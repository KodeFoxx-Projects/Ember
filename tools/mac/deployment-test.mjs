import assert from 'node:assert/strict';
import {deployment,checkDeployment} from './deployment.mjs';
import {readdirSync,readFileSync,statSync} from 'node:fs';
import {join} from 'node:path';

const thin=Buffer.alloc(56);
for(const [offset,value] of [[0,0xfeedfacf],[4,0x100000c],[16,1],[20,24],[32,50],[36,24],[40,1],[44,14<<16]])
 thin.writeUInt32LE(value,offset);
assert.equal(deployment(thin,'arm64'),14<<16);
const universal=Buffer.alloc(104);
for(const [offset,value] of [[0,0xcafebabe],[4,2],[8,0x1000007],[28,0x100000c],[36,48],[40,56]])
 universal.writeUInt32BE(value,offset);
thin.copy(universal,48);
assert.equal(deployment(universal,'universal'),14<<16);
thin.writeUInt32LE(0x1000007,4);
assert.throws(()=>deployment(thin,'Intel'),/arm64/);
assert.throws(()=>checkDeployment('',[],'14.0','15.0'),/Godot/);
console.log('Mach-O arm64, universal and unsupported architecture checks OK.');
// Optional offline check on an extracted release, even from Windows.
for(const root of process.argv.slice(2)){
 const minimum=dir=>readFileSync(join(root,dir,'Info.plist'),'utf8')
  .match(/<key>LSMinimumSystemVersion<\/key>\s*<string>([\d.]+)<\/string>/)[1];
 const godot='Contents/Resources/Godot_mono.app/Contents';
 const dotnet='Contents/Resources/dotnet';
 const files=['Contents/MacOS/Ember',godot+'/MacOS/Godot',dotnet+'/dotnet',
  ...readdirSync(join(root,dotnet),{recursive:true}).filter(x=>x.endsWith('.dylib')).map(x=>join(dotnet,x))];
 for(const f of files)assert(statSync(join(root,f)).isFile());
 checkDeployment(root,files,minimum('Contents'),minimum(godot));
}
