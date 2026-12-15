import {execFileSync} from 'node:child_process';
import path from 'node:path';
import fs from 'node:fs';
import {desktopTool} from '../desktop-tools.mjs';
const [exe,out]=process.argv.slice(2);
if(!/^Godot_[a-zA-Z0-9._-]+_mono_win64\.exe$/.test(exe))throw Error('Unexpected engine filename');
const cache=path.resolve('.tools/zig-cache');
fs.mkdirSync(cache,{recursive:true});
execFileSync(desktopTool('zig'),['cc','-target','x86_64-windows-gnu','-Os','-s','-municode','-Wl,--subsystem,windows',
 '-DENGINE_NAME=L"'+exe+'"','tools/windows/launcher.c','tools/windows/Ember.rc','-luser32','-o',out],
 {stdio:'inherit',env:{...process.env,TMP:cache,TEMP:cache,ZIG_GLOBAL_CACHE_DIR:cache,ZIG_LOCAL_CACHE_DIR:cache}});
const binary=fs.readFileSync(out);
const ico=fs.readFileSync('build/Ember.ico');
for(let i=0;i<ico.readUInt16LE(4);i++){
 const entry=6+i*16,start=ico.readUInt32LE(entry+12);
 if(!binary.includes(ico.subarray(start,start+ico.readUInt32LE(entry+8))))throw Error('Missing Ember icon size '+(ico[entry]||256));
}
for(const name of ['NvOptimusEnablement','AmdPowerXpressRequestHighPerformance'])
 if(!binary.includes(name))throw Error('Missing GPU export '+name);
