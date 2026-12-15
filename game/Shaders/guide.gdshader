shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never, shadows_disabled;
uniform float clock;
uniform float amount;
uniform float darkness;
uniform bool column;
uniform vec3 tint : source_color;
void fragment(){
 float across=abs(UV.x*2.-1.);
 float core=exp(-across*across*7.);
 float fade=1.-smoothstep(.48,1.,across);
 float flow=.5+.5*cos(UV.y*42.-clock*4.);
 if(column){
  ALBEDO=mix(tint,vec3(1.,.92,.68),core*.53);
  ALPHA=amount*fade*core*(1.-smoothstep(.0,1.,UV.y))*.64;
 }else{
  ALBEDO=mix(tint,vec3(1.,.95,.79),core*.62)*(1.32-.33*darkness);
  ALPHA=amount*fade*(.16+core*(.44+.39*flow))*smoothstep(0.,.058,UV.y);
 }
}
