shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
uniform vec3 water : source_color;
uniform vec3 light_tint : source_color;
uniform vec3 sun;
uniform bool night;
uniform float clock;
uniform vec4 ripples[5];
uniform sampler2D depth_map : hint_depth_texture, filter_nearest, repeat_disable;
uniform sampler2D view_map : hint_screen_texture, filter_linear_mipmap, repeat_disable;
varying vec3 world;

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
void fragment(){
 vec2 p=world.xz;
 float t=clock;
 vec3 eye=normalize(world-CAMERA_POSITION_WORLD);
 float depth=max(0.,(depth_at(SCREEN_UV,INV_PROJECTION_MATRIX)+VERTEX.z)*max(.04,-eye.y));
 float a=noise(p*vec2(.72,2.4)+vec2(.16,.33)*t);
 float b=noise(p*vec2(2.1,5.7)-vec2(.31,.53)*t+a*.8);
 vec2 slope=vec2(a-.5,b-.5)*vec2(.088,.122);
 float crest=0.;
 for(int i=0;i<5;i++){
  vec2 q=p-ripples[i].xy;
  float age=ripples[i].z;
  float d=length(q)-age*1.35;
  float ring=exp(-19.*d*d)*(1.-smoothstep(.1,1.8,age));
  slope+=q/max(.001,length(q))*ring*.155*sin(25.*d);
  crest+=ring*max(0.,cos(d*25.));
 }
 vec3 n=normalize(vec3(slope.x,1.,slope.y));
 vec3 r=reflect(eye,n);
 float fr=pow(1.-clamp(-dot(eye,n),0.,1.),3.);
 vec2 uv=SCREEN_UV+slope*min(.13,depth*.29);
 if(depth_at(uv,INV_PROJECTION_MATRIX)<-VERTEX.z)uv=SCREEN_UV;
 vec3 sand=textureLod(view_map,uv,.46).rgb;
 vec3 blue=water*(night?.61:1.04);
 vec3 shallows=mix(sand*vec3(.69,.96,.89),blue,1.-exp(-depth*1.47));
 vec3 sky=mix(light_tint*(night?.31:.91),blue*1.48,smoothstep(.03,.61,r.y));
 // Trace the mirrored ray in view space, fading to the sky at the screen edges.
 vec3 ray=mat3(VIEW_MATRIX)*r;
 vec3 reflected=sky;
 float previous=.05;
 for(int i=1;i<=21;i++){
  float len=.135*float(i)+.079*float(i*i);
  vec3 hit=VERTEX+ray*len;
  vec4 projected=PROJECTION_MATRIX*vec4(hit,1.);
  vec2 st=projected.xy/projected.w*.5+.5;
  if(hit.z>-.06||any(lessThan(st,vec2(.001)))||any(greaterThan(st,vec2(.999))))break;
  float gap=depth_at(st,INV_PROJECTION_MATRIX)+hit.z;
  if(gap<0.&&previous>0.&&gap>-.62-len*.21){
   vec2 edge=min(st,1.-st);
   reflected=mix(sky,textureLod(view_map,st,1.75).rgb,smoothstep(.0,.08,min(edge.x,edge.y)));
   break;
  }
  previous=gap;
 }
 float sparkle=pow(max(dot(r,normalize(sun)),.0),780.);
 float lap=.038+.022*sin(2.7*t+a*5.)+.022*b;
 float foam=(1.-smoothstep(.0,.025,abs(depth-lap)))*smoothstep(.2,.7,b);
 vec3 col=mix(shallows,reflected,.17+.67*fr);
 col+=light_tint*(sparkle*1.61+.28*foam+.32*crest)*(night?.54:1.);
 ALBEDO=mix(sand,col,smoothstep(.0,.046,depth));
 ALPHA=1.;
}
