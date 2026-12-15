// Build-only dependencies. Neither archive nor executable ships in the game.
import fs from 'node:fs';
import path from 'node:path';
import {execFileSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
const root=fileURLToPath(new URL('../.tools/',import.meta.url));
const win=process.platform==='win32';
const platform=win?'win32-x64':'darwin-arm64';
const zig='zig-'+(win?'x86_64-windows':'aarch64-macos')+'-0.15.2';
const version=win?'4.1.0':'4.1.5';
const tools={
 ffmpeg:{
  url:'https://registry.npmjs.org/@ffmpeg-installer/'+platform+'/-/'+platform+'-'+version+'.tgz',
  sha512:win?'Drt5u2vzDnIONf4ZEkKtFlbvwj6rI3kxw1Ck9fpudmtgaZIHD4ucsWB2lCZBXRxJgXR+2IMSti+4rtM4C4rXgg==':'hYqTiP63mXz7wSQfuqfFwfLOfwwFChUedeCVKkBtl/cliaTM7/ePI9bVzfZ2c+dWu3TqCwLDRWNSJ5pqZl8otA==',
  exe:'package/ffmpeg'+(win?'.exe':'')
 },
 zig:{
  url:'https://ziglang.org/download/0.15.2/'+zig+(win?'.zip':'.tar.xz'),
  sha256:win?'3a0ed1e8799a2f8ce2a6e6290a9ff22e6906f8227865911fb7ddedc3cc14cb0c':'3cc2bab367e185cdfb27501c4b30b1b0653c28d9f73df8dc91488e66ece5fa6b',
  exe:zig+'/zig'+(win?'.exe':'')
 }
};
export function desktopTool(name){
 const t=tools[name],archive=path.join(root,path.basename(t.url)),dest=archive+'.files';
 const exe=path.join(dest,t.exe);
 fs.mkdirSync(root,{recursive:true});
 if(!fs.existsSync(archive)){
  if(process.env.EMBER_OFFLINE==='1')throw Error('Missing cached archive '+archive);
  execFileSync('curl',['-fsSL','--retry','2','--output',archive+'.part',t.url],{stdio:'inherit'});
 }
 const file=fs.existsSync(archive)?archive:archive+'.part';
 const hash=createHash(t.sha512?'sha512':'sha256').update(fs.readFileSync(file)).digest(t.sha512?'base64':'hex');
 if(hash!==(t.sha512||t.sha256))throw Error('Unexpected checksum: '+file);
 if(file!==archive)fs.renameSync(file,archive);
 if(!fs.existsSync(path.join(dest,'.ready'))||!fs.existsSync(exe)){
  fs.mkdirSync(dest,{recursive:true});
  execFileSync(win?'tar.exe':'tar',['-xf',archive,'-C',dest],{stdio:'inherit'});
  fs.accessSync(exe,fs.constants.X_OK);
  fs.writeFileSync(path.join(dest,'.ready'),hash);
 }
 return exe;
}
