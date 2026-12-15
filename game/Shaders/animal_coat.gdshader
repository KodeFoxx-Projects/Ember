shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
uniform vec3 breeze;
uniform float phase;
uniform vec3 light_dir;
varying vec3 skin_normal;
varying vec3 v_color;

void vertex(){
    v_color=pow(COLOR.rgb,vec3(2.2));
    vec3 n=normalize(NORMAL);
    vec3 wind=transpose(mat3(MODEL_MATRIX))*vec3(breeze.x,-.16*breeze.y,breeze.z);
    float ripple=.61+.23*sin(phase*3.1+VERTEX.z*9.)+.16*cos(phase*5.+UV.y*TAU);
    VERTEX+=UV.x*((wind-n*dot(n,wind))*ripple-n*breeze.y*.57);
    skin_normal=normalize(MODELVIEW_NORMAL_MATRIX*n);
}

void fragment(){
    NORMAL=normalize(skin_normal);
    vec3 tint=v_color*(1.-.21*breeze.y);
    float edge=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
    float backlight=pow(max(0.,dot(-VIEW,mat3(VIEW_MATRIX)*light_dir)),3.);
    ALBEDO=tint;
    ROUGHNESS=.9-.28*breeze.y;
    SPECULAR=.15+.21*breeze.y;
    EMISSION=tint*.075+vec3(1.,.71,.44)*edge*(.039+.24*backlight);
}
