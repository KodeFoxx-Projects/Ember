// The same six positions as the Godot lights. Bake distance once for
// nearby static surfaces so six point lights never run per fragment.
export function lampPools(T,mesh,anchors,dusk){
 const geo=mesh.geometry,p=geo.attributes.position;
 if(!geo.boundingBox)geo.computeBoundingBox();
 const box=geo.boundingBox,near=anchors.filter(([x,,z])=>
  x>box.min.x-7&&x<box.max.x+7&&z>box.min.z-7&&z<box.max.z+7);
 if(!near.length)return;
 const values=new Uint8Array(p.count);
 let lit=false;
 for(let i=0;i<p.count;i++){
  const u=p.getX(i),v=p.getY(i),w=p.getZ(i);
  let energy=0;
  for(const [x,y,z] of near){
   const q=1-((u-x)**2+(w-z)**2+.68*(v-y)**2)/45;
   if(q>0)energy+=q*q*q;
  }
  // Keep the tram's painted side panels darker than its windows.
  if(energy>.003){values[i]=Math.round((mesh.name.startsWith('park-')?64:204)*Math.min(1,energy));lit=true}
 }
 if(!lit)return;
 geo.setAttribute('lantern',new T.BufferAttribute(values,1,true));
 mesh.material.onBeforeCompile=shader=>{
  shader.uniforms.dusk=dusk;
  shader.vertexShader='attribute float lantern; varying float pool;\n'+shader.vertexShader.replace(
   '#include <begin_vertex>','#include <begin_vertex>\n pool=lantern;');
  shader.fragmentShader='uniform float dusk; varying float pool;\n'+shader.fragmentShader.replace(
   '#include <opaque_fragment>','outgoingLight+=vec3(.39,.152,.036)*pool*(.16+.84*dusk);\n#include <opaque_fragment>');
 };
}

// The city keeps one directional light and one emissive window mesh,
// regardless of how many rooms are lit. Update the palette at 10 Hz.
function cityEvening(T,scene,key,sky,weather){
 const u=sky.material.uniforms,water=scene.getObjectByName('pool')?.material.uniforms;
 const fill=scene.children.find(o=>o.isHemisphereLight);
 const fades=[];
 function fade(color,night){if(color)fades.push([color,color.clone(),new T.Color(night)])}
 fade(u.zenith.value,0x101944);fade(u.horizon.value,0xb45661);
 fade(scene.fog.color,0x463c68);fade(key.color,0x9ebef8);
 fade(u.tint.value,0x789ad5);fade(water?.tint.value,0x9fb7d7);
 fade(fill?.color,0x99b7f5);fade(fill?.groundColor,0x7074b6);
 const daySun=u.sun.value.clone(),moon=new T.Vector3(daySun.x,.43,daySun.z).normalize();
 let previous=-1,windows;
 return (dt,time,forecast)=>{
  const altitude=Math.cos(2*Math.PI*time/326+1.31);
  const k=Math.max(0,Math.min(1,(.37-altitude)/.84));
  const target=forecast===4?1:forecast===3?0:k*k*(3-2*k);
  weather.dusk=previous<0?target:weather.dusk+(target-weather.dusk)*(1-Math.exp(-.84*dt));
  if(time-previous<.1&&time>=previous)return;
  previous=time;
  const dusk=weather.dusk;
  for(let i=0;i<fades.length;i++){
   const [color,start,end]=fades[i];color.lerpColors(start,end,dusk);
  }
  u.sun.value.lerpVectors(daySun,moon,dusk).normalize();
  if(u.dusk)u.dusk.value=dusk;
  if(fill)fill.intensity=1.65-.49*dusk;
  windows??=scene.getObjectByName('city-lights')?.material;
  if(windows)windows.color.setScalar(.91+.72*dusk);
 };
}

