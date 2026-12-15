shader_type spatial;
render_mode cull_disabled, depth_draw_never, ambient_light_disabled, specular_disabled;
uniform vec3 water : source_color;
uniform vec3 light_tint : source_color;
uniform vec3 sun;
uniform vec3 moon;
uniform bool night;
uniform float clock;
uniform float detail;
uniform vec4 weather;
uniform float snowfall;
uniform vec2 flow;
uniform vec3 canopy : source_color;
uniform sampler2D tree_line : filter_linear, repeat_enable;
uniform vec2 lake_center;
uniform vec4 ripples[5];
uniform sampler2D depth_map : hint_depth_texture, filter_nearest, repeat_disable;
uniform sampler2D view_map : hint_screen_texture, filter_linear_mipmap, repeat_disable;
varying vec3 world;
varying vec3 direct_light;

void vertex(){world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}

float depth_at(vec2 uv, mat4 inv){
 float z=textureLod(depth_map,uv,0.).r;
 return -inv[3].z/(z*inv[2].w+inv[3].w);
}
float hash(vec2 p){
 vec3 q=fract(vec3(p.xyx)*.1031);
 q+=dot(q,q.yzx+33.33);
 return fract((q.x+q.y)*q.z);
}
float noise(vec2 p){
 vec2 a=floor(p),b=fract(p);b=b*b*(3.-2.*b);
 return mix(mix(hash(a),hash(a+vec2(1,0)),b.x),mix(hash(a+vec2(0,1)),hash(a+1.),b.x),b.y);
}
// A narrow core reflected from individual wave facets, over a long path of glints.
float glimmer(vec3 ray,vec3 source,float flecks){
 vec2 across=vec2(source.z,-source.x);
 float side=dot(ray.xz,across);
 float height=ray.y-source.y;
 float path=exp(-side*side*235.-height*height*23.)*smoothstep(.66,.93,dot(ray,source));
 float core=pow(max(.0,dot(ray,source)),630.);
 return (1.82*core+path*(.082+1.24*flecks))*smoothstep(-.075,.061,source.y);
}
void fragment(){
 vec2 p=world.xz;
 float t=clock;
 vec3 eye=normalize(world-CAMERA_POSITION_WORLD);
 float depth=max(0.,(depth_at(SCREEN_UV,INV_PROJECTION_MATRIX)+VERTEX.z)*max(.04,-eye.y));
 float rain=weather.z*(1.-snowfall);
 float breeze=length(weather.xy);
 float a=noise((p-flow*.43)*vec2(.72,2.4)+vec2(.09,.27)*t);
 float b=noise((p-flow*.21)*vec2(2.1,5.7)-vec2(.31,.53)*t+a*.8);
 vec2 slope=vec2(a-.5,b-.5)*vec2(.084,.106)*(.64+.82*breeze);
 // Capillary waves vanish at a distance, before they can shimmer between frames.
 float close_wave=1.-smoothstep(5.,21.,length(world-CAMERA_POSITION_WORLD));
 if(detail>1.5&&close_wave>0.){
  vec2 grain=p*vec2(6.7,12.1)-flow*2.7;
  slope+=vec2(noise(grain+t*.83)-.5,noise(grain.yx-t*.66)-.5)*.021*close_wave;
 }
 float crest=0.;
 if(rain>.01){
  vec2 cell=p*1.63;
  float phase=hash(floor(cell));
  float cycle=t*(.67+.78*phase)+phase*17.;
  float age=fract(cycle);
  vec2 seed=floor(cell)+19.51*floor(cycle);
  vec2 drop=vec2(hash(seed),hash(seed+7.3));
  vec2 q=fract(cell)-.38-drop*.24;
  float radius=length(q);
  float lap=abs(radius-.37*age);
  float density=smoothstep(.0,.21,rain-.8*fract(drop.x+drop.y));
  float ring=density*sqrt(rain)*(1.-smoothstep(.004,.045,lap))*(1.-age);
  slope+=q/max(.025,radius)*ring*.085;
  crest+=.79*ring;
 }
 for(int i=0;i<5;i++){
  float age=ripples[i].z;
  if(age>=1.8)continue;
  vec2 q=p-ripples[i].xy;
  float qlen=length(q);
  float d=qlen-age*1.35;
  float ring=exp(-19.*d*d)*(1.-smoothstep(.1,1.8,age));
  slope+=q/max(.001,qlen)*ring*.155*sin(25.*d);
  crest+=ring*max(0.,cos(d*25.));
 }
 vec3 n=normalize(vec3(slope.x,1.,slope.y));
 vec3 r=reflect(eye,n);
 float fr=pow(1.-clamp(-dot(eye,n),0.,1.),3.);
 vec2 uv=SCREEN_UV+slope*min(.13,depth*.29);
 if(depth_at(uv,INV_PROJECTION_MATRIX)<-VERTEX.z)uv=SCREEN_UV;
 vec3 sand=textureLod(view_map,uv,.46).rgb;
 if(detail>.5&&depth>0.03&&depth<1.35&&weather.w<.72){
  float cwave=1.-abs(a-b)*2.;
  float caustic=pow(max(0.,cwave),6.)*(1.-smoothstep(.15,1.35,depth))*smoothstep(.02,.18,depth);
  if(detail>1.5){
   vec2 drift_uv=p*3.1+vec2(a,b)*2.6;
   vec2 lattice=sin(drift_uv+vec2(.4,-.54)*t)+sin(drift_uv.yx*1.41+t*.39);
   float line=1.-smoothstep(.0,.21,abs(lattice.x*lattice.y-.23));
   caustic+=line*close_wave*.67*smoothstep(.02,.24,depth)*(1.-smoothstep(.4,1.35,depth));
  }
  sand+=light_tint*caustic*.19*(1.-weather.w)*(1.-.75*weather.z);
 }
 vec3 blue=water*(1.04-.43*weather.w)*(1.-.21*weather.z);
 vec3 absorb=exp(-depth*vec3(1.85,1.28,.96));
 vec3 shallows=mix(blue,sand*vec3(.78,.98,.92),absorb);
 vec3 sky_horizon=light_tint*(.91-.6*weather.w);
 float twilight=4.*weather.w*(1.-weather.w);
 sky_horizon=mix(sky_horizon,vec3(1.,.46,.28),twilight*.28*(1.-weather.z));
 vec3 sky=mix(sky_horizon,blue*1.48,smoothstep(.03,.61,r.y));
 if(detail>1.5&&night&&weather.w>.12){
  float at=r.x*4.+r.z*3.+flow.x*.05;
  float band=exp(-abs(r.y-(.3+.1*sin(at*1.5)))*9.);
  sky+=mix(vec3(.05,.82,.48),vec3(.34,.16,.72),smoothstep(.12,.52,r.y))*band*weather.w*.26*(1.-.6*weather.z);
 }
 float open_sky=1.;
 if(detail>.5&&r.y<.98){
  // Intersect a circular stand-in for the distant bank, with parallax across the lake.
  vec2 dir=r.xz/max(length(r.xz),.001);
  vec2 offset=p-lake_center;
  float k=dot(offset,dir);
  float span=sqrt(max(.01,k*k+484.-dot(offset,offset)))-k;
  vec2 bank=offset+dir*span;
  vec3 profile=textureLod(tree_line,vec2(atan(bank.y,bank.x)/TAU,.5),0.).rgb;
  open_sky=smoothstep(profile.r-.045,profile.r+.055,r.y*span/22.);
  vec3 trees=mix(vec3(.032,.119,.109),canopy,profile.g*profile.g)*(.61+profile.b*.52);
  trees*=1.-.67*weather.w;
  sky=mix(trees,sky,.32+.68*open_sky);
 }
 // Trace the mirrored ray in view space, fading to the sky at the screen edges.
 vec3 ray=mat3(VIEW_MATRIX)*r;
 vec3 reflected=sky;
 if(r.y<.72){
  float previous=.05,previous_len=0.;
  int steps=detail<.5?10:(detail<1.5?16:28);
  float jitter=detail>1.5?hash(FRAGCOORD.xy+fract(t)*37.)*.45:0.;
  for(int i=1;i<=steps;i++){
   float u=(float(i)-jitter)/float(steps);
   float len=2.74*u+35.*u*u;
   vec3 hit=VERTEX+ray*len;
   vec4 projected=PROJECTION_MATRIX*vec4(hit,1.);
   vec2 st=projected.xy/projected.w*.5+.5;
   if(hit.z>-.06||any(lessThan(st,vec2(.001)))||any(greaterThan(st,vec2(.999))))break;
   float gap=depth_at(st,INV_PROJECTION_MATRIX)+hit.z;
   if(gap<0.&&previous>0.&&gap>-.62-len*.21){
    // Refine the coastline and reflected tree silhouettes at native resolution.
    if(detail>1.5){
     float lo=previous_len,hi=len;
     for(int j=0;j<4;j++){
      float mid=(lo+hi)*.5;
      vec3 probe=VERTEX+ray*mid;
      vec4 clip=PROJECTION_MATRIX*vec4(probe,1.);
      vec2 tex=clip.xy/clip.w*.5+.5;
      if(depth_at(tex,INV_PROJECTION_MATRIX)+probe.z>0.)lo=mid;
      else {hi=mid;st=tex;}
     }
    }
    vec2 edge=min(st,1.-st);
    float weight=smoothstep(.0,.08,min(edge.x,edge.y));
    reflected=mix(sky,textureLod(view_map,st,1.16+.63*breeze).rgb,weight);
    open_sky*=1.-weight;
    break;
   }
   previous=gap;previous_len=len;
  }
 }
 float flecks=detail<.5?smoothstep(.46,.79,b):smoothstep(.56,.78,noise(p*vec2(4.,18.)-flow*1.72+t*.48));
 float gold=glimmer(r,sun,flecks)*(1.-weather.w);
 float silver=glimmer(r,moon,flecks)*weather.w;
 vec3 sparkle=gold*light_tint+silver*vec3(.39,.59,.84);
 sparkle*=(.31+.69*open_sky)*(1.-.81*weather.z);
 float lap=.038+.022*sin(2.7*t+a*5.)+.022*b;
 float foam=(1.-smoothstep(.0,.025,abs(depth-lap)))*smoothstep(.2,.7,b);
 vec3 col=mix(shallows,reflected,.23+.63*fr);
 col+=light_tint*(.28*foam+.32*crest)*(1.-.46*weather.w);
 float submerged=smoothstep(.0,.046,depth);
 // Let the real directional shadow map occlude the highlights without darkening reflections twice.
 EMISSION=mix(sand,col*.79,submerged);
 direct_light=(.21*col+sparkle)*submerged;
 ALBEDO=vec3(1.);
 ALPHA=1.;
}
void light(){
 if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=ATTENUATION*direct_light;
}
