import {execFileSync} from 'node:child_process';
import path from 'node:path';
import fs from 'node:fs';
import {desktopTool} from '../desktop-tools.mjs';
const [exe,out]=process.argv.slice(2);
if(!/^Godot_[a-zA-Z0-9._-]+_mono_win64\.exe$/.test(exe))throw Error('Unexpected engine filename');
const cache=path.resolve('.tools/zig-cache');
fs.mkdirSync(cache,{recursive:true});
// The RC step in Zig 0.15 can fail to link its macOS host tool. Emit the
// equivalent compiled resource on the cross-build path. Each RT_GROUP_ICON
// entry replaces the ICO file offset with the ID of an RT_ICON resource.
function iconResources(ico){
 const count=ico.readUInt16LE(4);
 const resources=[];
 function add(type,id,data){
  const record=Buffer.alloc(32+Math.ceil(data.length/4)*4);
  record.writeUInt32LE(data.length);
  record.writeUInt32LE(32,4);
  record.writeUInt16LE(0xffff,8);
  record.writeUInt16LE(type,10);
  record.writeUInt16LE(0xffff,12);
  record.writeUInt16LE(id,14);
  if(type)record.writeUInt16LE(0x1030,20);
  data.copy(record,32);
  resources.push(record);
 }
 add(0,0,Buffer.alloc(0));
 const group=Buffer.alloc(6+count*14);
 ico.copy(group,0,0,6);
 for(let i=0;i<count;i++){
  const p=6+i*16,start=ico.readUInt32LE(p+12);
  ico.copy(group,6+14*i,p,p+12);
  group.writeUInt16LE(i+1,18+14*i);
  add(3,i+1,ico.subarray(start,start+ico.readUInt32LE(p+8)));
 }
 add(14,1,group);
 return Buffer.concat(resources);
}
const ico=fs.readFileSync('build/Ember.ico');
const resource=process.platform==='darwin'?'build/Ember.res':'tools/windows/Ember.rc';
if(process.platform==='darwin')fs.writeFileSync(resource,iconResources(ico));
execFileSync(desktopTool('zig'),['cc','-target','x86_64-windows-gnu','-Os','-s','-municode','-Wl,--subsystem,windows',
 '-DENGINE_NAME=L"'+exe+'"','tools/windows/launcher.c',resource,'-luser32','-o',out],
 {stdio:'inherit',env:{...process.env,TMP:cache,TEMP:cache,ZIG_GLOBAL_CACHE_DIR:cache,ZIG_LOCAL_CACHE_DIR:cache}});
const binary=fs.readFileSync(out);
for(let i=0;i<ico.readUInt16LE(4);i++){
 const entry=6+i*16,start=ico.readUInt32LE(entry+12);
 if(!binary.includes(ico.subarray(start,start+ico.readUInt32LE(entry+8))))throw Error('Missing Ember icon size '+(ico[entry]||256));
}
for(const name of ['NvOptimusEnablement','AmdPowerXpressRequestHighPerformance'])
 if(!binary.includes(name))throw Error('Missing GPU export '+name);
