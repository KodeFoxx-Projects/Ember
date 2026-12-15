shader_type canvas_item;
uniform bool choosing;
void fragment(){
 vec2 uv=UV;
 float top=1.-smoothstep(-.05,.19,uv.y);
 float bottom=smoothstep(.78,1.05,uv.y);
 float edge=smoothstep(.32,.75,length(uv-.5));
 if(choosing){
  float side=1.-smoothstep(.20,.49,uv.x);
  float lower=smoothstep(.70,1.02,uv.y);
  COLOR=vec4(.022,.086,.093,clamp(.09+.80*side+.77*lower+.18*top,.0,.965));
 }else COLOR=vec4(.02,.065,.09,.41*top+.48*bottom+.195*edge);
}
