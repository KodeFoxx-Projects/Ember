import {execFileSync} from 'node:child_process';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
process.chdir(fileURLToPath(new URL('../',import.meta.url)));
const execute=(exe,...args)=>execFileSync(exe,args,{encoding:'utf8',maxBuffer:12e6});
const curl=(...args)=>execute("curl","-fsSL","--connect-timeout","15","--retry","3",...args);
const api=url=>JSON.parse(curl("--max-time","35",url));
const lock=fs.existsSync('versions.json')?JSON.parse(fs.readFileSync('versions.json')):{};
const windows=process.platform==='win32';
const cache=windows?'.tools/windows':'.tools';
const winAssets={};
fs.mkdirSync(cache,{recursive:true});
const feeds={
 dotnet(){
   const base='https://builds.dotnet.microsoft.com/dotnet/release-metadata/';
   const index=api(base+'releases-index.json')['releases-index'];
   const ch=index.find(x=>x['support-phase']==='active' && !x['latest-sdk'].includes('-'));
   const rel=api(base+ch['channel-version']+'/releases.json');
   const sdk=rel.releases.flatMap(r=>r.sdks||[r.sdk]).find(s=>s.version===ch['latest-sdk']);
   const runtime=rel.releases.find(r=>r.runtime?.version===sdk['runtime-version'])?.runtime||rel.releases[0].runtime;
   const player=runtime?.files.find(f=>f.url.includes('/dotnet-runtime-')&&f.rid==='win-x64'&&f.url.endsWith('.zip'));
   if(player)winAssets.runtime={version:runtime.version,url:player.url,hash:player.hash.toLowerCase(),algorithm:'sha512'};
   const win=sdk.files.find(f=>f.rid==='win-x64'&&f.url.endsWith('.zip'));
   if(win)winAssets.dotnet={version:sdk.version,url:win.url,hash:win.hash.toLowerCase(),algorithm:'sha512'};
   const file=sdk.files.find(f=>f.rid==='osx-arm64'&&f.url.endsWith('.tar.gz'));
   return {version:sdk.version,url:file.url,hash:file.hash.toLowerCase(),algorithm:'sha512'};
 },
 godot(){
   const data=api("https://api.github.com/repos/godotengine/godot-builds/releases/latest");
   const win=data.assets.find(a=>/stable_mono_win64.zip$/.test(a.name));
   const file=data.assets.find(a=>/stable_mono_macos\.(arm64|universal)\.zip$/.test(a.name));
   if(!file)throw Error(data.tag_name+' has no macOS .NET arm64 download');
   const v=data.tag_name.split('-')[0];
   if(win)winAssets.godot={version:v.split('.').length===2?v+'.0':v,url:win.browser_download_url,hash:win.digest?.split(':')[1],algorithm:'sha256'};
   return {version:v.split('.').length===2?v+'.0':v,url:file.browser_download_url,hash:file.digest?.split(':')[1],algorithm:'sha256'};
 },
 three(){
   const data=api("https://registry.npmjs.org/three/latest");
   return {version:data.version,url:data.dist.tarball,algorithm:"sha512",hash:Buffer.from(data.dist.integrity.split('-')[1],"base64").toString("hex")};
 }
};
const mode=process.argv[2]||'check';
for(const [name,query] of Object.entries(feeds)){
 try {
  const pkg=mode==='install'?lock[name]:query();
  if(windows&&name!=='three'){
   if(mode==='install')Object.assign(winAssets,lock.windows);
   if(!winAssets[name]?.hash||winAssets[name].version!==pkg.version)throw Error('Missing matching Windows x64 release');
   if(mode==='check'&&lock[name]?.version!==pkg.version)process.exitCode=2;
   lock[name]=pkg;
   continue;
  }
  console.log(name,lock[name]?.version||'—','→',pkg.version,pkg.url);
  if(mode==='check'){
    if(pkg.version!==lock[name]?.version)process.exitCode=2;
    continue;
  }
  if(!['update','install'].includes(mode)) throw Error('Use check, update or install');
  const installed={
    dotnet:cache+'/dotnet-'+pkg.version+'/dotnet',
    godot:cache+'/godot-'+pkg.version+'/Godot_mono.app/Contents/MacOS/Godot',
    three:'web/vendor/three.module.js'
  };
  if(mode==='update'&&pkg.version===lock[name]?.version&&pkg.hash===lock[name]?.hash&&fs.existsSync(installed[name])&&(name!=='three'||fs.existsSync('web/vendor/three.core.js')))continue;
  const archive=path.resolve(cache,name+'-'+pkg.version+(name==='godot'?'.zip':'.tar.gz'));
  if(!fs.existsSync(archive))curl('--output',archive+'.part',pkg.url);
  const source=fs.existsSync(archive)?archive:archive+'.part';
  const digest=createHash(pkg.algorithm).update(fs.readFileSync(source)).digest('hex');
  if(!pkg.hash||digest!==pkg.hash)throw Error('Missing or invalid checksum: '+digest);
  if(source!==archive)fs.renameSync(source,archive);
  const dest=cache+'/'+name+'-'+pkg.version;
  fs.mkdirSync(dest,{recursive:true});
  if(name==='godot')execute('unzip','-qo',archive,'-d',dest);
  else if(name==='dotnet')execute('tar','-xzf',archive,'-C',dest);
  else {
    execute('tar','-xzf',archive,'-C',dest);
    for(const f of ['three.module.js','three.core.js','LICENSE']){
      fs.copyFileSync(dest+'/package/'+(f==='LICENSE'?'':'build/')+f,'web/vendor/'+f);
    }
  }
  lock[name]=pkg;
 } catch(e) {console.error(name,e.message);process.exitCode=1;}
}

if(mode!=='check' && !process.exitCode && lock.dotnet && lock.godot && lock.three){
 const {dotnet:d,godot:g}=lock;
 if(winAssets.godot?.hash&&winAssets.dotnet?.hash)lock.windows=winAssets;
 fs.writeFileSync('versions.json',JSON.stringify(lock,null,2)+'\n');
 fs.writeFileSync('global.json',JSON.stringify({sdk:{version:d.version,rollForward:'disable',allowPrerelease:false}},null,2)+'\n');
 const replace=(file,re,value)=>fs.writeFileSync(file,fs.readFileSync(file,'utf8').replace(re,value));
 replace('game/Ember.csproj',/Godot.NET.Sdk\/[0-9.]+/,'Godot.NET.Sdk/'+g.version);
 replace('game/Ember.csproj',/net\d+\.0/,'net'+d.version.split('.')[0]+'.0');
 replace('NuGet.Config',/\.tools\/.*?Godot_mono.app/,'.tools/godot-'+g.version+'/Godot_mono.app');
 replace('game/project.godot',/PackedStringArray\("[0-9.]+"/,'PackedStringArray("'+g.version.split('.').slice(0,2).join('.')+'"');
}
