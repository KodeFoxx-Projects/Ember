shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_disabled;
uniform int kind;
uniform vec3 sun;
uniform bool night;
uniform float darkness;
uniform float detail;
uniform float clock;
uniform vec4 weather;
uniform vec2 surface_water;
uniform float coat_snow;
// Accumulated rain, fresh snow, current rainfall and the glacial island.
uniform vec4 soil_state;
uniform vec3 paw_splash;
uniform bool flame=false;
uniform vec3 fox_pos;
uniform vec3 mouse_pos;
uniform vec4 rest_focus=vec4(0.);
instance uniform int rig = 0;
instance uniform vec4 bend = vec4(0.);
instance uniform vec4 paw_pose = vec4(0.);
varying vec3 world;
varying vec3 v_color;
varying vec3 local_point;
varying flat float cover;
varying flat float eye_closure;
void vertex(){
 local_point=VERTEX;
 cover=0.;
 eye_closure=0.;
 v_color=pow(COLOR.rgb,vec3(2.2));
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
 if(kind>=1&&kind<=3){
  float gust=sin(world.x*1.57+world.z*.94+TIME*1.57)+.47*sin(world.z*3.1+TIME*2.3);
  vec2 breeze=weather.xy*(.27+weather.z*1.7)*(.48+gust);
  if(kind==1){VERTEX.xz+=breeze*.084*COLOR.a;}
  else if(kind==2){VERTEX.xz+=breeze*VERTEX.y*.12;}
  else {VERTEX.xz+=breeze*max(0.,VERTEX.y-2.)*.017;}
 }
}
// Material variation is locked to the model, so grass and fur carry it with them.
float fleck(vec2 p){
 vec3 q=fract(p.xyx*vec3(.1031,.1030,.0973));
 q+=dot(q,q.yzx+33.33);
 return fract((q.x+q.y)*q.z);
}
float mottling(vec2 p){
 vec2 i=floor(p),u=fract(p);
 u=u*u*(3.-2.*u);
 return mix(mix(fleck(i),fleck(i+vec2(1.,0.)),u.x),
            mix(fleck(i+vec2(0.,1.)),fleck(i+1.),u.x),u.y);
}
void fragment(){
 // CUTOUT_START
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
 // CUTOUT_END
 vec3 c=v_color;
 float bark=0.;
 if(kind==3){
  bark=(1.-smoothstep(.04,.09,c.g))*(1.-smoothstep(.12,.18,c.r))*smoothstep(.008,.025,c.r-c.g);
  bark=max(bark,1.-smoothstep(1.2,2.4,local_point.y));
 }
 if(detail>1.5){
  float near_view=1.-smoothstep(8.,30.,length(VERTEX));
  if(kind==3){
   vec2 surface=vec2(local_point.x+.71*local_point.z,local_point.y+.28*local_point.z);
   float canopy=.53*mottling(surface*vec2(3.1,4.7))+.47*mottling(local_point.xz*4.9);
   float speck=.56*mottling(surface*vec2(13.,18.)+canopy*2.7)+.44*mottling(local_point.zy*17.);
   float grain=mottling(surface*vec2(37.,3.1)+canopy);
   float clusters=.62+canopy*.49+smoothstep(.28,.76,speck)*.36;
   c*=mix(1.,mix(clusters,.64+.83*grain,bark),near_view);
   c*=mix(vec3(.71,.81,.9),vec3(1.09,1.04,.98),smoothstep(.1,6.1,local_point.y));
  }else if(kind==1||kind==2){
   float tip=smoothstep(.01,.39,local_point.y);
   c*=mix(vec3(.38,.51,.47),vec3(1.06,1.05,.94),tip);
   c*=.81+.34*mottling(world.xz*1.94);
  }else if(kind==0||kind==6){
   vec2 patch=world.xz+world.y*vec2(.73,.61);
   float m1=mottling(patch*2.7);
   float m2=mottling(patch*11.3+m1*1.7);
   c*=.84+.26*m1+.12*(m2-.5)*near_view;
   if(kind==0){
    float top=smoothstep(.45,.92,NORMAL.y);
    c*=mix(vec3(.88,.9,.95),vec3(1.04,1.03,.97),top);
    NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX)*vec3(m2-.5,0.,m1-.5)*near_view*.14);
   }
  }
 }
 if(kind==1 || kind==2)NORMAL=normalize(mix(NORMAL,(VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz,.72));
 if(kind==4){
  float n=sin(world.x*5.7+sin(world.z*3.1))*cos(world.z*6.4+world.x*4.3);
  vec3 offset=world-fox_pos;
  c*=1.-.39*exp(-dot(offset,offset)*3.2);
  float grain=world.z*51.+world.x*26.;
  c*=1.+.041*n+.02*sin(grain)*(1.-smoothstep(.8,3.,fwidth(grain)));
  if(detail>1.5){
   // Broad pools of light, drifting over the trail without moving the terrain.
   vec2 q=world.xz*.31+weather.xy*.17+vec2(.024,-.017)*clock;
   float shade=smoothstep(.08,1.41,sin(q.x+.52*sin(q.y))+cos(q.y*1.7-q.x*.28));
   c*=mix(vec3(1.),mix(vec3(.86,.91,.98),vec3(1.07,1.035,.97),shade),1.-darkness);
   vec2 soil=world.xz;
   float earth=mottling(soil*2.1);
   float grit=mottling(soil*37.+earth*2.);
   float coarse=mottling(soil*11.+earth);
   float closeup=1.-smoothstep(4.,17.,length(VERTEX));
   c*=mix(vec3(.78,.83,.88),vec3(1.06,1.03,.96),earth);
   c*=1.+closeup*((grit-.5)*.24+(coarse-.5)*.32);
   c+=vec3(.048,.038,.03)*smoothstep(.68,.92,coarse)*closeup;
   NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX)*vec3(grit-.5,0.,coarse-.5)*closeup*.18);
  }
 }
 float rim=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
 float glow=pow(max(0.,dot(-VIEW,(VIEW_MATRIX*vec4(sun,0.)).xyz)),3.);
 ALBEDO=c;
 ROUGHNESS=1.;
 if(flame){
  EMISSION=c*(.22+.66*COLOR.g+.15*sin(TIME*4.+world.y*6.))+vec3(.35,.023,.01)*rim;
 } else if(kind==5){
  if(detail>1.5&&!(rig==3&&COLOR.a>.5)){
   vec3 p=local_point;
   vec2 grain=p.xy*vec2(228.,71.)+p.z*vec2(31.,124.);
   float wool=.66*mottling(grain+2.7*mottling(p.xy*18.))+.34*mottling(p.zy*vec2(201.,84.));
   c*=mix(.68,1.09,wool)*mix(.77,1.,smoothstep(-.4,.74,NORMAL.y));
   if(rig==3){
    float brow=1.-smoothstep(.02,.083,length((vec2(abs(p.x),p.y)-vec2(.165,.133))*vec2(.82,1.52)));
    c+=vec3(.084,.047,.018)*brow*smoothstep(.14,.28,-p.z);
   }
  }
  float wet=weather.w;
  float sheen=pow(max(0.,dot(NORMAL,normalize(VIEW+(VIEW_MATRIX*vec4(sun,0.)).xyz))),18.);
  ALBEDO=c*(1.-wet*.44);
  EMISSION=c*(.125-wet*.056)+vec3(1.,.56,.23)*rim*mix(.53,.16,darkness)*(.19+glow);
  EMISSION+=wet*(.29*sheen+.13*rim)*vec3(.75,.91,1.);
  // Keep the deposit attached to the coat. Leave the eyes, snout and feet bare.
  if(coat_snow>.01&&(rig==4||rig==2||rig==3&&local_point.y>.11&&local_point.z>-.30)){
   float top=dot(NORMAL,VIEW_MATRIX[1].xyz);
   vec2 patch=local_point.xz+local_point.y*vec2(.79,.43);
   float grain=mottling(patch*21.)-.5;
   if(detail>1.5)grain+=.37*(mottling(patch*88.)-.5);
   float snow=smoothstep(.87,1.22,top+.51*grain+.72*coat_snow)*smoothstep(.01,.47,coat_snow);
   ALBEDO=mix(ALBEDO,vec3(.79,.89,.97)*(.94+.14*grain),snow*.93);
   EMISSION=mix(EMISSION,vec3(.09,.12,.17)*(.67+rim),snow);
  }
  if(rig==3&&COLOR.a>.5){
   float open_eye=1.-eye_closure;
   // The lashes meet before the last glint can thin to a bright line.
   float exposed=open_eye*smoothstep(.04,.26,open_eye);
   ALBEDO=mix(vec3(.018,.012,.014),c,exposed);
   EMISSION=COLOR.a>.94?vec3(1.8,1.75,1.67)*exposed:
    (c*.42+vec3(.044,.056,.079)*sheen+vec3(.02,.031,.05)*rim)*exposed;
  }
 } else if(kind==4){
  ALBEDO*=1.-soil_state.x*.21;
  EMISSION=c*.047;
  vec2 ground=world.xz;
  float frozen=soil_state.w*(1.-smoothstep(11.45,12.,length(ground-vec2(70.,-54.))));
  if(frozen>.0 || soil_state.x>.08 || soil_state.y>.02){
   float wet=soil_state.x;
   float x=ground.x,z=ground.y;
   float basin=.48+.19*sin(1.71*x+.86*sin(2.42*z))+.21*cos(2.33*z+.91*sin(.79*x))+.12*sin(3.2*x-2.9*z);
   vec3 up=(VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz;
   float flatness=smoothstep(.945,.982,abs(dot(up,NORMAL)));
   float pool=smoothstep(.04,.18,wet)*flatness*smoothstep(.04,.13,world.y)*smoothstep(1.01,1.06,basin+.44*wet)*(1.-frozen);
   float powder=soil_state.y*(1.-.94*frozen)*(1.-pool)*smoothstep(.15,.83,basin+.4*soil_state.y);
   ALBEDO=mix(ALBEDO,vec3(.76,.87,.96),.67*powder);
   if(pool+frozen>.001){
    vec3 eye=normalize(world-CAMERA_POSITION_WORLD);
    float gleam=pow(1.-clamp(-eye.y,0.,1.),3.);
    vec3 sky=mix(vec3(.29,.55,.72),vec3(.023,.055,.14),darkness);
    float glint=pow(max(0.,dot(reflect(eye,vec3(0.,1.,0.)),sun)),96.);
    float shine=.0;
    if(frozen>.0){
     vec2 q=vec2(ground.x+.27*ground.y,ground.y-ground.x*.42);
     float vein=abs(sin(q.x+.12*sin(q.y*4.)+.06*sin(q.y*1.6)+.02*sin(q.y*18.)));
     shine+=.27*(1.-smoothstep(.0,.034+fwidth(vein),vein))*mottling(ground*.63);
     float frost=mottling(ground*.42)+.24*mottling(ground*3.1);
     float lip=smoothstep(8.8,12.4,length(ground-vec2(70.,-54.))+1.8*frost);
     vec3 sheet=mix(vec3(.021,.126,.31),vec3(.17,.56,.78),clamp(.17+.71*frost+.17*gleam,0.,1.));
     ALBEDO=mix(ALBEDO,mix(sheet,vec3(.73,.88,.94),lip*.88),.79*frozen);
     ROUGHNESS=mix(ROUGHNESS,.115+.34*lip,frozen);
    }
    if(pool>.0){
     float age=clock-paw_splash.z;
     float ring=length(ground-paw_splash.xy)-age*.85;
     shine+=.64*exp(-690.*ring*ring)*(1.-smoothstep(.05,.64,age));
     if(soil_state.z>.0&&detail>.5){
      vec2 cell=ground*1.9;
      float life=fract(clock*1.3+fleck(floor(cell)));
      float diff=length(fract(cell)-.5)-life*.45;
      shine+=.32*soil_state.z*(1.-smoothstep(.0,.055,abs(diff)))*(1.-life);
     }
    }
    ALBEDO=mix(ALBEDO,vec3(.065,.14,.17),pool*.78);
    EMISSION+=(pool+.69*frozen)*(sky*(.14+.52*gleam)+vec3(.81,.92,1.)*shine+vec3(1.,.84,.62)*glint);
   }
  }
 } else if(kind==1 || kind==2) {
  EMISSION=c*(.13+glow*.26);
 } else if(kind==3){
  float leaves=smoothstep(1.5,4.,world.y);
  vec3 backlight=vec3(1.,.75,.39)*glow*(1.-darkness);
  EMISSION=c*(.063+leaves*(backlight*.27+rim*.042));
 } else if(kind==6){
  EMISSION=vec3(.014,.028,.05)+c*.16;
 } else {EMISSION=c*.063;}
 if(kind>=1&&kind<=3&&max(surface_water.x,surface_water.y)>.005){
  // Porous bark stays dark after the thin film on the leaves has dried.
  float water=mix(surface_water.x,surface_water.y,bark);
  float facing=clamp(dot(NORMAL,VIEW_MATRIX[1].xyz),0.,1.);
  float film=water*mix(.53+.47*facing,.88,bark);
  float reflection=max(0.,dot(NORMAL,normalize(VIEW+mat3(VIEW_MATRIX)*sun)));
  float glint=pow(reflection,mix(42.,18.,bark));
  ALBEDO*=1.-film*mix(.26,.4,bark);
  EMISSION*=1.-film*.23;
  EMISSION+=vec3(.59,.78,1.)*film*(.52+.48*(1.-darkness))*
    (.12*rim+.26*glint)*mix(1.,.48,bark);
 }
}
