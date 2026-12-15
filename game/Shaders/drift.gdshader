shader_type spatial;
render_mode unshaded, shadows_disabled;
uniform float clock;
uniform bool snow;
uniform vec4 weather;
uniform vec3 tint : source_color;
void vertex(){
 float i=float(INSTANCE_ID), a=i*2.39, r=2.+mod(i*3.23,17.);
 float size=snow?.019*smoothstep(.0,.34,weather.z*weather.w):(.013+.009*sin(clock*2.+i))*(1.-.84*weather.z);
 float y=mod(7.312*i+clock*(snow?-.97:.21),10.);
 VERTEX*=size*smoothstep(0.,.55,min(y,10.-y));
 VERTEX+=vec3(r*cos(a)+.46*sin(clock*.53+i),y-2.,r*sin(a)+.56*cos(clock*.33+i));
 VERTEX.xz+=weather.xy*(snow?10.-y:y)*.28;
}
void fragment(){ALBEDO=tint*4.4;}
