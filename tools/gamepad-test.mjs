// Optional browser test. Uses the same local Chromium and playwright-core as mobile-test.mjs.
// Only the hardware boundary is simulated. The packaged game polls navigator.getGamepads()
// and handles the events, animation frames, dialogs and inputs itself.
import {createRequire} from 'node:module';
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {createReadStream} from 'node:fs';
import {createServer} from 'node:http';
import assert from 'node:assert/strict';
const file=resolve('build/Ember.html');
const server=createServer((req,res)=>{
 if(req.url!=='/Ember.html'){res.writeHead(204).end();return}
 res.setHeader('content-type','text/html; charset=utf-8');
 createReadStream(file).on('error',()=>res.writeHead(404).end()).pipe(res);
});
const {chromium}=createRequire(resolve('.tools/webtest/browser.cjs'))('playwright-core');
const browser=await chromium.launch({args:['--mute-audio','--enable-unsafe-swiftshader',
 ...(process.env.EMBER_ANGLE?['--use-angle='+process.env.EMBER_ANGLE]:[])]});
async function exercise(url){
 const page=await browser.newPage({viewport:{width:1280,height:720},deviceScaleFactor:.35});
 const errors=[];
 page.on('pageerror',e=>errors.push(e.message));
 page.on('console',m=>{if(m.type()==='error')errors.push(m.text().slice(0,300))});
 await page.addInitScript(()=>{
  localStorage.emberFox=JSON.stringify({quality:0,muted:true});
  const slots=[null,null,null,null];
  const buttons=['A','B','X','Y','LB','RB','LT','RT','View','Menu','L3','R3','Up','Down','Left','Right','Home'];
  Object.defineProperty(navigator,'getGamepads',{value:()=>slots.slice()});
  let pad;
  const frame=()=>new Promise(resolve=>requestAnimationFrame(resolve));
  // Follow the game's 50 ms simulation step limit even on a slow software renderer.
  async function advance(ms=0){
   let t=await frame();
   while(ms>0){const next=await frame();ms-=Math.min(50,next-t);t=next}
  }
  function notify(){
   const event=new Event(pad.connected?'gamepadconnected':'gamepaddisconnected');
   Object.defineProperty(event,'gamepad',{value:pad});
   window.dispatchEvent(event);
  }
  function set(key,pressed){
   const b=pad.buttons[buttons.indexOf(key)];
   Object.assign(b,{pressed,touched:pressed,value:Number(pressed)});
   pad.timestamp=performance.now();
  }
  window.testPad={
   async plug(index,emit=true){
    pad=slots[index]={index,id:'Xbox Wireless Controller (STANDARD GAMEPAD Vendor: 045e Product: 0b13)',
     mapping:'standard',connected:true,timestamp:performance.now(),axes:[0,0,0,0],
     buttons:buttons.map(()=>({pressed:false,touched:false,value:0}))};
    if(emit)notify();
    await advance();
   },
   async press(key,hold=0){
    set(key,true);await advance(hold);
    set(key,false);await advance();
   },
   async loseFocus(){
    window.dispatchEvent(new Event('blur'));
    pad.axes[1]=-1;set('Y',true);await advance(75);
    window.dispatchEvent(new Event('focus'));await advance(240);
    pad.axes[1]=0;set('Y',false);await advance();
   },
   async runAndUnplug(){
    pad.axes=[0,-1,.86,0];set('RT',true);
    await advance(320);
    // Drop the controller with both sticks and the trigger still held.
    slots[pad.index]=null;pad.connected=false;notify();
    await advance();
    const heading=document.getElementById('bearing').textContent;
    await advance(680);
    return heading;
   }
  };
 });
 const text=id=>page.textContent('#'+id);
 const press=(key,ms)=>page.evaluate(([k,t])=>testPad.press(k,t),[key,ms]);
 const shown=async(id,value=true)=>assert.equal(await page.isVisible('#'+id),value,id+' visible');
 const hints=async labels=>{
  for(const [id,key] of Object.entries(labels))assert.equal(await text(id+' kbd'),key,id+' hint');
 };
 const status=async(connected,active)=>{
  for(const [name,value] of Object.entries({connected,active}))
   assert.equal(await page.getAttribute('#padStatus','data-'+name),String(value),'pad '+name);
 };
 const position=()=>page.locator('#you').evaluate(({style})=>
  [style.left,style.top].map(v=>(parseFloat(v)-50)*4)); // 400 metre atlas
 await page.goto(url);
 await page.locator('#boot').waitFor({state:'hidden'});
 assert.equal(await page.locator('#padStatus').count(),1,'Bundle the current web client with node tools/web.mjs first');
 await shown('start');await shown('padStatus',false);
 const name=await text('foxName');
 await page.evaluate(()=>testPad.plug(2));
 await status(true,false);await shown('padHints',false);
 assert.match(await text('padStatus'),/Xbox/i);
 await press('Right',100);await status(true,true);await shown('padHints');
 await hints({demoToggle:'Y',startAbout:'View'});
 assert.notEqual(await text('foxName'),name);
 await press('Left');assert.equal(await text('foxName'),name,'one choice per press');
 await press('Y');assert.equal(await page.getAttribute('#demoToggle','aria-pressed'),'true');
 await press('Y');assert.equal(await page.getAttribute('#demoToggle','aria-pressed'),'false');
 await press('View');await shown('about');await press('B');await shown('about',false);
 await press('Menu');await shown('settings');
 await press('Down');await press('Down');await press('Right');
 assert.equal(await text('preferences .chosen span'),'6 / 10','camera sensitivity');
 await press('Left');await press('B');await shown('settings',false);
 await press('A');await shown('start',false);await shown('hud');
 await hints({sitKey:'Y',callFox:'B',book:'View',runKey:'RT',jumpKey:'A',scentKey:'RB'});
 await press('B');
 assert(await page.evaluate(()=>JSON.parse(localStorage.emberFox).notes?.includes('meet_deer')),'call at spawn');
 assert.match(await text('fieldToast'),/^→/,'discovery follows the controller');
 await press('View');await shown('menu');
 const origin=await position();
 await hints({destination6:'LB',destination2:'RB',fastTravel:'R3',readField:'Y',restart:'X'});
 await press('Right');assert.equal(await page.getAttribute('#fruitTab','aria-pressed'),'true');
 await press('Y');await shown('field');await press('B');await shown('field',false);
 await press('B');await shown('menu',false);
 const startHeading=await text('bearing');
 const heading=await page.evaluate(()=>testPad.runAndUnplug());
 assert.notEqual(heading,startHeading,'right stick rotates camera');
 assert.equal(await text('bearing'),heading,'camera stopped at disconnect');
 await status(false,false);await shown('padHints',false);
 await hints({sitKey:'X',callFox:'T',book:'M',runKey:'Shift',jumpKey:'Spatie',scentKey:'F'});
 await page.keyboard.press('m');await shown('menu');
 const [x,z]=await position(),travel=Math.hypot(x-origin[0],z-origin[1]);
 assert(z<origin[1]&&travel>1.3&&travel<3.6,'sprint and stop after unplug, metres '+travel);
 await hints({destination6:'6',destination2:'2'});
 await page.keyboard.press('m');await shown('menu',false);
 // Polling must also find a replacement in another slot without a connection event.
 await page.evaluate(()=>testPad.plug(0,false));
 await status(true,false);
 await page.evaluate(()=>testPad.loseFocus());await shown('rest',false);
 await press('View');await shown('menu');
 const [afterX,afterZ]=await position();
 assert(Math.hypot(afterX-x,afterZ-z)<.03,'no stale stick after focus loss');
 await press('B');await shown('menu',false);
 await press('Y',100);await shown('rest');
 await hints({stand:'Y',breathe:'RB'});
 await press('RB');await shown('session');await shown('pace');
 await press('A');assert.equal(await text('hold'),'Hervatten');
 await press('LB');assert.match(await text('cycleBreath'),/^2\/5/);
 await press('R3');await shown('explain');await press('B');await shown('explain',false);
 await press('RB');await shown('session',false);
 await press('Y');await shown('rest',false);
 await page.keyboard.press('x');await shown('rest');await hints({stand:'X',breathe:'F'});
 await press('Y');await shown('rest',false);await hints({sitKey:'Y'});
 await press('View');await press('LB');await shown('menu',false);
 await press('View');await shown('menu');
 assert.equal(await page.getAttribute('#destination6','aria-current'),'location');
 await hints({destination1:'RB',destination5:'LB'});
 await press('RB');await shown('menu',false);
 assert.equal(await page.evaluate(()=>JSON.parse(localStorage.emberFox).id),0);
 assert.deepEqual(errors,[]);
 await page.close();
 console.log(new URL(url).protocol,'Ember.html Xbox OK · hot-plug, start, settings, call, sticks, sprint, disconnect, keyboard, focus, rest, breathing, atlas and Stadsrand');
}
try{
 await exercise(pathToFileURL(file).href);
 await new Promise((ok,fail)=>server.once('error',fail).listen(0,'127.0.0.1',ok));
 await exercise('http://127.0.0.1:'+server.address().port+'/Ember.html');
}finally{server.close();await browser.close()}
