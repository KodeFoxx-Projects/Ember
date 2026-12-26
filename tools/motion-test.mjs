import assert from 'node:assert/strict';
import * as T from '../web/vendor/three.module.js';
import {foxMotion} from '../web/motion.mjs';
import {restVisitors} from '../web/visitors.mjs';
import {generateFoxes} from './valley.mjs';

const {foxes,groups}=generateFoxes();
const frame=1/60;
const flat=()=>0;
const motion=foxMotion();

// Isolate flight from head motion. Both animals face the horizontal tangent
// until final descent, then lift vertically before setting off again.
{
 const flight=restVisitors(T,()=>.42),root=new T.Group(),body=new T.Group(),head=new T.Group();
 root.add(body);body.add(head);flight.bind(root,head,'red');
 const rest={active:true},arrivals=new Set(),departures=new Set();
 let previous,landed=false,lifted=false;
 for(let i=0;i<30*30;i++){
  rest.elapsed=i/30;
  flight.prepare(1/30,rest);flight.update();
  if(!rest.visitor){previous=null;landed=lifted=false;continue}
  const guest=root.getObjectByName(rest.visitor),p=guest.position;
  if(rest.perched){landed=true;arrivals.add(rest.visitor)}
  if(previous){
   const dx=p.x-previous.x,dz=p.z-previous.z,len=Math.hypot(dx,dz);
   if(len>.0001){
    const yaw=guest.rotation.y;
    assert((-dx*Math.sin(yaw)-dz*Math.cos(yaw))/len>.999);
    if(landed){assert(lifted);departures.add(rest.visitor)}
   }else if(landed&&!rest.perched&&p.y>previous.y)lifted=true;
  }
  previous=p.clone();
 }
 assert.equal(arrivals.size,2);assert.equal(departures.size,2);
}

// Inspect the actual uniforms passed to both Three.js rendering passes.
function uniforms(mesh){
 const lit={uniforms:{},vertexShader:T.ShaderLib.lambert.vertexShader,fragmentShader:T.ShaderLib.lambert.fragmentShader};
 const depth={uniforms:{},vertexShader:T.ShaderLib.depth.vertexShader};
 mesh.material.onBeforeCompile(lit);
 mesh.customDepthMaterial.onBeforeCompile(depth);
 assert.match(lit.vertexShader,/foxVertex\(posed,objectNormal\)/);
 assert.match(depth.vertexShader,/foxVertex\(transformed,ignored\)/);
 assert.equal(lit.uniforms.bend,depth.uniforms.bend);
 assert.equal(lit.uniforms.paw,depth.uniforms.paw);
 return lit.uniforms;
}

