shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform float brilliance=.15;
uniform vec3 echo_front=vec3(0.,0.,-1.);
varying vec3 crystal;
varying vec3 base;
void vertex(){
    crystal=VERTEX;
    base=pow(COLOR.rgb,vec3(2.2));
}
void fragment(){
    vec3 bounce=normalize((INV_VIEW_MATRIX*vec4(reflect(-VIEW,NORMAL),0.)).xyz);
    float rim=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
    float shine=pow(max(0.,dot(bounce,normalize(vec3(.4,.8,-.25)))),56.);
    float cut=.5+.5*sin(dot(crystal,vec3(16.,21.,-12.))+5.*bounce.y);
    float fault=pow(cut,9.);
    float light=.25+.75*smoothstep(-.66,.92,bounce.y);
    vec3 transmitted=mix(base*base,base,light);
    // Fine growth bands inside the stone. The second layer shifts with
    // viewing angle while the first stays on the cut surface.
    float grain=dot(crystal,vec3(-7.3,25.1,14.4))+.81*sin(7.*crystal.z);
    float band=1.-smoothstep(.0,.11+fwidth(grain)*.27,abs(sin(grain)));
    float inner=pow(max(0.,cos(grain*.57+4.2*bounce.y)),8.);
    transmitted*=.93+.13*band+.17*inner;
    ALBEDO=transmitted*(.47+.28*light);
    ROUGHNESS=.105+.1*fault+.076*band;
    SPECULAR=.83;
    METALLIC=.08;
    EMISSION=brilliance*(transmitted*(.53+light+.18*fault)+sqrt(base)*rim*.61)
          +vec3(.96,.96,1.)*shine*1.72+vec3(.18,.28,.39)*rim;
    if(echo_front.z>=0.){
        float delta=abs(distance(crystal.xz,echo_front.xy)-echo_front.z);
        EMISSION+=sqrt(base)*(.52+1.4*rim+.8*fault)*(1.-smoothstep(.12,1.65,delta));
    }
}
