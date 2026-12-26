// Standalone, silent geometry / navigation / puzzle test. No DOM or GPU required.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import * as T from '../web/vendor/three.module.js';
import {createCaves,planCave} from '../web/caves.mjs';
import {lands} from './valley.mjs';
const notes=new Set(readFileSync(new URL('../game/Data/fieldnotes.txt',import.meta.url),'utf8').trim().split(/\r?\n/).map(line=>line.split('\t')[0]));
const variants=new Set();
for(let i=0;i<128;i++)for(let id=0;id<6;id++){
 const p=planCave(id===5?1:id,id===5,i*1257+4121);
 assert.equal(p.destination,[3,4,1,2,0,4][id]);
 assert.equal(p.depth,id===3?42:23);
 assert.equal(p.sites.length,6);
 assert.deepEqual(p.sites,planCave(p.id,p.mine,p.seed).sites);
 for(const {x,z,key} of [...p.sites,...p.bells,p.far]){
  assert.ok(Math.abs(x-p.center(z))<=p.width(z)-1.42);
  assert.ok(z>=1.42-p.depth&&z<=21.58);
  if(key)assert.ok(notes.has(key))
 }
 for(let z=21.5;z>1.42-p.depth;z-=.25){
  assert.ok(p.width(z)>2.15);
  assert.ok(p.roof(z)-p.floor(p.center(z),z)>2.25)
 }
 if(p.id===3){
  assert.equal(new Set(p.motif.slice(0,3)).size,3);
  assert.notEqual(p.motif[2],p.motif[3]);
  variants.add(p.motif.join(''))
 }
}
assert.equal(variants.size,12);
const found=new Set(),surface=new T.Scene(),fox=new T.Group(),cam=new T.PerspectiveCamera(54,.52,.045,240);
fox.position.set(13,2,14);surface.add(fox);
const calls=[],leaves=[];
const caves=createCaves({T,cam,lands,canvas:{render(scene,camera){
 scene.updateMatrixWorld();camera.updateMatrixWorld();
 assert.ok(camera.matrixWorld.elements.every(Number.isFinite));
 assert.ok(scene.children.length<=30)
}},learn:key=>{assert.ok(notes.has(key));found.add(key)},has:key=>found.has(key),
audio:(name)=>calls.push(name),leave:id=>leaves.push(id)});
const {command,walk,draw}=caves;
const at=q=>{fox.position.set(q.x,0,q.z);walk(1/60)};
const checkExit=id=>{
 assert.equal(leaves.at(-1),id);assert.equal(caves.active,false);
 assert.equal(fox.parent,surface);assert.deepEqual(fox.position.toArray(),[13,2,14])
};
for(let id=0;id<5;id++){
 caves.enter(id,fox,4121+id);
 const p=caves.plan;
 assert.equal(fox.parent,caves.scene);
 assert.equal(caves.canInteract,false);
 // At the entry a full camera arm used to put the lens behind the door,
 // hiding the entire fox. Exercise the normal and seated orbit as well.
 for(const zoom of [5.24,10])for(const rest of [false,true]){
  draw(0,.12,zoom,rest);assert.ok(cam.position.z<21.2&&cam.position.z>17);
  for(let angle=0;angle<Math.PI*2;angle+=Math.PI/8){
   draw(angle,.2,zoom,rest);assert.ok(cam.position.z<21.2)
  }
 }
 command('KeyF');assert.equal(caves.progress.target,p.sites[1]);
 for(let f=0;f<60;f++){
  walk(1/60,{v:-1,run:true});draw(f*.11,.12,4,f>40)
 }
 assert.ok(fox.position.z<12);
 // Teleport through the real keyboard atlas as well as walking to finds.
 command('KeyM');assert.ok(caves.paused);assert.equal(walk(1/60,{v:1}),0);
 command('KeyG');assert.ok(!caves.paused);walk(1/60);
 for(let i=1;i<=4;i++){at(p.sites[i]);assert.ok(found.has(p.sites[i].key))}
 if(id===1){
  at(p.far);command('KeyE');assert.ok(caves.plan.mine);draw(0,.1,4);
  at(caves.plan.sites[0]);command('KeyE');assert.equal(caves.plan,p);
  at(p.far);command('KeyE');assert.ok(caves.plan.mine);
  for(const q of caves.plan.sites.slice(1,5))at(q)
 }
 if(id===3){
  at(p.far);assert.equal(caves.canInteract,false);command('KeyE');assert.ok(caves.active);
  at(p.bells[p.motif[1]]);command('KeyE');assert.equal(caves.progress.played,0);assert.equal(caves.progress.hint,p.motif[0]);
  for(const n of p.motif){at(p.bells[n]);command('KeyE')}
  assert.equal(caves.progress.played,4);assert.deepEqual(p.sites[5],p.far);
  for(const n of [2,1,0,2,0]){at(p.bells[n]);command('KeyE')}
  assert.deepEqual(caves.progress.melody,[1,0,2,0]);
  calls.length=0;command('KeyT');for(let i=0;i<200;i++)walk(1/60);
  assert.deepEqual(calls,['bell3','bell1','bell5','bell1'])
 }
 at(caves.plan.far);assert.ok(caves.canInteract);
 draw(Math.PI,.12,10,true);assert.ok(cam.position.z>1.92-p.depth);
 command('KeyE');checkExit(p.destination);
 caves.enter(id,fox);at(caves.plan.sites[0]);command('KeyE');checkExit(null);
 caves.enter(id,fox);
 if(id===1){at(caves.plan.far);command('KeyE')}
 command('KeyM');command('KeyR');checkExit(null)
}
assert.equal(found.size,25);
console.log('Webgrotten OK · 768 plattegronden, 25 vondsten, 5 doorgangen, mijn en terugweg, 12 klankreeksen en eigen echo');