for(const spec of foxes){
 const tags=name=>{
  const group=groups.find(g=>g.name===spec.id+'.'+name);
  return new Set(Array.from({length:group.count},(_,i)=>group.bytes[i*20+19]));
 };
 for(const name of ['fore','hind'])assert.deepEqual(tags(name),new Set([0,85,170,255]));
 assert(tags('head').has(255));
 const scene=new T.Scene(),root=new T.Group(),body=new T.Mesh(),head=new T.Mesh(),tail=new T.Mesh(),glow=new T.PointLight();
 scene.add(root);
 const legs=Array.from({length:4},()=>new T.Mesh());
 root.scale.set(spec.scale,spec.scale*(spec.id==='arctic'?.91:1),spec.scale);
 root.add(body);body.add(head,tail,...legs);head.add(new T.Mesh(),new T.Mesh());tail.add(glow);
 motion.bind(T,root,spec,legs,glow,Three=>restVisitors(Three,()=>.42));
 const face=uniforms(head).bend.value,brush=uniforms(tail).bend.value;
 const joints=legs.map(uniforms);
 assert.equal(new Set(joints.map(j=>j.paw.value)).size,4);
 motion.portrait(frame,2.63);assert.equal(face.y,1);
 motion.portrait(frame,2.9);assert.equal(face.y,0);
 const rest={active:false,guided:false,wave:0};
 let step=0,t=0;
 function pose(speed=0,floor=flat,lift=0,vy=0,sleep=0,rise=0,sniff=0,bite=0,bark=0,dig=0){
  t+=frame;step+=motion.stride(frame,speed);
  root.position.z-=speed*frame;
  motion.pose(frame,t,step,speed,lift,vy,floor,0,rest,sleep,rise,sniff,bite,bark,dig);
  for(const j of joints)assert([...j.bend.value,...j.paw.value].every(Number.isFinite));
 }
 function pad(i){
  const {x:y,y:z,w:x}=joints[i].paw.value;
  return new T.Vector3(x,y,z).add(legs[i].position).applyMatrix4(body.matrix);
 }
 pose();
 for(let i=0;i<4;i++)assert(Math.abs(pad(i).y-.062)<1e-6);
 // Guided breath, a gradual return to standing and a cave floor below sea level.
 rest.active=rest.guided=true;
 for(let i=0;i<75;i++){
  const prior=body.rotation.x;pose(0,null);
  assert(Math.abs(body.rotation.x-prior)<.025);
 }
 assert.equal(body.rotation.x,.54);assert(brush.x>1.45&&face.y>=.9);
 const exhale=body.position.y;rest.wave=1;pose(0,null);assert(body.position.y>exhale+.04);
 rest.active=rest.guided=false;
 for(let i=0;i<42;i++){
  const prior=body.rotation.x;pose();
  assert(Math.abs(body.rotation.x-prior)<.03);
 }
 assert.equal(body.rotation.x,0);
 pose(0,flat,0,0,1);assert.equal(face.y,1);
 pose(0,flat,0,0,0,1);assert(pad(0).y>.86&&pad(2).y<.08);
 pose(0,flat,0,0,0,0,1,1,0,.4);assert(face.x>.06);
 pose(0,flat,0,0,0,0,0,0,1);assert(face.x>.06);
 pose(0,flat,.85,0);assert(pad(1).y>.2);
 // Check both landings against the actual turning head, then interrupt the
 // second visit. No guest should follow a running fox or appear underground.
 const seen=new Set(),guests=new Set();
 for(let session=0;session<2;session++){
  rest.active=true;
  for(let i=0;i<405;i++){
   rest.elapsed=i*frame;pose();
   if(!rest.visitor)continue;
   const guest=root.getObjectByName(rest.visitor);
   assert(guest&&guest.position.toArray().every(Number.isFinite));
   guests.add(guest);
   if(!rest.perched)continue;
   seen.add(rest.visitor);
   const local=head.worldToLocal(root.localToWorld(guest.position.clone()));
   assert(Math.abs(local.x)<.001);
   if(rest.visitor==='robin'){
    assert(local.y>.24&&local.y<.32);assert(Math.abs(local.z+.126)<.001);
   }else{
    assert(local.y>.017&&local.y<.029);assert(local.z<-.39&&local.z>-.53);
   }
  }
  assert.equal(seen.size,session+1);
  rest.active=false;pose();assert(root.children.length>1);
  for(let i=0;i<96;i++){root.rotation.y+=.05;pose(3)}
  assert.equal(root.children.length,1);
 }
 assert.equal(guests.size,2);
 rest.active=rest.underground=true;
 for(let i=0;i<300;i++)pose(0,null);
 assert(!rest.visitor&&root.children.length===1);
 rest.active=rest.underground=false;
 for(let i=0;i<43;i++)pose();
 for(const speed of [1.1,3.37,6.75]){
  let contacts=0,swings=0;
  for(let i=0;i<120;i++){
   pose(speed);if(pad(0).y<.064)contacts++;if(pad(0).y>.1)swings++;
  }
  assert(contacts&&swings);
 }
 // Re-entering the menu must reuse the material hooks and clear leg motion.
 motion.bind(T,root,spec,legs,glow,restVisitors);motion.portrait(frame,0);
 assert.equal(uniforms(head).bend.value,face);
 assert.equal(body.rotation.x,0);assert.equal(face.y,0);
 const coat=uniforms(head).coatWeather.value;
 assert.equal(coat,uniforms(tail).coatWeather.value);
 const weather=rest.weather={rain:0,snow:0,wet:1,swim:0};
 for(const [event,drops] of [['rain',36],['snow',30],['swim',48]]){
  motion.bind(T,root,spec,legs,glow,restVisitors);
  weather[event]=1;
  for(let i=0;i<238;i++)pose();
  const axis=event==='snow'?'y':'x';
  assert(coat[axis]>.52);
  assert.equal(scene.children.length,1);
  weather[event]=0;rest.active=true;
  for(let i=0;i<8;i++)pose();
  assert.equal(scene.children.length,1);
  rest.active=false;
  let peak=0;
  for(let i=0;i<36;i++){pose();peak=Math.max(peak,Math.abs(body.rotation.z))}
  assert(peak>.065);
  const spray=scene.children[1];
  assert.equal(spray.count,drops);
  assert(spray.instanceMatrix.array.every(Number.isFinite));
  assert(coat[axis]<.52);
  for(let i=0;i<149;i++)pose();
  assert.equal(scene.children.length,1);assert.equal(body.rotation.z,0);
 }
 rest.underground=true;weather.rain=weather.snow=1;
 for(let i=0;i<60;i++)pose();
 assert(coat.x<.18&&coat.y<.01);
}
console.log('Webanimaties voor '+foxes.length+' vossen gecontroleerd.');
