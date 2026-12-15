import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {boundary,height,lands} from './valley.mjs';

// Accept either the packed desktop header or the Three.js world from generate().
// Use a dry half-metre grid and cardinal steps, so finding a path never depends
// on squeezing diagonally between two trunks or crossing a lake.
export function checkPaths(world,k){
 const name=lands[k].name,mid=320,width=2*mid+1;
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
 for(const [k,land] of lands.entries()){
  const file=readFileSync(new URL('../game/Data/land'+k+'.bin',import.meta.url));
  const world=JSON.parse(file.subarray(4,4+file.readUInt32LE(0)));
  checkPaths(world,k);
  console.log(land.name,world.secrets.length,'secrets,',world.passages.length,'caves,',world.sites.length,'fruit sites reachable on dry land');
 }
}
