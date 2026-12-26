// Run after node tools/web.mjs with the same Chromium as mobile-test.mjs.
// Use the actual standalone file, an empty profile and normal player controls.
import {createRequire} from 'node:module';
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {mkdirSync} from 'node:fs';
import assert from 'node:assert/strict';
const {chromium}=createRequire(resolve('.tools/webtest/browser.cjs'))('playwright-core');
const angle=process.env.EMBER_ANGLE??(process.platform==='win32'?'d3d11':'');
const out='artifacts/orchard/play';
mkdirSync(out,{recursive:true});
const browser=await chromium.launch({args:['--mute-audio','--enable-unsafe-swiftshader',...(angle?['--use-angle='+angle]:[])]});
try{
 const page=await browser.newPage({viewport:{width:1366,height:768}});
 const errors=[];
 page.on('pageerror',e=>errors.push(e.message.slice(0,200)));
 page.on('console',m=>{if(m.type()==='error')errors.push(m.text().slice(0,200))});
 await page.goto(pathToFileURL(resolve('build/Ember.html')).href);
 await page.locator('#boot').waitFor({state:'hidden',timeout:45000});
 await page.locator('#play').click();
 const key=k=>page.keyboard.press(k);
 const shot=async label=>{await page.screenshot({path:out+'/'+label+'.png'})};
 const fruits=['blackberry','rosehip','winterfruit','cherry','seaberry','blackberry'];
 for(const [index,world] of ['Zonvallei','Koperwoud','Maanmeer','Bloesemdal','Duinbaai','Stadsrand'].entries()){
  if(index){await key('m');await key(String(index+1))}
  await page.waitForFunction(name=>document.getElementById('name').textContent===name,world);
  await key('m');
  await page.locator('#journalTab').click();
  await page.locator('#entries button').first().focus();
  await key('g');
  const label=index+'-'+world;
  await page.waitForTimeout(740);
  await shot(label+'-berry');
  await key('e');await page.waitForTimeout(630);await shot(label+'-pick');
  await page.waitForFunction(k=>JSON.parse(localStorage.emberFox).notes?.includes(k),fruits[index]);
  await page.waitForTimeout(1050);
  await key('m');await page.locator('#fruitTab').click();
  const tree=page.locator('#entries button').filter({hasText:'Schud een'}).first();
  await tree.focus();await key('g');
  await page.waitForFunction(()=>document.getElementById('prompt').textContent.includes('Schud een'));
  await page.waitForTimeout(720);await shot(label+'-tree');
  const bearing=await page.textContent('#bearing');
  await page.keyboard.down('l');
  try{await page.waitForFunction(old=>document.getElementById('bearing').textContent!==old,bearing,{timeout:5000})}
  finally{await page.keyboard.up('l')}
  console.log(world,fruits[index],await page.textContent('#prompt'),'· turn OK');
 }
 assert.deepEqual(errors,[]);
 console.log('Review the 18 screenshots in',out);
}finally{await browser.close()}
