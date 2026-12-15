shader_type sky;
uniform vec3 zenith : source_color;
uniform vec3 horizon : source_color;
uniform vec3 light_tint : source_color;
uniform vec3 sun;
uniform bool night;

float hash(vec2 p) {
 vec3 q = fract(vec3(p.xyx)*.1031);
 q += dot(q,q.yzx+33.33);
 return fract((q.x+q.y)*q.z);
}
float noise(vec2 p){
 vec2 a=floor(p), b=fract(p); b=b*b*(3.-2.*b);
 return mix(mix(hash(a),hash(a+vec2(1,0)),b.x),mix(hash(a+vec2(0,1)),hash(a+1.),b.x),b.y);
}
void sky(){
 vec3 d=EYEDIR;
 float h=max(0.,d.y), dist=length(d-sun);
 vec3 col=mix(horizon,zenith,smoothstep(.02,.69,pow(h,.68)));
 vec2 cloud=d.xz/(h+.09)*vec2(1.7,3.8);
 float cumulus=noise(cloud)*.58+noise(cloud*2.7)*.28+noise(cloud*6.)*.14;
 if(night){
  col*=.55;
  vec2 st=d.xz/(h+.32)*230.;
  col+=smoothstep(.995,1.,hash(floor(st)))*(1.-smoothstep(.07,.33,length(fract(st)-.5)))*2.8;
  float t=d.x*4.+d.z*3.;
  float wave=.285+.11*sin(t*1.52)+.07*sin(t*3.);
  float a=h-wave;
  col+=mix(vec3(.05,.95,.53),vec3(.37,.13,.8),smoothstep(.0,.3,a))*smoothstep(-.03,.044,a)*exp(-abs(a)*8.)*(.25+.75*noise(vec2(t*26.,0.)));
 }else{
  col=mix(col,light_tint*1.31,smoothstep(.54,.77,cumulus)*smoothstep(.09,.38,h)*.82);
 }
 col+=light_tint*(night?.28:1.24)*exp(-dist*6.);
 col+=light_tint*(night?.29:2.)*exp(-dist*18.);
 col+=light_tint*(night?2.2:10.)*(1.-smoothstep(.043,.047,dist));
 COLOR=col;
}
