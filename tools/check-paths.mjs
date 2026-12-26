import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {boundary as rim,height as surface,lands,onIce,pathX} from './valley.mjs';

// Accept either the packed desktop header or the Three.js world from generate().
// Use a dry half-metre grid and cardinal steps, so finding a path never depends
// on squeezing diagonally between two trunks or crossing a lake.
export function checkPaths(world,k){
 const name=world.land.name,mid=400,width=2*mid+1;
 const urban=name==='Stadsrand';
 const boundary=(a,k)=>rim(a,k,urban),height=(x,z,k)=>surface(x,z,k,urban);
 if(urban){
  const area=city=>Array.from({length:3600},(_,i)=>rim(i*Math.PI/1800,k,city)**2).reduce((a,b)=>a+b)*Math.PI/3600;
  assert(area(true)>1.12*area(false),'extra woodland');
  const [x,y,z]=world.secrets[3];
  assert(y>13&&Math.abs(height(x,z,k)-y)<.003,'elevated city lookout');
  console.log('Stadsrand',Math.round(area(true)),'m², Koperwoud',Math.round(area(false)),'m², lookout',y,'m');
 }
 if(k===1||k===2||k===4)
  for(let z=-190;z<=190;z++)assert(Math.abs(pathX(z,k))>200,name+' unexpected worn trail');
 if(k===2){
  for(let z=-66;z<=-42;z++)for(let x=58;x<=82;x++)if(onIce(x,z,k))
   assert(Math.abs(height(x,z,k)-.46)<.001,'ice shelf must be walkable');
  assert(height(54,-49,k)<-.4,'glacier stream must reach the frozen lake');
 }
 const water=new Set(world.waterTiles.map(([x,z])=>x*32+z));
 assert.equal(water.size,world.waterTiles.length,name+' overlapping water tiles');
 for(const [x,z] of world.waterTiles)assert(Number.isInteger((x-16)/32)&&Number.isInteger((z-16)/32),name+' water alignment');
 // Inspect the entire playable surface, including enclosed pools that the
 // dry-land search cannot enter. Sample once per square metre.
 for(let x=-199.5;x<200;x++)for(let z=-199.5;z<200;z++){
  if(x*x+z*z>boundary(Math.atan2(z,x),k)**2||height(x,z,k)>=0)continue;
  const u=Math.floor(x/32)*32+16,v=Math.floor(z/32)*32+16;
  assert(water.has(u*32+v),name+' missing water at '+x+', '+z);
 }
 const [door,,entry]=world.secrets[5];
 for(let i=0;i<24;i++){
  const a=i*Math.PI/12,x=door+4*Math.cos(a),z=entry+4*Math.sin(a);
  assert(Math.abs(height(x,z,k)-3.8)<.001,name+' uneven portal approach');
 }
 assert(world.obstacles.every(([x,z,r])=>Math.hypot(x-door,z-entry)>r+3.8),name+' portal obstructed');
 const [a,,b]=world.secrets[[6,6,7,8,7][k]];
 let bank=false;
 for(let x=-10;x<=10;x++)for(let z=-10;z<=10;z++)
  if(x*x+z*z<100&&height(a+x,b+z,k)<-.35)bank=true;
 assert(bank,name+' missing floating observation site');
 const cells=new Uint8Array(width*width),queue=new Int32Array(cells.length);
 const cell=(a,b)=>a+mid+(b+mid)*width;
 const blocked=1,reached=2;
 function disk(x,z,r,visit){
  const left=Math.max(-mid,Math.ceil((x-r)*2)),right=Math.min(mid,(x+r)*2);
  const top=Math.max(-mid,Math.ceil((z-r)*2)),bottom=Math.min(mid,(z+r)*2);
  for(let b=top;b<=bottom;b++)for(let a=left;a<=right;a++)
   if((a*.5-x)**2+(b*.5-z)**2<r*r&&visit(cell(a,b)))return true;
  return false;
 }
 // Include room for the paws and a margin for the gaps between grid points.
 function block(i){cells[i]=blocked}
 for(const [x,z,r] of world.obstacles)disk(x,z,r+.58,block);
 for(const [x,z,type] of world.sites)disk(x,z,type===2?1.12:1.75,block);
 const start=cell(0,2*13);
 assert(!cells[start]&&height(0,13,k)>0,name+' spawn blocked');
 cells[start]=reached;queue[0]=start;
 const directions=[1,-1,width,-width];
 for(let head=0,end=1;head<end;head++){
  for(const d of directions){
   const next=queue[head]+d;
   if(cells[next]!==0)continue;
   const x=(next%width-mid)*.5,z=(Math.floor(next/width)-mid)*.5;
   cells[next]=blocked;
   if(Math.hypot(x,z)>boundary(Math.atan2(z,x),k)-.5||height(x,z,k)<0)continue;
   cells[next]=reached;queue[end++]=next;
  }
 }
 function reachable(x,z,r,label){
  assert(disk(x,z,r,i=>cells[i]===reached),name+' unreachable '+label+' ('+x+', '+z+')');
 }
 // Require access right up to a marker or entrance. For fruit, stop within
 // picking distance because the plant blocks the centre of its own site.
 world.secrets.forEach(([x,,z],i)=>reachable(x,z,.4,'secret '+i));
 world.passages.forEach(([x,z],i)=>reachable(x,z,.4,'cave '+i));
 world.sites.forEach(([x,z],i)=>reachable(x,z,2.2,'fruit '+i));
}

if(import.meta.filename===process.argv[1]){
 for(const [i,land] of [...lands,{name:'Stadsrand'}].entries()){
  const urban=i===lands.length,k=urban?1:i;
  const file=readFileSync(new URL('../game/Data/land'+(urban?'-city':k)+'.bin',import.meta.url));
  const world=JSON.parse(file.subarray(4,4+file.readUInt32LE(0)));
  checkPaths(world,k);
  console.log(land.name,world.secrets.length,'secrets,',world.passages.length,'caves,',world.sites.length,'fruit sites reachable on dry land');
 }
}
