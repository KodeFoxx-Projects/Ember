import fs from 'node:fs';
import {clips} from '../web/sound.mjs';
const read=p=>fs.readFileSync(p,'utf8');
const moduleUri=code=>'data:text/javascript;base64,'+Buffer.from(code).toString('base64');
// A file:// worker has an opaque origin and no access to the page import
// map. Inline these three files in dependency order, with no module fetches.
const worker="'use strict';\n"+['tools/city.mjs','tools/valley.mjs','web/worldworker.mjs']
 .map(path=>read(path).replace(/^import .* from '.*';\r?$/gm,'').replace(/^export /gm,'')).join('\n');
const imports={
 'three/core':moduleUri(read('web/vendor/three.core.js')),
 three:moduleUri(read('web/vendor/three.module.js').replaceAll("'./three.core.js'","'three/core'")),
 city:moduleUri(read('tools/city.mjs')),
 world:moduleUri(read('tools/valley.mjs').replace("'./city.mjs'","'city'")),
 sound:moduleUri(read('web/sound.mjs'))
};
const tracks=Object.fromEntries(fs.readdirSync('game/Data').filter(s=>s.endsWith('.wav')).map(s=>[s.slice(0,-4),'data:audio/wav;base64,'+fs.readFileSync('game/Data/'+s).toString('base64')]));
for(const name of fs.readdirSync('game/Data/Guide').filter(n=>n.endsWith('.ogg')))
 tracks['Guide/'+name.slice(0,-4)]='data:audio/ogg;base64,'+fs.readFileSync('game/Data/Guide/'+name).toString('base64');
// Only the ten short effects used by the browser. The desktop recordings
// remain stereo. The offline copy uses a mono mix without the silent tails.
for(const [id,seconds] of Object.entries(clips)){
 const wav=fs.readFileSync('game/Data/Sound/'+id+'.wav');
 if(wav.toString('ascii',36,40)!=='data'||wav.readUInt16LE(20)!==1||wav.readUInt16LE(22)!==2||wav.readUInt16LE(34)!==16)
  throw new Error('Expected stereo PCM16 for '+id);
 const rate=wav.readUInt32LE(24),n=Math.min(Math.round(rate*seconds),(wav.length-44)/4);
 const mono=Buffer.alloc(44+2*n);
 wav.copy(mono,0,0,44);
 mono.writeUInt32LE(mono.length-8,4);mono.writeUInt16LE(1,22);
 mono.writeUInt32LE(rate*2,28);mono.writeUInt16LE(2,32);mono.writeUInt32LE(2*n,40);
 for(let i=0;i<n;i++)mono.writeInt16LE((wav.readInt16LE(44+4*i)+wav.readInt16LE(46+4*i))>>1,44+2*i);
 tracks['Sound/'+id]='data:audio/wav;base64,'+mono.toString('base64');
}
const patterns=JSON.parse(read('game/Data/breathing.json'));
const models=JSON.parse(read('game/Data/resident-models.json'));
const catalog=read('game/Data/locale.txt');
const field=read('game/Data/fieldnotes.txt');
const play=read('web/play.mjs').replace("'./vendor/three.module.js'", "'three'").replace("'../tools/valley.mjs'", "'world'")
 .replace(/'\.\/(\w+)\.mjs'/g,(_,name)=>{
   imports[name]??=moduleUri(read('web/'+name+'.mjs'));return "'"+name+"'";
 });
const html=read('web/index.html').replace('<head>','<head><meta name="version" content="'+JSON.parse(read('game/Data/release.json')).tag+'">').replace('<!-- importmap -->',()=>'<script type="importmap">'+JSON.stringify({imports})+'</script><script>window.emberWorldWorker='+JSON.stringify(worker)+'</script>')
 .replace(/<link rel="stylesheet" href="(\w+)\.css">/g,(_,name)=>'<style>'+read('web/'+name+'.css')+'</style>')
 .replace(/<script type="module">import .*<\/script>/,()=>'<script>window.emberCatalog='+JSON.stringify(catalog)+';window.emberField='+JSON.stringify(field)+';window.emberModels='+JSON.stringify(models)+';window.emberPatterns='+JSON.stringify(patterns)+';window.tracks='+JSON.stringify(tracks)+'</script><script type="module">'+play+'\nstart();</script>')
 .replace('</body>',()=>'<!-- '+read('web/vendor/LICENSE')+' -->\n</body>');
fs.mkdirSync('build',{recursive:true});fs.writeFileSync('build/Ember.html',html);
