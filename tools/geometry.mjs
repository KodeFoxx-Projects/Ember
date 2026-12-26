import {generate,generateFoxes,lands} from './valley.mjs';
import fs from 'node:fs';
import {deflateSync} from 'node:zlib';
function pack(name,scene){
 const file=fs.openSync('game/Data/'+name+'.bin','w');
 const buffers=[],grids=new Set();
 const groups=scene.groups.map(({name,kind,count,bytes,indices,instances,far})=>{
  const g={name,kind,count,instances};
  if(bytes.length>=32768){
   const compressed=deflateSync(bytes,{level:3});
   g.compressedBytes=compressed.length;buffers.push(compressed);
  }else buffers.push(bytes);
  if(indices){
   g.indexCount=indices.length;
   if(grids.has(indices))g.sharedGrid=true;
   else {buffers.push(indices);if(kind==='ground')grids.add(indices)}
  }
  if(far){g.farCount=far.count;buffers.push(far.bytes)}
  if(instances.length&&!/^(fruit|orchard)/.test(name)){
   const transforms=new Float32Array(instances.length*5);
   instances.forEach((v,i)=>transforms.set(v,i*5));
   buffers.push(transforms);g.instanceCount=instances.length;g.instances=[];
  }
  return g;
 });
 const header=Buffer.from(JSON.stringify({...scene,format:2,groups},(key,value)=>typeof value==='number'?Math.round(value*10000)/10000:value));
 const n=Buffer.alloc(4);n.writeUInt32LE(header.length);fs.writeSync(file,n);fs.writeSync(file,header);
 for(const buffer of buffers)fs.writeSync(file,buffer);
 console.log(name,fs.fstatSync(file).size,'bytes',scene.groups.reduce((sum,g)=>sum+(g.indices?.length??g.count)*Math.max(1,g.instances.length)/3,0),'near triangles');
 fs.closeSync(file);
}

pack('foxes',generateFoxes());
for(let k=0;k<lands.length;k++)pack('land'+k,generate(k));
pack('land-city',generate(1,true));
