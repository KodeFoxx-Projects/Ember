// Optional real browser test. Install playwright-core matching the local Chromium in .tools/webtest.
import {createRequire} from 'node:module';
import {resolve,extname} from 'node:path';
import {pathToFileURL} from 'node:url';
import {createServer} from 'node:http';
import {mkdirSync,readFileSync} from 'node:fs';
import assert from 'node:assert/strict';
const {chromium}=createRequire(resolve('.tools/webtest/browser.cjs'))('playwright-core');
const patterns=JSON.parse(readFileSync('game/Data/breathing.json','utf8'));
assert.equal(patterns.length,5);
const out='artifacts/mobile';
mkdirSync(out,{recursive:true});
const server=createServer((req,res)=>{
 const f=req.url.slice(1);
 if(!/^(web\/(vendor\/)?[\w.-]+|tools\/(valley|city)\.mjs|game\/Data\/(Guide\/|Sound\/)?[\w.-]+)$/.test(f)){res.writeHead(404).end();return}
 try{
  const data=readFileSync(f);
  res.setHeader('content-type',({'.mjs':'text/javascript','.js':'text/javascript','.css':'text/css','.html':'text/html','.json':'application/json','.ogg':'audio/ogg','.wav':'audio/wav'})[extname(f)]||'text/plain');
  res.end(f==='web/index.html'?data.toString().replace('start(undefined,','window.game=start(undefined,'):data);
 }catch{res.writeHead(404).end()}
});
const browser=await chromium.launch({args:['--mute-audio','--enable-unsafe-swiftshader',...(process.env.EMBER_ANGLE?['--use-angle='+process.env.EMBER_ANGLE]:[])]});
try{
 await new Promise(ok=>server.listen(0,'127.0.0.1',ok));
 for(const local of [false,true]){
  const errors=[],prefix=local?'offline':'live';
  const page=await browser.newPage({viewport:{width:390,height:844},hasTouch:true,isMobile:true,deviceScaleFactor:1});
  page.setDefaultTimeout(30000);
  page.on('pageerror',err=>{errors.push(err.message);console.error(err.message.slice(0,200))});
  page.on('console',msg=>{if(msg.type()==='error'){errors.push(msg.text());console.error(msg.text().slice(0,300))}});
  const shot=id=>page.screenshot({path:out+'/'+prefix+'-'+id+'.png'});
  const tap=id=>page.locator('#'+id).tap();
  async function checkDestinations(current){
   const state=await page.evaluate(()=>{
    const nav=document.getElementById('worlds');
    const buttons=Array.from(nav.children);
    const hidden=buttons.filter(b=>{
     const r=b.getBoundingClientRect(),hit=document.elementFromPoint(r.x+r.width/2,r.y+r.height/2);
     return r.width<44||r.height<44||r.left<0||r.top<0||r.right>innerWidth||r.bottom>innerHeight||
      !b.contains(hit)||b.scrollWidth>b.clientWidth;
    }).map(b=>b.textContent);
    return {hidden,count:buttons.length,active:nav.querySelector('[aria-current]')?.id,
     city:nav.querySelector('[data-city]')?.textContent,scroll:document.getElementById('menu').scrollTop};
   });
   assert.equal(state.count,6);assert.deepEqual(state.hidden,[],prefix+' visible destinations');
   assert.equal(state.scroll,0);assert.equal(state.active,'destination'+current);
   assert.match(state.city,/Stadsrand[0-5]\/5/);
  }
  async function checkRhythm(index){
   const [name,inhale,exhale,,,cue,,benefit,source]=patterns[index];
   const view=await page.evaluate(()=>{
    const byId=id=>document.getElementById(id);
    const blocked=['cycleBreath','duration','hold','more','stand'].filter(id=>{
     const button=byId(id),r=button.getBoundingClientRect();
     const hit=document.elementFromPoint(r.x+r.width/2,r.y+r.height/2);
     return r.width<44||r.height<44||r.left<0||r.top<0||r.right>innerWidth||r.bottom>innerHeight||!button.contains(hit);
    });
    const text=id=>byId(id).textContent;
    return {blocked,label:text('cycleBreath'),name:text('routine'),cue:text('cue'),benefit:text('benefit'),
     source:byId('moreLink').getAttribute('href'),seconds:text('seconds')};
   });
   assert.deepEqual(view.blocked,[],prefix+' touch targets '+name);
   assert(view.label.startsWith((index+1)+'/'+patterns.length)&&view.label.includes(inhale+'·'+exhale));
   assert.equal(view.name,name);assert.equal(view.cue,cue);assert.equal(view.seconds,String(inhale));
   assert(view.benefit.includes(benefit));assert.equal(view.source,source);
  }
  const cdp=await page.context().newCDPSession(page);
  const event=(type,...points)=>cdp.send('Input.dispatchTouchEvent',{type:'touch'+type,touchPoints:points.map(([x,y],id)=>({x,y,id:id+1}))});
  const state=()=>page.evaluate(()=>{const a=window.game?.inspect();return a?[a.x,a.z,a.yaw]:null});
  // A tap may start a cold survey. Move as soon as the map actually closes,
  // checking that the visible and persisted destinations agree first.
  const arrived=key=>page.waitForFunction(k=>{
   const el=id=>document.getElementById(id);
   const save=JSON.parse(localStorage.emberFox);
   return !el('menu').open&&el('journey').hidden&&(save.city?6:save.id+1)===k&&
    el('name').textContent===el('destination'+k).children[1].textContent;
  },key,{timeout:8000});
  await page.goto(local?pathToFileURL(resolve('build/Ember.html')).href:'http://127.0.0.1:'+server.address().port+'/web/index.html');
  await page.locator('#boot').waitFor({state:'hidden'});
  await shot('start');await tap('play');await shot('walk');
  await tap('speak');
  await page.waitForFunction(()=>JSON.parse(localStorage.emberFox).notes?.includes('meet_deer'));
  await shot('first-encounter');
  console.log(prefix,'loaded');
  const box=await page.locator('#stick').boundingBox();
  assert(box&&box.width>80);
  const x=box.x+box.width/2,y=box.y+box.height/2;
  const before=await state();
  await event('Start',[x,y]);await event('Move',[x,y-52]);
  await event('Start',[x,y-52],[322,350]);await event('Move',[x,y-52],[248,330]);
  await page.waitForTimeout(470);await event('End');
  if(!local){
   const after=await state();
   assert(after[1]<before[1]&&after[2]!==before[2],'move and pan together');
  }
  await tap('cruise');await page.waitForTimeout(350);
  assert.equal(await page.getAttribute('#cruise','aria-pressed'),'true');
  await event('Start',[x,y]);await event('Cancel');
  assert.equal(await page.getAttribute('#cruise','aria-pressed'),'false');
  await tap('cruise');await tap('atlas');
  assert.equal(await page.getAttribute('#cruise','aria-pressed'),'false');
  await checkDestinations(1);await shot('map');await tap('destination6');
  await arrived(6);
  // Walk from the city spawn (0,13) to the trellis (4,8) by touch alone.
  await event('Start',[x,y]);await event('Move',[x+44,y-55]);
  try{await page.locator('#use').waitFor({state:'visible',timeout:8000})}
  finally{await event('End')}
  await tap('use');
  await page.waitForFunction(()=>JSON.parse(localStorage.emberFox).notes?.includes('blackberry'));
  for(const [w,h] of [[390,844],[320,568],[568,320],[844,390]]){
   await page.setViewportSize({width:w,height:h});
   const prompt=await page.locator('#prompt').boundingBox();
   assert(prompt&&prompt.y>0&&prompt.x>=0&&prompt.x+prompt.width<=w,'visible harvest text '+w);
   for(const id of ['use','stick','stride','actions']){
    const r=await page.locator('#'+id).boundingBox();
    assert(r&&(r.x>=prompt.x+prompt.width||r.x+r.width<=prompt.x||
      r.y>=prompt.y+prompt.height||r.y+r.height<=prompt.y),'harvest text overlaps '+id+' at '+w);
   }
   if(w===390||w===844)await shot('bramble-'+w);
  }
  await page.setViewportSize({width:390,height:844});
  console.log(prefix,'city blackberry, four touch layouts OK');
  await tap('atlas');await checkDestinations(6);
  assert.match(await page.textContent('#total'),/Stadsontdekkingen/);
  assert.match(await page.textContent('#entries'),/Het uitzichtpunt/);
  await shot('city-discoveries');
  await tap('travel-stop-4');
  await page.waitForTimeout(1000);
  if(!local){
   const [u,v]=await state();assert(Math.hypot(u-43,v+65)<5,'city overlook');
  }
  await shot('hill');await tap('atlas');
  await page.setViewportSize({width:844,height:390});await page.waitForTimeout(180);
  await checkDestinations(6);await shot('city-map-wide');await tap('destination1');
  await arrived(1);
  await tap('atlas');await checkDestinations(1);await tap('close');
  await page.setViewportSize({width:390,height:844});await page.waitForTimeout(180);
  await tap('cruise');await page.evaluate(()=>window.dispatchEvent(new Event('blur')));
  assert.equal(await page.getAttribute('#cruise','aria-pressed'),'false');
  await tap('sit');await tap('breathe');await page.waitForTimeout(1650);
  await shot('breathe');await tap('hold');await tap('more');await shot('help');await tap('dismiss');
  // Change while paused, including the wrap to the first exercise. The new
  // inhale, source and explanation must already match before resuming.
  for(let i=1;i<=patterns.length;i++){
   await tap('cycleBreath');await checkRhythm(i%patterns.length);
  }
  await tap('duration');await tap('hold');
  await page.setViewportSize({width:844,height:390});await page.waitForTimeout(500);
  await tap('hold');await tap('cycleBreath');await tap('duration');await tap('duration');
  await checkRhythm(1);await tap('hold');
  await shot('wide');await tap('stand');await shot('landscape');
  if(!local){
   await page.evaluate(()=>{const c=game.command;c('KeyM');c('ArrowLeft');for(let i=0;i<5;i++)c('ArrowDown');c('KeyG');c('KeyE')});
   assert(await page.evaluate(()=>game.inspect().caves.active));
   await page.waitForTimeout(1000);await shot('cave');
   await tap('cruise');await page.waitForTimeout(1800);await tap('cruise');await shot('depth');
   await tap('atlas');await shot('underground');await page.keyboard.press('r');
   assert(!await page.evaluate(()=>game.inspect().caves.active));
   await page.evaluate(()=>{game.command('KeyM');game.command('Digit6')});
   await arrived(6);
   assert(await page.evaluate(()=>game.inspect().saved.city));
   await page.waitForTimeout(650);await shot('city');
   await page.evaluate(()=>{game.command('KeyR');game.command('KeyR')});
   await page.waitForTimeout(1300);await shot('rain');
   await page.evaluate(()=>{game.command('KeyM');game.command('Digit3')});
   await arrived(3);
   await page.waitForTimeout(950);await shot('snow');
  }
  await page.reload();
  await page.locator('#boot').waitFor({state:'hidden'});
  assert(await page.evaluate(()=>JSON.parse(localStorage.emberFox).notes.includes('meet_deer')),'persist first encounter');
  assert.deepEqual(errors,[]);
  console.log(prefix,'touch, simultaneous camera, interruption, atlas, five breathing rhythms, orientation OK');
  await page.close();
 }
}finally{server.close();await browser.close()}
