shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;
uniform int island;
float ridge(float x, float layer){
    return .28+.062*sin(x*11.+layer)+.018*cos(x*36.-layer)+.009*sin(x*73.+layer)+.004*cos(x*173.);
}
void fragment(){
    vec2 p=UV;
    p.x+=.052*VIEW.x;
    vec3 sky=island==2?vec3(.023,.126,.31):island==3?vec3(.58,.27,.68):vec3(.13,.5,.75);
    vec3 horizon=island==2?vec3(.33,1.,1.24):island==1?vec3(2.,.57,.14):vec3(1.63,1.08,.67);
    vec3 c=mix(horizon,sky,smoothstep(.22,.96,p.y));
    float sun=length(p-vec2(.55,.53));
    c+=vec3(1.,.84,.61)*(.03/max(sun,.01)+2.*(1.-smoothstep(.068,.074,sun)));
    for(int j=0;j<4;j++){
        float f=float(j);
        float h=ridge(p.x,f*1.7)+.106-.064*f;
        if(j>=2 && island!=4){
            float i=floor(p.x*39.);
            h+=max(0.,1.-abs(fract(p.x*39.)-.5)*2.)*(.029+.026*sin(i*31.));
        }
        c=mix(c,mix(sky*.17,horizon*.42,.85-f*.26),1.-smoothstep(h-.003,h+.002,p.y));
    }
    if(island==4 && p.y<.31){
        float glitter=sin(263.*p.y+9.*sin(p.x*67.+p.y*128.));
        c=vec3(.04,.44,.53)+horizon*max(0.,glitter)*exp(-9.*abs(p.x-.55));
    }
    ALBEDO=c*(.48+smoothstep(.0,.32,p.y));
}
