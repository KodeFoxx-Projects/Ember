// node tools/web-perf.mjs [file] [label] [--stress] [--visible] [--gc]
// Intervals between active WebGL frames on the browser's animation clock.
// These are not physical monitor scanouts. Only foreground frames count.
import {createRequire} from 'node:module';
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {mkdirSync,writeFileSync} from 'node:fs';
import assert from 'node:assert/strict';
const {chromium}=createRequire(resolve('.tools/webtest/browser.cjs'))('playwright-core');
const args=process.argv.slice(2),stress=args.includes('--stress'),gc=args.includes('--gc');
const [file='build/Ember.html',label='current']=args.filter(a=>!a.startsWith('--'));
const channel=process.env.EMBER_BROWSER||undefined,visible=args.includes('--visible')||process.env.EMBER_VISIBLE==='1';
const cpuRate=Number(process.env.EMBER_CPU||1),seconds=Number(process.env.EMBER_SECONDS||12);
assert(!channel||['chrome','msedge','chromium'].includes(channel));
assert(cpuRate>=1&&cpuRate<=20&&seconds>=2&&seconds<=120);
assert(/^[a-zA-Z0-9_-]+$/.test(label));
const out='artifacts/web-perf';
mkdirSync(out,{recursive:true});
// launch() uses a temporary profile, including when using installed Chrome or Edge.
const browser=await chromium.launch({channel,headless:!visible,args:['--mute-audio','--enable-precise-memory-info',
 ...(process.env.EMBER_ANGLE?['--use-angle='+process.env.EMBER_ANGLE]:[]),
 ...(process.env.EMBER_UNCAPPED?['--disable-frame-rate-limit','--disable-gpu-vsync']:[])]});
