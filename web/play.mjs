import * as T from './vendor/three.module.js';
import {foxSounds,citySounds} from './sound.mjs';
import {stick,touchInput} from './touch.mjs';
import {foxMotion} from './motion.mjs';
import {restVisitors,visitorModels} from './visitors.mjs';
import {resolution} from './resolution.mjs';
import {vegetation} from './vegetation.mjs';
import {terrainLod} from './terrainlod.mjs';
import {residents} from './residents.mjs';
import {createCaves} from './caves.mjs';
import {createRest} from './rest.mjs';
import {precipitation,breathScreen,lampPools} from './atmosphere.mjs';
import {generate,packWorld,unpackWorld,lands,cityLand,height,pathX,onIce,boundary,foxes,generateFoxes} from '../tools/valley.mjs';
import {worldShelf} from './worlds.mjs';
function renderer(){
 // Prefer hardware MSAA. If the browser can only offer a slow context,
 // request single-sample rendering before allocating the back buffer.
 const canvas=document.createElement('canvas'),powerPreference='high-performance';
 const context=canvas.getContext('webgl2',{alpha:true,antialias:true,powerPreference,failIfMajorPerformanceCaveat:true});
 return new T.WebGLRenderer({canvas,context,antialias:!!context,powerPreference});
}
export function start(canvas=renderer(),catalog=globalThis.emberCatalog||'',tag=document.querySelector?.('meta[name="version"]')?.content||'',field=globalThis.emberField||'',models=globalThis.emberModels,patterns=globalThis.emberPatterns){
const $=id=>document.getElementById(id);
const {abs,sin,cos,min,max,sqrt,hypot,PI,atan2,round,exp}=Math;
const clamp=(x,lo,hi)=>min(hi,max(lo,x)),wrap=a=>atan2(sin(a),cos(a));
const vec=(...a)=>new T.Vector3(...a),clock=()=>performance.now()*.001;

canvas.shadowMap.enabled=true;
canvas.shadowMap.type=T.PCFShadowMap;
canvas.toneMapping=T.ACESFilmicToneMapping;canvas.toneMappingExposure=1.09;
document.body.appendChild(canvas.domElement);
const cam=new T.PerspectiveCamera(54,1,.045,240);
const mobile=globalThis.matchMedia?.('(pointer:coarse)').matches;
const weather={amount:0,wet:0,rain:0,snow:0,swim:0};
const moisture={value:0},orchardView={value:vec()};
let pickingCamera=null;
let forecast=0,updateWeather,wildlife;
function forecastName(){
 return tr(['Automatisch',saved.id===2?'Lichte sneeuw':'Motregen',saved.id===2?'Dichte sneeuw':'Regenbui','Zonlicht','Sterrennacht'][forecast])
}
const reduced=globalThis.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
// A browser can provide a WebGL context entirely on the CPU. Don't spend
// several seconds trying a 4K shadowed frame before the first input.
const gl=canvas.getContext?.(),gpuInfo=gl?.getExtension('WEBGL_debug_renderer_info');
const adapter=gpuInfo?gl.getParameter(gpuInfo.UNMASKED_RENDERER_WEBGL):'';
const software=/swiftshader|llvmpipe|softpipe|microsoft basic render|software rasterizer/i.test(adapter);
const samples=new Float32Array(180);
let sampleCount=0;
const quality=resolution(software);
let detail=1;
function resize(){
 quality.reset();
 detail=quality.scale(saved.quality);
 canvas.shadowMap.enabled=detail>.5&&!software;
 if(sunlight)sunlight.castShadow=canvas.shadowMap.enabled;
 // Budget in physical pixels, also for ultrawide/Retina screens. Fixed
 // settings remain exact and the HUD always uses native CSS resolution.
 const ratio=quality.ratio(saved.quality,innerWidth,innerHeight,devicePixelRatio,mobile);
 if(canvas.getPixelRatio?.()!==ratio)canvas.setPixelRatio(ratio);
 canvas.setSize(innerWidth,innerHeight);cam.aspect=innerWidth/innerHeight;cam.updateProjectionMatrix()
}

let scene,world,area,actor,body,head,tail,feet,clouds,scent,sky,lake,swish,sunlight;
let x,z,vx,vz,yaw,pitch,distance,face,lift,vy,step,age,trace,act,action,closest,goal,say,until,photo=false,keys=new Set();
let saved={language:0,id:0,bits:0,muted:false,wasd:false,toggleRun:false,sensitivity:5,quality:2,music:8,ambient:8,guide:7,fox:"red"};
try{Object.assign(saved,JSON.parse(localStorage.emberFox||'{}'))}catch{}
// Keep the first fifteen journal bits in their original 0.1 slots.
if(!Number.isInteger(saved.id)||!lands[saved.id])saved.id=0;
saved.bits&=(1<<(5*lands.length))-1;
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
 touch.labels();rest.labels();
 if(document.documentElement)document.documentElement.lang=['nl','en','fr'][saved.language];
 for(const [node,original] of fixed)node.nodeValue=original.replace(original.trim(),tr(original.trim()));
 for(const [id,title,key] of [['gear','Instellingen','O'],['full','Volledig scherm','G'],['pause','Pauze','M']]){
  $(id).title=tr(title)+' · '+key;$(id).setAttribute('aria-label',tr(title))
 }
 quality.reset();
 $('name').textContent=tr(area.name);$('hour').textContent=tr(area.time.toUpperCase());
 if(choosing){select(preview);refreshMenu()}
 if(auto)$('demoLabel').textContent='●   '+tr('DEMO')+'   ·   '+tr(area.name);
 if($('menu').open)menu();
 if($('field').open)renderField();
 if(noteTimer>0)showLatest();
 updatePadLabels();
}
function save(){
 if(!auto&&saved.city&&Number.isFinite(x)&&Number.isFinite(z)&&!caves.active&&!choosing)saved.cityPosition=[x,z];
 try{localStorage.emberFox=JSON.stringify(auto?{...saved,id:auto.home,city:auto.city,bits:auto.bits}:saved)}catch{}
}
const done=(i,id=saved.id)=>saved.bits&(1<<i+id*5);
const score=id=>[0,1,2,3,4].filter(i=>done(i,id)).length;
const dist=i=>hypot(x-world.points[i][0],z-world.points[i][2]);
const floor=(x,z)=>height(x,z,saved.id,saved.city);
// Stable desktop keys are independent of journal bits.
const notes=new Map(field.trim().split(/\r?\n/).filter(Boolean).map(line=>{const row=line.split('\t');return [row[0],row]}));
const discoveries=new Set((Array.isArray(saved.notes)?saved.notes:[]).filter(key=>notes.has(key)));
const fieldBook=$('field');
let reading=0,noteTimer=0;
function learn(key){
 if(auto||!notes.has(key)||discoveries.has(key))return;
 discoveries.add(key);saved.notes=[...discoveries];save();
 showLatest();$('fieldToast').hidden=false;noteTimer=5;
}
function showLatest(){
 $('fieldToast').textContent=(padActive?'→  ·  ':touch.enabled?'':'H  ·  ')+tr('Veldgids')+'   /   '+notes.get(saved.notes.at(-1))[2+saved.language];
}
function renderField(){
 const n=discoveries.size;
 const note=notes.get([...discoveries][reading]);
 $('progress').textContent=tr('Veldgids')+'   ·   '+(n?reading+1:0)+' / '+n;
 $('fieldTitle').textContent=note?.[2+saved.language]??tr('Nog te ontdekken');
 $('fieldBody').textContent=note?.[5+saved.language]??tr('Zoek een stapel stenen.');
 $('prevField').disabled=$('nextField').disabled=n<2;
 const source=$('fieldSource');
 source.hidden=!note;
 if(note){
  const url=new URL(note[1]);
  source.textContent=tr('Bron')+'  ·  '+url.hostname+' ↗';
  if(url.protocol==='https:')source.href=url.href;
 }
}
function browse(step){
 reading=(reading+step+discoveries.size)%max(1,discoveries.size);renderField()
}
function toggleField(){
 halt();
 if(fieldBook.open){fieldBook.close();return}
 reading=max(0,discoveries.size-1);renderField();fieldBook.showModal();$('fieldToast').hidden=true
}
$('fieldToast').onclick=$('readField').onclick=$('closeField').onclick=toggleField;
$('prevField').onclick=()=>browse(-1);$('nextField').onclick=()=>browse(1);
$('fromField').onclick=()=>{toggleField();if(!$('menu').open)menu()};
fieldBook.oncancel=e=>e.preventDefault();
// IDs 0–4 are memories, then orchard sites 1 onward, two gates and ten landmarks.
// Site 0 doubles as the first memory and must never be scored twice.
let pin=-1,selectedPin=0,nearCrop=-1,forage=null,fruitClock=0,orchard=[],gates=[],cairns=[],terrainId=-1;
const destinations=[...lands,cityLand],cityId=lands.length;
const shelf=worldShelf({cityId,generate,packWorld,unpackWorld,light:mobile||software});
let travelling=false;
const harvests=destinations.map(()=>[]);
const locationId=()=>saved.city?cityId:saved.id;
const distanceTo=p=>hypot(x-p.x,z-p.z);
const tabs=['journalTab','fruitTab','caveTab','cairnTab'];
const cityPlaces=['Het viaduct','De koperen reiger','De tramhalte','Het uitzichtpunt','De moestuin'];
const tabOf=id=>id<5?0:id<4+orchard.length?1:id<4+orchard.length+gates.length?2:3;
const point=id=>id<5?{x:world.points[id][0],z:world.points[id][2],name:area.points[id][2]}:
 orchard[id-4]??gates[id-4-orchard.length]??cairns[id-4-orchard.length-gates.length];
