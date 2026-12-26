shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
instance uniform int rig=0;
instance uniform vec4 bend=vec4(0.);
instance uniform vec4 paw_pose=vec4(0.);
uniform vec4 air;
uniform float coat_snow;
uniform float clock;
uniform vec3 source_dir;
uniform float dusk;
varying vec3 coat_normal;
varying vec3 v_color;
varying float powder;

void vertex(){
    v_color=pow(COLOR.rgb,vec3(2.2));
    powder=0.;
    if(coat_snow>.01&&(rig==4||rig==2||rig==3&&VERTEX.y>.11&&VERTEX.z>-.30)){
        float top=normalize(MODEL_NORMAL_MATRIX*NORMAL).y;
        // Vary the load per hair, so the tips dust over before the undercoat.
        powder=smoothstep(.81,1.21,top+.47*(UV.y-.5)+.72*coat_snow)*smoothstep(.01,.39,coat_snow);
    }
    // Keep roots in the skin. UV.x stores the free tip height in model metres.
    float z=VERTEX.z;
    if((rig==1||rig==5)&&bend.x<-.001){
        // Same rest bones and segment tags as land.gdshader. The toe pads stay bare.
        float k=rig==1?.046:-.093, h=rig==1?.012:.091;
        vec2 a=vec2(0.),b=vec2(-.288,k),c=vec2(0.),d=bend.xy;
        if(COLOR.a>.5){
            a=vec2(-.436,h);b=vec2(-.617,h-.036);
            c=bend.zw;d=paw_pose.xy+vec2(.004,.016);
        }else if(COLOR.a>.16){
            a=b;b=vec2(-.436,h);c=bend.xy;d=bend.zw;
        }
        vec2 origin=normalize(b-a),axis=normalize(d-c);
        mat2 from=mat2(origin,vec2(-origin.y,origin.x));
        mat2 dest=mat2(axis,vec2(-axis.y,axis.x));
        vec2 point=transpose(from)*(VERTEX.yz-a);
        point.x*=length(d-c)/length(b-a);
        VERTEX.x+=paw_pose.w*smoothstep(0.,.56,-VERTEX.y);
        VERTEX.yz=c+dest*point;
        NORMAL.yz=dest*(transpose(from)*NORMAL.yz);
    }else if(rig==2||rig==6){
        float a=bend.x*z;
        if(abs(bend.x)>.001){
            VERTEX.xz=vec2((1.-cos(a))/bend.x+VERTEX.x*cos(a),sin(a)/bend.x-VERTEX.x*sin(a));
            NORMAL.xz=mat2(vec2(cos(a),-sin(a)),vec2(sin(a),cos(a)))*NORMAL.xz;
        }
        VERTEX.x+=bend.y*z*z*sin(bend.z-3.1*z);
        VERTEX.y+=bend.w*z*z;
        if(rig==6)VERTEX.x+=.056*sin(TIME*4.+VERTEX.z*9.)*max(0.,VERTEX.y);
    }else if(rig==4){
        VERTEX.y-=.245*bend.x*smoothstep(.71,1.21,VERTEX.y)*smoothstep(.15,.43,-z);
    }else if(rig==3){
        VERTEX.y-=bend.x*smoothstep(.15,.43,-z)*(1.-smoothstep(-.095,-.038,VERTEX.y));
    }
    if(UV.x>0.){
        float gust=.65+.23*sin(clock*3.1-z*6.)+.12*sin(clock*5.7+UV.y*TAU);
        vec3 wind=transpose(mat3(MODEL_MATRIX))*vec3(air.x,-.14*air.z,air.y);
        vec3 slide=wind-NORMAL*dot(wind,NORMAL);
        VERTEX+=UV.x*(slide*gust*(1.-.6*air.w)-NORMAL*.73*air.w);
    }
    // Both sides use the skin normal for soft highlights.
    coat_normal=normalize(MODELVIEW_NORMAL_MATRIX*NORMAL);
}

void fragment(){
    NORMAL=normalize(coat_normal);
    vec3 tint=mix(v_color*(1.-.44*air.w),vec3(.79,.9,1.),powder);
    float rim=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
    float glow=pow(max(0.,dot(-VIEW,mat3(VIEW_MATRIX)*source_dir)),3.);
    vec3 halo=mix(vec3(1.,.51,.19),vec3(.46,.69,1.),dusk);
    float edge=clamp(dot(NORMAL,VIEW),0.,1.);
    float scatter=smoothstep(-.45,.78,NORMAL.y);
    float fiber=mix(.72,1.12,UV.y)*mix(.81,1.,scatter);
    ALBEDO=tint*fiber*(.81+.19*edge);
    ROUGHNESS=.93-.53*air.w;
    SPECULAR=.15+.32*air.w;
    EMISSION=tint*(.121-.04*air.w)+halo*rim*mix(.57,.16,dusk)*(.2+glow)*fiber;
    if(rig==6){
        float warmth=.32+.58*COLOR.g+.1*sin(clock*4.+UV.y*TAU);
        EMISSION=tint*warmth+vec3(.36,.044,.008)*rim;
    }
}
