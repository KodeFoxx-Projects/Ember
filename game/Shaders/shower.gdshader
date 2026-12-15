shader_type spatial;
render_mode world_vertex_coords, unshaded, cull_disabled, depth_draw_never, shadows_disabled;

uniform vec4 weather;
uniform vec3 travel;
uniform float snowfall;
uniform float active_drops;
varying float strength;

void vertex(){
    // World-space lattice recentered outside the visible volume. No CPU particle updates.
    float id=float(INSTANCE_ID)+.5;
    vec3 seed=fract(id*vec3(.75487767,.56984029,.438579));
    // Let individual rain streaks fade into flakes instead of changing every
    // particle's shape and speed at once during a forecast transition.
    float selector=.055+.89*fract(id*.328173);
    float snow=step(selector,snowfall);
    float weight=smoothstep(.0,.052,abs(snowfall-selector));
    weight*=smoothstep(.0,78.,active_drops-id);
    float force=length(weather.xy);
    vec3 extent=vec3(13.,8.,13.);
    vec3 pos=seed*extent*2.;
    pos.xz+=travel.xz*(1.42+seed.z);
    pos.y-=travel.y*mix(.84+.32*seed.x,.096+.116*seed.x,snow);
    if(snow>.5){
        float swirl=pos.y*1.38+id;
        pos.xz+=vec2(sin(swirl),cos(swirl*.78))*(.21+.34*force);
    }
    vec3 near_eye=mod(pos-CAMERA_POSITION_WORLD+extent,extent*2.)-extent;
    float d=length(near_eye);
    pos=CAMERA_POSITION_WORLD+near_eye;
    float fade=smoothstep(1.2,2.7,d)*(1.-smoothstep(8.,12.8,d));
    fade*=smoothstep(0.,.26,pos.y)*(1.-smoothstep(6.5,7.9,abs(near_eye.y)));
    strength=weight*fade*sqrt(weather.z)*(.43+.29*seed.y+.19*snow);
    vec3 down=vec3(.36*weather.x,-1.,.36*weather.y);
    down=mix(down,-INV_VIEW_MATRIX[1].xyz,snow);
    float size=.78+.38*seed.z;
    float width=mix(.017+.011*weather.z,.064*size,snow);
    float span=mix(.16+.16*weather.z+.13*seed.z,.074*size,snow);
    VERTEX=pos+(UV.x-.5)*width*INV_VIEW_MATRIX[0].xyz+(UV.y-.5)*span*down;
}

void fragment(){
    vec2 uv=UV*2.-1.;
    ALBEDO=mix(vec3(1.29,1.53,1.9),vec3(.66,.93,1.36),weather.w);
    ALPHA=strength*(1.-smoothstep(.16,1.,dot(uv,uv)));
}
