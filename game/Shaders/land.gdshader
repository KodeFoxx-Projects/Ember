shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_disabled;
uniform int kind;
uniform vec3 sun;
uniform bool night;
uniform float darkness;
uniform float clock;
uniform vec4 weather;
uniform bool flame=false;
uniform vec3 fox_pos;
uniform vec3 mouse_pos;
uniform vec4 rest_focus=vec4(0.);
instance uniform int rig = 0;
instance uniform vec4 bend = vec4(0.);
instance uniform vec4 paw_pose = vec4(0.);
varying vec3 world;
varying flat float cover;
varying flat float eye_closure;
void vertex(){
 cover=0.;
 eye_closure=0.;
 if((rig==1||rig==5)&&bend.x<-.001){
  // Segment endpoints follow the solved knee and hock. Rotate the normal with
  // the bone, keeping the width of the limb and the shape of the toes intact.
  float k=rig==1?.046:-.093, h=rig==1?.012:.091;
  vec2 a=vec2(0.),b=vec2(-.288,k),c=vec2(0.),d=bend.xy;
  if(COLOR.a>.83){
   a=vec2(-.621,h-.052);b=a+vec2(-1.,0.);c=paw_pose.xy;
   d=c-vec2(cos(paw_pose.z),sin(paw_pose.z));
  }else if(COLOR.a>.5){
   a=vec2(-.436,h);b=vec2(-.617,h-.036);
   c=bend.zw;d=paw_pose.xy+vec2(.004,.016);
  }else if(COLOR.a>.16){
   a=b;b=vec2(-.436,h);c=bend.xy;d=bend.zw;
  }
  vec2 origin=normalize(b-a),axis=normalize(d-c);
  mat2 from=mat2(origin,vec2(-origin.y,origin.x));
  mat2 dest=mat2(axis,vec2(-axis.y,axis.x));
  vec2 point=transpose(from)*(VERTEX.yz-a);
  point.x*=length(d-c)/length(b-a);
  VERTEX.x+=paw_pose.w*smoothstep(0.,.56,-VERTEX.y);
  VERTEX.yz=c+dest*point;
  NORMAL.yz=dest*(transpose(from)*NORMAL.yz);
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
  if(COLOR.a>.5){
   eye_closure=VERTEX.x>0.?bend.w:bend.y;
   // Follow each eye's inner and outer corners even on a shortened muzzle.
   float corner=COLOR.a>.94?-.18:clamp((COLOR.a*255.-186.)/49.,-1.,1.);
   float lid=bend.z-.006+.01*corner-.014*corner*corner;
   VERTEX.y=mix(VERTEX.y,lid,eye_closure*.925);
   if(COLOR.a>.94){VERTEX.z+=eye_closure*.038;VERTEX.x*=1.-.12*eye_closure;}
  }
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
  if(rest_focus.w>0.){
   // During low portraits keep the face clear while retaining a soft frame of
   // nearby flowers. Lower stems along the view ray without moving the roots.
   vec2 axis=rest_focus.xz-CAMERA_POSITION_WORLD.xz;
   vec2 relative=world.xz-CAMERA_POSITION_WORLD.xz;
   float t=clamp(dot(relative,axis)/max(.001,dot(axis,axis)),0.,1.);
   float clear=1.-smoothstep(.42,.91,length(relative-axis*t));
   part*=1.-rest_focus.w*clear;
  }
  VERTEX.y*=mix(.12,1.,part);
 }
 vec2 breeze=weather.xy*(.27+weather.z*1.7)*(.48+gust);
 if(kind==1){VERTEX.xz+=breeze*.084*COLOR.a;}
 else if(kind==2){VERTEX.xz+=breeze*VERTEX.y*.12;}
 else if(kind==3){VERTEX.xz+=breeze*max(0.,VERTEX.y-2.)*.017;}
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
  EMISSION=c*(.22+.66*COLOR.g+.15*sin(TIME*4.+world.y*6.))+vec3(.35,.023,.01)*rim;
 } else if(kind==5){
  float wet=weather.w;
  float sheen=pow(max(0.,dot(NORMAL,normalize(VIEW+(VIEW_MATRIX*vec4(sun,0.)).xyz))),18.);
  ALBEDO=c*(1.-wet*.35);
  EMISSION=c*(.18-wet*.074)+vec3(1.,.56,.23)*rim*mix(.57,.16,darkness)*(.35+glow);
  EMISSION+=wet*(.21*sheen+.09*rim)*vec3(.75,.91,1.);
  if(rig==3&&COLOR.a>.5){
   float open_eye=1.-eye_closure;
   // The lashes meet before the last glint can thin to a bright line.
   float exposed=open_eye*smoothstep(.04,.26,open_eye);
   ALBEDO=mix(vec3(.018,.012,.014),c,exposed);
   EMISSION=COLOR.a>.94?vec3(1.8,1.75,1.67)*exposed:
    (c*.42+vec3(.044,.056,.079)*sheen+vec3(.02,.031,.05)*rim)*exposed;
  }
 } else if(kind==4){
  ALBEDO*=1.-weather.w*.13;
  EMISSION=c*.047;
 } else if(kind==1 || kind==2) {
  EMISSION=c*(.13+glow*.21);
 } else if(kind==6){
  EMISSION=vec3(.014,.028,.05)+c*.16;
 } else {EMISSION=c*.063;}
}
