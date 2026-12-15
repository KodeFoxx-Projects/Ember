shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never, shadows_disabled;
uniform vec3 tint : source_color;
uniform float intensity; uniform float clock;
uniform vec3 source;
uniform sampler2D depth_map : hint_depth_texture, filter_nearest, repeat_disable;
varying float phase;
void vertex(){
 phase=float(INSTANCE_ID)*4.27;
 float h=UV.y;
 vec3 side=cross(normalize(source),normalize(INV_VIEW_MATRIX[3].xyz-MODEL_MATRIX[3].xyz));
 vec3 offset=normalize(side)*((UV.x-.5)*(2.1-.92*h)+sin(clock*.26+phase)*.24);
 VERTEX=offset+source*h*20.;
}
void fragment(){
 vec4 behind=INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.-1.,texture(depth_map,SCREEN_UV).r,1.);
 float gap=VERTEX.z-behind.z/behind.w;
 float u=UV.x+.025*sin(phase+clock*.19);
 float w=sin(u*37.+phase+sin(clock*.28))*.13+sin(93.*u+clock*.48)*.06+.81;
 float haze=exp(-20.*(u-.5)*(u-.5))*smoothstep(0.,.17,UV.y)*(1.-smoothstep(.31,1.,UV.y));
 ALBEDO=tint;
 ALPHA=intensity*w*haze*smoothstep(0.,1.16,gap)*smoothstep(.41,2.,-VERTEX.z);
}
