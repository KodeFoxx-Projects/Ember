// Read local Godot reports on Windows or macOS. Never send machine data anywhere.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {lands} from './valley.mjs';

const args=process.argv.slice(2);
const paths=args.filter(arg=>!arg.startsWith('--'));
const current=JSON.parse(fs.readFileSync(new URL('../game/Data/release.json',import.meta.url))).tag;
if(!paths.length)paths.push('artifacts/benchmark.json');
const fps=value=>value.toFixed(2).replace('.',',');
for(const input of paths){
 const file=fs.statSync(input).isDirectory()?path.join(input,'benchmark.json'):input;
 const b=JSON.parse(fs.readFileSync(file,'utf8'));
 if(args.includes('--current'))assert.equal(b.build,current,file+' build');
 assert(b.build&&b.gpu&&b.system&&b.width>0&&b.height>0,file+' metadata');
 const high=b.results.some(r=>r.scale==='150%');
 if(args.includes('--supersample'))assert(high,file+' missing 150%');
 if(args.includes('--standard'))assert(!high,file+' expected standard benchmark');
 const scales=high?['150%','100%','83%']:['100%','83%','67%'];
 assert(scales.includes(b.recommendedScale),file+' recommendation');
 const quick=b.mode==='quick';
 assert.equal(b.results.length,(quick?1:lands.length)*scales.length,file+' trial count');
 if(quick)console.log('Koperwoud · snelle meting ·',fps(b.seconds),'s');
 console.log(b.build,b.system,b.gpu,b.width+' × '+b.height,'· advies',b.recommendedScale);
 console.log('| Schaal | Gemiddeld | Laagste gemiddelde | Trage frames | Bloesemdal |');
 console.log('| --- | ---: | ---: | ---: | ---: |');
 for(const scale of scales){
  const rows=b.results.filter(r=>r.scale===scale).sort((a,b)=>a.world-b.world);
  assert.deepEqual(rows.map(r=>r.world),quick?[2]:lands.map((_,i)=>i+1),file+' worlds '+scale);
  assert(rows.every(r=>[r.fps,r.slowFps].every(v=>Number.isFinite(v)&&v>0)),file+' fps '+scale);
  const mean=rows.reduce((sum,r)=>sum+r.fps,0)/rows.length;
  const worst=rows.reduce((a,b)=>a.fps<b.fps?a:b);
  const slow=Math.min(...rows.map(r=>r.slowFps));
  const blossom=rows.find(r=>lands[r.world-1].name==='Bloesemdal');
  console.log('|',scale,'|',fps(mean),'|',fps(worst.fps),lands[worst.world-1].name,'|',fps(slow),'|',blossom?fps(blossom.fps):'—','|');
 }
}
