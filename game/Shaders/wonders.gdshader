shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_add, shadows_disabled;
uniform int island;
uniform float grotto_time;
uniform vec3 echo_front=vec3(0.,0.,-1.);
varying vec3 glow;
varying vec3 sheet;
void vertex(){
    float t=grotto_time;
    float wave=0.;
    if(echo_front.z>=0.){
        float passed=echo_front.z-distance(VERTEX.xz,echo_front.xy);
        wave=smoothstep(-1.6,.4,passed)*(1.-smoothstep(.4,10.,passed));
    }
    vec3 p=VERTEX;
    sheet=vec3(0.);
    float ink=.21;
    if(island==0){
        float angle=t*.84+p.z*2.+p.x;
        VERTEX.xz+=vec2(cos(angle),sin(angle))*(.36+wave*.63);
        VERTEX.y+=.19*sin(angle*1.3)+wave*1.09;
        ink=(.58+.4*sin(2.*angle))*(1.+wave*3.);
    }else if(island==1){
        VERTEX.x+=.058*sin(p.z*3.+t*1.4+p.y)+wave*.065*cos(7.*p.y);
        ink=.16+.18*sin(p.y*3.+t*1.7)+wave*(.71+.28*sin(p.y*5.+t*5.));
    }else if(island==2){
        if(p.y>3.){
            sheet=p;
            VERTEX.x+=.49*sin(.98*t+p.z);
            VERTEX.y+=.37*sin(.82*t+p.z*1.2)-wave*.76;
            ink=(.095+.035*cos(p.z*2.+t))*(1.+wave*2.1);
        }else ink=.17+.08*sin(t+p.x)+wave*1.4;
    }else if(island==3){
        vec3 ray=normalize(vec3(cos(t),-.5,sin(t)));
        float glint=pow(abs(dot(NORMAL,ray)),8.);
        ink=.17+.55*glint+.06*sin(p.z+t*2.)+wave*(.59+glint);
        VERTEX.y-=wave*.52;
    }else{
        float tide=sin(.91*p.z-1.42*t+.73*p.x);
        VERTEX.x+=.17*tide*clamp(p.y-1.,0.,1.4);
        ink=.13+.33*pow(.5+.5*tide,5.)+wave*.84;
    }
    glow=pow(COLOR.rgb,vec3(2.2))*max(ink,.02)*smoothstep(.6,2.,length(p-CAMERA_POSITION_WORLD));
}
void fragment(){
    vec3 light=glow;
    if(sheet.y>3.){
        float u=sheet.z+.29*sheet.x+.09*grotto_time;
        float stripes=.55+.23*sin(u*13.+sin(u*8.))+.16*cos(u*34.);
        float bottom=4.3+.36*cos(sheet.z*.86)+.09*sin(u*7.);
        light*=stripes*smoothstep(bottom,bottom+.62,sheet.y)*(1.-smoothstep(5.,6.45,sheet.y));
    }
    ALBEDO=light;
}
