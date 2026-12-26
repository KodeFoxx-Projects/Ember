// Round-trip each real map through the Worker transfer format. The same
// source is used by geometry.mjs for the desktop archives.
import assert from 'node:assert/strict';
import {generate,packWorld,unpackWorld,lands} from './valley.mjs';
import {worldShelf} from '../web/worlds.mjs';
for(let id=0;id<=lands.length;id++){
 const city=id===lands.length,k=city?1:id;
 const source=generate(k,city);
 const {world,buffers}=packWorld(source);
 assert(!('route' in world.scene));
 const size=buffers.reduce((bytes,b)=>bytes+b.byteLength,0);
 const grid=source.surface.map(96,400);
 const samples=Array.from({length:97},(_,i)=>grid(i,96-i));
 const expected=source.groups.map(g=>[g.name,g.bytes.byteLength,g.indices?.byteLength,g.far?.bytes.byteLength]);
 const packet=structuredClone(world,{transfer:buffers});
 assert(buffers.every(b=>b.byteLength===0));
 const visit=unpackWorld(packet);
 assert.equal(visit.land,source.land);
 assert.deepEqual(visit.groups.map(g=>[g.name,g.bytes.byteLength,g.indices?.byteLength,g.far?.bytes.byteLength]),expected);
 const restored=visit.surface.map(96,400);
 for(let i=0;i<samples.length;i++)assert.equal(restored(i,96-i),samples[i]);
 for(const key of ['sites','points','passages','crops','lanterns','secrets','obstacles','residents','route'])
  assert.deepEqual(visit[key],source[key],key);
 for(const [i,g] of visit.groups.entries()){
  if(g.kind!=='grass'&&g.kind!=='plant')continue;
  const entries=source.groups[i].instances;
  assert.equal(g.instances.length,entries.length*5);
  for(let j=0;j<entries.length;j++)for(let d=0;d<5;d++)
   assert.equal(g.instances[j*5+d],entries[j][d]);
 }
 visit.groups=null;
 const again=unpackWorld(packet);
 assert.equal(again.groups.length,expected.length);
 assert.deepEqual(again.route,source.route);
 console.log(visit.land.name+' · '+(size/1048576).toFixed(1)+' MiB · surface, instances, route and return OK');
}

// Model two slots with a slow prediction, a different destination, and a
// worker failure. A stale message must never change the current destination.
const jobs=[],fallbacks=[];
globalThis.document={hidden:false};
globalThis.Worker=class {
 postMessage(request){jobs.push({request,worker:this})}
 terminate(){this.stopped=true}
};
const shelf=worldShelf({cityId:5,light:true,launch:()=>new Worker(),
 generate(k,city){fallbacks.push([k,city]);return {k,city}},
 packWorld:world=>({world}),unpackWorld:world=>({...world})});
const seen=[];
function visit(id){
 shelf.visit(id,world=>{
  assert.equal(world.city?5:world.k,id);
  seen.push(id);shelf.arrived(id);
 });
}
function deliver({request:{id,k,city},worker}){
 worker.onmessage({data:{id,world:{k,city}}});
}
assert.equal(shelf.here(0).k,0);
shelf.arrived(0);assert.equal(jobs[0].request.id,1);
visit(5);assert(jobs[0].worker.stopped);
deliver(jobs[0]);assert.deepEqual(seen,[]);
deliver(jobs[1]);visit(0);
assert.deepEqual(seen,[5,0]);
visit(1);deliver(jobs[2]);visit(0);
assert.deepEqual(seen,[5,0,1,0]);
visit(5);assert.equal(jobs.length,4,'city packet evicted, original map retained');
jobs[3].worker.onerror({preventDefault(){}});
deliver(jobs[3]);
assert.deepEqual(seen,[5,0,1,0,5]);
assert.deepEqual(fallbacks,[[0,false],[1,true]]);
console.log('Two-slot cache, cancelled prediction, stale result, eviction and worker failure OK');
