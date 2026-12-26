shader_type spatial;
render_mode world_vertex_coords, unshaded, cull_disabled, depth_draw_never, shadows_disabled;

uniform vec4 weather;
uniform vec3 travel;
uniform float snowfall;
uniform float active_drops;
uniform float puff=-1.;
varying float strength;
varying vec3 flake;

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
    if(puff>=0.){
        // Release the two sides of the ruff a beat apart. MODEL_MATRIX is
        // frozen at take-off, so the fox can run out from under the snow.
        snow=1.;
        float side=seed.x<.5?-1.:1.;
        float t=clamp(puff-.19*seed.z-(side>0.?.08:0.),0.,1.05);
        float span=.21+t*(.63+seed.y*1.72);
        vec3 local=vec3(side*span,1.08+seed.z*.19+t*(1.6+1.74*seed.x-4.39*t),
            mix(-.49,.31,seed.y)+t*(seed.z-.44)*1.48);
        pos=(MODEL_MATRIX*vec4(local,1.)).xyz;
        pos.xz+=weather.xy*t*t*.87;
        d=length(pos-CAMERA_POSITION_WORLD);
        strength=weather.z*smoothstep(0.,.07,t)*(1.-smoothstep(.59,1.04,t))*
            smoothstep(-.86,-.11,local.y)*smoothstep(.23,.71,d);
    }
    vec3 down=vec3(.36*weather.x,-1.,.36*weather.y);
    down=mix(down,-INV_VIEW_MATRIX[1].xyz,snow);
    vec3 right=INV_VIEW_MATRIX[0].xyz;
    float width=.017+.011*weather.z;
    float span=.16+.16*weather.z+.13*seed.z;
    flake=vec3(0.);
    if(snow>.5){
        float twist=id+(puff>=0.?puff*42.:travel.y)*(.041+.099*seed.z)*(seed.y<.5?-1.:1.);
        float tilt=.81+.19*cos(twist*1.72);
        float diameter=(.05+.086*seed.z*seed.z)*(puff>=0.?.73:1.);
        width=diameter;
        span=diameter*tilt;
        vec3 old=right;
        right=old*cos(twist)+down*sin(twist);
        down=down*cos(twist)-old*sin(twist);
        flake=vec3(1.-smoothstep(3.,7.,d),seed.y,.76+.24*cos(twist*3.));
    }
    VERTEX=pos+(UV.x-.5)*width*right+(UV.y-.5)*span*down;
}

float twig(vec2 p,vec2 a,vec2 b){
    vec2 v=b-a;
    return length(p-a-v*clamp(dot(p-a,v)/dot(v,v),0.,1.));
}
void fragment(){
    vec2 uv=UV*2.-1.;
    float soft=1.-smoothstep(.16,1.,dot(uv,uv));
    ALBEDO=mix(vec3(1.29,1.53,1.9),vec3(.66,.93,1.36),weather.w);
    if(flake.z>0.){
        ALBEDO=mix(vec3(1.63,1.86,2.1),vec3(.88,1.27,1.65),weather.w)*flake.z;
        if(flake.x>0.){
            // Fold into a 30 degree sector. Adjacent arms share their
            // branches. Subpixel arms dissolve into the far-field flurry.
            vec2 p=abs(uv);
            vec2 edge=vec2(-.5,.8660254);
            p-=2.*max(dot(p,edge),0.)*edge;
            p.y=abs(p.y);
            float w=clamp(fwidth(uv.x)*.64,.013,.26);
            float b=.33+.12*flake.y;
            float d=min(twig(p,vec2(.0),vec2(.91,0.))-.043,
                        twig(p,vec2(b,0.),vec2(b+.22,.31))-.037);
            d=min(d,twig(p,vec2(.64,0.),vec2(.81,.196))-.032);
            float centre=flake.y<.42?.225:.124;
            d=min(d,dot(p,vec2(.8660254,.5))-centre);
            if(flake.y>.65)d=min(d,abs(dot(p,vec2(.8660254,.5))-.268)-.025);
            float sharp=1.-smoothstep(-w,w,d);
            soft=mix(soft,sharp+.12*soft,flake.x*(1.-smoothstep(.105,.26,w)));
        }
    }
    ALPHA=strength*soft;
}
