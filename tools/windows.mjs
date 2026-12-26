// Bundle the portable C# assembly with the official Windows .NET host and Godot.
// Run after the Mac build, or run this script directly on an x64 Windows machine.
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import {fileURLToPath} from 'node:url';
import {execFileSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
import {cityClips} from '../web/sound.mjs';
process.chdir(fileURLToPath(new URL('../',import.meta.url)));
const win=process.platform==='win32';
const run=(exe,...args)=>execFileSync(exe,args,{stdio:'inherit'});
const node=(...args)=>run(process.execPath,...args);
const dir=p=>fs.mkdirSync(p,{recursive:true});
const copy=(from,to)=>fs.cpSync(from,to,{recursive:true});
const locked=process.argv.includes('--locked');
const compileOnly=process.argv.includes('--compile-only');
const quick=process.argv.includes('--quick');
if(quick){
 assert(win&&!compileOnly,'Use --quick on Windows after a full local build.');
 // Reuse only an up-to-date desktop and browser asset set for C# and shader edits.
 const newest=(...sources)=>Math.max(...['versions.json','tools/desktop-tools.mjs',...sources].map(f=>fs.statSync(f).mtimeMs));
 const geometry=newest('tools/geometry.mjs','tools/valley.mjs'), audio=newest('tools/score.mjs','tools/city-audio.mjs');
 const generated=['foxes.bin',...cityClips.map(id=>id+'.wav')];
 const cityFile='game/Data/land-city.bin';
 assert(fs.existsSync(cityFile)&&fs.statSync(cityFile).mtimeMs>=Math.max(geometry,fs.statSync('tools/city.mjs').mtimeMs),
  'Missing or stale city. Run node tools/geometry.mjs.');
 for(let w=0;w<5;w++){
  generated.push('land'+w+'.bin','music'+w+'.ogg');
  for(const name of ['dawn','night','dusk','storm','zen','echo','harp'])generated.push('Sound/'+name+w+'.ogg');
 }
 for(const f of generated){
  const file=path.join('game/Data',f);
  assert(fs.existsSync(file)&&fs.statSync(file).mtimeMs>=(f.endsWith('.bin')?geometry:audio)&&fs.statSync(file).size>0,
   'Missing or stale '+file+'. Run node tools/windows.mjs --locked first.');
 }
}
if(compileOnly&&!win)throw Error('Use bash tools/compile.sh on macOS.');
if(win&&!compileOnly&&!quick)node('tools/versions.mjs',locked?'install':'update');
const lock=JSON.parse(fs.readFileSync('versions.json','utf8')),meta=lock.windows;
assert.equal(lock.godot.version,meta.godot.version);
assert.equal(lock.dotnet.version,meta.dotnet.version);
assert.equal(meta.runtime.version.split('.')[0],meta.dotnet.version.split('.')[0]);
const cache='.tools/windows';
dir(cache);
function fetchArchive(name){
 const data=meta[name],dest=cache+'/'+name+'-'+data.version,archive=dest+'.zip';
 if(compileOnly||quick){
  if(!fs.existsSync(dest))throw Error('Missing '+dest+'. Run node tools/windows.mjs --locked first.');
  return path.resolve(dest);
 }
 if(!fs.existsSync(archive)){
  run('curl','-fsSL','--retry','2','--output',archive+'.part',data.url);
  fs.renameSync(archive+'.part',archive);
 }
 const hash=createHash(data.algorithm).update(fs.readFileSync(archive)).digest('hex');
 assert.equal(hash,data.hash,'Unexpected archive hash for '+name);
 dir(dest);
 if(win)run('tar.exe','-xf',archive,'-C',dest);
 else run('unzip','-qo',archive,'-d',dest);
 console.log('Verified',name,data.version);
 return path.resolve(dest)
}
const godot=fetchArchive('godot');
const exe=fs.readdirSync(godot,{recursive:true}).find(file=>/_mono_win64\.exe$/i.test(file));
assert(exe,'Godot Windows executable missing');
const engine=path.dirname(path.join(godot,exe));
if(win){
 const sdk=fetchArchive('dotnet');
 const packages=path.join(engine,'GodotSharp/Tools/nupkgs');
 const sdkPackage=path.join(packages,'Godot.NET.Sdk.'+meta.godot.version+'.nupkg');
 if(!fs.existsSync(sdkPackage))throw Error('Missing '+sdkPackage+'. Run node tools/windows.mjs --locked.');
 console.log('Godot SDK:',sdkPackage);
 if(!compileOnly){
  dir('game/Data');dir('build');
  if(!quick){node('tools/geometry.mjs');node('tools/score.mjs','--ogg');}
  node('tools/web.mjs');
  if(!quick)node('tools/check.mjs','--ogg');
 }
 process.env.DOTNET_ROOT=sdk;process.env.DOTNET_CLI_HOME=path.resolve(cache,'cli');
 process.env.NUGET_PACKAGES=path.resolve(cache,'nuget');
 process.env.DOTNET_CLI_TELEMETRY_OPTOUT='1';
 process.env.DOTNET_GENERATE_ASPNET_CERTIFICATE='false';
 // MSBuild resolves the Godot SDK before restore processes --configfile.
 process.env.EMBER_GODOT_NUPKGS=packages;
 run(path.join(sdk,'dotnet.exe'),'build','game/Ember.csproj','--disable-build-servers');
 if(compileOnly)process.exit(0);
}
const runtime=fetchArchive('runtime');
node('tools/icons.mjs');
using work=fs.mkdtempDisposableSync(path.join(win?path.resolve(cache):os.tmpdir(),'ember-windows-'));
const stage=work.path;
const out=path.join(stage,'Ember'),project=path.join(out,'Valley');
dir(project);
const assembly='.godot/mono/temp/bin/Debug';
node('tools/desktop-data.mjs',project);
for(const file of ['Shaders','Source','Valley.tscn','Ember.csproj','project.godot'])copy('game/'+file,path.join(project,file));
dir(path.join(project,assembly));
for(const file of fs.readdirSync('game/'+assembly).filter(f=>/\.(dll|json)$/.test(f)))copy('game/'+assembly+'/'+file,path.join(project,assembly,file));
const deps=JSON.parse(fs.readFileSync(path.join(project,assembly,'Ember.deps.json')));
assert(!deps.runtimeTarget.name.includes('/'),'Ember must be platform-neutral');
assert(deps.libraries['GodotSharp/'+meta.godot.version]);
copy(runtime,path.join(out,'dotnet'));copy(engine,path.join(out,'engine'));
const start=['@echo off','setlocal','cd /d "%~dp0"','set "DOTNET_ROOT=%~dp0dotnet"','set "DOTNET_ROOT_X64=%DOTNET_ROOT%"','set "PATH=%DOTNET_ROOT%;%PATH%"','start "" "%~dp0engine\\'+path.basename(exe)+'" --path "%~dp0Valley"'];
fs.writeFileSync(path.join(out,'Ember.cmd'),start.join('\r\n')+'\r\n');
node('tools/windows/launcher.mjs',path.basename(exe),path.join(stage,'Ember.exe'));
copy(path.join(stage,'Ember.exe'),path.join(out,'Ember.exe'));
fs.writeFileSync(path.join(out,'Ember-D3D12.cmd'),'@echo off\r\nstart "" "%~dp0Ember.exe" --rendering-driver d3d12\r\n');
// Portable test entry point, isolated from the player's journal. No SDK or shell addons.
const testLaunch=start.at(-1).replace('start ""','start "" /wait');
fs.writeFileSync(path.join(out,'Ember-Benchmark.cmd'),[...start.slice(0,-1),
 'set "REPORT=%TEMP%\\Ember-benchmark-%RANDOM%-%RANDOM%"',
 'mkdir "%REPORT%" || exit /b 1',
 testLaunch+' --log-file "%REPORT%\\engine.log" --resolution 1920x1152 --audio-driver Dummy -- --capture "%REPORT%" --benchmark-only %*',
 'if errorlevel 1 exit /b 1',
 'if not exist "%REPORT%\\benchmark.json" exit /b 1',
 'echo "%REPORT%\\benchmark.json"'
].join('\r\n')+'\r\n');
const profileChecks=['write','read'].flatMap(mode=>[
 testLaunch+' --log-file "%REPORT%\\'+mode+'.log" --resolution 900x720 --audio-driver Dummy -- --capture "%REPORT%" --'+mode+'-profile',
 'if errorlevel 1 goto failed',
 'findstr /c:"ERROR:" /c:"Leaked instance" "%REPORT%\\'+mode+'.log" >nul && goto failed',
 'findstr /c:"Ember profile:" "%REPORT%\\'+mode+'.log" >nul || goto failed'
]);
const test=[...start.slice(0,-1),
 'set "REPORT=%TEMP%\\Ember-test-%RANDOM%-%RANDOM%"',
 'mkdir "%REPORT%" || exit /b 1',
 'echo Ember - GPU test and benchmark. Leave the game in the foreground.',
 start.at(-1).replace('start ""','start "" /wait')+' --log-file "%REPORT%\\engine.log" --resolution 1920x1152 --audio-driver Dummy -- --capture "%REPORT%"',
 'if errorlevel 1 goto failed',
 'if not exist "%REPORT%\\benchmark.json" goto failed',
 'findstr /c:"ERROR:" /c:"Leaked instance" "%REPORT%\\engine.log" >nul && goto failed',
 'findstr /c:"Ember test: automatic Retina" "%REPORT%\\engine.log" >nul || goto failed',
 'findstr /c:"Ember test: fullscreen" "%REPORT%\\engine.log" >nul || goto failed',
 ...profileChecks,
 testLaunch+' --log-file "%REPORT%\\intro.log" --resolution 1440x864 --audio-driver Dummy -- --capture "%REPORT%" --intro-test',
 'if errorlevel 1 goto failed',
 'findstr /c:"ERROR:" /c:"Leaked instance" "%REPORT%\\intro.log" >nul && goto failed',
 'findstr /c:"cold start, saved world" "%REPORT%\\intro.log" >nul || goto failed',
 'findstr /c:"keyboard, controller and mouse skip" "%REPORT%\\intro.log" >nul || goto failed',
 testLaunch+' --log-file "%REPORT%\\field.log" --resolution 1600x960 --audio-driver Dummy -- --capture "%REPORT%" --guide-test',
 'if errorlevel 1 goto failed',
 'findstr /c:"ERROR:" /c:"Leaked instance" "%REPORT%\\field.log" >nul && goto failed',
 'findstr /c:"50 landmarks, 12 fruits" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"Stadsrand, five cards" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"coat weather, tree cover" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"Stadsrand journal and position across a restart OK" "%REPORT%\\read.log" >nul || goto failed',
 'findstr /c:"5 foxes, 4 paths per visitor" "%REPORT%\\read.log" >nul || goto failed',
 'findstr /c:"mine, 5 mineral" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"70 distinct paw sounds" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"waterfalls" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"ice footsteps" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"eight crystal cave returns" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"32 meditation unlock patterns" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"four-note echo, interruption, pause and mute OK" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"two-door scent OK" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"full timers, pause, resume and exercise selection OK" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"fifteen exercise screens in NL, EN and FR OK" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"follow scent on foot and quick travel to five passages OK" "%REPORT%\\field.log" >nul || goto failed',
 'findstr /c:"cave crossing, autosave and restart at Moon Lake OK" "%REPORT%\\read.log" >nul || goto failed',
 'findstr /c:"fresh process and 30 portraits OK" "%REPORT%\\read.log" >nul || goto failed',
 'echo Completed. See benchmark.json in "%REPORT%"',
 'start "" explorer.exe "%REPORT%"',
 'exit /b 0',
 ':failed','echo Test failed. Inspect logs in "%REPORT%"','pause','exit /b 1'];
fs.writeFileSync(path.join(out,'Ember-Test.cmd'),test.join('\r\n')+'\r\n');
for(const f of ['Ember.exe','dotnet/dotnet.exe','engine/'+path.basename(exe)]){
 const buf=fs.readFileSync(path.join(out,f));
 assert.equal(buf.readUInt16LE(buf.readUInt32LE(60)+4),0x8664,'Expected x64 PE binary');
}
const dest=path.resolve('build/Ember-Windows-x64.zip');
const tempZip=path.join(stage,'Ember.zip');
if(win)run('tar.exe','-a','-cf',tempZip,'-C',stage,'Ember');
else execFileSync('zip',['-qr',tempZip,'Ember'],{cwd:stage});
fs.copyFileSync(tempZip,dest);
console.log('Portable x64 build:',dest);
