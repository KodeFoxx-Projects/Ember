shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform int region;
uniform bool fine;
uniform sampler2D face_diff : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D face_nor_gl : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D face_arm : repeat_enable, filter_linear_mipmap;
uniform sampler2D ground_diff : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D ground_nor_gl : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D ground_arm : repeat_enable, filter_linear_mipmap;
varying vec3 stone;
varying vec3 axis;
varying vec3 pigment;
void vertex(){
    stone=VERTEX;
    axis=NORMAL;
    pigment=pow(COLOR.rgb,vec3(2.2));
}
void fragment(){
    vec3 n=normalize(axis);
    vec3 w=pow(abs(n),vec3(6.));
    w/=dot(w,vec3(1.));
    vec2 side=vec2(stone.z,-stone.y)*.234;
    vec2 end=vec2(stone.x,-stone.y)*.234;
    vec2 floorUV=stone.xz*.403;
    float ice=region==2?1.:0.;
    vec3 col=texture(ground_diff,floorUV).rgb*w.y+
        texture(face_diff,side).rgb*w.x+texture(face_diff,end).rgb*w.z;
    vec2 arm=texture(ground_arm,floorUV).rg*w.y+
        texture(face_arm,side).rg*w.x+texture(face_arm,end).rg*w.z;
    float micro=dot(col,vec3(.27,.56,.17));
    float broad=texture(face_arm,stone.xz*.082+stone.y*.05).r;
    float wet=clamp((1.85-stone.y)*.61+.62*(.66-arm.y),0.,1.);
    vec3 tint=mix(pigment,vec3(.19,.20,.23),.24);
    vec3 rock=tint*(.16+1.58*sqrt(micro))*(.56+.56*broad)*(.52+.48*arm.x);
    rock=mix(rock,rock*vec3(.50,.61,.72),wet);
    if(region==1)rock=mix(rock,vec3(.04,.087,.015),.45*(1.-broad)*arm.x);
    if(region==2)rock=mix(rock,vec3(.018,.19,.38)*(.31+micro*3.),.64);
    ALBEDO=rock;
    AO=arm.x;
    EMISSION=rock*(.037+ice*.16);
    ROUGHNESS=clamp(.19+.71*arm.y-.39*wet-.31*ice,.13,.95);
    if(region==0){
        float layer=sin(stone.y*15.+stone.z*.8+stone.x*.5+micro*4.);
        ALBEDO*=mix(vec3(1.),vec3(1.37,.91,.68)+layer*.12,1.-w.y);
    }else if(region==1){
        float moss=smoothstep(.31,.52,broad*.61+arm.x*.22-micro*.36);
        ALBEDO=mix(ALBEDO,vec3(.039,.104,.028)*(.56+micro*3.),moss*.71);
    }else if(region==3){
        float vein=abs(sin(dot(stone,vec3(1.19,2.4,.74))+broad*2.7+micro*.84));
        float mineral=(1.-smoothstep(.02,.07,vein))*(.36+.64*arm.x);
        EMISSION+=vec3(.062,.021,.086)*mineral;
        ROUGHNESS*=1.-mineral*.52;
    }else if(region==4){
        float tide=(1.-smoothstep(1.2,1.64,stone.y+.33*micro))*(.47+.53*broad);
        ALBEDO=mix(ALBEDO,ALBEDO*vec3(.42,.82,.87),tide);
        ROUGHNESS=mix(ROUGHNESS,.14,tide);
    }
    SPECULAR=.53+.19*wet;
    if(fine){
        vec2 floorBump=texture(ground_nor_gl,floorUV).rg*2.-1.;
        vec2 wallBump=texture(face_nor_gl,side).rg*2.-1.;
        vec2 endBump=texture(face_nor_gl,end).rg*2.-1.;
        vec3 delta=w.y*vec3(floorBump.x,0.,-floorBump.y)+w.x*vec3(0.,wallBump.y,wallBump.x)+w.z*vec3(endBump.x,endBump.y,0.);
        delta-=dot(delta,n)*n;
        NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX)*delta*(.84-.38*ice));
    }
}
