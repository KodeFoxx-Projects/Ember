// node tools/travel-test.mjs [file] [label] [--direct] [--no-worker|--require-worker] [--http] [--visible]
// Clock the real keyboard path, including async work, in a fresh Chrome profile.
import {createRequire} from 'node:module';
import {resolve,extname} from 'node:path';
import {pathToFileURL} from 'node:url';
import {createServer} from 'node:http';
import {mkdirSync,readFileSync,writeFileSync} from 'node:fs';
import assert from 'node:assert/strict';
const {chromium}=createRequire(resolve('.tools/webtest/browser.cjs'))('playwright-core');
const args=process.argv.slice(2),direct=args.includes('--direct'),http=args.includes('--http');
const [file='build/Ember.html',label='current']=args.filter(x=>!x.startsWith('--'));
const channel=process.env.EMBER_BROWSER||undefined,visible=args.includes('--visible');
const noWorker=args.includes('--no-worker'),settle=direct?0:Number(process.env.EMBER_SETTLE_MS??1400);
assert(/^[a-zA-Z0-9_-]+$/.test(label)&&settle>=0&&settle<=30000);
const out='artifacts/web-perf';
mkdirSync(out,{recursive:true});
const browser=await chromium.launch({channel,headless:!visible,args:['--mute-audio',
 ...(process.env.EMBER_ANGLE?['--use-angle='+process.env.EMBER_ANGLE]:[])]});