try{
 const viewport={width:1920,height:1080};
 const deviceScaleFactor=Number(process.env.EMBER_DPR||1);
 const page=await browser.newPage({viewport,deviceScaleFactor});
 await page.bringToFront();
 const cdp=await page.context().newCDPSession(page);
 const collections=[];
 if(gc)cdp.on('Tracing.dataCollected',({value})=>{
  for(const e of value)if(e.ph==='X'&&['MinorGC','MajorGC'].includes(e.name))collections.push([e.name,e.dur/1000]);
 });
 const errors=[];
 page.on('pageerror',e=>errors.push(e.message.slice(0,200)));
 page.on('console',m=>{if(m.type()==='error')errors.push(m.text().slice(0,200))});
 await page.addInitScript(()=>{
  let calls=0,triangles=0,shadow=0,buffer=null;
  const proto=WebGL2RenderingContext.prototype;
  const bind=proto.bindFramebuffer;
  proto.bindFramebuffer=function(target,b){
   if(target!==this.READ_FRAMEBUFFER)buffer=b;
   return bind.apply(this,arguments)
  };
  for(const name of ['drawElements','drawArrays','drawElementsInstanced','drawArraysInstanced']){
   const fn=proto[name],idx=name.includes('Elements')?1:2,inst=name.endsWith('Instanced');
   proto[name]=function(){
    calls++;if(buffer)shadow++;
    if(arguments[0]===this.TRIANGLES)triangles+=arguments[idx]*(inst?arguments[arguments.length-1]:1)/3;
    return fn.apply(this,arguments)
   }
  }
  const raf=requestAnimationFrame.bind(window);
  let cpu=0;
  window.requestAnimationFrame=fn=>raf(t=>{const s=performance.now();fn(t);cpu+=performance.now()-s});
  window.measure=ms=>new Promise((resolve,reject)=>{
   let last,active=0,samples=[],invalid=0,nextHeap=0,stage=-1;
   const heap=[],sizes=[],canvas=document.querySelector('canvas[data-engine]');
   const held=new Set();
   function steer(keys){
    for(const code of held)if(!keys.includes(code)){
     window.dispatchEvent(new KeyboardEvent('keyup',{code}));held.delete(code);
    }
    for(const code of keys)if(!held.has(code)){
     window.dispatchEvent(new KeyboardEvent('keydown',{code,key:code}));held.add(code);
    }
   }
   // Keep the walk and turns time-based, even on a slow GPU. The two
   // diagonal runs have opposite directions to avoid circling at spawn.
   function drive(){
    const phase=ms?Math.floor(active/1500)%4:0;
    if(stage===phase)return;
    stage=phase;
    const side=['ArrowRight','KeyL','ArrowLeft','KeyJ'][phase];
    steer(!ms?['ArrowUp','KeyL']:['ArrowUp','ShiftLeft',side]);
   }
   let updated=performance.now();
   const timer=setInterval(()=>{
    if(performance.now()-updated>30000){
     clearInterval(timer);steer([]);reject(Error('30 s without a focused WebGL frame'));
    }
   },500);
   function tick(t){
    if(document.hidden||!document.hasFocus()){
     if(held.size)steer([]);
     last=undefined;stage=-1;invalid++;
    }else if(calls){
     updated=performance.now();
     if(last!=null&&t>last){
      samples.push([t-last,cpu,calls,triangles,shadow]);active+=t-last;
     }
     if(sizes.at(-1)?.[1]!==canvas.width||sizes.at(-1)?.[2]!==canvas.height)sizes.push([Math.round(active),canvas.width,canvas.height]);
     if(active>=nextHeap&&performance.memory){
      heap.push([Math.round(active),performance.memory.usedJSHeapSize]);nextHeap=active+250;
     }
     last=t;drive();
    }
    calls=triangles=shadow=cpu=0;
    if(ms?active>=ms:samples.length===90){
     clearInterval(timer);steer([]);
     resolve({rows:ms?samples:samples.slice(18),heap,sizes,invalid});
    }else raf(tick);
   }
   raf(tick)
  })
 });
 await page.goto(pathToFileURL(resolve(file)).href);
 await page.locator('#boot').waitFor({state:'hidden',timeout:45000});
 const {gpu,pixels}=await page.evaluate(()=>{
  const gl=document.querySelector('canvas[data-engine]').getContext('webgl2');
  const ext=gl.getExtension('WEBGL_debug_renderer_info');
  return {gpu:ext?gl.getParameter(ext.UNMASKED_RENDERER_WEBGL):'unknown',pixels:[gl.drawingBufferWidth,gl.drawingBufferHeight]};
 });
 const report={file,viewport,deviceScaleFactor,pixels,gpu,browser:browser.version(),channel,visible,
  stress,seconds:stress?seconds:null,cpuRate,gc,uncapped:!!process.env.EMBER_UNCAPPED,routes:{}};
 console.log(gpu,pixels);
 await page.locator('#play').click();
 if(cpuRate>1)await cdp.send('Emulation.setCPUThrottlingRate',{rate:cpuRate});
 for(const [name,key] of [['valley',0],['forest',2],['city',6]]){
  const transitions={};
  if(key){
   for(const [phase,button] of [['map','m'],['travel',String(key)]]){
    const start=performance.now();
    await page.keyboard.press(button);
    await page.evaluate(({phase,key})=>new Promise((resolve,reject)=>{
     let frames=0;
     const timer=setTimeout(()=>reject(Error('30 s without foreground transition frames')),30000);
     function tick(){
      const menu=document.getElementById('menu');
      const arrived=phase==='map'?menu.open:!menu.open&&document.getElementById('name').textContent===document.getElementById('destination'+key).children[1].textContent;
      if(arrived&&!document.hidden&&document.hasFocus()&&++frames===2){clearTimeout(timer);resolve()}
      else requestAnimationFrame(tick);
     }
     requestAnimationFrame(tick);
    }),{phase,key});
    transitions[phase]=Math.round(performance.now()-start);
   }
  }
  if(!stress)await page.waitForTimeout(500);
  if(gc){
   collections.length=0;
   await cdp.send('Tracing.start',{categories:'v8,disabled-by-default-v8.gc',transferMode:'ReportEvents'});
  }
  const {rows,heap,sizes,invalid}=await page.evaluate(ms=>window.measure(ms),stress?seconds*1000:0);
  if(gc){
   const done=new Promise(r=>cdp.once('Tracing.tracingComplete',r));
   await cdp.send('Tracing.end');await done;
  }
  const buffer=await page.locator('canvas[data-engine]').evaluate(c=>[c.width,c.height]);
  const pct=(j,p=.5)=>+rows.map(r=>r[j]).sort((a,b)=>a-b)[Math.ceil(rows.length*p)-1].toFixed(2);
  const stats={fps:+(1000*rows.length/rows.reduce((s,r)=>s+r[0],0)).toFixed(1),medianMs:pct(0),p95Ms:pct(0,.95),cpuMs:pct(1),calls:pct(2),triangles:pct(3),offscreen:pct(4),over25ms:rows.filter(r=>r[0]>25).length};
  const slow=rows.map(r=>r[0]).sort((a,b)=>b-a).slice(0,Math.ceil(rows.length*.01));
  Object.assign(stats,{frames:rows.length,p99Ms:pct(0,.99),worstMs:+slow[0].toFixed(2),cpuP95Ms:pct(1,.95),
   low1Fps:+(1000*slow.length/slow.reduce((a,b)=>a+b)).toFixed(1),over50ms:rows.filter(r=>r[0]>50).length,
   discarded:invalid,resizes:sizes.length-1,heapPeakMB:heap.length?+(Math.max(...heap.map(r=>r[1]))/1048576).toFixed(1):null},
   gc?{gcEvents:collections.length,gcMs:+collections.reduce((s,r)=>s+r[1],0).toFixed(2)}:{},transitions,{buffer});
  console.log(name,JSON.stringify(stats));
  report.routes[name]={stats,rows,heap,sizes,collections:gc?[...collections]:undefined};
  await page.screenshot({path:out+'/'+label+'-'+name+'.png'});
 }
 assert.deepEqual(errors,[]);
 writeFileSync(out+'/'+label+'.json',JSON.stringify(report));
}finally{await browser.close()}