// A single point cloud in camera space. The flakes keep their world
// position through an orbit and wrap in a box around the player.
export function precipitation(T,scene,light,weather,mobile,citySky=null){
 const count=mobile?920:2050;
 const vertices=new Float32Array(count*3);
 for(let i=0;i<count;i++){
  vertices[3*i]=i*.754877666%1;
  vertices[3*i+1]=i*.569840291%1;
  vertices[3*i+2]=i*.318309886%1;
 }
 const geo=new T.BufferGeometry();
 geo.setAttribute('position',new T.BufferAttribute(vertices,3));
 const u={travel:{value:0},gust:{value:0},density:{value:0},ice:{value:0},size:{value:1}};
 const points=new T.Points(geo,new T.ShaderMaterial({
  uniforms:u,transparent:true,depthWrite:false,
  vertexShader:`
   uniform float travel,gust,density,ice,size;
   varying float opacity,spin,diameter;
   void main(){
    vec3 p=position*vec3(19.,11.,19.);
    p.y-=travel*(.86+.33*position.x);
    p.x+=.52*gust+.48*ice*sin(position.y*45.+gust);
    p.z+=.38*ice*sin(position.z*68.+gust*.73);
    vec3 box=vec3(19.,11.,19.);
    p=mod(p-cameraPosition,box)-box*.5;
    float d=length(p);
    vec4 projected=projectionMatrix*viewMatrix*vec4(p+cameraPosition,1.);
    gl_Position=projected;
    gl_PointSize=clamp(size*(ice>.5?(.048+.056*position.y):.21)/max(.4,projected.w),1.25,ice>.5?36.:45.);
    diameter=gl_PointSize;
    opacity=density*smoothstep(.35,1.35,d)*(1.-smoothstep(5.5,9.3,d))*(.5+.45*position.z);
    spin=position.y*75.+gust*(.45+position.x);
   }`,
  fragmentShader:`
   uniform float ice;
   varying float opacity,spin,diameter;
   void main(){
    vec2 p=gl_PointCoord*2.-1.;
    if(ice>.5){
     float d=length(p),a=mod(atan(p.y,p.x)+spin+.5235988,1.04719755)-.5235988;
     vec2 ray=vec2(cos(a),abs(sin(a)))*d;
     float branch=min(abs(ray.x-ray.y-.42),abs(ray.x-ray.y-.67));
     float line=min(ray.y,mix(branch,1.,smoothstep(.19,.28,ray.y)));
     float feather=clamp(fwidth(line),.04,.18);
     float shape=1.-smoothstep(.035,.07+feather,line);
     float flake=mix(1.-smoothstep(.2,.82,d),shape,smoothstep(5.,14.,diameter));
     gl_FragColor=vec4(.88,.96,1.,opacity*flake*(1.-smoothstep(.8,1.,d)));
    }else{
     float line=abs(p.x+.14*p.y);
     gl_FragColor=vec4(.70,.84,.96,opacity*.49*(1.-smoothstep(.024,.135,line))*(1.-p.y*p.y));
    }
   }`
 }));
 points.frustumCulled=false;points.visible=false;scene.add(points);
 const base=light.intensity;
 weather.dusk=0;
 const evening=citySky?cityEvening(T,scene,light,citySky,weather):null;
 return (dt,time,id,forecast,ground,cover)=>{
  if(evening)evening(dt,time,forecast);
  const icy=id===2;
  const auto=.5+.5*Math.sin(.033*time-1.6+id*.74);
  const target=forecast===0?(icy?.38+.59*auto:Math.max(0,auto*1.7-.81)):forecast===1?.36:forecast===2?.99:0;
  const ease=(a,b,t)=>a+(b-a)*(1-Math.exp(-dt*t));
  weather.amount=ease(weather.amount,target,.59);
  weather.wet=ease(weather.wet,icy?0:weather.amount,weather.amount>weather.wet?.24:.067);
  weather.rain=icy?0:weather.amount*cover;
  weather.snow=icy?weather.amount*cover:0;
  weather.swim=Math.min(1,Math.max(0,(-ground-.17)/.38));
  light.intensity=ease(light.intensity,base*(1-.59*weather.amount)*(1-.5*weather.dusk),.9);
  points.visible=weather.amount>.018;
  if(!points.visible)return;
  u.density.value=Math.min(1,weather.amount*2.7)*cover;
  u.ice.value=icy?1:0;u.gust.value+=dt*(1.15+.49*Math.sin(.42*time));
  u.travel.value+=dt*(icy?1.14:9.6);
  u.size.value=Math.min(1680,innerHeight*Math.min(devicePixelRatio,mobile?1.35:2));
  geo.setDrawRange(0,Math.round(count*weather.amount));
 };
}

// Full-screen light, beneath the HTML controls. Does not copy the framebuffer.
export function breathScreen(T,canvas,reduced){
 const layer=new T.Scene(),camera=new T.Camera();
 const u={cycle:{value:0},strength:{value:0},tone:{value:new T.Color()}};
 const material=new T.ShaderMaterial({uniforms:u,transparent:true,depthWrite:false,depthTest:false,
 vertexShader:'varying vec2 p; void main(){p=uv-.5;gl_Position=vec4(position.xy,0.,1.);}',
 fragmentShader:`
  varying vec2 p; uniform float cycle,strength;uniform vec3 tone;
  void main(){
   float d=length(p),fade=smoothstep(.16,.64,d);
   float band=1.-smoothstep(.0,.14,abs(d-.32-.17*cycle));
   float light=(.13*band+.08*cycle)*fade;
   float dark=(.36-.19*cycle)*fade;
   gl_FragColor=vec4(mix(vec3(.015,.09,.13),tone,light/max(.001,dark+light)),strength*(dark+light));
  }`});
 const mesh=new T.Mesh(new T.PlaneGeometry(2,2),material);mesh.frustumCulled=false;layer.add(mesh);
 return rest=>{
  if(!rest.guided||!rest.active)return;
  u.strength.value=rest.blend;
  u.cycle.value=reduced?.5:rest.wave;
  u.tone.value.setHex([0xffdb88,0x9cffe0,0xffb3d4,0x90dfff,0xceadff][rest.pattern],T.LinearSRGBColorSpace);
  const clear=canvas.autoClear;canvas.autoClear=false;
  try{canvas.render(layer,camera)}finally{canvas.autoClear=clear}
 }
}
