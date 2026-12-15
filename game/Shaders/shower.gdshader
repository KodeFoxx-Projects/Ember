shader_type spatial;
render_mode world_vertex_coords, unshaded, cull_disabled, depth_draw_never, shadows_disabled;

uniform vec4 weather;
uniform vec3 travel;
uniform float snowfall;
varying float strength;

void vertex(){
    // World-space lattice recentered outside the visible volume. No CPU particle updates.
    float id=float(INSTANCE_ID)+.5;
    vec3 seed=fract(id*vec3(.75487767,.56984029,.438579));
    float snow=snowfall;
    vec3 extent=vec3(13.,8.,13.);
    vec3 pos=seed*extent*2.;
    pos.xz+=travel.xz*(1.9+seed.z);
    pos.y-=travel.y*(.84+.32*seed.x);
    pos.x+=snow*.39*sin(pos.y*1.6+id);
    vec3 near_eye=mod(pos-CAMERA_POSITION_WORLD+extent,extent*2.)-extent;
    float d=length(near_eye);
    pos=CAMERA_POSITION_WORLD+near_eye;
    float fade=smoothstep(1.2,2.7,d)*(1.-smoothstep(8.,12.8,d));
    fade*=smoothstep(0.,.26,pos.y)*(1.-smoothstep(6.5,7.9,abs(near_eye.y)));
    strength=fade*weather.z*(.46+.31*seed.y+.18*snow);
    vec3 down=vec3(.31*weather.x,-1.,.31*weather.y);
    down=mix(down,-INV_VIEW_MATRIX[1].xyz,snow);
    float width=mix(.028,.061,snow);
    float span=mix(.31+.14*seed.z,.072,snow);
    VERTEX=pos+(UV.x-.5)*width*INV_VIEW_MATRIX[0].xyz+(UV.y-.5)*span*down;
}

void fragment(){
    vec2 uv=UV*2.-1.;
    ALBEDO=mix(vec3(1.29,1.53,1.9),vec3(.66,.93,1.36),weather.w);
    ALPHA=strength*(1.-smoothstep(.16,1.,dot(uv,uv)));
}
