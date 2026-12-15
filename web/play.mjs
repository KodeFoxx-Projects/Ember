import * as T from './vendor/three.module.js';
import {generate,lands,height,foxes,generateFoxes} from '../tools/valley.mjs';
export function start(canvas=new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true,powerPreference:'high-performance'}),catalog=globalThis.emberCatalog||''){
const $=id=>document.getElementById(id);
const {abs,sin,cos,min,max,sqrt,hypot,PI,atan2,round,exp}=Math;
const clamp=(x,lo,hi)=>min(hi,max(lo,x)),wrap=a=>atan2(sin(a),cos(a));
const vec=(...a)=>new T.Vector3(...a),clock=()=>performance.now()*.001;

canvas.shadowMap.enabled=true;
canvas.shadowMap.type=T.PCFShadowMap;
canvas.toneMapping=T.ACESFilmicToneMapping;canvas.toneMappingExposure=1.09;
document.body.appendChild(canvas.domElement);
const cam=new T.PerspectiveCamera(54,1,.045,240);
function resize(){canvas.setPixelRatio(min(2,devicePixelRatio)*[.67,.83,1][saved.quality]);canvas.setSize(innerWidth,innerHeight);cam.aspect=innerWidth/innerHeight;cam.updateProjectionMatrix()}

let scene,world,area,actor,body,head,tail,feet,clouds,scent,sky,lake,swish;
let x,z,vx,vz,yaw,pitch,distance,face,lift,vy,step,age,trace,act,action,closest,goal,say,until,photo=false,keys=new Set();
let saved={language:0,id:0,bits:0,muted:false,wasd:false,toggleRun:false,sensitivity:5,quality:2,music:8,ambient:8,fox:"red"};
try{Object.assign(saved,JSON.parse(localStorage.emberFox||'{}'))}catch{}
const dictionary=new Map(catalog.trim().split(/\r?\n/).map(line=>{const values=line.split('|');return [values[0],values]}));
const tr=text=>dictionary.get(text)?.[saved.language]??text;
const story=()=>say?.split('\n').map(tr).join('\n')||'';
const fixed=[];
if(document.createTreeWalker){
 const nodes=document.createTreeWalker(document.body,NodeFilter.SHOW_TEXT);
 for(let node=nodes.nextNode();node;node=nodes.nextNode()){
  if(dictionary.has(node.nodeValue.trim()))fixed.push([node,node.nodeValue])
 }
}
function refreshLanguage(){
 if(document.documentElement)document.documentElement.lang=['nl','en','fr'][saved.language];
 for(const [node,original] of fixed)node.nodeValue=original.replace(original.trim(),tr(original.trim()));
 for(const [id,title,key] of [['gear','Instellingen','O'],['full','Volledig scherm','G'],['pause','Pauze','M']]){
  $(id).title=tr(title)+' · '+key;$(id).setAttribute('aria-label',tr(title))
 }
 $('name').textContent=tr(area.name);$('hour').textContent=tr(area.time.toUpperCase());
 if(choosing){select(preview);refreshMenu()}
 if(auto)$('demoLabel').textContent='●   '+tr('DEMO')+'   ·   '+tr(area.name);
 if($('menu').open)menu();
}
const save=()=>{try{localStorage.emberFox=JSON.stringify(auto?{...saved,id:auto.home,bits:auto.bits}:saved)}catch{}};
const done=(i,id=saved.id)=>saved.bits&(1<<i+id*5);
const score=id=>[0,1,2,3,4].filter(i=>done(i,id)).length;
const dist=i=>hypot(x-world.points[i][0],z-world.points[i][2]);
const floor=(x,z)=>height(x,z,saved.id);
resize();addEventListener('resize',resize);
const sounds={};
const soundVolume=(key,level)=>min(1,level*(/^(music|den|river)/.test(key)?saved.music:saved.ambient)/8);
let unlocked=false;
function audio(key,level,loop=true){
 if(!unlocked)return;
 if(!sounds[key]){
  const el=new Audio(window.tracks?.[key]||'../game/Data/'+key+'.wav');
  el.loop=loop;sounds[key]=el
 }
 const a=sounds[key];a.baseLevel=level;a.muted=saved.muted;a.volume=soundVolume(key,level);
 if(!loop)a.currentTime=0;
 if(a.paused)a.play().catch(()=>{});
}
function unlock(){
 if(unlocked)return;
 unlocked=true;audio('music'+saved.id,.33);audio('breeze',.05);audio('brook',0);audio('river'+saved.id,0);audio('den'+saved.id,0)
}
addEventListener('pointerdown',unlock);addEventListener('keydown',unlock);
function meshData(g){
 const geo=new T.BufferGeometry(),p=new Float32Array(g.count*3),n=new Float32Array(p.length),c=new Float32Array(p.length);
 const f=new Float32Array(g.bytes.buffer,g.bytes.byteOffset,g.count*5);
 for(let i=0;i<g.count;i++)for(let j=0;j<3;j++){
  const q=i*3+j;p[q]=f[i*5+j];n[q]=(g.bytes[i*20+12+j]-128)/127;c[q]=(g.bytes[i*20+16+j]/255)**2.2;
 }
 geo.setAttribute('position',new T.BufferAttribute(p,3));
 geo.setAttribute('normal',new T.BufferAttribute(n,3));
 geo.setAttribute('color',new T.BufferAttribute(c,3));
 const little=['plant','grass'].includes(g.kind);
 const mat=new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide});
 if(g.kind==='tree')mat.onBeforeCompile=shader=>{
  shader.uniforms.foxPos={value:actor.position};
  shader.vertexShader='uniform vec3 foxPos;\n'+shader.vertexShader.replace('#include <begin_vertex>', `#include <begin_vertex>
   vec2 ray=foxPos.xz-cameraPosition.xz;
   vec2 delta=instanceMatrix[3].xz-cameraPosition.xz;
   float t=dot(delta,ray)/max(dot(ray,ray),.01);
   if(t<.93 && length(delta-ray*clamp(t,0.,1.))<2.1*length(instanceMatrix[0].xyz))transformed.y-=120.;
  `);
 };
 if(little)mat.onBeforeCompile=shader=>{
  shader.uniforms.seconds=swish;
  shader.vertexShader='uniform float seconds;\n'+shader.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n transformed.x+=.12*max(0.,position.y)*sin(seconds*2.+instanceMatrix[3].x*1.35+instanceMatrix[3].z);');
 };
 if(g.instances.length){
  const inst=new T.InstancedMesh(geo,mat,g.instances.length),temp=new T.Object3D();
  g.instances.forEach(([x,y,z,s,r],i)=>{temp.position.set(x,y,z);temp.rotation.y=r;temp.scale.setScalar(s);temp.updateMatrix();inst.setMatrixAt(i,temp.matrix)});
  inst.castShadow=!little;inst.receiveShadow=true;scene.add(inst);return
 }
 const obj=new T.Mesh(geo,mat);obj.receiveShadow=true;obj.castShadow=g.kind!=='mountain';
 if(g.kind==='fox'){
  if(g.name==='fire.tail'){
   mat.onBeforeCompile=shader=>{
    shader.uniforms.seconds=swish;
    shader.fragmentShader='uniform float seconds;\n'+shader.fragmentShader.replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\n totalEmissiveRadiance+=diffuseColor.rgb*(.6+diffuseColor.g*1.6+.19*sin(seconds*4.));');
   }
  }
  return obj
 }
 scene.add(obj)
}
function environment(){
 const night=saved.id===2,light=vec(...area.sun).normalize(),tint=hex=>new T.Color('#'+hex);
 scene.fog=new T.Fog(tint(area.fog),6,saved.id===1?98:144);
 const shader=(geo,fragmentShader,uniforms)=>new T.Mesh(geo,new T.ShaderMaterial({
  uniforms:{sun:{value:light},tint:{value:tint(area.sky[2])},time:swish,...uniforms},
  side:T.DoubleSide,vertexShader:'varying vec3 p; void main(){p=(modelMatrix*vec4(position,1.)).xyz;gl_Position=projectionMatrix*viewMatrix*vec4(p,1.);}',
  fragmentShader:'varying vec3 p;uniform vec3 sun,tint;uniform float time;\n'+fragmentShader+'\n#include <tonemapping_fragment>\n#include <colorspace_fragment>\n}'
 }));
 sky=shader(new T.SphereGeometry(195,48,32),`
 uniform vec3 zenith,horizon;uniform bool night;
 float hash(vec2 p){return fract(sin(dot(p,vec2(123.4,345.6)))*43322.12);}
 void main(){
 vec3 d=normalize(p-cameraPosition);float h=max(0.,d.y),s=length(d-sun);
 vec3 col=mix(horizon,zenith,smoothstep(.03,.65,pow(h,.69)));
 col+=tint*((night?.36:1.55)*exp(-s*5.7)+7.*(1.-smoothstep(.043,.047,s)));
 if(night){
 vec2 a=d.xz/(h+.35)*173.;
 col+=smoothstep(.994,1.,hash(floor(a)))*(1.-smoothstep(.05,.3,length(fract(a)-.5)));
 float t=d.x*4.+d.z*3.;
 float b=h-.27-.14*sin(t*1.52)-.07*sin(t*3.);
 col+=vec3(.09,.5,.36)*smoothstep(-.04,.05,b)*exp(-abs(b)*8.)*(.8+.2*sin(t*64.));}
 gl_FragColor=vec4(col,1.);`,{zenith:{value:tint(area.sky[0])},horizon:{value:tint(area.sky[1])},night:{value:night}});
 scene.add(sky);
 lake=shader(new T.PlaneGeometry(132,132),`
 uniform vec3 water; void main(){
 vec3 d=normalize(p-cameraPosition);float a=sin(p.x*3.8+p.z*5.1+time)+sin(p.x*6.2-p.z*8.3-time)+sin(p.x*1.2+p.z*17.3+time*2.);
 float b=sin(p.z*26.+a*1.3)+sin(p.x*7.+time*1.6+p.z*4.);
 vec3 r=reflect(d,normalize(vec3(a*.016,1.,b*.044)));
 float gleam=pow(max(dot(r,sun),0.),230.);
 vec3 col=mix(water*.7,tint,.24+pow(1.-abs(d.y),4.)*.37)+tint*gleam*3.4;
 col+=tint*smoothstep(1.81,1.96,b)*.33;
 gl_FragColor=vec4(col,1.);`,{water:{value:new T.Color(area.water)}});
 lake.rotation.x=-PI/2;scene.add(lake);
 scene.add(new T.HemisphereLight(night?0xa2c5ff:0xdfecff,night?0x536da3:0xf8c090,night?1.18:1.77));
 const key=new T.DirectionalLight(tint(area.sky[2]),night?2.16:3.94);
 key.castShadow=true;key.position.set(light.x,.58,light.z).multiplyScalar(59);
 Object.assign(key.shadow.camera,{left:-36,right:36,top:36,bottom:-36,near:1,far:138});
 key.shadow.mapSize.set(2048,2048);key.shadow.bias=-.00025;key.shadow.normalBias=.027;key.shadow.camera.updateProjectionMatrix();
 scene.add(key);
 function specks(n,c){
  const geo=new T.BufferGeometry();geo.setAttribute('position',new T.BufferAttribute(new Float32Array(n*3),3));
  let pts=new T.Points(geo,new T.PointsMaterial({color:c,size:.057,toneMapped:false}));pts.frustumCulled=false;scene.add(pts);return pts
 }
 clouds=specks(night?540:194,night?0xf3ffff:0xffe684);
 scent=specks(65,0xffdc87)
}
function load(id){
 if(scene){
  for(const p of Object.values(parts)){p.geometry.dispose();p.material.dispose()}
  scene.traverse(o=>{o.geometry?.dispose();o.material?.dispose();o.dispose?.()});
  for(let name of ['music','den','river'])sounds[name+saved.id]?.pause();
 }
 saved.id=id;save();
 area=lands[id];world=generate(id);scene=new T.Scene();swish={value:0};
 environment();
 parts={};
 for(const g of world.groups)meshData(g);
 for(const g of generateFoxes().groups)parts[g.name]=meshData(g);
 world.groups=null;
 actor=new T.Group();scene.add(actor);body=null;
 glow=new T.PointLight(0xff5d13,1.1,2.3);glow.position.set(0,.32,1.23);
 applyFox(max(0,selected()));
 x=yaw=lift=vy=vx=vz=step=age=trace=act=until=0;z=13;pitch=.09;face=-.95;distance=5.24;action=closest=goal=-1;
 $('name').textContent=tr(area.name);$('hour').textContent=tr(area.time.toUpperCase());
 keys.clear();audio('music'+id,.33);
}
// The same actor is posed for the portrait, exploration and the automatic tour.
let choosing=false,preview=0,spin=0,menuAge=0,showDemo=false,auto=null,canResume=false,returnJournal=false;
let parts,glow,prefRow=0,running=false;
const selected=()=>foxes.findIndex(f=>f.id===saved.fox);
function applyFox(index){
 const spec=foxes[index];
 const part=name=>parts[spec.id+'.'+name];
 if(body)actor.remove(body);
 body=part('body');head=part('head');tail=part('tail');
 actor.add(body);
 if(!body.children.length){
  body.add(head,tail);head.add(part('earL'),part('earR'));
  tail.position.set(0,.757,.425);
  for(let i=0;i<4;i++)body.add(part(i<2?'fore':'hind').clone())
 }
 feet=body.children.slice(2,6);
 actor.scale.set(spec.scale,spec.scale*(spec.id==='arctic'?.91:1),spec.scale);
 glow.visible=spec.id==='fire';tail.add(glow);
}
function select(index){
 preview=(index+foxes.length)%foxes.length;spin=menuAge=0;
 const f=foxes[preview];applyFox(preview);
 $('foxName').textContent=tr(f.name);$('detail').textContent=tr(f.detail);
 $('foxes').replaceChildren(...foxes.map((item,i)=>{
  const button=document.createElement('button');
  if(i===preview)button.className='active';
  const [base,highlight,white]=item.colors;
  button.innerHTML='<svg viewBox="0 0 64 64"><circle cx="32" cy="32" r="31" fill="#122322"/><path fill="#'+base+'" d="M12 12 23 22 32 19 41 22 52 12 49 35 32 53 15 35Z"/><path fill="#'+highlight+'" d="M12 12 23 22 32 19 32 53 15 35Z"/><path fill="#'+white+'" d="M15 31 32 44 49 31 55 38 32 53 9 38Z"/><g fill="#122322"><circle cx="22" cy="32" r="2"/><circle cx="42" cy="32" r="2"/><circle cx="32" cy="47" r="2.6"/></g></svg><div><strong>'+tr(item.name)+'</strong><em>'+tr(item.latin)+'</em></div>';
  button.onclick=()=>select(i);return button
 }))
}
function controls(){
 $('moveKeys').textContent=saved.wasd?'WASD':'←↑↓→';
 $('howTo').textContent=[saved.wasd?'Beweeg met WASD en draai met ← →.':'Beweeg met de pijltjes of WASD.','Kijk rond met de muis of J en L. Zoom met het scrollwiel.',saved.toggleRun?'Druk op Shift om te wisselen tussen stappen en rennen.':'Houd Shift ingedrukt om te rennen.','Spring met spatie. Ruik met F en onderzoek met E.'].map(tr).join(' ');
}
function refreshMenu(){
 $('toggleState').textContent=tr(showDemo?'Aan':'Uit');
 $('demoToggle').setAttribute('aria-pressed',String(showDemo));
 $('play').innerHTML='▶　 '+tr(showDemo?'Demo starten':canResume?'Verder spelen':'Spelen')+'<span>'+tr('Enter')+' ↵</span>'
}
function den(resume=true){
 if(auto)restoreTour();running=false;
 canResume=resume;returnJournal=$('menu').open;
 if(returnJournal)$('menu').close();
 keys.clear();photo=false;choosing=true;showDemo=false;
 $('hud').hidden=true;$('start').hidden=false;$('utilities').hidden=false;
 select(max(0,selected()));refreshMenu()
}
function leave(confirm){
 choosing=false;$('start').hidden=true;$('hud').hidden=false;keys.clear();
 if(confirm){saved.fox=foxes[preview].id;save()}
 applyFox(max(0,selected()));cam.fov=54;cam.clearViewOffset();cam.updateProjectionMatrix();
 if(confirm&&showDemo){
  auto={home:saved.id,pose:{x,z,face,yaw,distance,pitch},bits:saved.bits,visits:0};
  $('hud').hidden=true;$('demoHud').hidden=false;startTour()
 }else if(!confirm&&returnJournal)menu()
}
function portrait(dt){
 menuAge+=dt;
 let t=menuAge,scale=foxes[preview].scale;
 actor.position.set(0,floor(0,13),13);actor.rotation.y=2.18+.19*sin(t*.61)+spin;
 body.rotation.set(0,0,0);body.position.y=-.027+.009*sin(2.7*t);
 head.position.set(0,1.085,-.656);head.rotation.set(.035*sin(t*2.7),.16+.15*sin(t*1.1),.048*cos(t*1.65));
 tail.scale.setScalar(1);tail.rotation.set(.045*sin(t*2.7)-.04,.068+.19*sin(t*1.76),0);
 feet.forEach((p,i)=>{p.rotation.x=0;p.position.set(i%2?.148:-.148,i<2?.674:.654,i<2?-.386:.332)});
 const focus=actor.position.clone();focus.y+=(foxes[preview].id==='fennec'?.87:.74)*scale;
 cam.fov=43;cam.setViewOffset(innerWidth,innerHeight,-innerWidth*.174,0,innerWidth,innerHeight);
 cam.position.copy(focus).add(vec(0,.35,3.83*(.36+.64*scale)));cam.lookAt(focus);sky.position.copy(cam.position);
 swish.value=t;scent.visible=false;clouds.visible=false;
 canvas.render(scene,cam);
}
function startTour(){
 Object.assign(auto,{stop:0,way:0,wait:1.6,time:0,leg:0});
 x=0;z=13;vx=vz=lift=vy=act=trace=until=yaw=0;face=-.95;distance=5.1;pitch=.12;
 $('demoLabel').textContent='●   '+tr('DEMO')+'   ·   '+tr(area.name);
}
function restoreTour(){
 const {home,pose}=auto;
 if(saved.id!==home)load(home);
 auto=null;canvas.domElement.style.opacity='1';$('demoHud').hidden=true;
 ({x,z,face,yaw,distance,pitch}=pose);
 vx=vz=vy=lift=act=trace=until=0;closest=goal=action=-1
}
function tour(dt){
 const a=auto;
 a.time+=dt;
 if(a.wait>0){
  a.wait-=dt;vx=vz=0;yaw+=(a.stop===0?.08:-.22)*dt;distance+=(4.19-distance)*dt;
  if(a.wait<=0){
   if(a.stop===5){a.visits++;load((saved.id+1)%3);startTour();return}
   a.leg=0;goal=a.stop;trace=3.7;audio('bell0',.29,false)
  }
  return
 }
 const route=world.route[a.stop],[u,v]=route[a.way],dx=u-x,dz=v-z,len=hypot(dx,dz);
 a.leg+=dt;
 const rate=a.leg<1.46?2.45:4.85+.62*sin(a.time*1.2);
 const factor=min(1,rate*dt/max(.001,len));
 vx=dx*rate/max(.001,len);vz=dz*rate/max(.001,len);
 x+=dx*factor;z+=dz*factor;
 face+=wrap(atan2(-dx,-dz)-face)*min(1,dt*7);
 yaw+=wrap(face-.68+.24*sin(a.time*.55)-yaw)*dt*1.86;
 pitch+=(.185+.085*cos(.63*a.time)-pitch)*dt;distance+=(5.5+.6*sin(.41*a.time)-distance)*dt;
 if(factor<1||++a.way<route.length)return;
 vx=vz=0;closest=a.stop;interact();a.wait=a.stop===4?5.8:3.64;a.stop++;a.way=0;
}
function full(){
 const p=document.fullscreenElement?document.exitFullscreen():document.documentElement.requestFullscreen?.();
 p?.catch(()=>{});keys.clear()
}
const labels=['Bewegen','Shift om te rennen','Cameragevoeligheid','Volledig scherm','3D-resolutie','Geluid','Muziek','Omgevingsgeluid','Taal'];
function settings(){
 const values=[saved.wasd?'WASD':'Pijltjes',saved.toggleRun?'Wisselen':'Ingedrukt houden',saved.sensitivity+' / 10',document.fullscreenElement?'Aan':'Uit',['67%','83%','100%'][saved.quality],saved.muted?'Uit':'Aan',saved.music*10+'%',saved.ambient*10+'%',['Nederlands','English','Français'][saved.language]];
 const rows=[];
 labels.forEach((label,i)=>{
  if([0,3,5].includes(i)){const section=document.createElement('small');section.textContent=tr(i===0?'Besturing':i===3?'Beeld':'Geluid');rows.push(section)}
  const row=document.createElement('div'),value=document.createElement('span');
  if(prefRow===i)row.className='chosen';
  row.textContent=tr(label);value.textContent=tr(values[i]);
  const button=d=>{const b=document.createElement('button');b.textContent=d===1?'›':'‹';b.onclick=()=>adjust(i,d);b.setAttribute('aria-label',tr(label)+' '+tr(d===1?'volgende':'vorige'));return b};
  row.append(button(-1),value,button(1));rows.push(row)
 });
 $('volume').textContent=tr(saved.muted?'Geluid aan':'Geluid uit');
 $('preferences').replaceChildren(...rows);$('goStart').hidden=choosing
}
function adjust(i,d){
 prefRow=i;
 if(i===0)saved.wasd=!saved.wasd;
 if(i===1){saved.toggleRun=!saved.toggleRun;running=false}
 if(i===2)saved.sensitivity=clamp(saved.sensitivity+d,1,10);
 if(i===3)full();
 if(i===4){saved.quality=(saved.quality+3+d)%3;resize()}
 if(i===5)saved.muted=!saved.muted;
 if(i===6)saved.music=clamp(saved.music+d,0,10);
 if(i===7)saved.ambient=clamp(saved.ambient+d,0,10);
 if(i===8){saved.language=(saved.language+3+d)%3;refreshLanguage()}
 for(const [key,a] of Object.entries(sounds)){a.muted=saved.muted;a.volume=soundVolume(key,a.baseLevel)}
 save();controls();settings()
}
function toggleSettings(){
 keys.clear();
 if($('settings').open)$('settings').close();else{settings();$('settings').showModal()}
}
function overlay(key){
 if(key==='KeyO'||key==='F1'){toggleSettings();return true}
 if(key==='KeyG'){full();return true}
 if(key==='KeyB'){adjust(5,1);return true}
 if($('settings').open){
  if(key==='Escape')toggleSettings();
  if(key==='KeyV'){toggleSettings();if(!choosing)den()}
  if(key==='ArrowUp'||key==='ArrowDown'){prefRow=(prefRow+(key==='ArrowUp'?labels.length-1:1))%labels.length;settings()}
  if(['ArrowLeft','ArrowRight','Enter','Space'].includes(key))adjust(prefRow,key==='ArrowLeft'?-1:1);
  return true
 }
 if(choosing){
  if(['ArrowUp','ArrowLeft'].includes(key))select(preview-1);
  if(['ArrowDown','ArrowRight'].includes(key))select(preview+1);
  if(/^Digit[1-5]$/.test(key))select(Number(key.at(-1))-1);
  if(key==='KeyD'){showDemo=!showDemo;refreshMenu()}
  if(key==='Enter'||key==='Space')leave(true);
  if(key==='Escape')leave(false);
  return true
 }
 if(key==='KeyV'||(auto&&['Escape','KeyM'].includes(key))){den();return true}
 if(auto)return true;
 if(saved.toggleRun&&key.startsWith('Shift')&&!photo&&!$('menu').open)running=!running;
 return false
}
$('play').onclick=()=>leave(true);$('demoToggle').onclick=()=>command('KeyD');
$('stopDemo').onclick=$('changeFox').onclick=()=>den();$('gear').onclick=$('back').onclick=$('menuGear').onclick=toggleSettings;
$('goStart').onclick=()=>command('KeyV');$('full').onclick=full;$('settings').oncancel=e=>e.preventDefault();
addEventListener('fullscreenchange',()=>{if($('settings').open)settings()});
function command(key){
 if(overlay(key))return;
 if(key==='KeyM'||key==='Escape'){
  if(photo){photo=false;$('hud').hidden=$('utilities').hidden=false;return}
  if($('menu').open)$('menu').close();else menu();
  return
 }
 if($('menu').open){
  if(/^Digit[123]$/.test(key))travel(Number(key.at(-1))-1);
  return
 }
 if(key==='KeyP'){photo=!photo;$('hud').hidden=$('utilities').hidden=photo;return}
 if(photo&&key==='Enter'){
  let a=document.createElement('a');a.href=canvas.domElement.toDataURL();a.download='Ember-'+Date.now()+'.png';a.click();return
 }
 if(photo)return;
 if(key==='Space'&&!lift&&act<=0)vy=5.24;
 if(key==='KeyF'){
  goal=[0,1,2,3,4].filter(i=>!done(i)).sort((a,b)=>dist(a)-dist(b))[0]??-1;
  trace=8;audio('bell0',.29,false);
  if(goal<0){say='Alle sporen gevonden. Reis verder met M.';until=4}
 }
 if(key==='KeyE')interact();
}
function interact(){
 if(closest!==-1&&act<=0&&!lift){
  action=closest;act=action===4?4:1.6;trace=0;
  face=atan2(x-world.points[action][0],z-world.points[action][2]);
  if(action===2)vy=6.1;
  if(!auto){saved.bits|=1<<(saved.id*5+action);save()}audio('bell'+(action+1),.29,false);
  say=area.points[action][2]+'\n'+area.points[action][4];until=4.2;
 }
}
function travel(id){$('menu').close();load(id)}
function menu(){
 keys.clear();if(!$('menu').open)$('menu').showModal();$('song').textContent='♫ '+tr(area.track);
 $('total').textContent='Ember   /   '+[0,1,2].reduce((a,i)=>a+score(i),0)+' / 15';
 $('worlds').replaceChildren(...lands.map((land,i)=>{
  let b=document.createElement('button');b.textContent=(i+1)+'   ' +tr(land.name)+' · '+score(i)+'/5';
  if(i===saved.id)b.className='active';b.onclick=()=>travel(i);return b
 }));
 $('entries').innerHTML=area.points.map((a,i)=>'<div><span>'+(done(i)?tr('Gevonden'):Math.ceil(dist(i))+' m')+'</span>'+(done(i)?'◆ ':'◇ ')+tr(a[2])+'</div>').join('');
 $('volume').textContent=tr(saved.muted?'Geluid aan':'Geluid uit')
}
$('volume').onclick=()=>{saved.muted=!saved.muted;save();$('volume').textContent=tr(saved.muted?'Geluid aan':'Geluid uit');for(const a of Object.values(sounds))a.muted=saved.muted};
$('pause').onclick=$('book').onclick=menu;$('close').onclick=()=>$('menu').close();
$('menu').oncancel=e=>e.preventDefault();
addEventListener('keydown',e=>{if(e.metaKey||e.ctrlKey)return;if(['Escape','ArrowUp','ArrowDown','ArrowLeft','ArrowRight','Space','F1'].includes(e.code)||e.code==='Enter'&&(choosing||$('settings').open))e.preventDefault();keys.add(e.code);if(!e.repeat)command(e.key.toLowerCase()==="m"?"KeyM":e.code)});
addEventListener('keyup',e=>keys.delete(e.code));addEventListener('blur',()=>keys.clear());
canvas.domElement.onpointermove=e=>{if(e.buttons&&!auto){if(choosing)spin+=e.movementX*.008;else{yaw-=e.movementX*.001*saved.sensitivity;pitch=clamp(pitch+e.movementY*.0008*saved.sensitivity,-.21,1.15)}}};
canvas.domElement.onwheel=e=>{if(choosing||auto)return;distance=clamp(distance+e.deltaY*.008,photo?1.7:2.6,10)};
const held=(...codes)=>Number(codes.some(c=>keys.has(c)));
function walk(dt){
 if(choosing){portrait(dt);return}
 if(!auto)yaw+=((photo||saved.wasd?held('ArrowLeft')-held('ArrowRight'):0)+held('KeyJ')-held('KeyL'))*dt*1.95;
 if(photo){pitch=clamp(pitch+(held('ArrowUp')-held('ArrowDown'))*dt,-.21,1.15);return}
 trace-=dt;act-=dt;until-=dt;age+=dt;swish.value=age;
 if(auto)tour(dt);
 else{
 let h=saved.wasd?held('KeyD')-held('KeyA'):held('KeyD','ArrowRight')-held('KeyA','ArrowLeft'),v=held('KeyS','ArrowDown')-held('KeyW','ArrowUp');
 const rate=((saved.toggleRun?running:held('ShiftLeft','ShiftRight'))?6.75:3.37)/max(1,hypot(h,v)),f=1-exp(-11*dt);
 vx+=((h*cos(yaw)+v*sin(yaw))*rate-vx)*f;
 vz+=((v*cos(yaw)-h*sin(yaw))*rate-vz)*f;
 if(act>0)vx=vz=0;
 const speed=hypot(vx,vz);
 if(speed>.04)face+=wrap(atan2(-vx,-vz)-face)*f;
 x+=vx*dt;z+=vz*dt;const radius=max(1,hypot(x,z)/43);x/=radius;z/=radius;
 for(const [a,b,r] of world.obstacles){
  const d=hypot(x-a,z-b);if(d<r+.21&&d>.001){x=a+(x-a)*(r+.21)/d;z=b+(z-b)*(r+.21)/d}
 }
 }
 const speed=hypot(vx,vz);
 vy-=dt*12.7;lift+=vy*dt;if(lift<0){vy=lift=0}
 closest=[0,1,2,3,4].find(i=>dist(i)<(i===4?3.5:2.25))??-1;
 const ground=floor(x,z);actor.position.set(x,max(-.44,ground)+lift,z);actor.rotation.y=face;
 step+=speed*dt*3.93;
 const gait=min(1,speed/3),breath=sin(age*2.7),sniff=trace>6.36||(act>0&&[0,1,3].includes(action))?.83:0;
 const dx=-sin(face)*.54,dz=-cos(face)*.54,sleep=act>0&&action===4?min(1,act,4-act):0;
 body.rotation.x=clamp((floor(x+dx,z+dz)-floor(x-dx,z-dz))*.83,-.45,.45)+vy*.044;
 body.position.y=-.021+.011*breath+gait*.055*abs(sin(step))-.37*sleep;
 head.position.set(0,1.085-.285*sniff-.27*sleep,-.656);
 head.rotation.set(.05*breath-sniff-.47*sleep,(-.17+.3*sin(age*1.51))*(1-gait)+sleep*1.2,.05*sin(age*1.25));
 const fire=saved.fox==='fire';
 tail.scale.setScalar(fire?.85:1);
 tail.rotation.set(.085*breath+(fire?.21-.014*speed:-.084-speed*.03),(fire?.58:.42)+.18*sin(age*1.91)+.134*sin(step)+sleep*1.32,0);
 feet.forEach((p,i)=>{
  let side=i===0||i===3?1:-1;
  p.rotation.x=side*sin(step)*gait*(speed>4?.86:.57)+sleep*(i<2?1.34:-1.32)+(lift>.04?(i<2?.83:-.64):0);
  p.position.set(i%2? .148:-.148,.674+.08*max(0,side*cos(step))*gait,i<2?-.386:.332)
 });
 if(unlocked){const shore=clamp(1-ground*.51,0,1);audio('brook',.124*shore);audio('river'+saved.id,.19*shore);audio('den'+saved.id,.22*clamp(1-dist(4)/8,0,1));audio('music'+saved.id,.33-shore*.08-sleep*.13);audio('breeze',saved.id===2?.014:.055)}
}
function draw(){
 if(choosing){portrait(0);return}
 clouds.visible=true;
 const focus=actor.position.clone();focus.y+=(photo?.82:1.55)*(.3+.7*actor.scale.x);
 cam.position.copy(focus).addScaledVector(vec(sin(yaw)*cos(pitch),sin(pitch),cos(yaw)*cos(pitch)),distance*(.43+.57*actor.scale.x));
 cam.position.y=max(cam.position.y,max(.1,floor(cam.position.x,cam.position.z))+.27);
 cam.lookAt(focus);sky.position.copy(cam.position);
 let points=clouds.geometry.attributes.position;
 for(let i=0;i<points.count;i++){
  const r=2+(i*3.23)%17,a=i*2.39;
  points.setXYZ(i,x+r*cos(a)+.46*sin(age*.53+i),actor.position.y-2+(7.312*i+age*(saved.id===2?-.97:.21)+1e5)%10,z+r*sin(a)+.56*cos(age*.33+i))
 }
 points.needsUpdate=true;
 scent.visible=trace>0&&goal>=0;
 if(scent.visible){
  points=scent.geometry.attributes.position;
  for(let i=0;i<points.count;i++){
   const f=(i/points.count+age*.24)%1,u=x+(world.points[goal][0]-x)*f+.22*sin(f*18-age*1.6),v=z+(world.points[goal][2]-z)*f;
   points.setXYZ(i,u,max(0,floor(u,v))+.53+.13*cos(f*16+age),v)
  }
  points.needsUpdate=true
 }
 canvas.render(scene,cam);
 if(auto){canvas.domElement.style.opacity=String(clamp(auto.stop===5?auto.wait/.8:auto.time/.84,0,1));$('demoStory').hidden=until<=0;$('demoStory').textContent=story()||'';return}
 $('count').textContent='◆  '+score(saved.id)+' / 5';
 $('bearing').textContent=scent.visible?tr(area.points[goal][2])+' · '+Math.ceil(dist(goal))+' m':'·  ──  '+['N NO O ZO Z ZW W NW','N NE E SE S SW W NW','N NE E SE S SO O NO'][saved.language].split(' ')[(round(-yaw*4/PI)%8+8)%8]+'  ──  ·';
 const prompt=until>0?story():closest>=0?'E   '+tr(area.points[closest][3]):'';
 $('prompt').hidden=!prompt;$('prompt').textContent=prompt;
 let i=scent.visible?goal:area.points.findIndex((a,i)=>!done(i)&&dist(i)<12);
 $('spark').hidden=true;
 if(i>=0&&closest!==i){
  const pos=vec(...world.points[i]);pos.y+=i===4?2.45:1.55;pos.project(cam);
  if(abs(pos.x)<1&&abs(pos.y)<.69&&abs(pos.z)<1){
    $('spark').hidden=false;$('spark').style.left=((1+pos.x)*50)+'%';$('spark').style.top=((1-pos.y)*50)+'%'
  }
 }
}
load(saved.id);refreshLanguage();controls();den(false);$('boot').hidden=true;
let last=clock();
function animate(){let now=clock(),dt=min(.05,now-last);last=now;if(!$('settings').open&&!$('menu').open){walk(dt);if(!choosing)draw()}requestAnimationFrame(animate)}
animate();
return {command,travel,walk,draw,keys,inspect:()=>({x,z,world,scene,goal,closest,score:score(saved.id),lift,choosing,preview,auto,saved,actor,yaw})};
}
