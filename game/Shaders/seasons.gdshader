shader_type spatial;
render_mode world_vertex_coords, cull_disabled, diffuse_lambert_wrap, specular_disabled;
uniform vec3 sun;
uniform bool night;
uniform float clock;
uniform vec2 paws;
uniform vec4 rest_focus=vec4(0.);
uniform vec4 weather;
uniform vec2 surface_water;
uniform vec4 leaf_flow;
varying float shimmer;
varying vec3 v_color;
varying float v_height;
varying flat float v_motion;

mat2 turn(float a){
    float c=cos(a), s=sin(a);
    return mat2(vec2(c,s),vec2(-s,c));
}

void vertex(){
    // The instance origin anchors roots, waterlines and leaf flight paths.
    vec3 anchor=MODEL_MATRIX[3].xyz;
    vec3 p=VERTEX-anchor;
    int motion=int(round(INSTANCE_CUSTOM.x*3.0));
    float phase=INSTANCE_CUSTOM.y*TAU;
    float variety=INSTANCE_CUSTOM.z;
    float wind=sin(clock*1.56-dot(anchor.xz,vec2(.89,.46)));
    vec2 away=anchor.xz-paws;
    float d=length(away);
    float contact=1.-smoothstep(.15,1.24,d);
    vec2 push=away/max(.12,d)*contact;
    shimmer=0.;
    if(motion==0){
        float h=max(0.,p.y);
        float gust=wind+.42*sin(clock*2.35+phase)+leaf_flow.z*.35;
        p.xz+=h*(weather.xy*(.14+.15*gust)*h+push*.78);
        p.y-=h*(.77*contact*contact+weather.z*.038);
        // Bend the whole clump from its root. Tall lupines and reeds use a
        // separate material from the meadow grass and can mask a low portrait.
        if(rest_focus.w>0.){
            vec2 axis=rest_focus.xz-CAMERA_POSITION_WORLD.xz;
            vec2 offset=anchor.xz-CAMERA_POSITION_WORLD.xz;
            float t=clamp(dot(offset,axis)/max(.001,dot(axis,axis)),0.,1.);
            float amount=rest_focus.w*(1.-smoothstep(.72,1.35,length(offset-axis*t)));
            p.y*=1.-.94*amount;
        }
    }else if(motion==1){
        float wave=sin(clock*1.83+phase);
        p.y+=(.009+.004*weather.z)*wave+p.x*.018*wind;
        p.xz+=.038*vec2(wind,wave)+push*.68+.13*weather.xy;
    }else if(motion==2){
        // A gust sheds leaves under the canopy. Quieter air lets them settle.
        float range_end=19.+7.*leaf_flow.w;
        float strength=leaf_flow.y*(.55+.225*leaf_flow.w);
        float show=smoothstep(.0,.13,strength-INSTANCE_CUSTOM.w)
            *(1.-smoothstep(range_end-6.,range_end,distance(anchor,CAMERA_POSITION_WORLD)));
        if(show>.001){
            float age=fract(INSTANCE_CUSTOM.y+leaf_flow.x*(.083+variety*.063));
            float a=age*TAU;
            float lift=sin(PI*age);
            mat2 roll=turn((.72*sin(a*4.+phase)+.38+.37*leaf_flow.z)*lift);
            mat2 spin=turn(2.*a+phase+.62*sin(a*3.)+leaf_flow.z*.88);
            p.xy=roll*p.xy;
            p.xz=spin*p.xz;
            NORMAL.xy=roll*NORMAL.xy;
            NORMAL.xz=spin*NORMAL.xz;
            p*=show*smoothstep(0.,.08,age)*(1.-smoothstep(.91,1.,age));
            p+=vec3(.85*sin(a+phase),(.88+.34*variety)*5.8*(1.-age),.72*cos(2.*a+phase));
            p.y+=lift*(.23*sin(3.*a)+.62*leaf_flow.z);
            p.xz+=weather.xy*((age-.16)*3.6+lift*wind);
        }else{
            p=vec3(0.);
        }
    }else{
        float glint=max(0.,sin(1.37*clock+phase+dot(NORMAL,sun)*3.));
        shimmer=pow(glint,18.)*smoothstep(.24,.83,p.y);
    }
    VERTEX=anchor+p;
    v_height=p.y;
    v_motion=float(motion);
    v_color=pow(COLOR.rgb*mix(vec3(1.,.86,.89),vec3(.91,1.,1.),variety),vec3(2.2));
}

void fragment(){
    vec3 tint=v_color;
    if(v_motion<.5){
        float tip=smoothstep(-.02,.48,v_height);
        tint*=mix(vec3(.52,.62,.58),vec3(1.05,1.03,.96),tip);
    }
    float glow=pow(max(0.,dot(-VIEW,(VIEW_MATRIX*vec4(sun,0.)).xyz)),3.);
    float rim=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
    float translucency=(v_motion<.5||abs(v_motion-2.)<.5)?glow*(1.-weather.w)*.24:0.;
    float film=surface_water.x;
    ALBEDO=tint*(1.-.24*film);
    ROUGHNESS=.86-.32*film;
    EMISSION=tint*(.11+.11*weather.w+translucency+shimmer*1.34)+vec3(1.,.86,.62)*tint*rim*(1.-weather.w)*.09;
    if(film>.005){
        float bead=pow(max(0.,dot(NORMAL,normalize(VIEW+mat3(VIEW_MATRIX)*sun))),34.);
        EMISSION+=vec3(.59,.78,1.)*film*(.1*rim+.23*bead)*(1.-.5*weather.w);
    }
}
