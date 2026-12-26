// Validate the arm64 slice of every shipped native host and library, including
// the nested Godot bundle and the private .NET runtime. No macOS tools needed.
import {readFileSync} from 'node:fs';
import {join} from 'node:path';
import assert from 'node:assert/strict';

function packed(version){
 const [major,minor=0,patch=0]=version.split('.').map(Number);
 assert(major>=10&&minor>=0&&minor<=255&&patch>=0&&patch<=255,'Ongeldige macOS-versie '+version);
 return major*65536+minor*256+patch;
}
const version=n=>[n>>>16,n>>>8&255,n&255].join('.');
const arm64=0x0100000c;
export function deployment(data,name){
 const magic=data.readUInt32BE();
 if(magic===0xcafebabe||magic===0xcafebabf){
  const wide=magic===0xcafebabf;
  let slice;
  for(let i=0;i<data.readUInt32BE(4);i++){
   const p=8+i*(wide?32:20);
   if(data.readUInt32BE(p)!==arm64||(data.readUInt32BE(p+4)&0xffffff)!==0)continue;
   const offset=wide?Number(data.readBigUInt64BE(p+8)):data.readUInt32BE(p+8);
   const length=wide?Number(data.readBigUInt64BE(p+16)):data.readUInt32BE(p+12);
   slice=data.subarray(offset,offset+length);break;
  }
  assert(slice,name+' mist arm64');data=slice;
 }
 assert(data.readUInt32LE()===0xfeedfacf&&data.readUInt32LE(4)===arm64&&
   (data.readUInt32LE(8)&0xffffff)===0,name+' mist standaard arm64');
 for(let i=0,p=32;i<data.readUInt32LE(16);i++){
  const cmd=data.readUInt32LE(p),size=data.readUInt32LE(p+4);
  assert(size>=8&&p+size<=data.length,name+' heeft een ongeldige Mach-O-opdracht');
  if(cmd===0x32){
   assert(size>=24&&data.readUInt32LE(p+8)===1,name+' is geen macOS-binary');
   return data.readUInt32LE(p+12);
  }
  if(cmd===0x24)return data.readUInt32LE(p+8);
  p+=size;
 }
 throw Error(name+' vermeldt geen macOS-doelversie');
}
export function checkDeployment(root,files,minimum,nested){
 const limit=packed(minimum);
 assert(packed(nested)<=limit,'De Godot-bundel vereist macOS '+nested);
 for(const name of files){
  const v=deployment(readFileSync(join(root,name)),name);
  assert(v<=limit,name+' vereist macOS '+version(v)+' terwijl Ember '+minimum+' vermeldt');
 }
 console.log('OK arm64 · macOS '+minimum+' · '+files.length+' Mach-O');
}
