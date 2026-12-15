shader_type spatial;
render_mode world_vertex_coords, cull_disabled, diffuse_lambert_wrap, specular_disabled;
uniform vec3 sun;
uniform bool night;
uniform float clock;
uniform vec2 paws;
uniform vec4 weather;
varying float shimmer;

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
        float gust=wind+.42*sin(clock*2.35+phase);
        p.xz+=h*(weather.xy*(.14+.15*gust)*h+push*.78);
        p.y-=h*(.77*contact*contact+weather.z*.038);
    }else if(motion==1){
        float wave=sin(clock*1.83+phase);
        p.y+=(.009+.004*weather.z)*wave+p.x*.018*wind;
        p.xz+=.038*vec2(wind,wave)+push*.68+.13*weather.xy;
    }else if(motion==2){
        // A soft release, a sideways gust and a brief flutter before touching down.
        float age=fract(INSTANCE_CUSTOM.y+clock*(.083+variety*.063));
        float a=age*TAU;
        mat2 roll=turn(.78*sin(a*4.+phase)+.36);
        mat2 spin=turn(2.*a+phase+.62*sin(a*3.));
        p.xy=roll*p.xy;
        p.xz=spin*p.xz;
        NORMAL.xy=roll*NORMAL.xy;
        NORMAL.xz=spin*NORMAL.xz;
        p*=smoothstep(0.,.09,age)*(1.-smoothstep(.87,1.,age));
        p+=vec3(.88*sin(a+phase)+.61*wind,5.6*(1.-age)+.12*sin(3.*a),.72*cos(2.*a+phase));
        p.xz+=weather.xy*(age-.5)*3.1;
    }else{
        float glint=max(0.,sin(1.37*clock+phase+dot(NORMAL,sun)*3.));
        shimmer=pow(glint,18.)*smoothstep(.24,.83,p.y);
    }
    VERTEX=anchor+p;
    COLOR.rgb*=mix(vec3(1.,.86,.89),vec3(.91,1.,1.),variety);
}

void fragment(){
    vec3 tint=pow(COLOR.rgb,vec3(2.2));
    ALBEDO=tint*(1.-.15*weather.z);
    ROUGHNESS=.86-.32*weather.z;
    EMISSION=tint*(.14+.12*weather.w+shimmer*1.34);
}
