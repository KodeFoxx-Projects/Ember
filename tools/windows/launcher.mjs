import {execFileSync} from 'node:child_process';
import path from 'node:path';
import fs from 'node:fs';
import {desktopTool} from '../desktop-tools.mjs';
const [exe,out]=process.argv.slice(2);
if(!/^Godot_[a-zA-Z0-9._-]+_mono_win64\.exe$/.test(exe))throw Error('Unexpected engine filename');
const cache=path.resolve('.tools/zig-cache');
fs.mkdirSync(cache,{recursive:true});
execFileSync(desktopTool('zig'),['cc','-target','x86_64-windows-gnu','-Os','-s','-municode','-Wl,--subsystem,windows',
 '-DENGINE_NAME=L"'+exe+'"','tools/windows/launcher.c','-luser32','-o',out],
 {stdio:'inherit',env:{...process.env,TMP:cache,TEMP:cache,ZIG_GLOBAL_CACHE_DIR:cache,ZIG_LOCAL_CACHE_DIR:cache}});
const binary=fs.readFileSync(out);
for(const name of ['NvOptimusEnablement','AmdPowerXpressRequestHighPerformance'])
 if(!binary.includes(name))throw Error('Missing GPU export '+name);
