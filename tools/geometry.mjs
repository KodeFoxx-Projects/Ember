import {generate,generateFoxes,lands} from './valley.mjs';
import fs from 'node:fs';
function pack(name,scene){
 const file=fs.openSync('game/Data/'+name+'.bin','w');
 const header=Buffer.from(JSON.stringify(scene,(key,value)=>key==='bytes'?undefined:typeof value==='number'?Math.round(value*10000)/10000:value));
 const n=Buffer.alloc(4);n.writeUInt32LE(header.length);fs.writeSync(file,n);fs.writeSync(file,header);
 for(let group of scene.groups)fs.writeSync(file,group.bytes);
 fs.closeSync(file);console.log(name,scene.groups.map(g=>g.count* Math.max(1,g.instances.length)/3).reduce((a,b)=>a+b),'triangles')
}

pack('foxes',generateFoxes());
for(let k=0;k<lands.length;k++)pack('land'+k,generate(k));