const server=createServer((req,res)=>{
 const f=req.url.slice(1);
 if(f==='favicon.ico'){res.writeHead(204).end();return}
 if(!/^(web\/(vendor\/)?[\w.-]+|tools\/(valley|city)\.mjs|game\/Data\/(Guide\/|Sound\/)?[\w.-]+)$/.test(f)){res.writeHead(404).end();return}
 try{
  res.setHeader('content-type',({'.mjs':'text/javascript','.js':'text/javascript','.css':'text/css','.html':'text/html','.json':'application/json','.ogg':'audio/ogg','.wav':'audio/wav'})[extname(f)]||'text/plain');
  res.end(readFileSync(f));
 }catch{res.writeHead(404).end()}
});
try{
 const page=await browser.newPage({viewport:{width:1920,height:1080}});
 const errors=[],press=k=>page.keyboard.press(k);
 let workers=0;
 page.on('worker',()=>workers++);
 page.on('response',r=>{if(r.status()>=400)errors.push(r.status()+' '+r.url().slice(0,200))});
 page.on('pageerror',e=>errors.push(e.message.slice(0,200)));
 page.on('console',m=>{if(m.type()==='error')errors.push(m.text().slice(0,200))});
 await page.bringToFront();
 await page.addInitScript(noWorker=>{
  if(noWorker)Object.defineProperty(window,'Worker',{value:undefined});
  const el=id=>document.getElementById(id);
  let trip,mapStart,draws=0,target=false;
  addEventListener('keydown',e=>{
   const now=performance.now();
   if(e.code==='KeyM')mapStart=now;
   if(!/^Digit[1-6]$/.test(e.code)||!el('menu').open)return;
   const key=Number(e.code.at(-1)),name=el('destination'+key).children[1].textContent;
   draws=0;target=false;
   trip={key,name,start:now,last:now,lastDraw:now,mapMs:Math.round(now-mapStart),gapMs:0,drawGapMs:0,frames:0};
   window.arrival=null;
   requestAnimationFrame(tick);
  },true);
  // A new label alone is insufficient. Verify the destination at draw time and
  // require a new batch of WebGL commands on two successive rendered frames.
  const proto=WebGL2RenderingContext.prototype;
  for(const name of ['drawElements','drawArrays','drawElementsInstanced','drawArraysInstanced']){
   const fn=proto[name];
   proto[name]=function(){
    if(trip&&draws++===0)target=!el('menu').open&&el('name').textContent===trip.name;
    return fn.apply(this,arguments);
   };
  }
  function tick(){
   if(document.hidden||!document.hasFocus())throw Error('Travel measurement lost focus');
   const now=performance.now(),elapsed=Math.round(now-trip.start);
   trip.gapMs=Math.max(trip.gapMs,Math.round(now-trip.last));trip.last=now;
   // A loading message can repaint while the old scene is frozen. Distinguish
   // browser animation gaps from gaps between actual batches of WebGL commands.
   if(draws>=8){
    trip.drawGapMs=Math.max(trip.drawGapMs,Math.round(now-trip.lastDraw));trip.lastDraw=now;
   }
   if(target&&draws>=8){
    const saved=JSON.parse(localStorage.emberFox);
    if((saved.city?6:saved.id+1)!==trip.key)throw Error('Incorrect saved destination');
    if(++trip.frames===1)trip.travelMs=elapsed;
    if(trip.frames===2){
     const {key,name,mapMs,travelMs,gapMs,drawGapMs}=trip;
     window.arrival={key,name,mapMs,travelMs,gapMs,drawGapMs,secondMs:elapsed};
     trip=null;return;
    }
   }else if(draws)trip.frames=0;
   target=false;draws=0;requestAnimationFrame(tick);
  }
 },noWorker);
 if(http)await new Promise(ok=>server.listen(0,'127.0.0.1',ok));
 await page.goto(http?'http://127.0.0.1:'+server.address().port+'/web/index.html':pathToFileURL(resolve(file)).href);
 await page.locator('#boot').waitFor({state:'hidden',timeout:45000});
 const info=await page.evaluate(()=>{
  const gl=document.querySelector('canvas[data-engine]').getContext('webgl2');
  const ext=gl.getExtension('WEBGL_debug_renderer_info');
  return {gpu:ext?gl.getParameter(ext.UNMASKED_RENDERER_WEBGL):'unknown',
   pixels:[gl.drawingBufferWidth,gl.drawingBufferHeight],version:document.querySelector('meta[name=version]')?.content};
 });
 const report={...info,file:http?'web/index.html':file,browser:browser.version(),noWorker,settle,visible,trips:[]};
 console.log(info.version||report.file,info.gpu,info.pixels);
 await page.locator('#play').click();
 const open=async (key,moved=false)=>{
  await press('m');
  await page.waitForFunction(k=>document.querySelector('#menu[open] #worlds [aria-current]')?.id==='destination'+k,key);
  if(moved){
   // Every map trip places the fox at (0, 13) on the 400 m map.
   const z=await page.locator('#you').evaluate(el=>(parseFloat(el.style.top)-50)*4);
   assert(z<12.9,'Forward movement did not resume on destination '+key);
  }
 };
 let from=1;
 for(const to of [2,6,2,3,4,5,1]){
  if(settle)await page.waitForTimeout(settle);
  await open(from,from!==1);
  await press(String(to));
  const trip=await (await page.waitForFunction(k=>window.arrival?.key===k&&window.arrival,to)).jsonValue();
  report.trips.push(trip);console.log(JSON.stringify(trip));
  const bearing=await page.textContent('#bearing');
  await page.keyboard.down('ArrowUp');
  await page.keyboard.down('l');
  await page.waitForFunction(b=>document.getElementById('bearing').textContent!==b,bearing);
  await page.keyboard.up('l');
  await page.keyboard.up('ArrowUp');
  from=to;
 }
 await open(1,true);
 assert.deepEqual(errors,[]);
 if(noWorker)assert.equal(workers,0);
 if(args.includes('--require-worker'))assert(workers>0,'Missing web worker');
 report.workers=workers;
 writeFileSync(out+'/travel-'+label+'.json',JSON.stringify(report,null,2));
 console.log('Six destinations, return to the valley, saved world, walking and steering OK. Workers:',workers);
}finally{
 await browser.close();
 if(server.listening)server.close();
}
