shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_disabled;
uniform int kind;
uniform vec3 sun;
uniform bool night;
uniform bool flame=false;
uniform vec3 fox_pos;
uniform vec3 mouse_pos;
instance uniform int rig = 0;
instance uniform vec4 bend = vec4(0.);
varying vec3 world;
varying flat float cover;
void vertex(){
 cover=0.;
 if(rig==1){
  // Calf and paw follow the support point. Keep toes level as the knee bends.
  float t=clamp(-VERTEX.y/.60,0.,1.);
  VERTEX.yz+=bend.xy*t+bend.zw*sin(t*3.141593);
 } else if(rig==2){
  // Curve the brush around the haunches, with ripples travelling toward the tip.
  float z=VERTEX.z, a=bend.x*z;
  if(abs(bend.x)>.001){
   VERTEX.xz=vec2((1.-cos(a))/bend.x+VERTEX.x*cos(a),sin(a)/bend.x-VERTEX.x*sin(a));
   NORMAL.xz=mat2(vec2(cos(a),-sin(a)),vec2(sin(a),cos(a)))*NORMAL.xz;
  }
  VERTEX.x+=bend.y*z*z*sin(bend.z-3.1*z);
  VERTEX.y+=bend.w*z*z;
 }else if(rig==4){
  VERTEX.y-=.245*bend.x*smoothstep(.71,1.21,VERTEX.y)*smoothstep(.15,.43,-VERTEX.z);
 }else if(rig==3){
  VERTEX.y-=bend.x*smoothstep(.15,.43,-VERTEX.z)*(1.-smoothstep(-.095,-.038,VERTEX.y));
 }
 if(kind==3){
  vec2 line=fox_pos.xz-CAMERA_POSITION_WORLD.xz;
  vec2 offset=MODEL_MATRIX[3].xz-CAMERA_POSITION_WORLD.xz;
  float fraction=dot(offset,line)/max(dot(line,line),.01);
  float near_line=length(offset-line*clamp(fraction,0.,1.));
  float radius=2.73*length(MODEL_MATRIX[0].xyz);
  cover=(1.-smoothstep(radius-.27,radius+.23,near_line))*(1.-smoothstep(.92,1.18,fraction));
 }
 world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
 if(flame){VERTEX.x+=.056*sin(TIME*4.+VERTEX.z*9.)*max(0.,VERTEX.y);}
 float gust=sin(world.x*1.57+world.z*.94+TIME*1.57)+.47*sin(world.z*3.1+TIME*2.3);
 if(kind==1||kind==2){
  // Let grass bend below passing paws without lifting its roots.
  float part=min(smoothstep(.43,1.22,distance(world.xz,mouse_pos.xz)),smoothstep(.72,1.77,distance(world.xz,fox_pos.xz)));
  VERTEX.y*=mix(.12,1.,part);
 }
 if(kind==1){VERTEX.x+=gust*.064*COLOR.a;}
 else if(kind==2){VERTEX.x+=gust*VERTEX.y*.09;}
 else if(kind==3){VERTEX.x+=gust*max(0.,VERTEX.y-2.)*.006;}
}
void fragment(){
 if(kind==1||kind==2){
  float dist=length(world-CAMERA_POSITION_WORLD);
  if(dist<1.6)discard;
 }
 if(kind==3){
  // Clear individual overhanging branches across the line of sight.
  vec3 ray=fox_pos+vec3(0.,.86,0.)-CAMERA_POSITION_WORLD;
  vec3 v=world-CAMERA_POSITION_WORLD;
  float u=dot(v,ray)/max(.001,dot(ray,ray));
  if(u<1.03&&length(v-ray*max(u,0.))<1.29)discard;
 }
 if(kind==3 && cover>0.){
  float dither=fract(52.982*fract(dot(FRAGCOORD.xy,vec2(.06711056,.00583715))));
  if(cover>dither)discard;
 }
 vec3 c=pow(COLOR.rgb,vec3(2.2));
 if(kind==1 || kind==2)NORMAL=normalize(mix(NORMAL,(VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz,.72));
 if(kind==4){
  float n=sin(world.x*5.7+sin(world.z*3.1))*cos(world.z*6.4+world.x*4.3);
  vec3 offset=world-fox_pos;
  c*=1.-.39*exp(-dot(offset,offset)*3.2);
  c*=1.+.041*n+.02*sin(world.z*51.+world.x*26.);
 }
 float rim=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
 float glow=pow(max(0.,dot(-VIEW,(VIEW_MATRIX*vec4(sun,0.)).xyz)),3.);
 ALBEDO=c;
 ROUGHNESS=1.;
 if(flame){
  EMISSION=c*(.48+1.6*COLOR.g+.22*sin(TIME*4.+world.y*6.))+vec3(.39,.036,.01)*rim;
 } else if(kind==5){
  EMISSION=c*.28+vec3(1.,.51,.19)*rim*(night?.16:.58)*(.35+glow);
 } else if(kind==1 || kind==2) {
  EMISSION=c*(.13+glow*.21);
 } else if(kind==6){
  EMISSION=vec3(.014,.028,.05)+c*.16;
 } else {EMISSION=c*.063;}
}
