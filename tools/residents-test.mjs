import assert from 'node:assert/strict';
import fs from 'node:fs';
import * as T from '../web/vendor/three.module.js';
import {residents} from '../web/residents.mjs';
import {visitorModels} from '../web/visitors.mjs';
import {generate,height} from './valley.mjs';

const models=JSON.parse(fs.readFileSync('game/Data/resident-models.json','utf8'));
const kinds=[['deer','hare','moth'],['hare','robin'],['hare'],['moth','robin','hare'],['gull','hare'],['robin','moth','deer']];
const hints={deer:'Begroet het ree',hare:'Roep de haas',moth:'Lok de vlinder',gull:'Roep de meeuw',robin:'Roep het roodborstje'};
let count=0;
for(const [n,list] of kinds.entries()){
 const id=n===5?1:n,city=n===5,scene=new T.Scene(),saved={id,city},world=generate(id,city);
 const floor=(x,z)=>height(x,z,id,city),learned=new Set();
 world.trees=world.groups.filter(g=>g.kind==='tree').flatMap(g=>g.instances);
 let guides=0;
 const data=fs.readFileSync('game/Data/'+(city?'land-city':'land'+id)+'.bin');
 const packed=JSON.parse(data.subarray(4,4+data.readUInt32LE(0)));
 assert.deepEqual(world.residents,packed.residents,'Godot/Three.js residents '+n);
 const fauna=residents({models,T,scene,saved,world,floor,learn:k=>learned.add(k),visitorModels,robinTarget:()=>{guides++;return {x:4,z:6}}});
 const rest={active:false},weather={rain:0,snow:0},dt=1/30;
 let t=0;
 const step=(x,z)=>fauna.step(dt,x,z,weather,rest,t+=dt);
 const animals=scene.children.slice();
 assert.deepEqual(animals.map(o=>o.name),list.map(k=>'resident-'+k));
 const homes=animals.map(o=>o.position.clone());
 for(const [i,kind] of list.entries()){
  const root=animals[i],a=homes[i],x=i?a.x:0,z=i?a.z+3:13;
  if(kind==='deer'){
   const {lofts,parts,eyes}=models.roe;
   assert.equal(root.children.length,lofts.length+1);
   assert.equal(root.children.at(-1).count,parts.length+eyes.length*2);
   for(const [j,{joints,rings,sides}] of lofts.entries()){
    const section=root.children[j];
    assert.equal(section.count,joints.length);
    assert.equal(section.geometry.index.count,rings*sides*6);
    assert.equal(section.geometry.attributes.position.count,(rings+1)*sides);
    for(const key of ['position','normal','color'])assert(section.geometry.attributes[key].array.every(Number.isFinite));
   }
  }else if(kind==='hare'){
   const markings=root.children[0],back=new T.Color();
   assert.equal(markings.count,models.hare.parts.length);
   markings.getColorAt(0,back);assert.equal(back.getHexString(),models.hare.palette.back[id]);
  }
  assert(floor(a.x,a.z)>.23);
  assert(world.obstacles.every(([u,v,r])=>Math.hypot(u-a.x,v-a.z)>r+(i?1.4:.71)));
  weather.snow=weather.rain=0;rest.active=false;
  for(let f=0;f<80;f++)step(x,z);
  assert.equal(fauna.hint,hints[kind]);assert(!fauna.guides);assert(fauna.call());assert(!fauna.call());
  const before=root.position.clone();
  let travel=0;
  for(let f=0;f<265;f++){
   step(x,z);
   travel=Math.max(travel,before.distanceTo(root.position));
   assert(root.visible&&root.position.toArray().every(Number.isFinite));
   assert(root.position.y>=floor(root.position.x,root.position.z)-.001);
  }
  assert(travel>.25,kind+' did not move');
  if(kind==='robin'){
   assert.equal(guides,0);assert(fauna.guides);assert(fauna.call());assert.equal(guides,1);
  }
  if(kind!=='gull')assert(learned.has(kind));else assert(!learned.has('w4c'));
  assert(learned.has('meet_'+kind));
  rest.active=true;step(x,z);assert.equal(fauna.hint,'');assert(!fauna.call());
  rest.active=false;weather[id===2?'snow':'rain']=1;
  for(let f=0;f<40;f++)step(x,z);
  assert(!fauna.call());assert.equal(fauna.hint,'');
  root.traverse(o=>{if(o.isInstancedMesh)assert(o.instanceMatrix.array.every(Number.isFinite))});
  count++;
 }
}
console.log(count+' ontmoetingen op zes locaties gecontroleerd.');
