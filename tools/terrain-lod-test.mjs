// Topology and lifetime checks on the real shared Stadsrand tiles. No GPU.
import assert from 'node:assert/strict';
import * as T from '../web/vendor/three.module.js';
import {generate} from './valley.mjs';
import {terrainLod} from '../web/terrainlod.mjs';

const {groups}=generate(1,true);
const tiles=groups.filter(g=>g.kind==='ground');
assert.equal(tiles.length,64);
const lod=terrainLod(T),cam=new T.PerspectiveCamera(),meshes=[];
function register(tile){
 const src=new Float32Array(tile.bytes.buffer,tile.bytes.byteOffset,tile.count*5);
 const position=new T.BufferAttribute(new Float32Array(tile.count*3),3);
 for(let i=0;i<tile.count;i++)position.setXYZ(i,src[i*5],src[i*5+1],src[i*5+2]);
 const full=new T.BufferGeometry();
 full.setAttribute('position',position);
 full.setAttribute('color',new T.BufferAttribute(new Float32Array(tile.count*3),3));
 full.setAttribute('normal',new T.BufferAttribute(new Float32Array(tile.count*3),3));
 if(tile.indices)full.setIndex(new T.BufferAttribute(tile.indices,1));
 const mesh=new T.Mesh(full);
 mesh.name=tile.name;lod.add(mesh);return mesh;
}
for(const tile of tiles)meshes.push(register(tile));
const alps=register(groups.find(g=>g.name==='alps')),mountains=alps.geometry;
const original=meshes.map(m=>m.geometry);
const center=meshes.find(m=>m.name==='terrain_264_264');
function at(distance,detail=1,cameraDistance=distance){
 cam.position.set(-cameraDistance,1,1);
 lod.update(cam,-distance,1,detail);
 return center.geometry;
}
const full=at(0),medium=at(40),far=at(82);
assert(full.index.count>medium.index.count&&medium.index.count>far.index.count);
assert.equal(at(74),far);
assert.equal(at(72),medium);
assert.equal(at(76),medium);
assert.equal(at(32),full);
assert.equal(at(36),full);
assert.equal(at(27,.67),medium);
assert.equal(at(200,.67,2),full,'protect a camera close to the terrain');
assert.equal(at(2,.67,200),full,'protect the fox');
cam.zoom=2;assert.equal(at(60),full);cam.zoom=1;
const low=at(30,.45),lowest=at(90,.45);
const ridge=alps.geometry;
assert.equal(mountains.attributes.position.count,70560);
assert.equal(ridge.attributes.position,mountains.attributes.position);
assert.equal(ridge.index.count,3360*3);
assert.equal(lod.original(alps),mountains);
const used=new Set(ridge.index.array);
assert.equal(used.size,2*420*3);
for(let i=0;i<2*420;i++){
 assert(used.has(i*84),'missing foot vertex');
 assert(used.has(i*84+81),'missing summit vertex');
}
for(const ring of [0,1]){
 const start=ring*420*84,end=start+419*84;
 const seam=(ring*420+419)*12;
 assert.deepEqual([...ridge.index.array.slice(seam,seam+12)],
  [end,start,end+48,end+48,start,start+48,end+48,start+48,end+81,end+81,start+48,start+81]);
}
assert(far.index.count>low.index.count&&low.index.count>lowest.index.count);
assert.equal(at(46,.58),lowest);
assert.equal(at(44,.58),low);
assert.equal(at(46,.58),low);
assert.equal(at(18,.45),far);
assert.equal(at(19,.45),far);
assert.equal(at(7,.4),medium);
assert.equal(at(8,.4),medium);
assert.equal(at(10,.4),far);
assert.equal(at(400,.4,3),medium,'protect the camera in software mode');
assert.equal(at(3,.4,400),medium,'protect the fox in software mode');
assert.equal(at(400,.59),far,'reserve coarsest levels for fallback');
assert.equal(alps.geometry,mountains);
assert.equal(at(0,.59),full);
const views=[medium,far,low,lowest];

// Each interior half-edge must cancel against its opposite. The remainder
// must match the complete directed outline of the original grid.
function outline(geo){
 const data=geo.index.array,edges=new Set(),n=geo.attributes.position.count;
 let area2=0;
 function edge(a,b){
  if(edges.delete(b*n+a))return;
  assert(!edges.has(a*n+b),'duplicate directed edge');
  edges.add(a*n+b);
 }
 for(let i=0;i<data.length;i+=3){
  const a=data[i],b=data[i+1],c=data[i+2];
  assert(a<n&&b<n&&c<n);
  const area=(Math.floor(b/67)-Math.floor(a/67))*(c%67-a%67)-(b%67-a%67)*(Math.floor(c/67)-Math.floor(a/67));
  assert(area>0,'winding agrees with the full grid');
  area2+=area;
  edge(a,b);edge(b,c);edge(c,a);
 }
 assert.equal(area2,66*66*2);
 assert.equal(edges.size,4*66);
 return edges;
}
const border=outline(full);
for(const view of views){
 assert.deepEqual(outline(view),border);
 for(const key in full.attributes)assert.equal(view.attributes[key],full.attributes[key]);
 assert.equal(view.boundingSphere,full.boundingSphere);
}
// All distance levels keep the same winding and coverage on real nonuniform
// grid spacing as well, including the coarse skirt beyond the shoreline.
for(const tile of original){
 const p=tile.attributes.position;
 for(const view of views){
  let sum=0;
  const ix=view.index.array;
  for(let i=0;i<ix.length;i+=3){
   const a=ix[i],b=ix[i+1],c=ix[i+2];
   const area=(p.getZ(b)-p.getZ(a))*(p.getX(c)-p.getX(a))-(p.getX(b)-p.getX(a))*(p.getZ(c)-p.getZ(a));
   assert(area>0);
   sum+=area;
  }
  const end=p.count-1;
  assert(Math.abs(sum-2*(p.getX(end)-p.getX(0))*(p.getZ(end)-p.getZ(0)))<1e-6);
 }
}
const total=()=>meshes.reduce((s,m)=>s+m.geometry.index.count/3,0);
for(const [x,z] of [[0,13],[43,-65]]){
 cam.position.set(x,12,z);
 lod.update(cam,x,z,100); // Reset hysteresis to the full-detail initial state.
 lod.update(cam,x,z);
 assert(total()<557568*.5);
 const normal=total();
 lod.update(cam,x,z,100);
 lod.update(cam,x,z,.45);
 assert(total()<557568*.08);
 console.log('Stadsrand',x,z,'normal',normal,'fallback',total(),'of 557568 terrain triangles before frustum culling');
}
at(400,.45);
assert.equal(alps.geometry,ridge,'reuse mountain indices');
assert(meshes.every(m=>m.geometry.index===lowest.index&&m.geometry.index.version===0));
at(400);
assert(meshes.every(m=>m.geometry.index===far.index&&m.geometry.index.version===0));
assert.equal(at(40),medium);
let released=0;
for(const view of [full,...views,ridge,mountains])view.addEventListener('dispose',()=>released++);
lod.dispose();lod.dispose();
assert.equal(released,5);
assert.equal(alps.geometry,mountains);
assert(meshes.every((m,i)=>m.geometry===original[i]));
console.log('64 tiles, 264 border edges per level, winding, coverage, 840 mountain peaks, zoom, hysteresis, buffer reuse and disposal OK');
