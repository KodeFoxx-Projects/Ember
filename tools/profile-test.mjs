// Run two launches using a new save directory. Never consume a player's journal.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
process.chdir(fileURLToPath(new URL('../',import.meta.url)));
const windows=process.platform==='win32';
const app=path.resolve(process.env.EMBER_APP||(windows?'build/Windows-x64/Ember':'build/Ember.app'));
const executable=path.join(app,windows?'Ember.exe':'Contents/MacOS/Ember');
const {tag}=JSON.parse(fs.readFileSync('game/Data/release.json','utf8'));
fs.mkdirSync('artifacts',{recursive:true});
const dir=fs.mkdtempSync(path.resolve('artifacts/profile-'));
console.log('Test journal and portraits',dir);
function launch(mode){
 // The native Windows launcher does not inherit the parent's output handles.
 const file=path.join(dir,mode+'.log');
 const proc=spawnSync(executable,
  ['--resolution','900x720','--audio-driver','Dummy',...(windows?['--log-file',file]:[]),
   '--','--capture',dir,'--'+mode+'-profile'],
  {encoding:'utf8',timeout:120000,windowsHide:true,env:windows?{...process.env,APPDATA:dir}:process.env});
 if(proc.error)throw proc.error;
 const log=windows?fs.readFileSync(file,'utf8'):proc.stdout+'\n'+proc.stderr;
 if(!windows)fs.writeFileSync(file,log);
 console.log(log.split('\n').filter(line=>/Ember (profile|test|encounter \d+):|ERROR:/.test(line)).join('\n'));
 assert.equal(proc.status,0);
 assert.doesNotMatch(log,/ERROR:|Leaked instance|WARNING:/);
 const line=log.split('\n').find(l=>l.startsWith('Ember profile: '+tag+' '));
 assert(line);
 const openings=line.split(' ').at(-2).split(',');
 assert(new Set(openings).size===3&&!openings.includes('None'));
 if(mode==='read'){
  assert.match(log,/four hunger and stamina profiles across a restart OK/);
  assert.match(log,/cave crossing, autosave and restart at Moon Lake OK/);
  assert.match(log,/live paw washing, sleep, butterfly on nose and robin on head OK/);
  assert.match(log,/fresh process and 30 portraits OK/);
  assert.match(log,/Stadsrand journal and position across a restart OK/);
  assert.match(log,/5 foxes, 4 paths per visitor/);
 }
 return line;
}
assert.equal(launch('write'),launch('read'));
const shots=fs.readdirSync(dir).filter(p=>p.endsWith('.png'));
assert.equal(shots.length,30);
assert.equal(new Set(shots.map(p=>createHash('sha256').update(fs.readFileSync(path.join(dir,p))).digest('hex'))).size,30);
console.log('Restart and all 30 distinct portraits passed on '+tag);
