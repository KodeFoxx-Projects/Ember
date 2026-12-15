// Both desktop packagers use the same transparent master and locked scaler.
import fs from 'node:fs';
import {execFileSync} from 'node:child_process';
import assert from 'node:assert/strict';
import {fileURLToPath} from 'node:url';
import {desktopTool} from './desktop-tools.mjs';

process.chdir(fileURLToPath(new URL('../',import.meta.url)));
fs.mkdirSync('build',{recursive:true});
const master='game/Data/Ember.png', source=fs.readFileSync(master);
assert(source.readUInt32BE(16)>=1024&&source.readUInt32BE(16)===source.readUInt32BE(20)&&source[25]===6,'Expected square RGBA master');
const ffmpeg=desktopTool('ffmpeg');
const scaled=new Map();
function png(n,mac=false){
 const key=(mac?'mac':'win')+n;
 if(!scaled.has(key)){
  // Leave room around the tile in the Dock. Use the full icon area in Explorer.
  const side=mac?Math.round(n*.85/2)*2:n;
  const filter='scale='+side+':'+side+':flags=lanczos,format=rgba'+
   (mac?',pad='+n+':'+n+':(ow-iw)/2:(oh-ih)/2:color=black@0':'');
  const bytes=execFileSync(ffmpeg,['-v','error','-i',master,'-vf',filter,
   '-frames:v','1','-c:v','png','-f','image2pipe','pipe:1'],{maxBuffer:8*1024*1024});
  assert.equal(bytes.readUInt32BE(16),n);
  assert.equal(bytes.readUInt32BE(20),n);
  assert.equal(bytes[25],6);
  scaled.set(key,bytes);
 }
 return scaled.get(key);
}

const sizes=[16,20,24,32,40,48,64,96,128,256];
const table=Buffer.alloc(6+16*sizes.length);
table.writeUInt16LE(1,2);
table.writeUInt16LE(sizes.length,4);
let offset=table.length;
const images=sizes.map((n,i)=>{
 const bytes=png(n),p=6+i*16;
 table[p]=table[p+1]=n===256?0:n;
 table.writeUInt16LE(1,p+4);
 table.writeUInt16LE(32,p+6);
 table.writeUInt32LE(bytes.length,p+8);
 table.writeUInt32LE(offset,p+12);
 offset+=bytes.length;
 return bytes;
});
fs.writeFileSync('build/Ember.ico',Buffer.concat([table,...images]));
fs.writeFileSync('build/Ember.png',png(256));

function chunk(type,payload){
 const header=Buffer.alloc(8);
 header.write(type);header.writeUInt32BE(payload.length+8,4);
 return Buffer.concat([header,payload]);
}
const macSizes={icp4:16,icp5:32,icp6:64,ic07:128,ic08:256,ic09:512,ic10:1024,ic11:32,ic12:64,ic13:256,ic14:512};
const icons=Object.entries(macSizes).map(([id,n])=>chunk(id,png(n,true)));
fs.writeFileSync('build/Ember.icns',chunk('icns',Buffer.concat(icons)));
console.log('Ember.ico (16–256), Ember.png (256) and Ember.icns (16–1024)');
