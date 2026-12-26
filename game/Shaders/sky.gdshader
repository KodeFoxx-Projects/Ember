shader_type sky;
uniform vec3 zenith : source_color;
uniform vec3 horizon : source_color;
uniform vec3 light_tint : source_color;
uniform vec3 sun;
uniform vec3 moon;
uniform vec4 weather;
uniform float humidity;
uniform bool night;
uniform bool city;

float hash(vec2 p) {
 vec3 q = fract(vec3(p.xyx)*.1031);
 q += dot(q,q.yzx+33.33);
 return fract((q.x+q.y)*q.z);
}
float noise(vec2 p){
 vec2 a=floor(p), b=fract(p); b=b*b*(3.-2.*b);
 return mix(mix(hash(a),hash(a+vec2(1,0)),b.x),mix(hash(a+vec2(0,1)),hash(a+1.),b.x),b.y);
}
void sky(){
 vec3 d=EYEDIR;
 float h=max(0.,d.y), dusk=weather.w, storm=weather.z;
 vec3 day_horizon=night?vec3(.91,.82,.77):horizon;
 vec3 day_zenith=night?vec3(.095,.33,.62):zenith;
 vec3 upper=mix(day_zenith,night?zenith*.55:vec3(.004,.012,.066),dusk);
 vec3 lower=mix(day_horizon,night?horizon*.55:vec3(.098,.149,.298),dusk);
 if(city){
  // Reflected street light stays low above the northern skyline.
  float skyline=max(0.,-d.z);
  lower=mix(lower,vec3(.44,.108,.13),skyline*skyline*dusk*.72);
 }
 lower=mix(lower,vec3(1.,.26,.15),3.3*dusk*(1.-dusk)*max(.0,dot(d,sun)));
 vec3 col=mix(lower,upper,smoothstep(.02,.69,pow(h,.68)));
 if(!AT_CUBEMAP_PASS){
  if(dusk>.01){
   vec2 st=d.xz/(h+.32)*230.;
   float sseed=hash(floor(st));
   float twinkle=.76+.24*sin(weather.x*2.4+sseed*62.8);
   float star=smoothstep(.995,1.,sseed)*(1.-smoothstep(.07,.33,length(fract(st)-.5)));
   col+=star*twinkle*2.8*dusk*smoothstep(.04,.27,h);
   if(night){
    float t=d.x*4.+d.z*3.+weather.x*.008;
    float a=h-(.285+.11*sin(t*1.52)+.07*sin(t*3.+weather.y*.027));
    float b=h-(.41+.08*cos(t*1.9-weather.y*.019)+.05*sin(t*3.7));
    col+=mix(vec3(.05,.95,.53),vec3(.37,.13,.8),smoothstep(.0,.3,a))
       *smoothstep(-.03,.044,a)*exp(-abs(a)*8.)*(.25+.75*noise(vec2(t*26.,weather.y*.023)))*dusk;
    col+=mix(vec3(.12,.76,.92),vec3(.52,.22,.85),smoothstep(.0,.26,b))
       *smoothstep(-.025,.04,b)*exp(-abs(b)*10.)*(.2+.65*noise(vec2(t*19.+4.,weather.x*.019)))*dusk*.55;
   }
  }
  float dist=length(d-sun), lunar=length(d-moon);
  float warm=smoothstep(-.096,.09,sun.y);
  float cool=smoothstep(-.06,.08,moon.y);
  col+=light_tint*warm*(1.24*exp(-dist*6.)+2.*exp(-dist*18.)+10.*(1.-smoothstep(.043,.047,dist)));
  vec3 silver=vec3(.69,.86,1.);
  col+=silver*cool*(.28*exp(-lunar*6.)+.36*exp(-lunar*18.));
  if(lunar<.049){
   float surface=noise((d.xy-moon.xy)*88.);
   col+=silver*cool*(2.25-.8*surface)*(1.-smoothstep(.045,.048,lunar));
  }
  vec2 cloud=(d.xz/(h+.09)-weather.xy*.011)*vec2(1.7,3.8);
  float cumulus=noise(cloud)*.58+noise(cloud*2.7)*.28+noise(cloud*6.)*.14;
  float cover=smoothstep(.54-.31*storm,.77-.24*storm,cumulus)*smoothstep(.035,.28,h);
  // Directional self-shadowing and sunlit silver-lining on cumulus edges.
  vec2 sun_step=sun.xz*vec2(.11,.22);
  float sun_sample=noise(cloud+sun_step)*.66+noise((cloud+sun_step)*2.7)*.34;
  float lit_edge=clamp(.58+(cumulus-sun_sample)*1.85,0.,1.25);
  float lining=pow(max(0.,dot(d,sun)),8.)*(1.-smoothstep(.35,.95,cover))*cover*warm;
  vec3 vapor=mix(light_tint*(.96+.36*lit_edge),vec3(.24,.34,.47)*(.58+cumulus*.56+.18*lit_edge),storm);
  vapor+=light_tint*lining*.55*(1.-.5*storm);
  vapor=mix(vapor,vec3(.042,.072,.15)*(.53+cumulus),dusk);
  col=mix(col,vapor,cover*mix(.82,.43,dusk)+storm*.12);
  // The bow appears opposite the sun while droplets linger in clear air.
  if(humidity>.01&&dusk<.65){
   float angle=(dot(d,-sun)-.756)*81.;
   vec3 bow=vec3(1.)-smoothstep(vec3(.12),vec3(1.14),abs(vec3(angle)-vec3(-.72,.0,.72)));
   col+=bow*humidity*.31*(1.-dusk)*smoothstep(.015,.14,h)*(1.-.65*cover);
  }
 }
 COLOR=col;
}
