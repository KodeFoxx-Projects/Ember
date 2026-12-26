// Run on an extracted desktop Valley/Data directory, not the staging tree.
import fs from 'node:fs';
import {join,resolve} from 'node:path';
import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {cityClips} from '../web/sound.mjs';

const source='game/Data',file=(dir,name)=>fs.readFileSync(join(dir,name));
const sha=bytes=>createHash('sha256').update(bytes).digest('hex');
function same(name,expected,actual){
 assert.equal(sha(actual),sha(expected),'Asset verschilt van de bron: '+name);
}
const models='resident-models.json';
const raw=file(source,models),changed=Buffer.from(raw);
changed[0]^=1;
assert.throws(()=>same(models,raw,changed),/Asset verschilt van de bron: resident-models.json/);
const guide=fs.readdirSync(source+'/Guide').filter(n=>n.endsWith('.ogg')).sort();
assert.equal(guide.length,51);
const shared=[models,'breathing.json','fieldnotes.txt','locale.txt','release.json',...guide.map(n=>'Guide/'+n),...cityClips.map(id=>id+'.wav')];
const maps=['foxes','land0','land1','land2','land3','land4','land-city'].map(n=>n+'.bin');
const html=fs.readFileSync('build/Ember.html','utf8');
for(const [name,value] of [['Models',JSON.parse(raw)],['Patterns',JSON.parse(file(source,'breathing.json'))],['Catalog',file(source,'locale.txt').toString()],['Field',file(source,'fieldnotes.txt').toString()]]){
 assert(html.includes('window.ember'+name+'='+JSON.stringify(value)+';'),'Web: '+name);
}
const audio=html.match(/window\.tracks=(\{.*?\})<\/script>/);
assert(audio,'Ontbrekende audiobundel');
const tracks=JSON.parse(audio[1]);
for(const id of cityClips){
 const prefix='data:audio/wav;base64,';
 assert(tracks[id]?.startsWith(prefix),id);
 same(id,file(source,id+'.wav'),Buffer.from(tracks[id].slice(prefix.length),'base64'));
}
for(const name of guide){
 const id='Guide/'+name.slice(0,-4),prefix='data:audio/ogg;base64,';
 assert(tracks[id]?.startsWith(prefix),id);
 same(id,file(source,'Guide/'+name),Buffer.from(tracks[id].slice(prefix.length),'base64'));
}
const map=JSON.parse(html.match(/<script type="importmap">(.*?)<\/script>/)[1]).imports;
// Verify the self-contained file:// generator alongside the main graph.
const worker=JSON.parse(html.match(/<script>window\.emberWorldWorker=(.*?)<\/script>/)[1]);
for(const path of ['tools/city.mjs','tools/valley.mjs','web/worldworker.mjs']){
 const source=fs.readFileSync(path,'utf8').replace(/^import .* from '.*';\r?$/gm,'').replace(/^export /gm,'');
 assert(worker.includes(source),'Incomplete embedded worker: '+path);
}
assert(!/^import /m.test(worker),'worker cannot load external dependencies offline');
new Function(worker); // Compile without running the worker in Node.
for(const name of ['world','city']){
 const code=fs.readFileSync(name==='world'?'tools/valley.mjs':'tools/city.mjs','utf8');
 same(name,Buffer.from(code.replace("'./city.mjs'","'city'")),Buffer.from(map[name].split(',')[1],'base64'));
}
console.log('Web OK: models, breathing, 2 generators, 2 catalogues, 51 recordings, '+cityClips.length+' city sounds. Modified model rejected.');
for(const dir of process.argv.slice(2)){
 assert.notEqual(fs.realpathSync(dir),fs.realpathSync(source));
 for(const name of [...shared,...maps])same(name,file(source,name),file(resolve(dir),name));
 console.log(dir+' OK: '+(shared.length+maps.length)+' files, model SHA-256 '+sha(raw));
}
