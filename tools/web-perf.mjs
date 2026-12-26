// Short file:// route on an unmodified build. Report actual presentation
// intervals separately from callback CPU time and submitted triangles.
import {createRequire} from 'node:module';
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {mkdirSync,writeFileSync} from 'node:fs';
import assert from 'node:assert/strict';
const {chromium}=createRequire(resolve('.tools/webtest/browser.cjs'))('playwright-core');
const [file='build/Ember.html',label='current']=process.argv.slice(2);
assert(/^[a-zA-Z0-9_-]+$/.test(label));
const out='artifacts/web-perf';
mkdirSync(out,{recursive:true});
const browser=await chromium.launch({args:['--mute-audio',...(process.env.EMBER_ANGLE?['--use-angle='+process.env.EMBER_ANGLE]:[]),...(process.env.EMBER_UNCAPPED?['--disable-frame-rate-limit','--disable-gpu-vsync']:[])]});
try{
 const viewport={width:1920,height:1080};
 const deviceScaleFactor=Number(process.env.EMBER_DPR||1);
 const page=await browser.newPage({viewport,deviceScaleFactor});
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
  window.measure=()=>new Promise(resolve=>{
   let last,samples=[];
   function tick(t){
    if(last&&t>last&&calls)samples.push([t-last,cpu,calls,triangles,shadow]);
    calls=triangles=shadow=cpu=0;last=t;
    if(samples.length===90)resolve(samples.slice(18));else raf(tick);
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
 const report={file,viewport,deviceScaleFactor,pixels,gpu,browser:browser.version(),routes:{}};
 console.log(gpu,pixels);
 await page.locator('#play').click();
 for(const [name,key] of [['valley',0],['forest',2],['city',6]]){
  const transitions={};
  if(key){
   for(const [phase,button] of [['map','m'],['travel',String(key)]]){
    const start=performance.now();
    await page.keyboard.press(button);
    await page.evaluate(()=>new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(()=>r()))));
    transitions[phase]=Math.round(performance.now()-start);
   }
  }
  await page.waitForTimeout(500);
  await page.keyboard.down('ArrowUp');await page.keyboard.down('l');
  const rows=await page.evaluate(()=>window.measure());
  const buffer=await page.locator('canvas[data-engine]').evaluate(c=>[c.width,c.height]);
  await page.keyboard.up('l');await page.keyboard.up('ArrowUp');
  const pct=(j,p=.5)=>+rows.map(r=>r[j]).sort((a,b)=>a-b)[Math.ceil(rows.length*p)-1].toFixed(2);
  const stats={fps:+(1000*rows.length/rows.reduce((s,r)=>s+r[0],0)).toFixed(1),medianMs:pct(0),p95Ms:pct(0,.95),cpuMs:pct(1),calls:pct(2),triangles:pct(3),offscreen:pct(4),over25ms:rows.filter(r=>r[0]>25).length};
  Object.assign(stats,transitions,{buffer});
  console.log(name,JSON.stringify(stats));
  report.routes[name]={stats,rows};
  await page.screenshot({path:out+'/'+label+'-'+name+'.png'});
 }
 assert.deepEqual(errors,[]);
 writeFileSync(out+'/'+label+'.json',JSON.stringify(report));
}finally{await browser.close()}
