import {start} from '../web/play.mjs';
import {height,lands,foxes} from './valley.mjs';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {REVISION} from '../web/vendor/three.module.js';

// Exercise the real Three.js scene graph and input state without a browser or graphics driver.
const elements=new Map();
const element=()=>({setAttribute(){},append(){},replaceChildren(){},showModal(){this.open=true},close(){this.open=false},style:{}});
globalThis.document={body:{appendChild(){}},getElementById(id){if(!elements.has(id))elements.set(id,element());return elements.get(id)},createElement:element};
Object.assign(globalThis,{localStorage:{},innerWidth:1280,innerHeight:768,devicePixelRatio:1,addEventListener(){},requestAnimationFrame(){}});
const text=fs.readFileSync("game/Data/locale.txt","utf8");
const translations=new Map();
for(const line of text.trim().split(/\r?\n/)){
 const words=line.split('|');assert.equal(words.length,3);assert(words.every(t=>t.trim().length));
 assert(!translations.has(words[0]),words[0]);translations.set(words[0],words)
}
for(const {name,time,points} of lands){
 for(const label of [name,time.toUpperCase(),...points.flatMap(p=>p.slice(2))])assert(translations.has(label),label)
}
const samples=new Set();
for(const fox of foxes){
 assert(translations.has(fox.name)&&translations.has(fox.detail));
 for(const mood of ['call','no','bite','full','whine']){
  const wav=fs.readFileSync('game/Data/Sound/'+fox.id+'-'+mood+'.wav');
  assert.equal(wav.readUInt32LE(40),wav.length-44);
  assert.equal(wav.readUInt32LE(24),24000);
  let peak=0;for(let i=44;i<wav.length;i+=2)peak=Math.max(peak,Math.abs(wav.readInt16LE(i)));
  assert(peak>4000&&peak<32000);samples.add(wav.subarray(44).toString('base64'))
 }
}
assert.equal(samples.size,25);
for(let i=0;i<3;i++)assert(fs.statSync('game/Data/Sound/zen'+i+'.wav').size>60*96000);
console.log('Verified 25 distinct voice clips, 3 zen scores and',translations.size,'trilingual strings');
const game=start({shadowMap:{},domElement:{style:{}},setPixelRatio(){},setSize(){},render(scene,camera){camera.updateMatrixWorld();scene.updateMatrixWorld()}},text);
const advance=n=>{for(let i=0;i<n;i++)game.walk(1/60)};
assert(game.inspect().choosing);
for(let index=0;index<5;index++){
 game.command('Digit'+(index+1));game.draw();
 assert.equal(game.inspect().preview,index);
 assert(game.inspect().actor.children[0].isMesh);
}
game.command('KeyO');game.command('ArrowRight');assert.equal(game.inspect().saved.wasd,true);
game.command('ArrowLeft');
game.command('ArrowUp');game.command('ArrowRight');
assert.equal(elements.get('foxName').textContent,'Gray fox');
game.command('ArrowRight');assert.equal(elements.get('foxName').textContent,'Renard gris');
assert.equal(JSON.parse(localStorage.emberFox).language,2);
game.command('ArrowRight');assert.equal(elements.get('foxName').textContent,'Grijze vos');
game.command('Escape');
game.command('Digit3');game.command('Enter');
assert.equal(game.inspect().saved.fox,'arctic');
game.keys.add('ArrowRight');advance(23);game.keys.clear();advance(26);
assert(game.inspect().x>.7);assert.equal(game.inspect().yaw,0);
game.keys.add('ShiftLeft');game.keys.add('ArrowLeft');advance(23);
assert(game.inspect().x<-.32);
game.keys.clear();advance(30);
const home=game.inspect();
game.command('KeyV');game.command('KeyD');game.command('Enter');
for(let j=0;j<6200&&game.inspect().auto.visits<3;j++){
 game.walk(.05);
 if(j%150===0)game.draw();
}
assert.equal(game.inspect().auto.visits,3);
game.command('Escape');assert(game.inspect().choosing);
game.command('Enter');assert.equal(game.inspect().saved.id,0);
assert.equal(game.inspect().x,home.x);assert.equal(game.inspect().score,0);
assert.equal(JSON.parse(localStorage.emberFox).bits,0);
console.log("Fox selection, default arrows, Shift, demo and save isolation verified.");
for(let k=0;k<3;k++){
 if(k){game.command('KeyM');game.command('Digit'+(k+1))}
 game.draw();
 const {world,scene}=game.inspect();
 assert.equal(world.sites.length,13);
 assert.equal(world.sites.filter(p=>p[2]===2).length,4);
 assert.equal(world.points.length,5);assert(scene.children.length>15);
 let meshes=0;
 scene.traverse(o=>{
  if(o.isMesh){
   meshes++;o.geometry.computeBoundingSphere();assert(Number.isFinite(o.geometry.boundingSphere.radius));
  }
 });
 const file=fs.readFileSync('game/Data/land'+k+'.bin');
 const len=file.readUInt32LE(0);const data=JSON.parse(file.subarray(4,len+4));
 assert.equal(file.length,4+len+data.groups.reduce((n,g)=>n+g.count*20,0));
 for(const [x,y,z] of data.points)assert(Math.abs(height(x,z,k)-y)<.003);
 game.command('Space');advance(15);assert(game.inspect().lift>.2);advance(90);assert.equal(game.inspect().lift,0);
 for(let i=0;i<5;i++){
  game.command('KeyF');game.draw();
  const goal=game.inspect().goal;assert(goal>=0);
  const [u,,v]=world.points[goal];
  let last=Infinity;
  for(let n=0;n<2400;n++){
   const {x,z}=game.inspect();game.keys.clear();
   const distance=Math.hypot(u-x,v-z);
   if(distance<1.9)break;
   if(n%45===0){
    if(last-distance<.22){
     // Step around a boulder or a tree in the direct line to the destination.
     game.keys.add(Math.abs(x-u)>Math.abs(z-v)?(n%2?'KeyS':'KeyW'):(n%2?'KeyD':'KeyA'));
     advance(34);last=Infinity;continue;
    }
    last=distance;
   }
   if(Math.abs(x-u)>.15)game.keys.add(x<u?'KeyD':'KeyA');
   if(Math.abs(z-v)>.15)game.keys.add(z<v?'KeyS':'KeyW');
   advance(1);
  }
  game.keys.clear();advance(18);
  assert.equal(game.inspect().closest,goal,'walk to '+world.land.name+' '+goal);
  game.command('KeyE');advance(256);game.draw();
  assert.equal(game.inspect().score,i+1)
 }
 console.log('Three.js r'+REVISION,world.land.name,meshes,'meshes, 5/5 encounters');
}
assert.equal(JSON.parse(localStorage.emberFox).bits,32767);
const html=fs.readFileSync('build/Ember.html','utf8');
assert.equal((html.match(/data:audio\/wav;base64,/g)||[]).length,17);
assert(!html.includes("from './play.mjs'"));assert(html.includes('start();</script>'));
const imports=JSON.parse(html.match(/<script type="importmap">(.*?)<\/script>/)[1]).imports;
for(const name of ['three','three/core','world'])assert(imports[name].startsWith('data:text/javascript;base64,'));
assert(!Buffer.from(imports.three.split(',')[1],'base64').toString().includes("'./three.core.js'"));
console.log('Verified embedded modules, all recordings and saved progress.');
