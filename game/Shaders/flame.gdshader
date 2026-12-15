shader_type spatial;
render_mode unshaded, shadows_disabled, depth_draw_never, cull_back;
uniform float clock;
uniform vec2 draft;
varying float height;
varying float heat;
varying float strand;

float hash(vec2 p){
 vec3 v=fract(p.xyx*vec3(.1031,.11369,.13787));
 v+=dot(v,v.yzx+19.19);
 return fract((v.x+v.y)*v.z);
}
float turbulence(vec2 p){
 vec2 a=floor(p),f=fract(p); f=f*f*(3.-2.*f);
 return mix(mix(hash(a),hash(a+vec2(1.,0.)),f.x),
            mix(hash(a+vec2(0.,1.)),hash(a+1.),f.x),f.y);
}
void vertex(){
 float h=clamp(VERTEX.y+.5,0.,1.);
 float seed=float(INSTANCE_ID)*2.39996;
 float wave=clock*6.3+seed-7.3*h;
 float pulse=sin(clock*6.4+seed)+.5*sin(clock*11.3-seed*3.);
 float ratio=length(MODEL_MATRIX[1].xyz)/max(.001,length(MODEL_MATRIX[0].xyz));
 float width=pow(1.-h,.64)*(.86+.83*sin(PI*h))*(1.+.23*sin(wave)+.11*sin(1.7*wave+seed));
 vec2 curl=vec2(sin(wave),cos(wave*.83+seed))*.64
          +vec2(sin(wave*1.72+seed),cos(wave*1.49))*.21;
 VERTEX.xz=VERTEX.xz*width+curl*h+draft*ratio*h*h;
 VERTEX.y=h*(1.+.19*pulse);
 height=h;
 heat=.058*sin(wave)+.049*pulse;
 strand=seed;
}
void fragment(){
 // Ripples travel up the brush. Fine tongues split and fade independently.
 float core=abs(dot(normalize(NORMAL),VIEW));
 vec2 p=vec2(UV.x*5.+strand,height*2.7-clock*2.8);
 float swirl=turbulence(p*.73)*.62+turbulence(p*1.87+clock*.33)*.27+turbulence(p*4.2)*.11;
 float edge=clamp(height+.23*(1.-core)-heat+.61*(swirl-.48),0.,1.);
 vec3 color=mix(vec3(3.1,1.09,.076),vec3(2.48,.21,.007),smoothstep(.13,.51,edge));
 color=mix(color,vec3(1.53,.031,.009),smoothstep(.41,.72,edge));
 ALBEDO=mix(color,vec3(.93,.018,.104),smoothstep(.72,1.,edge));
 ALPHA=(.38+.36*core)*(1.-smoothstep(.54,.92,edge))*smoothstep(.035,.26,height);
}