const ready=id=>tabOf(id)!==1||point(id).ripe.some(t=>t<=fruitClock);
const labelOf=id=>(tabOf(id)===2?tr('Grot')+' · ':'')+tr(point(id).name);
const inside=(a,b)=>hypot(a,b)<=boundary(atan2(b,a),saved.id,saved.city);
const compass=()=>['N NO O ZO Z ZW W NW','N NE E SE S SW W NW','N NE E SE S SO O NO'][saved.language].split(' ');
const direction=(a,b)=>wrap(atan2(a-x,z-b)+yaw);
const ramp=(t,lo,hi)=>{const u=clamp((t-lo)/(hi-lo),0,1);return u*u*(3-2*u)};
resize();addEventListener('resize',resize);
const sounds={};
const soundVolume=(key,level)=>min(1,level*(/^(music|den|river)/.test(key)?saved.music:saved.ambient)/8);
let unlocked=false;
function audio(key,level,loop=true,rate=1,offset=0,side=0){
 if(!unlocked)return;
 const slot=side?key+'-right':key;
 if(!sounds[slot]){
  const el=new Audio(window.tracks?.[key]||'../game/Data/'+key+'.wav');
  el.loop=loop;sounds[slot]=el
 }
 const a=sounds[slot],volume=soundVolume(key,level);a.baseLevel=level;
 if(a.muted!==saved.muted)a.muted=saved.muted;
 if(a.volume!==volume)a.volume=volume;
 if(!loop){a.preservesPitch=false;a.playbackRate=rate;a.currentTime=offset}
 if(a.paused)a.play().catch(()=>{});
}
const street=citySounds();
const paws=foxSounds((clip,gain,rate,offset,side)=>{
 if(!saved.muted&&saved.ambient>0)audio('Sound/'+clip,gain,false,rate,offset,side);
});
function resetPaws(){
 paws.reset();
 for(const [key,a] of Object.entries(sounds))if(key.startsWith('Sound/'))a.pause();
}
function unlock(){
 street.resume();
 if(unlocked)return;
 unlocked=true;audio('music'+saved.id,.33);audio('breeze',.05);audio('brook',0);audio('river'+saved.id,0);audio('den'+saved.id,0)
}
addEventListener('pointerdown',unlock);addEventListener('keydown',unlock);
const linear=Float32Array.from({length:256},(_,i)=>(i/255)**2.2);
function geometryData(g){
 const geo=new T.BufferGeometry(),p=new Float32Array(g.count*3),n=new Float32Array(p.length),c=new Float32Array(p.length);
 const f=new Float32Array(g.bytes.buffer,g.bytes.byteOffset,g.count*5);
 for(let i=0;i<g.count;i++)for(let j=0;j<3;j++){
  const q=i*3+j;p[q]=f[i*5+j];n[q]=(g.bytes[i*20+12+j]-128)/127;c[q]=linear[g.bytes[i*20+16+j]];
 }
 geo.setAttribute('position',new T.BufferAttribute(p,3));
 geo.setAttribute('normal',new T.BufferAttribute(n,3));
 geo.setAttribute('color',new T.BufferAttribute(c,3));
 if(g.kind==='fox'&&/\.(head|fore|hind)$/.test(g.name)){
  const tags=new Uint8Array(g.count);
  for(let i=0;i<g.count;i++)tags[i]=g.bytes[i*20+19];
  geo.setAttribute('rigTag',new T.BufferAttribute(tags,1));
 }
 if(g.indices)geo.setIndex(new T.BufferAttribute(g.indices,1));
 return geo;
}
function meshData(g){
 const geo=geometryData(g);
 const little=['plant','grass'].includes(g.kind);
 const mat=g.kind==='citylight'?new T.MeshBasicMaterial({vertexColors:true,side:T.DoubleSide,toneMapped:false})
   :new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide});
 if(g.kind==='tree'||g.name.startsWith('orchard')){
  const wood=mat.onBeforeCompile;
  mat.onBeforeCompile=shader=>{
   wood(shader);
   shader.uniforms.wet=moisture;
   shader.fragmentShader='uniform float wet;\n'+shader.fragmentShader.replace('#include <opaque_fragment>',`
    float glint=pow(max(0.,dot(normal,normalize(vec3(.18,.79,.59)))),14.);
    outgoingLight=outgoingLight*(1.-wet*.28)+wet*(.13*glint+.026)*vec3(.69,.86,1.);
    #include <opaque_fragment>`);
  };
 }
 if(g.kind==='tree'&&!g.name.startsWith('orchard')){
  const wet=mat.onBeforeCompile;
  mat.onBeforeCompile=shader=>{
  wet(shader);
  shader.uniforms.foxPos={value:actor.position};
  shader.uniforms.cropView=orchardView;
  shader.uniforms.crownWidth={value:Number(g.name.at(-1))>=3?4.65:2.48};
  shader.vertexShader='uniform vec3 foxPos,cropView; uniform float crownWidth;\n'+shader.vertexShader.replace('#include <begin_vertex>', `#include <begin_vertex>
   vec2 ray=mix(foxPos.xz,cropView.xy,cropView.z)-cameraPosition.xz;
   vec2 delta=modelMatrix[3].xz+instanceMatrix[3].xz-cameraPosition.xz;
   float t=dot(delta,ray)/max(dot(ray,ray),.01);
   float width=mix(2.1,crownWidth,cropView.z);
   // A trunk just behind the midpoint can still put a bough across the fox.
   if(t<.93+.26*cropView.z && length(delta-ray*clamp(t,0.,1.))<width*length(instanceMatrix[0].xyz))transformed.y-=120.;
  `);
  };
 }
 if(little)mat.onBeforeCompile=shader=>{
  shader.uniforms.seconds=swish;
  shader.vertexShader='uniform float seconds;\n'+shader.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n vec2 patchXZ=modelMatrix[3].xz+instanceMatrix[3].xz; transformed.x+=.12*max(0.,position.y)*sin(seconds*2.+patchXZ.x*1.35+patchXZ.y);');
 };
 if(g.instances.length){
  const temp=new T.Object3D();
  function batch(geometry,items){
   const mesh=new T.InstancedMesh(geometry,mat,items.length);
   items.forEach(([x,y,z,s,r],i)=>{temp.position.set(x,y,z);temp.rotation.y=r;temp.scale.setScalar(s);temp.updateMatrix();mesh.setMatrixAt(i,temp.matrix)});
   mesh.receiveShadow=true;return mesh;
  }
  if(little||g.far||g.name==='boulders'||g.name.startsWith('tree')){
   world.vegetation.add(geo,g.far?geometryData(g.far):null,mat,g.instances,little,g.name==='boulders');
   return;
  }
  const inst=batch(geo,g.instances);
  const patch=/^(fruit|orchard)(\d+)$/.exec(g.name);
  if(patch){
   const site=orchard[Number(patch[2])];
   if(patch[1]==='fruit'){
    site.mesh=inst;site.homes=g.instances;
    site.ripe=harvests[locationId()][site.id]??=Array(g.instances.length).fill(0);
    site.redraw=0;
   }else site.plant=inst;
  }
  inst.castShadow=!little;inst.receiveShadow=true;scene.add(inst);return
 }
 const obj=new T.Mesh(geo,mat);obj.name=g.name;obj.receiveShadow=!g.kind.startsWith('city');
 if(saved.city&&(g.kind==='ground'||g.name.startsWith('park-')))lampPools(T,obj,world.lanterns,sky.material.uniforms.dusk);
 if(g.kind==='ground'||g.name==='alps')world.terrain.add(obj);
 if(g.name==='gate')world.entrances=obj;
 obj.castShadow=obj.receiveShadow&&g.kind!=='mountain'&&g.kind!=='ground';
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
const depthNames=['Het vossenhol','Het wortelgewelf','De ijsgrot','De kristalgrot','De zeegrot'];
function caveMouth(){
 const [a,y,b]=world.secrets[5],arch=new T.Group();
 arch.name='cairn5';arch.position.set(a,y,b);arch.rotation.y=Math.atan2(-a,-b);
 const rock=new T.DodecahedronGeometry(1),ice=saved.id===2;
 const stone=new T.MeshStandardMaterial({color:[0x78534a,0x64513d,0xafdeff,0x887596,0x997660][saved.id],roughness:ice?.22:.8});
 const glow=new T.MeshStandardMaterial({color:0xffddaa,emissive:ice?0x88ccee:0xd67423});
 function part(shape,mat,x,y,z,w,h,d){
  const m=new T.Mesh(shape,mat);m.position.set(x,y,z);m.scale.set(w,h,d);arch.add(m);return m;
 }
 part(rock,new T.MeshStandardMaterial({color:0x101523}),0,0,-.55,3.8,3.45,1.8);
 for(let i=0;i<11;i++){
  const t=PI*i/10;
  part(rock,stone,3.18*Math.cos(t),3.35*Math.sin(t),.1,1.14,1.48,1.55).rotation.z=t;
 }
 for(const s of [-1,1])part(rock,glow,s*2,.69,1.4,.16,.28,.16);
 if(ice){
  const tip=new T.ConeGeometry(1,1,6);
  for(let i=-4;i<=4;i++)part(tip,stone,.42*i,2.14-.045*i*i,1.23,.14,.56+.52*Math.cos(4*i),.14).rotation.x=PI;
 }
 scene.add(arch);
}
function environment(){
 const night=saved.id===2,light=vec(...area.sun).normalize(),tint=hex=>new T.Color('#'+hex);
 cam.far=saved.city?510:240;cam.updateProjectionMatrix();
 scene.fog=new T.Fog(tint(area.fog),saved.city?125:6,saved.city?425:saved.id===1?98:144);
 const shader=(geo,fragmentShader,uniforms)=>new T.Mesh(geo,new T.ShaderMaterial({
  uniforms:{sun:{value:light},tint:{value:tint(area.sky[2])},time:swish,...uniforms},
  side:T.DoubleSide,vertexShader:'varying vec3 p; void main(){p=(modelMatrix*vec4(position,1.)).xyz;gl_Position=projectionMatrix*viewMatrix*vec4(p,1.);}',
  fragmentShader:'varying vec3 p;uniform vec3 sun,tint;uniform float time;\n'+fragmentShader+'\n#include <tonemapping_fragment>\n#include <colorspace_fragment>\n}'
 }));
 sky=shader(new T.SphereGeometry(saved.city?490:195,48,32),`
 uniform vec3 zenith,horizon;uniform bool night;uniform float dusk;
 float hash(vec2 p){return fract(sin(dot(p,vec2(123.4,345.6)))*43322.12);}
 void main(){
 vec3 d=normalize(p-cameraPosition);float h=max(0.,d.y),s=length(d-sun);
 vec3 col=mix(horizon,zenith,smoothstep(.03,.65,pow(h,.69)));
 col+=tint*((night?.36:1.55)*exp(-s*5.7)+7.*(1.-smoothstep(.043,.047,s)));
 if(night||dusk>.02){
 vec2 a=d.xz/(h+.35)*173.;
 col+=(night?1.:dusk)*smoothstep(.994,1.,hash(floor(a)))*(1.-smoothstep(.05,.3,length(fract(a)-.5)));
 }
 if(night){
 float t=d.x*4.+d.z*3.;
 float b=h-.27-.14*sin(t*1.52)-.07*sin(t*3.);
 col+=vec3(.09,.5,.36)*smoothstep(-.04,.05,b)*exp(-abs(b)*8.)*(.8+.2*sin(t*64.));}
 gl_FragColor=vec4(col,1.);`,{zenith:{value:tint(area.sky[0])},horizon:{value:tint(area.sky[1])},night:{value:night},dusk:{value:0}});
 sky.material.side=T.BackSide;sky.renderOrder=10;scene.add(sky);
 lake=shader(new T.PlaneGeometry(32,32),`
 uniform vec3 water; uniform bool sea; void main(){
 vec3 d=normalize(p-cameraPosition);float a=sin(p.x*3.8+p.z*5.1+time)+sin(p.x*6.2-p.z*8.3-time)+sin(p.x*1.2+p.z*17.3+time*2.);
 float b=sin(p.z*26.+a*1.3)+sin(p.x*7.+time*1.6+p.z*4.);
 if(sea){
  a+=.68*sin(p.x*1.35+p.z*.8+time*1.28);
  b+=.9*sin(p.z*1.1-p.x*.35+time*1.74+.28*a);
 }
 vec3 r=reflect(d,normalize(vec3(a*.016,1.,b*.044)));
 float gleam=pow(max(dot(r,sun),0.),230.);
 vec3 col=mix(water*.7,tint,(sea?.09:.24)+pow(1.-abs(d.y),4.)*.37)+tint*gleam*3.4;
 if(sea)col+=vec3(.76,.97,1.)*smoothstep(2.2,2.85,b)*.51;
 col+=tint*smoothstep(1.81,1.96,b)*.33;
 gl_FragColor=vec4(col,1.);`,{water:{value:new T.Color(area.water)},sea:{value:saved.id===4}});
 lake.rotation.x=-PI/2;
 for(const [a,b] of world.waterTiles){
  const pool=lake.clone();pool.name='pool';pool.position.set(a,0,b);scene.add(pool);
 }
 scene.add(new T.HemisphereLight(night?0xa2c5ff:0xdfecff,night?0x536da3:0xf8c090,night?1.18:1.77));
 const key=new T.DirectionalLight(tint(area.sky[2]),night?2.16:3.94);
 key.castShadow=canvas.shadowMap.enabled;key.position.set(light.x,.58,light.z).multiplyScalar(59);
 Object.assign(key.shadow.camera,{left:-36,right:36,top:36,bottom:-36,near:1,far:138});
 const shadow=mobile||detail<=.75?1024:2048;
 key.shadow.mapSize.set(shadow,shadow);key.shadow.bias=-.00025;key.shadow.normalBias=.027;key.shadow.camera.updateProjectionMatrix();
 sunlight=key;scene.add(key,key.target);
 updateWeather=precipitation(T,scene,key,weather,mobile,saved.city?sky:null);
 function specks(n,c){
  const geo=new T.BufferGeometry();geo.setAttribute('position',new T.BufferAttribute(new Float32Array(n*3),3));
  let pts=new T.Points(geo,new T.PointsMaterial({color:c,size:.057,toneMapped:false}));pts.frustumCulled=false;scene.add(pts);return pts
 }
 clouds=specks(night?0:saved.id===3?340:194,saved.id===3?0xffc7dc:0xffe684);
 if(saved.id===3){
  // A falling petal twists in the breeze. All petals share a single draw.
  clouds.material.size=.146;
  clouds.material.onBeforeCompile=shader=>{
   shader.uniforms.seconds=swish;
   shader.vertexShader='uniform float seconds; varying float petalAngle;\n'+shader.vertexShader.replace('#include <begin_vertex>',`#include <begin_vertex>
     petalAngle=seconds*1.53+float(gl_VertexID)*2.39996;
   `);
   shader.fragmentShader='varying float petalAngle;\n'+shader.fragmentShader.replace('#include <color_fragment>',`#include <color_fragment>
     vec2 q=gl_PointCoord-.5;
     float angle=petalAngle;
     q=mat2(cos(angle),sin(angle),-sin(angle),cos(angle))*q;
     q.x*=1.47+.31*sin(angle*1.58);
     if(dot(q,q)>.21+.13*q.y)discard;
     diffuseColor.rgb+=vec3(0.,.36,.15)*(.5+q.y);
   `);
  };
 }
 scent=specks(237,0xffdc87);scent.material.size=.143
}
function followSun(a,b){
 // Keep the 72 m shadow map centred on the player even at the outer ridges.
 const dx=round(a/12)*12-sunlight.target.position.x,dz=round(b/12)*12-sunlight.target.position.z;
 if(dx||dz){
  sunlight.target.position.x+=dx;sunlight.target.position.z+=dz;
  sunlight.position.x+=dx;sunlight.position.z+=dz;
 }
 world.terrain.update(cam,a,b,detail);
 world.vegetation.update(cam,a,b,detail);
 if(world.entrances)world.entrances.visible=detail>.58||gates.some(g=>(g.x-a)**2+(g.z-b)**2<45**2);
 // Keep branches and fruit at picking distance. Individual berries and
 // their tiny shadows no longer submit hundreds of triangles at the horizon.
 for(const site of orchard){
  const d=(site.x-a)**2+(site.z-b)**2;
  const tree=site.kind===2;
  const range=detail<=.5?(tree?9:5):(tree?58:38)*detail*detail;
  site.mesh.visible=d<(range+(site.mesh.visible?1:0))**2;
  site.mesh.castShadow=d<(14*detail)**2;
  if(site.plant){
   site.plant.castShadow=d<((tree?38:24)*detail)**2;
   site.plant.visible=d<((tree?145:90)*detail*detail+(site.plant.visible?4:0))**2;
  }
 }
}
// Match the bank used by Drift.cs, next to the drinking spot. Keep each
// floating group anchored so it remains reachable when the wind changes.
function floatingFindings(){
 const id=saved.id,cx=(id<3?1:-1)*(9-5*(id%3)),cz=-11;
 const [u,,v]=world.points[1],a=atan2(v-cz,u-cx)+(id===1||id===3?.21:-.21);
 let wet=4,dry=22;
 for(let i=0;i<12;i++){
  const m=(wet+dry)*.5;
  if(floor(cx+m*cos(a),cz+m*sin(a))>0)dry=m;else wet=m;
 }
 const b=dry+.04;
 const spot={x:cx+b*cos(a),z:cz+b*sin(a),water:true,key:'w'+id+'k',
  id:world.sites.length+4+gates.length+cairns.length,
  get name(){return discoveries.has(this.key)?notes.get(this.key)[2+saved.language]:tr('Aan het water')}};
 cairns.push(spot);
 const material=new T.MeshLambertMaterial({color:[0x74a84f,0x865439,0xbcecff,0xffbbd0,0x809844][id]});
 const geo=id===1?new T.CylinderGeometry(.065,.086,1.22,7):new T.DodecahedronGeometry(1,0);
 const parts=[];
 const add=(x,z)=>{
  for(let i=0;i<16;i++){
   const r=.51*sqrt(i),u=x+r*cos(i*2.4),v=z+r*sin(i*2.4);
   if(floor(u,v)>-.31||onIce(u,v,id))continue;
   const piece=new T.Mesh(geo,material),s=(i? .64:.98)*(id===2?.56:id===3?.083:.245);
   if(id===1){piece.rotation.z=PI*.5;piece.scale.setScalar(i?.51:1)}
   else piece.scale.set(s,id===2?s*.27:.018,s*.71);
   piece.rotation.order='YXZ';scene.add(piece);parts.push({u,v,piece});
   if(i>=6)break;
  }
 };
 add(spot.x-2.24*cos(a),spot.z-2.24*sin(a));
 const [rx,,rz]=world.secrets[[6,6,7,8,7][id]];
 for(let i=0;i<196;i++){
  const r=.83*sqrt(i),x=rx+r*cos(i*2.4),z=rz+r*sin(i*2.4);
  if(floor(x,z)<-.62){add(x,z);break}
 }
 world.floats=parts;
}
function drift(){
 const key='w'+saved.id+'k';
 let i=0;
 for(const {u,v,piece} of world.floats){
  const t=age*.48+i++;
  piece.position.set(u+.19*sin(t),.037+.014*cos(4*t),v+.12*cos(t));
  piece.rotation.y=.23*sin(t*.71)+i*2.4;
  if(!auto&&!discoveries.has(key)&&distanceTo(piece.position)<3.5)learn(key);
 }
}
function load(id,survey=shelf.here(id)){
 const destination=id;
 pickingCamera=null;orchardView.value.set(0,0,0);
 rest.underground=false;
 Object.assign(weather,{amount:id===2?.55:0,wet:0,rain:0,snow:0,swim:0});moisture.value=0;
 halt();stand();caves.close();document.body.classList?.remove('underground');
 resetPaws();
 if(scene){
  world.terrain.dispose();
  actor.removeFromParent();glow.removeFromParent();glow.dispose();
  const released=new Set();
  scene.traverse(o=>{
   for(const resource of [o.geometry,o.material,o])if(resource?.dispose&&!released.has(resource)){
    resource.dispose();released.add(resource);
   }
  });
  for(let name of ['music','den','river'])sounds[name+saved.id]?.pause();
 }
 saved.city=id===cityId;if(saved.city)id=1;
 if(!saved.city&&forecast===4)forecast=0;
 saved.id=id;
 world=survey;area=world.land;scene=new T.Scene();swish??={value:0};swish.value=0;
 // Keep source order and include the entire collision radius in every
 // overlapping eight-metre cell, including the margin around the paws.
 world.collision=new Map();
 for(const obstacle of world.obstacles){
  const [a,b,r]=obstacle,pad=r+.21;
  for(let i=Math.floor((a-pad)/8);i<=Math.floor((a+pad)/8);i++)
   for(let j=Math.floor((b-pad)/8);j<=Math.floor((b+pad)/8);j++){
    const key=i*64+j;
    if(!world.collision.has(key))world.collision.set(key,[]);
    world.collision.get(key).push(obstacle);
   }
 }
 environment();world.terrain=terrainLod(T);world.vegetation=vegetation(T,scene,sunlight);caveMouth();
 pin=nearCrop=-1;selectedPin=0;forage=null;
 gates=world.passages.map(([x,z,destination],i)=>({x,z,destination,id:world.sites.length+4+i,name:lands[destination].name}));
 cairns=world.secrets.map(([x,,z],i)=>({x,z,id:world.sites.length+4+gates.length+i,key:(saved.city&&i<5?'city_':'w'+saved.id)+'abcdefghij'[i],
  get name(){return saved.city&&i<5?tr(cityPlaces[i]):discoveries.has(this.key)?notes.get(this.key)[2+saved.language]:i===5?tr(depthNames[saved.id]):tr('Stenen')+' · '+String(i+1).padStart(2,'0')}}));
 floatingFindings();
 if(saved.id===2)cairns.push({x:70,z:-54,id:world.sites.length+4+gates.length+cairns.length,ice:true,name:'Bevroren meer'});
 orchard=world.sites.map(([x,z,kind],id)=>({x,z,kind,id,y:floor(x,z),name:world.cropLabels[id],fruitKey:world.crops[id]}));
 world.trees=world.groups.filter(g=>g.kind==='tree').flatMap(g=>g.instances).filter(([a,,b])=>inside(a,b));
 // Schedule the map for every arrival and cancel the previous island's
 // idle work before it can continue painting from stale samples.
 quality.reset();prepareTerrain();
 for(const g of world.groups)meshData(g);
 wildlife=residents({models,T,scene,saved,world,floor,learn,visitorModels,robinTarget,software});
 if(!parts){
  parts={};
  for(const g of generateFoxes().groups)parts[g.name]=meshData(g);
 }
 world.groups=null;
 actor=new T.Group();scene.add(actor);body=null;
 glow=new T.PointLight(0xff5d13,1.1,2.3);glow.position.set(0,.32,1.23);
 applyFox(max(0,selected()));
 x=yaw=lift=vy=vx=vz=step=age=trace=act=until=0;z=13;pitch=.09;face=-.95;distance=5.24;action=closest=goal=-1;
 // Even a stationary branch uses the facing vector. Initialise it before
 // the first upload, otherwise the cached instance transforms contain NaN.
 updateFruit();
 save();
 $('name').textContent=tr(area.name);$('hour').textContent=tr(area.time.toUpperCase());
 keys.clear();audio('music'+id,.33);
 shelf.arrived(destination);
}
// The same actor is posed for the portrait, exploration and the automatic tour.
let choosing=false,preview=0,spin=0,menuAge=0,showDemo=false,auto=null,canResume=false,returnJournal=false;
let parts,glow,prefRow=0,running=false;
const motion=foxMotion();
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
 motion.bind(T,actor,spec,feet,glow,restVisitors);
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
 $('moveKeys').textContent=padActive?'LS':saved.wasd?'WASD':'←↑↓→';
 $('howTo').textContent=[saved.wasd?'Beweeg met WASD en draai met ← →.':'Beweeg met de pijltjes of WASD.','Kijk rond met de muis of J en L. Zoom met het scrollwiel.',saved.toggleRun?'Druk op Shift om te wisselen tussen stappen en rennen.':'Houd Shift ingedrukt om te rennen.','Spring met spatie. Ruik met F en onderzoek met E.'].map(tr).join(' ');
}
function refreshMenu(){
 $('toggleState').textContent=tr(showDemo?'Aan':'Uit');
 $('demoToggle').setAttribute('aria-pressed',String(showDemo));
 $('play').innerHTML='▶　 '+tr(showDemo?'Demo starten':canResume?'Verder spelen':'Spelen')+'<span>'+(padActive?'A':tr('Enter')+' ↵')+'</span>'
}
function den(resume=true){
 halt();stand();if(caves.active){caves.close();outside(null)}
 resetPaws();
 if(fieldBook.open)fieldBook.close();
 if(auto)restoreTour();running=false;
 canResume=resume;returnJournal=$('menu').open;
 if(returnJournal)$('menu').close();
 keys.clear();photo=false;choosing=true;showDemo=false;
 $('hud').hidden=true;$('start').hidden=false;$('utilities').hidden=false;
 select(max(0,selected()));refreshMenu()
}
function leave(confirm){
 choosing=false;$('start').hidden=true;$('hud').hidden=false;keys.clear();
 if(confirm){saved.fox=foxes[preview].id;if(!showDemo)learn(saved.fox);save()}
 applyFox(max(0,selected()));cam.fov=54;cam.clearViewOffset();cam.updateProjectionMatrix();
 if(confirm&&showDemo){
  auto={home:saved.id,city:saved.city,pose:{x,z,face,yaw,distance,pitch,pin},bits:saved.bits,visits:0};
  $('hud').hidden=true;$('demoHud').hidden=false;startTour()
 }else if(!confirm&&returnJournal)menu()
}
function portrait(dt){
 pickingCamera=null;orchardView.value.set(0,0,0);
 menuAge+=dt;
 let t=menuAge,scale=foxes[preview].scale;
 actor.position.set(0,floor(0,13),13);actor.rotation.y=2.18+.19*sin(t*.61)+spin;
 motion.portrait(dt,t);
 const focus=actor.position.clone();focus.y+=(foxes[preview].id==='fennec'?.87:.74)*scale;
 const vertical=touch.enabled&&innerWidth<=600&&innerHeight>innerWidth;
 cam.fov=vertical?54:43;cam.setViewOffset(innerWidth,innerHeight,vertical?0:-innerWidth*.174,vertical?innerHeight*.19:0,innerWidth,innerHeight);
 const framingDistance=vertical?max(6.6,3.72/cam.aspect):3.83;
 cam.position.copy(focus).add(vec(0,.35,framingDistance*(.36+.64*scale)));cam.lookAt(focus);sky.position.copy(cam.position);
 swish.value=t;scent.visible=false;clouds.visible=false;followSun(0,13);
 canvas.render(scene,cam);
}
function startTour(){
 pin=nearCrop=-1;forage=null;
 Object.assign(auto,{stop:0,way:0,wait:1.6,time:0,leg:0});
 x=0;z=13;vx=vz=lift=vy=act=trace=until=yaw=0;face=-.95;distance=5.1;pitch=.12;
 $('demoLabel').textContent='●   '+tr('DEMO')+'   ·   '+tr(area.name);
}
function restoreTour(){
 const {home,pose}=auto;
 if(saved.id!==home||saved.city!==auto.city)load(auto.city?cityId:home);
 auto=null;canvas.domElement.style.opacity='1';$('demoHud').hidden=true;
 ({x,z,face,yaw,distance,pitch,pin}=pose);
 vx=vz=vy=lift=act=trace=until=0;closest=goal=action=-1
}
function tour(dt){
 const a=auto;
 a.time+=dt;
 if(a.wait>0){
  a.wait-=dt;vx=vz=0;yaw+=(a.stop===0?.08:-.22)*dt;distance+=(4.19-distance)*dt;
  if(a.wait<=0){
   if(a.stop===5){a.visits++;load((saved.id+1)%lands.length);startTour();return}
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
const labels=['Bewegen','Shift om te rennen','Cameragevoeligheid','Volledig scherm','3D-resolutie','Geluid','Muziek','Omgevingsgeluid','Meditatiestem','Weer','Taal'];
function settings(){
 const values=[saved.wasd?'WASD':'Pijltjes',saved.toggleRun?'Wisselen':'Ingedrukt houden',saved.sensitivity+' / 10',document.fullscreenElement?'Aan':'Uit',['67%','83%',tr('Automatisch')+' · '+round(quality.scale(2)*100)+'%','100%'][saved.quality],saved.muted?'Uit':'Aan',saved.music*10+'%',saved.ambient*10+'%',saved.guide*10+'%',['Nederlands','English','Français'][saved.language]];
 values.splice(9,0,forecastName());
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
 if(i===1){saved.toggleRun=!saved.toggleRun;running=padToggle=false}
 if(i===2)saved.sensitivity=clamp(saved.sensitivity+d,1,10);
 if(i===3)full();
 if(i===4){saved.quality=(saved.quality+4+d)%4;resize()}
 if(i===5)saved.muted=!saved.muted;
 if(i===6)saved.music=clamp(saved.music+d,0,10);
 if(i===7)saved.ambient=clamp(saved.ambient+d,0,10);
 if(i===8)saved.guide=clamp(saved.guide+d,0,10);
 if(i===9){const count=saved.city?5:4;forecast=(forecast+d+count)%count}
 if(i===10){
  saved.language=(saved.language+3+d)%3;refreshLanguage();
  if(!choosing&&!$('menu').open)draw()
 }
 for(const [key,a] of Object.entries(sounds)){a.muted=saved.muted;a.volume=soundVolume(key,a.baseLevel)}
 save();controls();settings()
}
function toggleSettings(){
 halt();
 if($('settings').open)$('settings').close();else{settings();$('settings').showModal()}
}
const about=$('about');
const release=tag.replace(/^v/,'').match(/^(.+?)\.(\d{8}-\d{4})$/);
$('aboutVersion').textContent=tag;
$('aboutBuild').textContent=release?.[2]||'—';
function toggleAbout(){
 halt();
 if(about.open){about.close();return}
 // Keep the underlying settings or atlas dialog open so the browser restores focus.
 const times=samples.slice(0,Math.min(samples.length,sampleCount)).sort();
 const fps=times.length>4?Math.round(1000*times.length/times.reduce((s,n)=>s+n,0))+' fps · p95 '+Math.round(times[Math.ceil(times.length*.95)-1])+' ms · ':'';
 $('frameInfo').textContent=fps+canvas.domElement.width+' × '+canvas.domElement.height+' · '+(software?tr('Softwareweergave'):adapter||'WebGL 2');
 $('softwareHint').hidden=!software;
 about.showModal();about.scrollTop=0
}
$('startAbout').onclick=$('settingsAbout').onclick=$('aboutBack').onclick=toggleAbout;
about.oncancel=e=>{e.preventDefault();toggleAbout()};
function overlay(key){
 if(key==='KeyI'||(key==='Escape'&&about.open)){toggleAbout();return true}
 if(about.open)return true;
 if(key==='KeyO'||key==='F1'){toggleSettings();return true}
 if(key==='KeyG'){
  if($('menu').open&&!$('settings').open&&!fieldBook.open)fastTravel(selectedPin);
  else full();
  return true
 }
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
 if(!auto&&!photo&&(fieldBook.open||key==='KeyH')){
  if(key==='KeyM')$('fromField').onclick();
  else if(key==='KeyH'||key==='Escape')toggleField();
  else if(key==='ArrowLeft'||key==='ArrowUp')browse(-1);
  else if(key==='ArrowRight'||key==='ArrowDown')browse(1);
  return true
 }
 if(key==='KeyV'||(auto&&['Escape','KeyM'].includes(key))){den();return true}
 if(auto)return true;
 if(saved.toggleRun&&key.startsWith('Shift')&&!photo&&!$('menu').open)running=!running;
 return false
}
$('play').onclick=()=>leave(true);$('demoToggle').onclick=()=>command('KeyD');
$('callFox').onclick=()=>command('KeyT');
$('sitKey').onclick=()=>command('KeyX');
$('stopDemo').onclick=$('changeFox').onclick=()=>den();$('gear').onclick=$('back').onclick=$('menuGear').onclick=toggleSettings;
$('goStart').onclick=()=>command('KeyV');$('full').onclick=full;$('settings').oncancel=e=>e.preventDefault();
addEventListener('fullscreenchange',()=>{if($('settings').open)settings()});
function robinTarget(){
 return cairns.filter(p=>p.key&&!p.water&&!discoveries.has(p.key)).sort((a,b)=>distanceTo(a)-distanceTo(b))[0];
}
function command(key){
 if(travelling)return;
 if(!modal()&&rest.active){
  if(rest.handle(key))return;
  if(key==='KeyX'||key==='Escape'){stand();return}
  if(!['KeyO','KeyI','KeyB','F1','KeyV'].includes(key))return;
 }
 if(caves.paused){caves.command(key);return}
 if(overlay(key))return;
 if(caves.active&&!photo){
  if(key==='KeyT'&&act<=0)paws.call(saved.fox);
  if(['KeyE','KeyM','Escape'].includes(key))halt();
  if(caves.command(key))return;
 }
 if(key==='KeyM'||key==='Escape'){
  halt();
  if(photo){photo=false;$('hud').hidden=$('utilities').hidden=false;return}
  if($('menu').open)$('menu').close();else menu();
  return
 }
 if($('menu').open){
  if(!padActive&&(key==='Enter'||key==='Space')&&document.activeElement?.parentElement===$('worlds')){document.activeElement.click();return}
  if(/^Digit[1-9]$/.test(key)&&destinations[Number(key.at(-1))-1])travel(Number(key.at(-1))-1);
  if(key==='KeyR')travel(locationId());
  if(key==='Enter'||key==='Space')track(selectedPin);
  if(key==='ArrowLeft'||key==='ArrowRight')changeTab((tabOf(selectedPin)+tabs.length+(key==='ArrowLeft'?-1:1))%tabs.length);
  if(key==='ArrowDown'||key==='ArrowUp'){
   const ids=listIds(tabOf(selectedPin)).filter(ready);
   if(ids.length)choose(ids[(ids.indexOf(selectedPin)+ids.length+(key==='ArrowDown'?1:-1))%ids.length],true);
  }
  return
 }
 if(key==='KeyP'){halt();photo=!photo;$('hud').hidden=$('utilities').hidden=photo;return}
 if(photo&&key==='Enter'){
  draw();
  let a=document.createElement('a');a.href=canvas.domElement.toDataURL();a.download='Ember-'+Date.now()+'.png';a.click();return
 }
 if(photo)return;
 if(key==='KeyR'&&!caves.active){forecast=(forecast+1)%(saved.city?5:4);say=forecastName();until=2;return}
 if(key==='KeyX'&&lift<=0&&act<=0){sit();return}
 if(key==='KeyE'&&nearEntrance()&&lift<=0&&act<=0){descend();return}
 if(key==='KeyE')touch.stopCruise();
 if(key==='KeyT'&&act<=0){
  paws.call(saved.fox);
  if(!caves.active&&lift===0){
   const guide=wildlife.guides?robinTarget():null;
   if(wildlife.call()){
    touch.stopCruise();
    if(guide){pin=goal=guide.id;trace=9;until=0}
   }
  }
 }
 if(key==='Space'&&!lift&&act<=0)vy=5.24;
 if(key==='KeyF'){
  goal=pin>=0?pin:[0,1,2,3,4].filter(i=>!done(i)).sort((a,b)=>dist(a)-dist(b))[0]??-1;
  if(goal<0){
   const next=robinTarget()??cairns.find(p=>p.water&&!discoveries.has(p.key));
   if(next)goal=pin=next.id;
  }
  until=0;trace=8;audio('bell0',.29,false);
  if(goal<0){say='Alle sporen gevonden. Reis verder met M.';until=4}
 }
 if(key==='KeyE')interact();
}
function interact(){
 if(act>0||lift>0)return;
 if(!auto&&(closest===0||closest<0&&nearCrop>=0)){
  const site=orchard[closest===0?0:nearCrop];
  let nearest=-1,cost=Infinity;
  for(let i=0;i<site.homes.length;i+=site.kind===2?1:2){
   const [u,,v]=site.homes[i],d=hypot(u-x,v-z);
   if(site.ripe[i]<=fruitClock&&d<cost){nearest=i;cost=d}
  }
  if(nearest<0){say='Laat de vruchten nog even groeien.';until=2;return}
  const tree=site.kind===2;
  act=tree?3.2:1.55;action=site.id?5:0;trace=until=0;
  face=atan2(x-site.x,z-site.z);
  if(!reduced&&pickingCamera?.site!==site)pickingCamera=harvestAngle(site,false);
  forage={site,first:nearest,last:nearest+(tree?0:1),duration:act,tree,start:distanceTo(site)};
  for(let i=forage.first;i<=forage.last;i++)site.ripe[i]=fruitClock+158+24*site.kind+18*sin(fruitClock*2);
  site.redraw=0;
  if(site.id){audio('bell1',.21,false);return}
 }else if(closest<0)return;
 else{
  action=closest;act=action===4?4:1.6;trace=0;
  face=atan2(x-world.points[action][0],z-world.points[action][2]);
  if(action===2){vy=6.1;if(!saved.id)learn('mouse')}
 }
 if(!auto){saved.bits|=1<<(saved.id*5+action);save()}audio('bell'+(action+1),.29,false);
 say=area.points[action][2]+'\n'+area.points[action][4];until=4.2;
}
const fruitPose=new T.Object3D();
function updateFruit(){
 // Update only patches with harvested fruit. Use the same playing clock across travel.
 if(forage&&act<=0)forage=null;
 for(const site of orchard){
  if(fruitClock<site.redraw)continue;
  const active=forage?.site===site,t=active?forage.duration-act:0;
  const sway=active&&forage.tree?.074*sin(15*t)*ramp(t,.38,.77)*(1-ramp(t,1.3,1.82)):0;
  if(site.plant){
   fruitPose.position.set(site.x,site.y,site.z);
   fruitPose.rotation.set(cos(face)*sway,0,-sin(face)*sway);
   fruitPose.scale.setScalar(1);fruitPose.updateMatrix();
   site.plant.setMatrixAt(0,fruitPose.matrix);site.plant.instanceMatrix.needsUpdate=true;
  }
  // Once a fruit has disappeared, its mesh needs no updates until regrowth begins.
  site.redraw=active?0:Infinity;
  for(let i=0;i<site.homes.length;i++){
   const [u,h,v,size,rot]=site.homes[i],deadline=site.ripe[i];
   const tilt=(h-site.y)*sway;
   fruitPose.position.set(u+tilt*sin(face),h,v+tilt*cos(face));
   let scale=ramp(fruitClock,deadline-19,deadline);
   if(scale<1)site.redraw=min(site.redraw,deadline-19);
   if(active&&i>=forage.first&&i<=forage.last){
    const time=t-(forage.tree?1.57:0);
    if(forage.tree){
     const fall=clamp((time+.28)/.72,0,1);
     const a=x-sin(face)*actor.scale.x,b=z-cos(face)*actor.scale.x;
     fruitPose.position.lerp(vec(a,floor(a,b)+.13,b),fall);
     fruitPose.position.y+=(h-floor(a,b)-.13)*fall*(1-fall)+.1*abs(sin(max(0,time-.44)*18))*(1-ramp(time,.44,.74));
    }
    const mouth=head.localToWorld(vec(0,-.045,-.46));
    fruitPose.position.lerp(mouth,ramp(time,forage.tree?.55:.29,.87));
    scale=1-ramp(time,.8,1.08);
   }
   fruitPose.rotation.set(0,rot,0);fruitPose.scale.setScalar(size*max(.0001,scale));
   fruitPose.updateMatrix();site.mesh.setMatrixAt(i,fruitPose.matrix);
  }
  site.mesh.instanceMatrix.needsUpdate=true;
 }
}
function changeWorld(id,arrive){
 if(travelling)return;
 halt();travelling=true;
 const menu=$('menu'),banner=$('journey');
 banner.textContent=tr('Reizen')+' · '+tr(destinations[id].name);
 banner.hidden=false;
 if(menu.open){menu.inert=true;menu.setAttribute('data-trip',banner.textContent);menu.setAttribute('aria-busy','true')}
 shelf.visit(id,data=>{
  if(menu.open){menu.inert=false;menu.setAttribute('aria-busy','false');menu.close()}
  load(id,data);
  arrive?.();
  travelling=false;banner.hidden=true;
  if(suspended)for(const a of Object.values(sounds))a.pause();
 });
}
function travel(id){changeWorld(id)}
function cross(gate){
 const source=saved.id;
 changeWorld(gate.destination,()=>{
  const exit=gates.find(g=>g.destination===source);
  const inset=1-5.5/hypot(exit.x,exit.z);
  x=exit.x*inset;z=exit.z*inset;face=yaw=atan2(exit.x,exit.z);
  say=area.name;until=2.3;audio('bell0',.26,false);
  $('veil').animate?.([{opacity:1},{opacity:0}],{duration:480,easing:'ease-out'});
 });
}
// Terrain is static in each world. Draw it once on opening, and keep the interactive
// pins as focusable HTML controls at the same north-up coordinates as on desktop.
const extent=400;
let preparation;
function prepareTerrain(){
 if(terrainId===locationId()){preparation=null;return}
 const task=preparation=paintTerrain();
 // No timers in headless tests. A user opening the map can finish the job
 // immediately. Never paint a previous island after a fast travel.
 if(!globalThis.requestIdleCallback)return;
 function advance(deadline){
  if(preparation!==task)return;
  const end=performance.now()+3;
  while(deadline.timeRemaining()>1&&performance.now()<end){
   if(task.next().done){preparation=null;return}
  }
  requestIdleCallback(advance);
 }
 requestIdleCallback(advance);
}
function drawTerrain(){
 if(terrainId===locationId())return;
 const task=preparation??paintTerrain();preparation=null;
 while(!task.next().done){}
}
function* paintTerrain(){
 const map=$('terrain'),ctx=map.getContext('2d'),n=map.width,unit=extent/n;
 const low=[[98,144,118],[160,121,81],[117,149,159],[113,162,115],[162,152,91]][saved.id];
 const high=[[186,173,108],[220,166,91],[220,235,221],[232,175,177],[244,206,139]][saved.id];
 const deep=saved.id===4?[16,100,116]:[23,72,98],shore=saved.id===4?[94,205,186]:[95,185,180],sand=[245,207,130];
 const image=ctx.createImageData(n,n),pix=image.data;
 const sample=world.surface.map(n,extent);
 // Evaluate the analytic shoreline only at the rim. A generous inner/outer
 // band around each angle bin leaves the exact boundary test at the edge.
 const bins=8192,edge=new Float32Array(bins);
 for(let i=0;i<bins;i++)edge[i]=boundary((i+.5)*(2*PI/bins)-PI,saved.id,saved.city);
 for(let j=0;j<n;j++){
  const v=(j-n/2)*unit,path=pathX(v,saved.id);
  for(let i=0;i<n;i++){
   const u=(i-n/2)*unit;
   const r=edge[min(bins-1,Math.floor((atan2(v,u)+PI)*bins/(2*PI)))],d=u*u+v*v;
   if(d>(r+1)**2||d>(r-1)**2&&!inside(u,v))continue;
   const h=sample(i,j),light=sample(i+1,j+1)-h,idx=(j*n+i)*4;
   const a=h<0?deep:low,b=h<0?shore:high,mix=h<0?exp(1.13*h):ramp(h,.6,4.7);
   const trail=abs(h)<.066?.64:h>=0?.72*(1-ramp(abs(u-path),.42,.84)):0;
   const iso=1-ramp(abs(h*1.28-round(h*1.28)),0,.092);
   const shade=.96+light*1.22+.055*sin(i*8.46+j*17.82)+.12*iso;
   for(let c=0;c<3;c++)pix[idx+c]=((a[c]+(b[c]-a[c])*mix)*(1-trail)+sand[c]*trail)*shade;
   if(onIce(u,v,saved.id))pix.set([148,235,255],idx);
   pix[idx+3]=255;
  }
  if(j%8===7)yield;
 }
 ctx.putImageData(image,0,0);
 ctx.save();ctx.translate(n/2,n/2);ctx.scale(1/unit,1/unit);
 ctx.beginPath();
 for(const [a,,b,s] of world.trees){
  ctx.moveTo(a,b-.74*s);ctx.lineTo(a+.56*s,b+.58*s);ctx.lineTo(a-.56*s,b+.58*s);ctx.closePath()
 }
 ctx.fillStyle=saved.id===3?'#ffc9d4db':'#10241f9b';ctx.fill();
 ctx.beginPath();
 for(let i=0;i<360;i++){
  const a=i*PI/180,r=boundary(a,saved.id,saved.city);
  if(i)ctx.lineTo(cos(a)*r,sin(a)*r);else ctx.moveTo(cos(a)*r,sin(a)*r);
 }
 ctx.closePath();
 for(let i=0;i<48;i++){
  const a=i*PI/24,dx=cos(a),dz=sin(a),r=boundary(a,saved.id,saved.city)+.68,end=r+(i%3?.64:1.28);
  ctx.moveTo(dx*r,dz*r);ctx.lineTo(dx*end,dz*end);
 }
 ctx.strokeStyle='#ffde9a9c';ctx.lineWidth=.21;ctx.stroke();ctx.restore();
 terrainId=locationId();
}
const mapStyle=(node,a,b)=>{node.style.left=(50+a*100/extent)+'%';node.style.top=(50+b*100/extent)+'%'};
const listIds=tab=>tab===3?cairns.map(p=>p.id):tab===2?gates.map(g=>g.id):tab===1?
 orchard.slice(1).sort((a,b)=>distanceTo(a)-distanceTo(b)).map(site=>site.id+4):world.points.map((_,i)=>i);
const pins=new Map(),rows=new Map();
const meters=id=>Math.ceil(distanceTo(point(id)))+' m';
function highlight(id){
 const p=point(id),memory=id<5,ripe=ready(id);
 for(const collection of [pins,rows])for(const [key,button] of collection){
  button.className=button.base+(key===pin?' pinned':'')+(key===id?' highlight':'');
 }
 const route=$('routeLine');
 mapStyle(route,x,z);route.style.width=(distanceTo(p)*100/extent)+'%';
 route.style.transform='rotate('+atan2(p.z-z,p.x-x)+'rad)';
 $('noteTitle').textContent=memory?tr(area.points[id][3]):labelOf(id);
 $('noteBody').textContent=memory?tr(done(id)?area.points[id][4]:'Je schrijft hier iets na je eerste bezoek.'):
  p.ice?tr('Volg het spoor naar het ijs in het noordoosten.'):
  tabOf(id)===3?(discoveries.has(p.key)?notes.get(p.key)[5+saved.language]:tr(p.water?'Kijk aan het water naar wat er voorbijdrijft.':'Zoek een stapel stenen.')):
  tabOf(id)===2?tr('Loop de grot in om verder te reizen.'):meters(id)+'   ·   '+tr(ripe?'Fruit':'Nog niet rijp');
 $('follow').textContent=tr(id===pin?'Stop met volgen':ripe?'Volgen':'Nog niet rijp')+'   ·   '+meters(id);
 $('follow').disabled=!ripe&&pin!==id;
 $('fastTravel').disabled=!ripe;
}
function choose(id,focus=false,preventScroll=false){
 selectedPin=id;
 const tab=tabOf(id);
 if(saved.city)for(const [k,b] of pins){
  if(k<5)b.hidden=tab!==0;
  else if(cityStop(k))b.hidden=tab===0;
 }
 if(!rows.has(id)){
  rows.clear();
  tabs.forEach((name,i)=>$(name).setAttribute('aria-pressed',String(i===tab)));
  $('entries').replaceChildren(...listIds(tab).map(k=>{
   const b=mapButton(k);
   b.base='';
   const symbol=document.createElement('strong'),label=document.createElement('span'),gem=document.createElement('em');
   const stop=cityStop(k);
   if(stop)symbol.textContent=stop;
   else if(tab===3)symbol.textContent=point(k).ice?'❄':discoveries.has(point(k).key)?"◆":"◇";else if(tab)symbol.className=tab===2?'arch':'berry';else symbol.textContent=k+1;
   label.textContent=meters(k);gem.textContent=tab?'':done(k)?'◆':'◇';
   if(stop)gem.textContent=discoveries.has(point(k).key)?'◆':'◇';
   b.append(symbol,tr(ready(k)?point(k).name:'Nog niet rijp'),label,gem);
   rows.set(k,b);
   if(stop&&touch.enabled){
    const pair=document.createElement('div'),jump=document.createElement('button');
    pair.className='city-row';jump.id='travel-stop-'+stop;
    jump.textContent='↗';jump.setAttribute('aria-label',tr('Snelreizen')+' · '+labelOf(k));
    jump.onclick=()=>fastTravel(k);pair.append(b,jump);return pair;
   }
   return b
  }));
 }
 highlight(id);
 if(focus)rows.get(id).focus({preventScroll});
}
function cityStop(id){
 const n=id-cairns[0].id;
 return saved.city&&n>=0&&n<5?n+1:0;
}
function changeTab(tab){
 const ids=listIds(tab);
 choose(ids.find(ready)??ids[0],true)
}
function mapButton(id){
 const button=document.createElement('button');
 button.disabled=!ready(id)&&pin!==id;
 button.title=(button.disabled?tr('Nog niet rijp'):labelOf(id))+' · '+meters(id);
 button.setAttribute('aria-label',button.title+(id<5&&done(id)?' · '+tr('Gevonden'):''));
 button.setAttribute('aria-pressed',String(pin===id));
 button.onclick=()=>track(id);
 button.onmouseenter=()=>highlight(id);button.onmouseleave=()=>highlight(selectedPin);
 button.onfocus=()=>{if(rows.get(id)===button)selectedPin=id;highlight(id)};
 button.onblur=()=>highlight(selectedPin);
 return button;
}
function track(id){
 if(!ready(id)&&id!==pin)return;
 pin=pin===id?-1:id;
 trace=until=0;goal=-1;
 if(pin>=0&&tabOf(pin)===3){trace=9;goal=pin}
 if(pin>=0)audio('bell0',.29,false);
 keys.clear();$('menu').close()
}
// Present the harvest from the open side. This changes neither the fox's
// facing nor the basis for walking. Sample both sides only at the start of
// the shot, never while the player is steering the camera.
function harvestAngle(site,arrival){
 const tree=site.kind===2;
 let best=-Infinity,angle=0;
 for(const turn of [1.18,-1.18,.86,-.86,1.52,-1.52]){
  const a=face+turn,r=(tree?6.25:3.85)*max(1,.79/cam.aspect);
  const u=(x+site.x)*.5+r*sin(a),v=(z+site.z)*.5+r*cos(a);
  let score=-.4*abs(abs(turn)-1.3)-.12*abs(wrap(a-yaw))-max(0,floor(u,v)-site.y-.4);
  for(const other of orchard){
   if(other===site)continue;
   const d=(u-other.x)**2+(v-other.z)**2;
   if(d<9)score-=(9-d)*(other.kind===2?2:.4);
  }
  if(score>best){best=score;angle=a}
 }
 // The arrival is a cut under the travel veil. Match the compass and
 // camera-relative controls to it. An ordinary pick keeps the user's yaw.
 if(arrival)yaw=angle;
 return {site,arrival,angle,yaw,pitch,distance,weight:arrival?1:0};
}
function fastTravel(id){
 if(!ready(id))return;
 const p=point(id),tab=tabOf(id),gate=tab===2;
 // Approach gates from inland. Leave a few steps before a discovery or
 // crossing so the journey never chooses the next action on the fox's behalf.
 const lookout=saved.city&&p.key==='city_d';
 const initial=lookout?.88:gate?atan2(-p.z,-p.x):atan2(z-p.z,x-p.x);
 const base=gate?4.8:tab===3?3.45:id===4?3.05:2.06;
 for(let ring=0;ring<19;ring++)for(let n=0;n<32;n++){
  const a=initial+(n%2?1:-1)*Math.ceil(n/2)*PI/16,r=base+ring*.45;
  const u=p.x+r*cos(a),v=p.z+r*sin(a);
  if(!inside(u,v)||floor(u,v)<.09||gates.some(g=>hypot(g.x-u,g.z-v)<3.15))continue;
  if(world.obstacles.some(([a,b,size])=>hypot(u-a,v-b)<size+.53))continue;
  if(orchard.some(s=>hypot(u-s.x,v-s.z)<(s.kind===2?1.12:1.55)*actor.scale.x))continue;
  if(forage&&!forage.eaten){
   forage.site.ripe.fill(fruitClock,forage.first,forage.last+1);
   forage.site.redraw=0;
  }
  forage=null;resetPaws();keys.clear();running=false;
  x=u;z=v;face=yaw=lookout?.34:atan2(x-p.x,z-p.z);pitch=lookout?-.075:.12;
  pickingCamera=id===0||tab===1?harvestAngle(id===0?orchard[0]:p,true):null;
  vx=vz=vy=lift=step=act=until=trace=0;
  action=closest=nearCrop=pin=goal=-1;
  $('menu').close();audio('bell0',.26,false);
  $('veil').animate?.([{opacity:1},{opacity:0}],{duration:480,easing:'ease-out'});
  return;
 }
}
function destinationKeys(){
 const nav=$('worlds'),at=locationId(),n=destinations.length;
 nav.setAttribute('data-pad',String(padActive));
 for(let i=0;i<nav.children.length;i++){
  const badge=nav.children[i].children[0];
  const bumper=i===(at+n-1)%n?'LB':i===(at+1)%n?'RB':'';
  badge.textContent=padActive?bumper:String(i+1);
  if(padActive&&bumper)badge.setAttribute('data-bumper',bumper);
  else badge.removeAttribute?.('data-bumper');
 }
}
function menu(){
 halt();
 const isOpen=$('menu').open;
 keys.clear();if(!isOpen)$('menu').showModal();
 $('song').textContent='♫ '+tr(area.track);
 $('mapName').textContent=tr(area.name);
 const found=[...'abcde'].filter(c=>discoveries.has('city_'+c)).length;
 $('total').textContent=saved.city?tr('Stadsontdekkingen')+' · '+found+'/5':lands.reduce((a,_,i)=>a+score(i),0)+' / '+lands.length*5;
 $('cairnTab').textContent=tr(saved.city?'Stadsontdekkingen':'Stenen');
 $('worlds').setAttribute('aria-label',tr('Reizen'));
 $('worlds').replaceChildren(...destinations.map((land,i)=>{
  const b=document.createElement('button'),key=document.createElement('kbd'),name=document.createElement('span'),count=document.createElement('span');
  const n=i===cityId?found:score(i);
  name.textContent=tr(land.name);count.textContent=(i===cityId?'':'◆ ')+n+'/5';
  b.id='destination'+(i+1);b.setAttribute('aria-keyshortcuts',String(i+1));
  if(i===cityId){b.setAttribute('data-city','true');b.setAttribute('aria-label',name.textContent+' · '+tr('Stadsontdekkingen')+' '+n+'/5')}
  b.append(key,name,count);
  if(i===locationId()){b.className='active';b.setAttribute('aria-current','location')}
  b.onpointerenter=b.onfocus=()=>shelf.anticipate(i);
  b.onclick=()=>travel(i);return b
 }));
 destinationKeys();
 $('volume').textContent=tr(saved.muted?'Geluid aan':'Geluid uit');
 $('you').title=tr('Vos');
 drawTerrain();
 const cardinal=compass();
 ['north','east','south','west'].forEach((label,i)=>$(label).textContent=cardinal[i*2]);
 mapStyle($('you'),x,z);$('you').style.transform='translate(-50%,-50%) rotate('+(-face)+'rad)';
 pins.clear();rows.clear();
 $('mapPins').replaceChildren(...[...listIds(0),...listIds(1),...listIds(2),...listIds(3)].map(id=>{
  const button=mapButton(id),p=point(id);
  if(id<5)button.textContent=id+1;
  if(tabOf(id)===3)button.textContent=cityStop(id)||(p.ice?'❄':p.water?'≈':discoveries.has(p.key)?'◆':'◇');
  button.base=tabOf(id)===3?'cairn':tabOf(id)===2?'gate':id>=5?'fruit':done(id)?'found':'';
  mapStyle(button,p.x,p.z);pins.set(id,button);return button
 }));
 choose(isOpen?selectedPin:pin>=0?pin:saved.city?cairns[0].id:0,!isOpen,true);
 if(!isOpen)$('menu').scrollTop=0;
}
tabs.forEach((name,i)=>$(name).onclick=()=>changeTab(i));
$('follow').onclick=()=>track(selectedPin);
$('fastTravel').onclick=()=>fastTravel(selectedPin);
$('restart').onclick=()=>travel(locationId());
$('volume').onclick=()=>{saved.muted=!saved.muted;save();$('volume').textContent=tr(saved.muted?'Geluid aan':'Geluid uit');for(const a of Object.values(sounds))a.muted=saved.muted};
$('pause').onclick=$('book').onclick=()=>command('KeyM');$('close').onclick=()=>$('menu').close();
$('menu').oncancel=e=>e.preventDefault();
addEventListener('keydown',e=>{
 if(e.metaKey||e.ctrlKey)return;
 if(fieldBook.open&&!$('settings').open&&['Enter','Space'].includes(e.code))return;
 if(about.open&&e.code!=='Escape'&&e.code!=='KeyI')return;
 if((e.target===$('startAbout')||e.target===$('settingsAbout'))&&['Enter','Space'].includes(e.code))return;
 // Keep the dialog's native Tab, Space and Enter behavior on buttons and disclosure controls.
 if($('menu').open&&!$('settings').open&&['Enter','Space'].includes(e.code)&&e.target.matches('button,summary'))return;
 if(['Escape','ArrowUp','ArrowDown','ArrowLeft','ArrowRight','Space','F1'].includes(e.code)||e.code==='Enter'&&(choosing||$('settings').open))e.preventDefault();
 const letter=e.key.toLowerCase();
 const key=letter==='m'?'KeyM':rest.active&&letter==='z'?'KeyZ':e.code;
 if(!modal()&&!caves.paused&&!rest.info&&!choosing)keys.add(key);
 if(!e.repeat)command(key)
});
addEventListener('keyup',e=>keys.delete(e.code));
canvas.domElement.onwheel=e=>{if(choosing||auto)return;distance=clamp(distance+e.deltaY*.008,photo?1.7:2.6,10)};
const held=(...codes)=>Number(codes.some(c=>keys.has(c)));
let padX=0,padY=0,padRun=false,padToggle=false,padActive=false;
let currentPad=null,padFrame=0,panelScene='',panelId='',panelActive=false,panelLanguage=-1;
const padSlots=new Map(),padPanel=$('padPanel'),padStatus=$('padStatus'),padHints=$('padHints');
function padScene(){
 return about.open?'about':$('settings').open?'settings':fieldBook.open?'field':$('menu').open?'menu':
  choosing?'start':auto?'demo':photo?'photo':caves.paused?'caveMap':rest.info?'info':
  rest.guided?'breath':rest.active?'rest':caves.active?'cave':'play';
}
const padHelp={
 start:[['↔','Vos'],['A','Spelen'],['Y','Demomodus'],['View','Over Ember'],['Menu','Instellingen']],
 settings:[['↑↓','Kiezen'],['←→','Wijzigen'],['View','Over Ember'],['B','Terug']],
 about:[['RS','Bladeren'],['B','Terug']],
 demo:[['B','Demo stoppen']],
 play:[['RS','Rondkijken'],['X','Onderzoeken'],['→','Veldgids'],['Menu','Instellingen']],
 cave:[['X','Onderzoeken'],['B','Roepen'],['RB','Ruiken'],['View','Kaart']],
 caveMap:[['↑↓','Kiezen'],['A','Volgen'],['R3','Snelreizen'],['X','Naar buiten'],['B','Terug']],
 menu:[['LB / RB','Reizen'],['↑↓','Kiezen'],['A','Volgen'],['Y','Veldgids'],['B','Terug']],
 field:[['LB / RB','Bladeren'],['View','Kaart'],['B','Terug']],
 rest:[['RB','Samen ademen'],['Y','Opstaan']],
 breath:[['A','Pauze'],['LB','Ademritme'],['L3','Duur'],['R3','Uitleg'],['RB','Stoppen']],
 info:[['RS','Bladeren'],['B','Terug']],
 photo:[['RS','Rondkijken'],['↑↓','Zoomen'],['A','Foto bewaren'],['B','Terug']]
};
function showPad(){
 const screen=currentPad?padScene():'',id=currentPad?.id??'';
 if(screen===panelScene&&id===panelId&&panelActive===padActive&&panelLanguage===saved.language)return;
 panelScene=screen;panelId=id;panelActive=padActive;panelLanguage=saved.language;
 padStatus.setAttribute('data-connected',String(!!currentPad));
 padStatus.setAttribute('data-active',String(padActive));
 padPanel.hidden=!currentPad;padHints.hidden=!padActive;
 if(!currentPad){padStatus.textContent='';return}
 const host=['menu','field','settings','about'].includes(screen)?$(screen):document.body;
 if(padPanel.parentElement!==host)host.prepend?.(padPanel);
 padPanel.setAttribute('data-screen',screen);
 const name=tr(/xbox|045e/i.test(id)?'Xbox-controller verbonden':'Controller verbonden');
 if(padStatus.textContent!==name)padStatus.textContent=name;
 if(padActive)padHints.replaceChildren(...padHelp[screen].map(([key,label])=>{
  const badge=document.createElement('kbd'),hint=document.createElement('span');
  badge.setAttribute('data-pad-key',key);badge.textContent=key;
  hint.append(badge,tr(label));return hint
 }));
}
function updatePadLabels(){
 if(noteTimer>0)showLatest();
 if($('menu').open)destinationKeys();
 for(const [id,key,pad] of [['demoToggle','D','Y'],['startAbout','I','View'],['stopDemo','Esc','B'],
   ['goStart','V','Y'],['settingsAbout','I','View'],['aboutBack','Esc','B'],
   ['runKey','Shift','RT'],['jumpKey','Spatie','A'],['scentKey','F','RB'],
   ['sitKey','X','Y'],['callFox','T','B'],['changeFox','V','←'],['book','M','View'],
   ['stand','X','Y'],['cycleRest','Z','↕'],['breathe','F','RB'],['more','H','R3'],
   ['fromField','M','View'],['readField','H','Y'],['fastTravel','G','R3'],['trackKey','Enter','A'],
   ['restart','R','X'],['menuGear','O','Menu']]){
  const badge=$(id).querySelector?.('kbd');
  if(badge){
   badge.textContent=padActive?pad:tr(key);
   if(padActive)badge.setAttribute('data-pad-key',pad);else badge.removeAttribute('data-pad-key');
  }
 }
 $('rotateLabel').textContent=padActive?'RS · '+tr('Draaien'):tr('Sleep om te draaien');
 controls();if(choosing)refreshMenu();
 showPad();
}
function usePad(active){
 if(padActive===active)return;
 padActive=active;document.body.classList?.toggle('pad',active);
 if(!active)padToggle=false;
 if(caves.active)caves.command('');
 updatePadLabels();
}
addEventListener('keydown',()=>usePad(false),true);
addEventListener('pointerdown',()=>usePad(false),true);
addEventListener('pointermove',e=>{if(padActive&&e.pointerType==='mouse'&&(e.movementX||e.movementY))usePad(false)});
addEventListener('wheel',()=>usePad(false),{passive:true});
const rest=createRest({patterns,$,tr,saved,command,discoveries});
rest.weather=weather;
const renderBreath=breathScreen(T,canvas,reduced);
const caves=createCaves({T,cam,canvas,lands,learn,tr,audio,notes,language:()=>saved.language,
 controls:()=>padActive?'pad':touch.enabled?'touch':'keyboard',
 has:key=>discoveries.has(key),leave:outside,command,orient:angle=>{yaw=angle;pitch=.12}});
function modal(){return travelling||fieldBook.open||about.open||$('settings').open||$('menu').open}
const touch=touchInput({$,surface:canvas.domElement,tr,command,
 playing:()=>!choosing&&!auto&&!photo&&!rest.active&&!caves.paused&&!modal(),
 look(dx,dy,finger){
  if(auto||modal()||caves.paused||rest.info)return;
  if(choosing){spin+=dx*.008;return}
  const scale=(finger?.002:.001)*saved.sensitivity;
  yaw-=dx*scale;pitch=clamp(pitch+dy*scale*.8,-.21,1.15);
  if(rest.active)framing.manual=true;
 }});
let entrance,framing,side=Math.random()<.5?1:-1;
function halt(){
 keys.clear();vx=vz=padX=padY=0;padToggle=padRun=running=false;
 touch.reset();rest.stopVoice();
}
let suspended=false;
function suspend(){
 street.stop();
 suspended=true;save();
 for(const state of padSlots.values())state.waitNeutral=true;
 halt();for(const a of Object.values(sounds))a.pause();
 if(rest.guided){rest.paused=true;rest.labels()}
}
addEventListener('blur',suspend);addEventListener('pagehide',suspend);
function resume(){if(!document.hidden&&document.hasFocus?.()!==false){if(suspended)shelf.resume();suspended=false}}
for(const event of ['focus','pageshow','pointerdown','keydown'])addEventListener(event,resume);
addEventListener('visibilitychange',()=>document.hidden?suspend():resume());
function nearEntrance(){return !caves.active&&distanceTo(cairns[5])<4.2}
function descend(){
 halt();resetPaws();learn(cairns[5].key);
 entrance={x,z,face,yaw,distance,pitch};
 trace=until=0;pin=goal=closest=nearCrop=-1;forage=null;
 caves.enter(saved.id,actor);rest.underground=true;document.body.classList?.add('underground');
 $('veil').style.opacity=0;
 for(const a of Object.values(sounds))if(a.loop)a.pause();
}
function outside(id){
 halt();stand();rest.underground=false;document.body.classList?.remove('underground');
 if(id!=null){changeWorld(id);return}
 ({x,z,face,yaw,distance,pitch}=entrance);lift=vy=0;
}
function sit(){
 halt();trace=until=0;forage=null;side=-side;
 framing={yaw,pitch,distance,angle:side*(.47+Math.random()*.65),wide:4.7+Math.random()*1.7,manual:false};
 rest.underground=caves.active;rest.sit(true);
}
function stand(){
 if(!rest.active)return;
 rest.sit(false);({yaw,pitch,distance}=framing);
 cam.fov=54;cam.clearViewOffset();cam.updateProjectionMatrix();
}
function frameRest(dt){
 rest.step(dt);
 if(rest.perched&&rest.visitor&&!caves.active)learn(rest.visitor);
 if(rest.info||rest.paused)return;
 const t=rest.elapsed,f=1-exp(-dt*(reduced?5:1.55)),sway=reduced?0:sin(t*.19+framing.angle);
 const high=rest.mode===5,close=rest.guided||rest.perched||rest.mode===4;
 if(!framing.manual){
  yaw+=wrap(face+PI+framing.angle+.24*sway-yaw)*f;
  pitch+=((high?.7:rest.mode===2?.35:.15)+.09*sway-pitch)*f;
  const narrow=innerWidth<=600&&innerHeight>innerWidth;
  distance+=((close?(caves.active?5.3:narrow?5.15:4.15):framing.wide+(high?2.8:0))+.5*sway-distance)*f;
 }
 cam.fov+=((rest.guided?50-(reduced?0:3.8*rest.wave):54)-cam.fov)*f;
 const narrow=innerWidth<=600&&innerHeight>innerWidth;
 const blend=ramp(t,0,1.6);
 cam.setViewOffset(innerWidth,innerHeight,!narrow&&rest.guided?innerWidth*.13*blend:0,
   innerHeight*(narrow&&rest.guided?-.055:.065)*blend,innerWidth,innerHeight);
}
// Standard Gamepad indices. Each screen owns its face buttons, so a press
// that opens a menu never acts on the newly opened screen in the same frame.
const padActions={
 start:['Enter','Escape',null,'KeyD','ArrowLeft','ArrowRight',null,null,'KeyI','KeyO'],
 settings:['Enter','Escape',null,'KeyV',null,null,null,null,'KeyI','Escape'],
 about:['Escape','Escape',null,null,null,null,null,null,'Escape','Escape'],
 field:['ArrowRight','Escape',null,'Escape','ArrowLeft','ArrowRight',null,null,'KeyM','KeyO'],
 menu:['Enter','Escape','KeyR','KeyH',null,null,null,null,'KeyM','KeyO',null,'KeyG'],
 caveMap:['Enter','Escape','KeyR',null,null,null,null,null,'KeyM',null,null,'KeyG'],
 demo:[null,'Escape',null,null,null,null,null,null,'KeyM','KeyO'],
 photo:['Enter','Escape',null,null,null,null,null,null,'Escape','KeyO',null,'KeyP'],
 info:['Enter','Escape',null,null,null,null,null,null,null,null,null,'KeyH'],
 rest:[null,'Escape',null,'KeyX',null,'KeyF',null,null,null,'KeyO'],
 breath:['Space','Escape',null,'KeyX','KeyE','KeyF',null,null,null,'KeyO','KeyC','KeyH'],
 play:['Space','KeyT','KeyE','KeyX',null,'KeyF',null,null,'KeyM','KeyO',null,'KeyP']
};
const padArrows=['ArrowUp','ArrowDown','ArrowLeft','ArrowRight'];
function actionFor(screen,i){
 if(i>=12){
  if(screen==='rest'||screen==='breath')return i<14?'KeyZ':null;
  if(screen==='play'||screen==='cave')return i===14?'KeyV':i===15?'KeyH':null;
  return padArrows[i-12];
 }
 if(screen==='menu'&&(i===4||i===5)){
  const n=destinations.length;
  return 'Digit'+(1+(locationId()+n+(i===4?-1:1))%n);
 }
 return (padActions[screen]??padActions.play)[i];
}
function releasePad(){
 padX=padY=0;padRun=padToggle=false;
}
function choosePad(slot){
 if(currentPad===slot)return;
 currentPad=slot;releasePad();usePad(false);
}
function padAxis(pad,i){
 const n=pad.axes?.[i];return Number.isFinite(n)?clamp(n,-1,1):0;
}
// Track previous button states separately for each browser slot, including
// controllers other than the active one. A quiet pad never steals control.
function samplePad(pad,index,screen){
 const id=pad.id||'standard',slot=pad.index??index;
 let state=padSlots.get(slot);
 if(!state||state.id!==id){
  state={id,slot,mask:0,moving:false,stickKey:0};
  padSlots.set(slot,state);
 }
 const x=padAxis(pad,0),y=padAxis(pad,1),rx=padAxis(pad,2),ry=padAxis(pad,3);
 let mask=0;
 for(let i=0;i<16;i++){
  const b=pad.buttons?.[i];
  if(b?.pressed||b?.value>.56)mask|=1<<i;
 }
 const menu=screen==='start'||screen==='field'||screen==='settings'||screen==='menu'||screen==='caveMap';
 if(!menu||max(abs(x),abs(y))<.4)state.stickKey=0;
 else if(max(abs(x),abs(y))>.62)state.stickKey=1<<(abs(y)>=abs(x)?y<0?12:13:x<0?14:15);
 mask|=state.stickKey;
 const moving=hypot(x,y)>.18||hypot(rx,ry)>.18;
 // Ignore buttons and sticks held while the user was outside the tab.
 if(state.waitNeutral){
  state.waitNeutral=!!mask||moving;
  state.x=state.y=state.rx=state.ry=state.pressed=state.intent=state.mask=state.stickKey=0;
  state.moving=false;state.frame=padFrame;
  return state;
 }
 state.pressed=mask&~state.mask;
 state.intent=state.pressed?3:moving&&!state.moving?2:0;
 state.mask=mask;state.moving=moving;state.frame=padFrame;
 state.x=x;state.y=y;state.rx=rx;state.ry=ry;
 return state;
}
function applyPad(dt,state,screen){
 choosePad(state);
 padX=padY=0;padRun=false;
 if(!state){showPad();return}
 if(state.intent){
  usePad(true);
  if(!unlocked&&typeof Audio!=='undefined')unlock();
 }
 const {mask,pressed,rx,ry}=state;
 if(pressed){
  for(let i=0;i<16;i++)if(pressed&(1<<i)){
   const key=actionFor(screen,i);
   if(key){
    command(key);
    if($('settings').open)$('preferences').querySelector?.('.chosen')?.scrollIntoView?.({block:'nearest'});
    break;
   }
  }
 }
 showPad();
 if(screen!==padScene())return;
 if(screen==='about'||screen==='info'||screen==='field'){
  const scroll=abs(ry)>.18?ry:screen==='field'?0:abs(state.y)>.18?state.y:0;
  if(scroll)$(screen==='info'?'explain':screen).scrollTop+=scroll*dt*510;
  return;
 }
 if(screen==='start'){if(abs(rx)>.18)spin+=rx*dt*2.6;return}
 if(modal()||caves.paused||auto)return;
 if(screen==='play'||screen==='cave'||rest.active){
  [padX,padY]=stick(state.x,state.y,.18);
  if(padX||padY)touch.stopCruise();
 }
 if(screen==='play'||screen==='cave'){
  const run=(1<<4)|(1<<7);
  if(saved.toggleRun&&pressed&run)padToggle=!padToggle;
  padRun=saved.toggleRun?padToggle:!!(mask&run);
 }
 if(abs(rx)>.18||abs(ry)>.18){
  const turn=stick(rx,ry,.18);
  yaw-=turn[0]*dt*(1.25+saved.sensitivity*.26);
  pitch=clamp(pitch+turn[1]*dt*(.95+saved.sensitivity*.19),-.21,1.15);
  if(rest.active)framing.manual=true;
 }
 if(!rest.active&&mask&0x3000)distance=clamp(distance+((mask>>12&1)-(mask>>13&1))*dt*4,photo?1.7:2.6,10);
}
function recognised(pad){
 return !!pad&&pad.connected!==false&&pad.mapping==='standard'&&pad.buttons?.length>=12;
}
function pollPads(dt,pads,direct=false){
 if(suspended||document.hidden||document.hasFocus?.()===false){releasePad();return}
 if(!pads.length&&!padSlots.size)return;
 padFrame++;
 const screen=padScene();
 let best=null,priority=-1;
 for(let i=0;i<pads.length;i++){
  const pad=pads[i];if(!pad||!direct&&!recognised(pad))continue;
  const state=samplePad(pad,i,screen);
  const score=state.intent*2+Number(state===currentPad);
  if(score>priority){priority=score;best=state}
 }
 for(const [slot,state] of padSlots)if(state.frame!==padFrame)padSlots.delete(slot);
 applyPad(dt,best,screen);
}
// Preserve the direct single-pad path used by the headless checks.
function pollPad(dt,pad){pollPads(dt,pad?[pad]:[],true)}
addEventListener('gamepadconnected',e=>{
 if(suspended||!recognised(e.gamepad)||document.hidden||document.hasFocus?.()===false)return;
 const screen=padScene(),state=samplePad(e.gamepad,0,screen);
 if(!currentPad||state.intent)applyPad(0,state,screen);
});
addEventListener('gamepaddisconnected',e=>{
 const slot=e.gamepad.index;
 padSlots.delete(slot);
 if(currentPad?.slot===slot){choosePad(null);showPad()}
});
function poseFox(dt,speed,ground,flat=false){
 actor.position.set(x,(flat?ground:max(-.44,ground))+lift,z);actor.rotation.y=face;
 step+=motion.stride(dt,speed);
 const time=forage?forage.duration-act:0;
 const rise=forage?.tree?ramp(time,.14,.67)*(1-ramp(time,1.26,1.9)):0;
 const reach=forage?time-(forage.tree?1.57:0):0;
 const sniff=forage?ramp(reach,0,.68)*(1-ramp(reach,1.02,1.49))*(forage.tree?1:.52):
  trace>6.36||(act>0&&(action===0||action===1||action===3))?.83:0;
 const bite=forage?ramp(reach,.62,.83)*(1-ramp(reach,1.16,1.5))*(.5+.5*cos(reach*26)):0;
 const sleep=act>0&&action===4?ramp(4-act,0,.81)*ramp(act,0,.68):0;
 const bark=paws.walk(dt,saved.id,step,speed,lift,flat?1:ground,!flat&&abs(x-pathX(z,saved.id))<1.38,sleep>.1||rest.active);
 motion.pose(dt,age,step,speed,lift,vy,flat?null:floor,ground,rest,sleep,rise,sniff,bite,bark,act>0&&action===3?act:0);
 return sleep;
}
function walk(dt){
 if(choosing){portrait(dt);return}
 if(!auto)yaw+=((photo||saved.wasd?held('ArrowLeft')-held('ArrowRight'):0)+held('KeyJ')-held('KeyL'))*dt*1.95;
 if(photo){pitch=clamp(pitch+(held('ArrowUp')-held('ArrowDown'))*dt,-.21,1.15);return}
 trace-=dt;act-=dt;until-=dt;age+=dt;swish.value=age;
 if(auto)tour(dt);
 else{
 fruitClock+=dt;
 if(noteTimer>0&&(noteTimer-=dt)<=0)$('fieldToast').hidden=true;
 let h=saved.wasd?held('KeyD')-held('KeyA'):held('KeyD','ArrowRight')-held('KeyA','ArrowLeft'),v=held('KeyS','ArrowDown')-held('KeyW','ArrowUp');
 if(!h&&!v){h=touch.x||touch.y?touch.x:padX;v=touch.x||touch.y?touch.y:padY}
 if(rest.info){h=v=0}
 if(h||v){touch.stopCruise();stand()}else if(touch.forward)v=-1;
 if(rest.active)frameRest(dt);
 const run=touch.run||padRun||(saved.toggleRun?running:held('ShiftLeft','ShiftRight'));
 if(caves.active){
  const speed=caves.walk(dt,{h,v,yaw,run,lift:0});
  x=actor.position.x;z=actor.position.z;face=actor.rotation.y;lift=vy=0;
  poseFox(dt,speed,actor.position.y,true);return
 }
 const rate=(run?6.75:3.37)/max(1,hypot(h,v)),f=1-exp(-11*dt);
 vx+=((h*cos(yaw)+v*sin(yaw))*rate-vx)*f;
 vz+=((v*cos(yaw)-h*sin(yaw))*rate-vz)*f;
 if(act>0)vx=vz=0;
 const speed=hypot(vx,vz);
 if(speed>.04)face+=wrap(atan2(-vx,-vz)-face)*f;
 x+=vx*dt;z+=vz*dt;
 for(const [a,b,r] of world.collision.get(Math.floor(x/8)*64+Math.floor(z/8))??[]){
  const d=hypot(x-a,z-b);if(d<r+.21&&d>.001){x=a+(x-a)*(r+.21)/d;z=b+(z-b)*(r+.21)/d}
 }
 }
 if(forage&&!auto){
  const {site,tree,duration,start}=forage,t=duration-act;
  if(!forage.eaten&&t>(tree?2.41:.84)){forage.eaten=true;learn(site.fruitKey)}
  const reach=tree?1.12*actor.scale.x:.66+.95*actor.scale.x;
  const d=start+(reach-start)*ramp(t,0,.4)+(tree?.46*actor.scale.x*ramp(t,1.31,1.96):0);
  x=site.x+sin(face)*d;z=site.z+cos(face)*d;
 }
 const speed=hypot(vx,vz);
 vy-=dt*12.7;lift+=vy*dt;if(lift<0){vy=lift=0}
 closest=[0,1,2,3,4].find(i=>dist(i)<(i===4?3.5:2.25))??-1;
 nearCrop=-1;
 if(!auto){
  for(const site of orchard){
   const d=distanceTo(site),clearance=(site.kind===2?.94:1.41)*actor.scale.x;
   if(d<clearance&&d>.001){
    x=site.x+(x-site.x)*clearance/d;z=site.z+(z-site.z)*clearance/d;
   }
   if(d<2.25&&(nearCrop<0||d<distanceTo(orchard[nearCrop])))nearCrop=site.id;
  }
  const radius=max(1,hypot(x,z)/boundary(atan2(z,x),saved.id,saved.city));
  x/=radius;z/=radius;
  const gate=gates.find(g=>distanceTo(g)<=2);
  if(gate){cross(gate);return}
  for(const g of gates)if(distanceTo(g)<21)shelf.anticipate(g.destination);
  for(const p of cairns)if(p.key&&!discoveries.has(p.key)&&distanceTo(p)<3){learn(p.key);audio('bell3',.21,false)}
  if(pin>=0&&tabOf(pin)!==2&&distanceTo(point(pin))<(pin===4?3.4:tabOf(pin)===3?3:2.14)){pin=goal=-1;trace=0}
 }
 const ground=floor(x,z);
 let cover=1;
 if(weather.amount>.02)for(const [a,b,r] of world.collision.get(Math.floor(x/8)*64+Math.floor(z/8))??[]){
  if(r>.28)cover=min(cover,.21+.79*ramp(hypot(a-x,b-z),r+.15,r+1.85));
 }
 updateWeather(dt,age,saved.id,forecast,ground,cover);moisture.value=weather.wet;
 const sleep=poseFox(dt,speed,ground);
 drift();updateFruit();
 wildlife.step(dt,x,z,weather,rest,age);
 if(unlocked){const shore=clamp(1-ground*.51,0,1);audio('brook',.124*shore);audio('river'+saved.id,.19*shore);audio('den'+saved.id,.22*clamp(1-dist(4)/8,0,1));audio('music'+saved.id,.33-shore*.08-sleep*.13);audio('breeze',saved.id===2?.014:.055)}
}
function setLabel(el,value){if(el.textContent!==value)el.textContent=value}
function draw(){
 if(choosing){portrait(0);return}
 $('use').hidden=caves.active?!caves.canInteract:!nearEntrance()&&closest<0&&nearCrop<0;
 if(caves.active){caves.draw(yaw,pitch,distance,rest.active);renderBreath(rest);return}
 clouds.visible=saved.id!==2;
 const focus=actor.position.clone();focus.y+=(photo?.82:rest.active?.88:1.55)*(.3+.7*actor.scale.x);
 let zoom=distance*(.43+.57*actor.scale.x)*(!rest.active&&touch.enabled&&cam.aspect<.8?1.32:1);
 // On emergence the return gate is behind the fox. Keep the camera in front
 // of the rock face until the normal following distance fits again.
 for(const gate of gates){
  const a=gate.x-x,b=gate.z-z;
  const along=a*sin(yaw)+b*cos(yaw),side=a*cos(yaw)-b*sin(yaw);
  if(along>0&&abs(side)<3.1)zoom=min(zoom,max(1.48,(along-sqrt(3.1**2-side**2))/cos(pitch)));
 }
 cam.position.copy(focus).addScaledVector(vec(sin(yaw)*cos(pitch),sin(pitch),cos(yaw)*cos(pitch)),zoom);
 if(rest.active||photo||auto)pickingCamera=null;
 const shot=pickingCamera;
 if(shot){
  const manual=shot.yaw!==yaw||shot.pitch!==pitch||shot.distance!==distance||hypot(vx,vz)>.03||lift>0;
  if(manual&&shot.release==null){shot.release=age;shot.from=shot.weight}
  if(shot.release!=null)shot.weight=reduced?0:shot.from*(1-ramp(age-shot.release,0,.26));
  else if(!shot.arrival)shot.weight=forage?.site===shot.site?ramp(forage.duration-act,0,.4)*ramp(act,0,.39):0;
  if(!shot.weight&&(manual||shot.release!=null||forage?.site!==shot.site))pickingCamera=null;
 }
 orchardView.value.set(0,0,0);
 if(pickingCamera&&shot.weight>0){
  const site=shot.site,tree=site.kind===2;
  const w=shot.weight,a=shot.angle+(yaw-shot.yaw);
  const target=vec((x+site.x)*.5,(actor.position.y+site.y)*.5+(tree?1.25:.84),(z+site.z)*.5);
  orchardView.value.set(target.x,target.z,w);
  const r=(tree?6.25:3.85)*max(1,.79/cam.aspect);
  const camera=target.clone().add(vec(sin(a)*r,(tree?.48:1.04)+r*(pitch-shot.pitch),cos(a)*r));
  focus.lerp(target,w);cam.position.lerp(camera,w);
 }
 cam.position.y=max(cam.position.y,max(.1,floor(cam.position.x,cam.position.z))+.27);
 cam.lookAt(focus);sky.position.copy(cam.position);
 followSun(x,z);
 let points=clouds.geometry.attributes.position;
 const drift=saved.id===3?-.63:saved.id===2?-.97:.21;
 for(let i=0;i<points.count;i++){
  const r=2+(i*3.23)%17,a=i*2.39;
  points.setXYZ(i,x+r*cos(a)+.46*sin(age*.53+i),actor.position.y-2+(7.312*i+age*drift+1e5)%10,z+r*sin(a)+.56*cos(age*.33+i))
 }
 points.needsUpdate=true;
 scent.visible=trace>0&&goal>=0;
 if(scent.visible){
  const dest=point(goal);
  points=scent.geometry.attributes.position;
  for(let i=0;i<points.count;i++){
   const f=(i/points.count+age*.24)%1,u=x+(dest.x-x)*f+.35*sin(f*18-age*1.6)+.19*sin(i*2.39),v=z+(dest.z-z)*f+.19*cos(i*2.39);
   points.setXYZ(i,u,max(0,world.surface.height(u,v))+.53+.13*cos(f*16+age),v)
  }
  points.needsUpdate=true
 }
 canvas.render(scene,cam);renderBreath(rest);
 if(auto){canvas.domElement.style.opacity=String(clamp(auto.stop===5?auto.wait/.8:auto.time/.84,0,1));$('demoStory').hidden=until<=0;$('demoStory').textContent=story()||'';return}
 setLabel($('count'),'◆  '+score(saved.id)+' / 5');
 // Show the destination on approach, without directing the player back into
 // the cave they just left when it is behind the camera.
 const nearby=gates.find(g=>distanceTo(g)<10&&(distanceTo(g)<4||abs(direction(g.x,g.z))<PI*.58));
 $('veil').style.opacity=nearby ? .62*(1-ramp(distanceTo(nearby),2,3.8)) : 0;
 const focusId=pin>=0?pin:scent.visible?goal:nearby?.id??-1;
 if(focusId>=0){
  const p=point(focusId),bearing=$('bearing');
  if(bearing.className!=='tracking'){
   const arrow=document.createElement('i'),text=document.createElement('span');
   arrow.textContent='↑';bearing.replaceChildren(arrow,text);bearing.className='tracking';
  }
  bearing.firstChild.style.transform='rotate('+direction(p.x,p.z)+'rad)';
  setLabel(bearing.lastChild,labelOf(focusId)+' · '+meters(focusId));
 }else{
  if($('bearing').className)$('bearing').className='';
  setLabel($('bearing'),'·  ──  '+compass()[(round(-yaw*4/PI)%8+8)%8]+'  ──  ·');
 }
 const interactKey=padActive?'X   ':touch.enabled?'':'E   ';
 const animal=wildlife.hint;
 const prompt=until>0?story():act>0?'':nearEntrance()?interactKey+tr('Daal af'):closest>=0?interactKey+tr(area.points[closest][3]):nearCrop>=0?interactKey+tr(orchard[nearCrop].name):
  animal?(padActive?'B   ':touch.enabled?'':'T   ')+tr(animal):nearby?tr('Loop de grot in om verder te reizen.'):'';
 if($('prompt').hidden!==!prompt)$('prompt').hidden=!prompt;
 setLabel($('prompt'),prompt);
 let i=focusId>=0?focusId:area.points.findIndex((a,i)=>!done(i)&&dist(i)<12);
 let sparkle=false;
 if(i>=0&&closest!==i){
  const p=point(i),pos=vec(p.x,floor(p.x,p.z),p.z);pos.y+=tabOf(i)===2?3.9:i===4?2.45:p.kind===2?3.5:1.55;pos.project(cam);
  if(abs(pos.x)<1&&abs(pos.y)<.69&&abs(pos.z)<1){
    sparkle=true;$('spark').style.left=((1+pos.x)*50)+'%';$('spark').style.top=((1-pos.y)*50)+'%'
  }
 }
 if($('spark').hidden===sparkle)$('spark').hidden=!sparkle;
}
const resumeCity=saved.id===1&&saved.city===true;
const position=saved.cityPosition;
shelf.start(resumeCity?cityId:saved.id);
load(resumeCity?cityId:saved.id);
if(resumeCity&&Array.isArray(position)){
 const [a,b]=position;
 if(Number.isFinite(a)&&Number.isFinite(b)&&inside(a,b)&&floor(a,b)>=0&&
   world.obstacles.every(([u,v,r])=>hypot(a-u,b-v)>r+.19)&&gates.every(g=>hypot(g.x-a,g.z-b)>2)){
  x=a;z=b;save()
 }
}
refreshLanguage();controls();den(false);$('boot').hidden=true;
let last=clock();
function animate(){
 const now=clock(),interval=now-last,dt=min(.05,interval);last=now;
 if(unlocked&&!suspended)street.mix(dt,saved.city&&!choosing&&!auto,x,z,yaw,cairns,rest.active,caves.active,weather.rain,saved.muted?0:saved.ambient/8,weather.dusk??0);
 const pads=globalThis.navigator?.getGamepads;
 if(pads&&document.hasFocus?.()){
  try{pollPads(dt,pads.call(navigator))}
  catch(e){if(e.name!=='SecurityError')throw e;pollPads(dt,[])}
 }else pollPads(dt,[]);
 if(!suspended&&!document.hidden&&!modal()&&!caves.paused){
  if(!choosing&&interval>0)samples[sampleCount++%samples.length]=1000*interval;
  if(saved.quality===2&&!photo&&quality.step(interval))resize();
  walk(dt);if(!choosing)draw();
 }else quality.reset();
 requestAnimationFrame(animate)
}
animate();
return {command,travel,walk,draw,keys,pollPad,pollPads,inspect:()=>({x,z,world,scene,goal,closest,pin,selectedPin,nearCrop,orchard,fruitClock,score:score(saved.id),lift,choosing,preview,auto,saved,actor,yaw,rest,caves,touch,wildlife})};
}
