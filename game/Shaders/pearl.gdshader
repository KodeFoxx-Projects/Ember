shader_type spatial;
render_mode unshaded, shadows_disabled, depth_draw_never;
void fragment(){
    float rim=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),1.8);
    float gleam=pow(max(0.,dot(NORMAL,normalize(vec3(-.44,.52,.76)))),54.);
    ALBEDO=mix(vec3(.48,.9,1.),vec3(1.,.79,.73),smoothstep(.2,.8,NORMAL.y))+gleam*1.72;
    ALPHA=min(.9,.05+.85*rim+.8*gleam);
}
