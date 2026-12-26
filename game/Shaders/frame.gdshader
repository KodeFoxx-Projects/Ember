shader_type canvas_item;
uniform bool choosing;
uniform vec3 breath_frame;
void fragment(){
 vec2 uv=UV;
 float top=1.-smoothstep(-.05,.19,uv.y);
 float bottom=smoothstep(.78,1.05,uv.y);
 float edge=smoothstep(.32,.75,length(uv-.5));
 if(choosing){
  float side=1.-smoothstep(.20,.49,uv.x);
  float lower=smoothstep(.70,1.02,uv.y);
  COLOR=vec4(.022,.086,.093,clamp(.09+.80*side+.77*lower+.18*top,.0,.965));
 }else{
  vec4 frame=vec4(.02,.065,.09,.41*top+.48*bottom+.195*edge);
  if(breath_frame.x>0.){
   // Let the perimeter expand in phase with the fox, keeping the centre clear.
   float wave=breath_frame.y;
   vec2 p=uv-.5;
   float r=length(p);
   float swell=r-.32-.17*wave;
   float halo=1.-smoothstep(.0,.14,abs(swell));
   float rim=smoothstep(.19,.62,r);
   float light=(.105*halo+.055*wave)*rim;
   vec3 tint=breath_frame.z<.5?vec3(1.,.73,.34):breath_frame.z<1.5?vec3(.39,.92,.82):vec3(1.,.60,.72);
   float mask=frame.a+.23*rim*(1.-wave);
   float alpha=mask+light*(1.-mask);
   vec3 glow=(frame.rgb*mask*(1.-light)+tint*light)/max(.001,alpha);
   frame=mix(frame,vec4(glow,alpha),breath_frame.x);
  }
  COLOR=frame;
 }
}
