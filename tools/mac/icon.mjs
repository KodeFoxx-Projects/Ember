import fs from 'node:fs';
function chunk(type,payload){
 const header=Buffer.alloc(8);header.write(type);header.writeUInt32BE(payload.length+8,4);
 return Buffer.concat([header,payload]);
}
const sizes={icp4:16,icp5:32,icp6:64,ic07:128,ic08:256,ic09:512,ic10:1024,ic11:32,ic12:64,ic13:256,ic14:512};
const images=Object.entries(sizes).map(([id,n])=>{
 const retina=n===1024||Number(id.slice(2))>=11;
 const s=retina?n/2:n;
 return chunk(id,fs.readFileSync('build/Ember.iconset/icon_'+s+'x'+s+(retina?'@2x':'')+'.png'));
});
fs.writeFileSync('build/Ember.icns',chunk('icns',Buffer.concat(images)));
