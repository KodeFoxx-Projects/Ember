// node tools/city-audio-test.mjs [--web] after score.mjs. No GPU or speakers.
import fs from 'node:fs';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {resolve} from 'node:path';
import {cityClips} from '../web/sound.mjs';
import {cityAudio} from './city-audio.mjs';

const tracks={},seconds=[17,13,5,6];
cityAudio(24000,(id,samples,level)=>{
 const wav=fs.readFileSync('game/Data/'+id+'.wav');
 const count=12000*seconds[cityClips.indexOf(id)];
 assert.equal(wav.readUInt16LE(20),1);
 assert.equal(wav.readUInt16LE(22),1);
 assert.equal(wav.readUInt32LE(24),12000);
 assert.equal(wav.readUInt16LE(34),16);
 assert.equal(wav.readUInt32LE(40),count*2);
 assert.equal(wav.length,44+count*2);
 assert.equal(samples.length,count*2);
 const value=i=>wav.readInt16LE(44+2*i)/32768;
 let peak=0,maxDelta=0,power=0,bias=0;
 for(let i=0;i<count;i++){
  const y=value(i);
  peak=Math.max(peak,Math.abs(y));
  if(i)maxDelta=Math.max(maxDelta,Math.abs(y-value(i-1)));
  power+=y*y;bias+=y;
 }
 const rms=Math.sqrt(power/count),edge=Math.abs(value(0)-value(count-1));
 assert(peak<level&&peak>level-.001&&rms>.025&&Math.abs(bias/count)<.001,id+' level');
 assert(edge<maxDelta*.15,id+' seam');
 console.log(id,count/12000+'s','peak',peak.toFixed(3),'RMS',rms.toFixed(3),'seam',edge.toFixed(4));
 tracks[id]='data:audio/wav;base64,'+wav.toString('base64');
});
assert.deepEqual(Object.keys(tracks),cityClips);
if(process.argv.includes('--web')){
 const {chromium}=createRequire(resolve('.tools/webtest/browser.cjs'))('playwright-core');
 const browser=await chromium.launch({args:['--disable-gpu','--mute-audio']});
 try{
  const page=await browser.newPage();
  await page.setContent('<button>Start</button>');
  const code='data:text/javascript;base64,'+fs.readFileSync('web/sound.mjs').toString('base64');
  await page.evaluate(async({tracks,code})=>{
   window.tracks=tracks;
   const {citySounds}=await import(code);
   const started=[],gains=[],pans=[];
   class Probe extends AudioContext{
    createGain(){const g=super.createGain();gains.push(g.gain);return g}
    createStereoPanner(){const p=super.createStereoPanner();pans.push(p.pan);return p}
    createBufferSource(){
     const n=super.createBufferSource(),start=n.start.bind(n);
     n.start=()=>{started.push(Math.round(n.buffer.duration));start()};
     return n;
    }
   }
   window.AudioContext=Probe;
   const city=citySounds();
   const sites=[{x:95,z:27},{x:-86,z:41},{x:-90,z:-49},{x:43,z:-65},{x:8,z:81}];
   const update=(x=0,z=13,turn=0,sit=false,cave=false,volume=1,night=1,urban=true)=>
    city.mix(.055,urban,x,z,turn,sites,sit,cave,0,volume,night);
   window.probe={started,gains,pans,update,city};
   document.querySelector('button').onclick=()=>update();
  },{tracks,code});
  await page.click('button');
  await page.waitForFunction(()=>{probe.update();return probe.started.length===2},null,{timeout:5000});
  const readings=await page.evaluate(async()=>{
   const {started,gains,pans,update,city}=probe;
   const wait=ms=>new Promise(r=>setTimeout(r,ms));
   update(-98,-49);await wait(240);
   const right=pans[2].value;
   update(-98,-49,Math.PI);await wait(240);
   const left=pans[2].value;
   update(95,27,0,true);await wait(120);
   const before=started.length;
   update(95,27);await wait(380);
   const full=gains[3].value;
   update(95,27,0,false,true);await wait(380);
   const cave=gains[3].value;
   update(95,27,0,false,false,0);await wait(60);
   const muted=gains.every(g=>g.value===0);
   const first=started.slice();
   update();update(0,13,0,false,false,1,1,false);
   update();city.stop();await wait(60);
   return {first,right,left,before,full,cave,muted,stopped:gains.every(g=>g.value===0)};
  });
  assert.deepEqual(readings.first.slice(0,2).sort(),[13,17]);
  assert.deepEqual(readings.first.slice(2),[5,6]);
  assert.equal(readings.before,3,'no bridge event during rest');
  assert(readings.right>.5&&readings.left<-.5,'tram follows camera');
  assert(readings.full>.28&&readings.cave<.026&&readings.muted&&readings.stopped,'fade and stop');
  console.log('Chromium Web Audio OK',readings);
 }finally{await browser.close()}
}
