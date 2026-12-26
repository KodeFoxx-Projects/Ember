// Standalone build, no debug hooks. Keep the captures local for comparison.
import {createRequire} from 'node:module';
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {mkdirSync} from 'node:fs';
import assert from 'node:assert/strict';
const {chromium}=createRequire(resolve('.tools/webtest/browser.cjs'))('playwright-core');
const out='artifacts/city-web';
mkdirSync(out,{recursive:true});
const browser=await chromium.launch({args:['--mute-audio',...(process.env.EMBER_ANGLE?['--use-angle='+process.env.EMBER_ANGLE]:[])]});
try{
 const page=await browser.newPage({viewport:{width:1366,height:768}});
 const errors=[],key=k=>page.keyboard.press(k);
 page.on('pageerror',err=>errors.push(err.message.slice(0,200)));
 page.on('console',m=>{if(m.type()==='error'||m.text().includes('Stadsrand audio unavailable'))errors.push(m.text().slice(0,250))});
 await page.goto(pathToFileURL(resolve('build/Ember.html')).href);
 await page.locator('#boot').waitFor({state:'hidden',timeout:45000});
 await page.locator('#play').click();await key('m');await key('6');
 await page.waitForFunction(()=>document.getElementById('name').textContent==='Stadsrand');
 const shot=async label=>{await page.screenshot({path:out+'/'+label+'.png'})};
 async function visit(i){
  await key('m');await page.locator('#cairnTab').click();
  await page.locator('#entries button').nth(i).focus();await key('g');
  await page.keyboard.down('ArrowUp');await page.waitForTimeout(i===3?340:540);await page.keyboard.up('ArrowUp');
  await page.waitForFunction(k=>JSON.parse(localStorage.emberFox).notes?.includes(k),'city_'+'abcde'[i]);
  await page.waitForTimeout(720);
 }
 await visit(3);
 for(let i=0;i<3;i++)await key('r');
 await page.waitForTimeout(4050);await shot('day');
 await key('r');
 await page.waitForFunction(()=>document.getElementById('prompt').textContent==='Sterrennacht',null,{timeout:3500});
 await page.waitForTimeout(5500);await shot('night');
 await key('i');assert.match(await page.textContent('#frameInfo'),/fps .*p95 .*ms/);
 console.log('Overlook',await page.textContent('#frameInfo'));await shot('stats');await key('Escape');
 for(const [i,name] of [[2,'tram'],[0,'viaduct'],[1,'heron'],[4,'garden']]){
  await visit(i);await shot(name);
 }
 await key('m');assert.match(await page.textContent('#total'),/5\/5/);await key('2');
 await page.waitForFunction(()=>document.getElementById('name').textContent==='Koperwoud');
 await key('r');await page.waitForTimeout(250);assert.match(await page.textContent('#prompt'),/Motregen/);
 assert.deepEqual(errors,[]);
 console.log('Five discoveries, day, starry night, performance panel, return to Copperwood and forecast reset OK.');
}finally{await browser.close()}
