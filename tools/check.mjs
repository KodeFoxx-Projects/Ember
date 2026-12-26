import {clips,foxSounds,cityClips} from '../web/sound.mjs';
import {checkPaths} from './check-paths.mjs';
import {start} from '../web/play.mjs';
import {stick} from '../web/touch.mjs';
import {height,lands,foxes,boundary} from './valley.mjs';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {inflateSync} from 'node:zlib';
import {REVISION} from '../web/vendor/three.module.js';

// Exercise the real Three.js scene graph and input state without a browser or graphics driver.
const elements=new Map();
const release=JSON.parse(fs.readFileSync('game/Data/release.json','utf8'));
const guide='game/Data/Guide/';
const cues=fs.readFileSync(guide+'lines.txt','utf8').trim().split(/\r?\n/);
assert.equal(cues.length,17);
const cueNames=new Set();
for(const line of cues){
 const fields=line.split('|'),cue=fields[0];
 assert(fields.length===4&&fields.every(x=>x.trim())&&/^[a-z]+$/.test(cue)&&!cueNames.has(cue),line);
 cueNames.add(cue);
 for(const lang of ['nl','en','fr']){
  const file=guide+lang+'-'+cue+'.ogg',clip=fs.readFileSync(file),last=clip.lastIndexOf('OggS');
  assert.equal(clip.toString('ascii',29,35),'vorbis',file);
  assert(clip[39]===1&&clip.readUInt32LE(40)===24000&&last>0&&(clip[last+5]&4),file);
  const seconds=Number(clip.readBigUInt64LE(last+6))/24000;
  assert(seconds>.45&&seconds<({nose:4,long:6,rise:5,fall:5,soft:2,lips:4,in:2,out:4}[cue]??8),file);
 }
}
console.log('Verified 51 offline meditation cues across NL, EN and FR.');
// Verify the portable files Godot loads directly, including glTF sidecars.
const rock=JSON.parse(fs.readFileSync('game/Data/Geology/rock_face_01_1k.gltf','utf8'));
for(const buffer of rock.buffers)
 assert.equal(fs.statSync('game/Data/Geology/'+buffer.uri).size,buffer.byteLength,buffer.uri);
assert.equal(rock.accessors[rock.meshes[0].primitives[0].indices].count,20174*3);
for(const index of Object.values(rock.meshes[0].primitives[0].attributes)){
 const a=rock.accessors[index],view=rock.bufferViews[a.bufferView];
 assert.equal(view.byteStride*a.count,view.byteLength,'rock vertex stride');
}
const images=['kodefoxx.jpg',...rock.images.map(i=>'Geology/'+i.uri)];
for(const surface of ['ground','face'])for(const channel of ['diff','nor_gl','arm'])
 images.push('Geology/textures/rock_'+surface+'_'+channel+'_1k.jpg');
for(const file of images){
 const jpeg=fs.readFileSync('game/Data/'+file);
 assert.equal(jpeg.readUInt16BE(0),0xffd8,file);
 assert.equal(jpeg.readUInt16BE(jpeg.length-2),0xffd9,file);
}
// Compare the packaged vertices and sockets with the running Three.js client.
// The stem ends in a tiny ring, so its closest twig vertex can be a few mm off.
function checkHarvest(orchard,groups){
 for(const site of orchard){
  const plant=groups.get(site.id?'orchard'+site.id:'place0');
  const fruit=groups.get('fruit'+site.id);
  for(const [packed,mesh] of [[fruit,site.mesh],[plant,site.plant]]){
   if(!mesh)continue;
   const pos=mesh.geometry.attributes.position.array;
   assert.equal(pos.length,packed.g.count*3);
   for(let i=0;i<pos.length;i++){
    const p=packed.raw.readFloatLE(Math.floor(i/3)*20+(i%3)*4);
    assert(Math.abs(pos[i]-p)<.00001,'matching crop geometry');
   }
  }
  const twigs=[],[cx,cy,cz]=[site.x,site.y,site.z];
  for(let i=0;i<plant.raw.length;i+=20){
   const a=plant.raw.readFloatLE(i),b=plant.raw.readFloatLE(i+4),c=plant.raw.readFloatLE(i+8);
   if(a*a+c*c>(site.kind===2?1.42:.53)**2)twigs.push([cx+a,cy+b,cz+c]);
  }
  let stem=0;
  for(let i=0;i<fruit.raw.length;i+=20){
   const a=fruit.raw.readFloatLE(i),b=fruit.raw.readFloatLE(i+4),c=fruit.raw.readFloatLE(i+8);
   if(a*a+c*c<.008**2)stem=Math.max(stem,b);
  }
  assert(stem>.075&&stem<.26);
  assert.equal(fruit.g.instances.length,site.homes.length);
  for(const [i,p] of site.homes.entries()){
   assert(p.every((v,j)=>Math.abs(v-fruit.g.instances[i][j])<.00006),'shared fruit placement');
   const [x,y,z,s]=p;
   assert(twigs.some(([a,b,c])=>(a-x)**2+(b-y-stem*s)**2+(c-z)**2<.018**2),
    'detached stem '+site.fruitKey+' / '+site.id+' / '+i);
  }
 }
}
function checkMeshFile(name,live){
 const file=fs.readFileSync('game/Data/'+name+'.bin');
 let offset=4+file.readUInt32LE(0);
 const data=JSON.parse(file.subarray(4,offset));
 assert.equal(data.format,2);
 if(live){
  const {world,orchard}=game.inspect();
  assert.deepEqual(data.crops,world.crops,'shared crop species');
  assert.deepEqual(data.cropLabels,world.cropLabels,'shared harvest labels');
  assert.equal(orchard.length,37);
  for(const [i,site] of orchard.entries()){
   assert(ids.has(site.fruitKey)&&site.fruitKey===data.crops[i],'field note for '+name+' / '+i);
   assert(translations.has(site.name)&&site.name===data.cropLabels[i],'translated harvest action');
   assert.equal(site.kind===2,['apple','pear'].includes(site.fruitKey),'tree vs bush');
  }
 }
 function take(size){
  offset+=size;assert(offset<=file.length,name+' truncated');return file.subarray(offset-size,offset);
 }
 const plants=new Map();
 let grid,triangles=0,trees=0;
 for(const g of data.groups){
  const raw=g.compressedBytes?inflateSync(take(g.compressedBytes)):take(g.count*20);
  assert.equal(raw.length,g.count*20);
  if(live&&/^(fruit\d+|orchard\d+|place0)$/.test(g.name))plants.set(g.name,{g,raw});
  if(g.indexCount){
   const list=g.sharedGrid?grid:take(g.indexCount*2);
   assert.equal(list.length,g.indexCount*2);
   assert.equal(g.indexCount%3,0);
   for(let j=0;j<list.length;j+=2)assert(list.readUInt16LE(j)<g.count,g.name);
   if(g.kind==='ground'){
    grid=list;triangles+=g.indexCount/3;
    const tile=live?.getObjectByName(g.name);
    const full=game.inspect().world.terrain.original(tile);
    assert(full?.index?.count===g.indexCount,'indexed Three.js terrain');
    assert.equal(full.attributes.position.count,g.count);
    assert.equal(tile.geometry.attributes.position,full.attributes.position);
    assert(Buffer.from(full.index.array.buffer).equals(list),'matching tile winding');
   }
  }else assert.equal(g.count%3,0);
  if(g.farCount){assert(g.farCount<g.count/3);take(g.farCount*20);trees++}
  if(g.instanceCount){
   const poses=take(g.instanceCount*20);
   for(let j=0;j<poses.length;j+=4)assert(Number.isFinite(poses.readFloatLE(j)));
  }
 }
 if(live){
  assert.equal(triangles,557568);assert.equal(trees,3);
  checkHarvest(game.inspect().orchard,plants);
  console.log(name+' · 37 shared crop sites and all fruit stems attached');
 }
 else assert(data.groups.every(g=>g.indexCount>0));
 assert.equal(offset,file.length);
 return data;
}
checkMeshFile('foxes');
const layer={
 createImageData(w,h){return {data:new Uint8ClampedArray(w*h*4)}},putImageData(image){this.image=image},
 save(){},translate(){},scale(){},beginPath(){},moveTo(){},lineTo(){},closePath(){},fill(){},arc(){},stroke(){},restore(){}
};
const element=()=>({
 children:[],attributes:{},width:640,getContext(){return layer},style:{},
 setAttribute(key,value){this.attributes[key]=value},
 append(...children){this.children.push(...children)},
 replaceChildren(...children){this.children=children;this.firstChild=children[0];this.lastChild=children.at(-1)},
 showModal(){this.open=true},close(){this.open=false},focus(){this.onfocus?.()}
});
globalThis.document={body:{appendChild(){}},getElementById(id){if(!elements.has(id))elements.set(id,element());return elements.get(id)},createElement:element};
document.querySelector=selector=>selector==='meta[name="version"]'?{content:release.tag}:null;
Object.assign(globalThis,{localStorage:{},innerWidth:1280,innerHeight:768,devicePixelRatio:1,addEventListener(){},requestAnimationFrame(){}});
const text=fs.readFileSync("game/Data/locale.txt","utf8");
const patterns=JSON.parse(fs.readFileSync('game/Data/breathing.json','utf8'));
const models=JSON.parse(fs.readFileSync('game/Data/resident-models.json','utf8'));
const field=fs.readFileSync('game/Data/fieldnotes.txt','utf8');
const ids=new Set();
const guideDoc=fs.readFileSync('docs/VELDGIDS.md','utf8');
for(const line of field.trim().split(/\r?\n/)){
 const [key,link,...labels]=line.split('\t');
 assert.match(key,/^(?:[a-z0-9]+|city_[a-e]|meet_(deer|hare|moth|robin|gull))$/);
 assert(!ids.has(key),key);ids.add(key);
 assert.equal(new URL(link).protocol,'https:');
 assert.equal(labels.length,6);
 assert(guideDoc.includes('['+labels[0]+']('+link+')'),'missing source for '+key);
 labels.forEach((value,i)=>assert(value.trim()&&value.length<=(i<3?30:210),key+' '+i));
}
assert.equal(ids.size,115);
assert.deepEqual([...ids].slice(110),['meet_deer','meet_hare','meet_moth','meet_robin','meet_gull']);
assert.equal(patterns.length,5);
for(const [title,inhale,exhale,inCue,outCue,up,down,help,url] of patterns){
 for(const key of [title,up,down,help])assert(text.split(/\r?\n/).some(line=>line.startsWith(key+'|')),key);
 assert.equal(new URL(url).protocol,'https:');
 for(const [cue,phase] of [[inCue,inhale],[outCue,exhale]])for(const lang of ['nl','en','fr']){
  const clip=fs.readFileSync(guide+lang+'-'+cue+'.ogg');
  assert(Number(clip.readBigUInt64LE(clip.lastIndexOf('OggS')+6))/24000<phase,lang+'-'+title);
 }
}
assert.deepEqual([...ids].slice(100,110),['w1p','w1q','w1r','w1s','w1t','city_a','city_b','city_c','city_d','city_e'],
 'preserve the mine and append Stadsrand as chapter 22');
const desktopKeys=fs.readFileSync('game/Source/FieldGuide.cs','utf8').match(/string\[\] Notes=(\[[^;]+\]);/);
assert.deepEqual([...ids],JSON.parse(desktopKeys[1]),'chapter and key order');
for(const fox of foxes)assert(ids.has(fox.id));
for(let i=0;i<lands.length;i++)for(const letter of 'abcdefghijklmno')assert(ids.has('w'+i+letter));
const translations=new Map();
for(const line of text.trim().split(/\r?\n/)){
 const words=line.split('|');assert.equal(words.length,3);assert(words.every(t=>t.trim().length));
 assert(!translations.has(words[0]),words[0]);translations.set(words[0],words)
}
assert.equal(lands.length,5);
for(const label of ['Grot','Grotten','Loop de grot in om verder te reizen.'])assert(translations.has(label),label);
for(const {name,time,points,track} of lands){
 for(const label of [name,time.toUpperCase(),track,...points.flatMap(p=>p.slice(2))])assert(translations.has(label),label)
}
const samples=new Set();
for(const fox of foxes){
 assert(translations.has(fox.name)&&translations.has(fox.detail));
 for(const mood of ['call','no','bite','full','whine','yip','howl','bark','chirp']){
  const wav=fs.readFileSync('game/Data/Sound/'+fox.id+'-'+mood+'.wav');
  assert.equal(wav.readUInt32LE(40),wav.length-44);
  assert.equal(wav.readUInt32LE(24),24000);
  let peak=0;for(let i=44;i<wav.length;i+=2)peak=Math.max(peak,Math.abs(wav.readInt16LE(i)));
  assert(peak>4000&&peak<32000);samples.add(wav.subarray(44).toString('base64'))
 }
}
assert.equal(samples.size,45);
for(const fox of foxes){
 const queue=[],fx=foxSounds(name=>queue.push(name),()=>.42);
 for(let i=0;i<8;i++){
  fx.call(fox.id);
  assert(queue.at(-1).startsWith(fox.id+'-')&&!queue.slice(-3,-1).includes(queue.at(-1)));
  fx.walk(2,0,0,0,0,1,false,false);
 }
 assert.equal(queue.length,8);
}
for(let i=0;i<lands.length;i++){
 const zen=fs.readFileSync('game/Data/Sound/zen'+i+'.wav');
 const day=fs.readFileSync('game/Data/music'+i+'.wav');
 for(const [part,bars] of Object.entries({music:16,dawn:24,night:20,dusk:16,storm:8,zen:16,echo:16,harp:24})){
  const path='game/Data/'+(part==='music'?'':'Sound/')+part+i;
  const wav=fs.readFileSync(path+'.wav'),mono=part==='harp';
  const base=['zen','echo','harp'].includes(part)?zen:day;
  assert.equal(wav.readUInt16LE(22),mono?1:2);
  assert.equal(wav.readUInt32LE(24),mono?12000:24000);
  assert.equal((wav.length-44)*(mono?4:1)*16,(base.length-44)*bars,path);
  if(!mono){
   let stereo=false;
   for(let j=44;j<wav.length;j+=400)if(wav.readInt16LE(j)!==wav.readInt16LE(j+2)){stereo=true;break}
   assert(stereo,path+' is silent or mono');
  }
  if(process.argv.includes('--ogg')){
   const ogg=fs.readFileSync(path+'.ogg'),last=ogg.lastIndexOf('OggS');
   assert.equal(ogg.toString('ascii',29,35),'vorbis');
   assert.equal(ogg[39],wav.readUInt16LE(22));
   assert.equal(ogg.readUInt32LE(40),wav.readUInt32LE(24));
   assert(last>0&&(ogg[last+5]&4));
   assert.equal(Number(ogg.readBigUInt64LE(last+6)),(wav.length-44)/(mono?2:4),path+' loop frames');
  }
 }
 const harp=fs.readFileSync('game/Data/Sound/harp'+i+'.wav');
 assert(zen.length>60*96000);
 assert.equal(harp.readUInt32LE(40),harp.length-44);
 assert.equal(harp.readUInt16LE(22),1);
 assert.equal(harp.readUInt32LE(24),12000);
 assert.equal(8*(harp.length-44),3*(zen.length-44),'Harp and strings must realign after 48 bars');
 let peak=0;for(let j=44;j<harp.length;j+=2)peak=Math.max(peak,Math.abs(harp.readInt16LE(j)));
 assert(peak>4000&&peak<32000);
}
console.log('Verified 45 distinct voice clips,',lands.length,'zen scores with harp and',translations.size,'trilingual strings');
let renderedCamera;
const boot=()=>start({shadowMap:{},domElement:{style:{}},setPixelRatio(){},setSize(){},render(scene,camera){renderedCamera=camera;camera.updateMatrixWorld();scene.updateMatrixWorld()}},text,release.tag,field,models,patterns);
function cameraOffset(client,site){
 client.draw();
 const {yaw,actor}=client.inspect(),delta=renderedCamera.position.clone().sub(actor.position);
 const behind=site?Math.atan2(actor.position.x-site.x,actor.position.z-site.z):yaw;
 const turn=Math.atan2(delta.x,delta.z)-behind;
 return Math.abs(Math.atan2(Math.sin(turn),Math.cos(turn)));
}
const game=boot();
// The first world used to cache non-finite transforms until a harvest
// or a second load repaired them. Check before the demo changes areas.
for(const site of game.inspect().orchard){
 for(const mesh of [site.plant,site.mesh].filter(Boolean)){
  assert(mesh.instanceMatrix.array.every(Number.isFinite),'finite first-load crop '+site.id);
 }
}
const pad={axes:[0,0,0,0],buttons:[]};
pad.buttons[13]={pressed:true};
game.pollPad(.016,pad);game.pollPad(.016,pad);
assert.equal(game.inspect().preview,1,'held D-pad advances once');
game.pollPad(.016,null);
pad.buttons=[];pad.axes[1]=-.8;
game.pollPad(.016,pad);assert.equal(game.inspect().preview,0,'analog menu');
game.pollPad(.016,null);
const advance=n=>{for(let i=0;i<n;i++)game.walk(1/60)};
assert(game.inspect().choosing);
elements.get('startAbout').onclick();
assert(elements.get('about').open);
assert.equal(elements.get('aboutVersion').textContent,release.tag);
assert.equal(elements.get('aboutBuild').textContent,release.build);
game.command('Enter');game.command('KeyD');game.command('Escape');
assert(!elements.get('about').open&&game.inspect().choosing);
game.command('KeyO');elements.get('settingsAbout').onclick();
assert(elements.get('settings').open&&elements.get('about').open);
game.command('Escape');assert(elements.get('settings').open&&!elements.get('about').open);
game.command('Escape');game.command('KeyI');
assert(elements.get('about').open);elements.get('aboutBack').onclick();
assert(!elements.get('settings').open&&!elements.get('about').open);
console.log('About dialog, build metadata, shortcut and return to settings verified.');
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
for(let j=0;j<2100*lands.length&&game.inspect().auto.visits<lands.length;j++){
 game.walk(.05);
 if(j%150===0)game.draw();
}
assert.equal(game.inspect().auto.visits,lands.length);
game.command('Escape');assert(game.inspect().choosing);
game.command('Enter');assert.equal(game.inspect().saved.id,0);
assert.equal(game.inspect().x,home.x);assert.equal(game.inspect().score,0);
assert.equal(JSON.parse(localStorage.emberFox).bits,0);
console.log("Fox selection, default arrows, Shift, demo and save isolation verified.");
const el=id=>elements.get(id);
const press=(...commands)=>commands.forEach(game.command);
el('book').onclick();
assert(el('menu').open);
assert.equal(el('mapPins').children.length,54);
assert.equal(el('worlds').children.length,lands.length+1);
assert.equal(el('total').textContent,'0 / 25');
assert.equal(el('entries').children.length,5);
press('ArrowLeft');
assert.equal(el('entries').children.length,11);
assert.equal(el('cairnTab').attributes['aria-pressed'],'true');
press('Enter','KeyF');game.draw();
assert.equal(game.inspect().goal,game.inspect().pin);
assert(el('bearing').lastChild.textContent.startsWith('Stenen'));
press('KeyM','Enter','KeyH');
assert(el('field').open);
assert.equal(el('fieldTitle').textContent,'Warme zolen');
assert.deepEqual(JSON.parse(localStorage.emberFox).notes,['arctic'],'no discoveries in demo');
press('Escape','KeyM','ArrowLeft','ArrowLeft');
assert.equal(el('entries').children.length,2);
assert.equal(el('caveTab').attributes['aria-pressed'],'true');
assert.equal(el('noteTitle').textContent,'Grot · Duinbaai');
press('ArrowDown','Enter');game.draw();
assert(el('bearing').lastChild.textContent.startsWith('Grot · Koperwoud'));
press('KeyM','Enter','KeyM');
press('ArrowDown','Enter');assert.equal(game.inspect().pin,1);
game.draw();
assert(el('bearing').lastChild.textContent.startsWith('Aan de oever'));
press('KeyM','Enter');assert.equal(game.inspect().pin,-1);
press('KeyM','ArrowRight');
assert.equal(el('entries').children.length,36);
press('KeyO','ArrowRight');assert.equal(el('mapName').textContent,'Sun Valley');
press('ArrowRight');assert.equal(el('mapName').textContent,'Val doré');
assert.equal(el('east').textContent,'E');assert.equal(el('west').textContent,'O');
press('ArrowRight','Escape');
const patch=game.inspect().orchard[1];
el('mapPins').children.find(b=>b.title.startsWith(patch.name)&&Math.abs(parseFloat(b.style.left)-50-patch.x*100/400)<.01).onclick();
assert.equal(game.inspect().pin,5);
game.draw();
assert(el('bearing').lastChild.textContent.startsWith('Eet bosbessen'));
const expected=Math.atan2(patch.x-game.inspect().x,game.inspect().z-patch.z);
assert(Math.abs(parseFloat(el('bearing').firstChild.style.transform.slice(7))-expected)<.001);
game.keys.add('KeyJ');advance(20);game.keys.clear();game.draw();
assert(Math.abs(parseFloat(el('bearing').firstChild.style.transform.slice(7))-expected-game.inspect().yaw)<.001,'camera-relative heading');
game.keys.add('KeyL');advance(20);game.keys.clear();
game.keys.add('ArrowUp');game.keys.add('ArrowRight');advance(72);game.keys.clear();advance(18);
assert.equal(game.inspect().nearCrop,1);assert.equal(game.inspect().pin,-1);
const homeMatrices=patch.mesh.instanceMatrix.array.slice();
press('KeyE');advance(36);
assert(cameraOffset(game,patch)>.65,'show a side angle when picking on foot');
game.keys.add('KeyL');advance(2);game.draw();advance(18);game.keys.clear();
assert(cameraOffset(game)<.001,'manual turn takes back the camera during the pick');
advance(64);game.draw();
assert.equal(game.inspect().score,0);
assert.notDeepEqual(homeMatrices,patch.mesh.instanceMatrix.array);
for(let i=1;i<patch.ripe.length/2;i++){press('KeyE');advance(100)}
assert(patch.ripe.every(t=>t>game.inspect().fruitClock));
assert.deepEqual(JSON.parse(localStorage.emberFox).notes,['arctic','blueberry'],'repeated harvest gives exactly one new card');
press('KeyM','ArrowRight');assert(el('entries').children[0].disabled,'depleted fruit disabled');
press('Escape');advance(60*80);assert.notDeepEqual(homeMatrices,patch.mesh.instanceMatrix.array);
advance(60*135);assert.deepEqual(homeMatrices,patch.mesh.instanceMatrix.array);
press('KeyM','ArrowRight');assert(!el('entries').children[0].disabled,'regrown fruit selectable');
press('Escape');
press('KeyM','KeyR');
const tree=game.inspect().orchard[2];
game.keys.add('ArrowLeft');advance(100);game.keys.clear();advance(18);
assert.equal(game.inspect().nearCrop,2);
const trunk=tree.plant.instanceMatrix.array.slice();
press('KeyE');advance(56);
assert.notDeepEqual(trunk,tree.plant.instanceMatrix.array,'tree sways');
assert(!game.inspect().saved.notes.includes('apple'),'wait for the actual bite');
advance(145);
assert.deepEqual(trunk,tree.plant.instanceMatrix.array,'tree settles');
assert.equal(tree.ripe.filter(t=>t>game.inspect().fruitClock).length,1,'apple picked');
assert.equal(game.inspect().score,0,'fruit cannot award extra memories');
press('KeyH');assert.equal(el('fieldTitle').textContent,'Kamertjes in het klokhuis');
press('ArrowLeft');assert.equal(el('fieldTitle').textContent,'Een laagje op de bosbes');
press('Escape');
press('KeyM','KeyR');
console.log('Interactive atlas, localized compass, fruit navigation, harvest and regrowth verified.');
function walkTo(u,v,tolerance){
 const current=game.inspect().world;
 let last=Infinity,best=Infinity,detours=0;
 for(let n=0;n<5300;n++){
  const {x,z,world}=game.inspect();game.keys.clear();
  const distance=Math.hypot(u-x,v-z);
  if(current!==world||distance<tolerance)break;
  if(n%45===0){
   if(best-distance>.8){best=distance;detours=0}
   if(last-distance<.22){
    // Widen the detour if a cluster of rocks blocks the direct approach.
    const eastWest=Math.abs(x-u)>Math.abs(z-v);
    game.keys.add(eastWest?(detours%2?'KeyW':'KeyS'):(detours%2?'KeyA':'KeyD'));
    advance(Math.min(135,34+23*detours++));game.keys.clear();
    if(current!==game.inspect().world)break;
    game.keys.add(eastWest?(x<u?'KeyD':'KeyA'):(z<v?'KeyS':'KeyW'));
    advance(52);last=Infinity;continue;
   }
   last=distance;
  }
  if(Math.abs(x-u)>.15)game.keys.add(x<u?'KeyD':'KeyA');
  if(Math.abs(z-v)>.15)game.keys.add(z<v?'KeyS':'KeyW');
  advance(1);
 }
 game.keys.clear();advance(18);
}
for(let k=0;k<lands.length;k++){
 if(k){game.command('KeyM');game.command('Digit'+(k+1))}
 game.draw();
 const {world,scene}=game.inspect();
 assert(world.floats.length>0&&world.floats.every(p=>height(p.u,p.v,k)<-.31),'floating subjects in water');
 press('KeyM');
 assert.equal(el('mapName').textContent,world.land.name);
 assert.equal(el('mapPins').children.length,world.sites.length+4+world.passages.length+world.secrets.length+1+(k===2?1:0));
 assert(el('mapPins').children.some(b=>b.textContent==='≈'),'shore marker');
 if(k===2)assert(el('mapPins').children.some(b=>b.textContent==='❄'&&b.title.startsWith('Bevroren meer')));
 assert.equal(el('mapPins').children.filter(b=>b.base==='gate').length,2);
 const pixel=(x,z)=>(Math.round(320+z*640/400)*640+Math.round(320+x*640/400))*4;
 const water=pixel([9,4,-1,-9,-4][k],-7);
 assert(layer.image.data[water+2]>layer.image.data[water],'lake drawn');
 assert.equal(layer.image.data[3],0,'outside atlas is transparent');
 const edges=Array.from({length:36},(_,i)=>{
  const a=i*Math.PI/18,r=boundary(a,k);
  const alpha=d=>layer.image.data[pixel(d*Math.cos(a),d*Math.sin(a))+3];
  assert.equal(alpha(r-1),255);assert.equal(alpha(r+1),0);
  return r;
 });
 assert(Math.max(...edges)-Math.min(...edges)>45,'non-circular map');
 assert(Math.PI*edges.reduce((s,r)=>s+r*r,0)/edges.length>56000,'over 5.6 hectares of playable terrain');
 press('Escape');
 assert.equal(world.sites.length,37);
 assert.equal(world.sites.filter(p=>p[2]===2).length,12);
 for(const site of game.inspect().orchard){
  assert(translations.has(site.name),site.name);
  assert(site.mesh&&site.homes.length>0&&site.ripe.length===site.homes.length);
  assert(Math.hypot(site.x,site.z)<=boundary(Math.atan2(site.z,site.x),k),'fruit reachable on map');
 }
 assert.equal(world.points.length,5);assert(scene.children.length>15);
 let meshes=0;
 scene.traverse(o=>{
  if(o.isMesh){
   meshes++;o.geometry.computeBoundingSphere();assert(Number.isFinite(o.geometry.boundingSphere.radius));
  }
 });
 const data=checkMeshFile('land'+k,scene);
 checkPaths(data,k);
 assert.deepEqual(data.waterTiles,world.waterTiles);
 assert.equal(scene.children.filter(o=>o.name==='pool').length,world.waterTiles.length);
 assert.equal(data.secrets.length,10);
 data.secrets.forEach(([x,y,z],i)=>{
  const [u,h,v]=world.secrets[i];
  assert(Math.hypot(u-x,h-y,v-z)<.001,'native and Web field sites agree');
  assert(y>.38&&Math.abs(y-height(x,z,k))<.003,'dry field site');
  assert(Math.hypot(x,z)>72&&Math.hypot(x,z)<boundary(Math.atan2(z,x),k)-6,'explorable outer field site');
  assert(world.obstacles.every(([a,b,r])=>Math.hypot(x-a,z-b)>r+1.1),'clear field site');
  assert(scene.getObjectByName('cairn'+i),'field marker visible');
 });
 if(k>=2){
  const [x,z]=data.pool;
  assert(height(x,z,k)<-1&&scene.getObjectByName('pool'),'secondary pool');
 }
 for(const group of data.groups.filter(g=>g.name.startsWith('orchard')))assert.equal(group.instances.length,1,group.name);
 assert(data.groups.some(g=>g.name==='gate'&&g.count>0));
 assert.equal(world.passages.length,2);
 world.passages.forEach(([a,b,destination],i)=>{
  assert.equal(destination,(k+lands.length+(i?1:-1))%lands.length);
  const [u,v,j]=data.passages[i];
  assert(j===destination&&Math.hypot(a-u,b-v)<.001,'native and Web cave locations agree');
 });
 for(const [x,y,z] of data.points)assert(Math.abs(height(x,z,k)-y)<.003);
 game.command('Space');advance(15);assert(game.inspect().lift>.2);advance(90);assert.equal(game.inspect().lift,0);
 for(let i=0;i<5;i++){
  game.command('KeyF');game.draw();
  const goal=game.inspect().goal;assert(goal>=0);
  const [u,,v]=world.points[goal];
  walkTo(u,v,1.9);
  assert.equal(game.inspect().closest,goal,'walk to '+world.land.name+' '+goal);
  game.command('KeyE');advance(256);game.draw();
  assert.equal(game.inspect().score,i+1)
 }
 press('KeyF');game.draw();
 const afterFive=game.inspect();
 const firstStone=world.sites.length+4+world.passages.length;
 const nextStone=afterFive.goal-firstStone;
 assert(nextStone>=0&&nextStone<10&&afterFive.pin===afterFive.goal,'find a field note after five memories');
 press('KeyF');assert.equal(game.inspect().goal,afterFive.goal,'keep the trail when sniffing again');
 const [sx,,sz]=world.secrets[nextStone];
 walkTo(sx,sz,2.4);advance(20);
 assert.equal(game.inspect().pin,-1,'discovery ends the trail');
 press('KeyF');assert.notEqual(game.inspect().goal,afterFive.goal,'do not repeat the last discovery');
 press('KeyM','KeyR','KeyM','ArrowLeft','ArrowDown','Enter');
 const [u,v,destination]=world.passages[1];
 walkTo(u,v,1);
 const arrival=game.inspect();
 assert.equal(arrival.saved.id,destination,'through cave from '+world.land.name);
 assert.equal(arrival.pin,-1);
 const [a,b]=arrival.world.passages[0];
 assert(Math.abs(Math.hypot(arrival.x-a,arrival.z-b)-5.5)<.001);
 assert(Math.abs(arrival.yaw-Math.atan2(a,b))<.001);
 game.draw();
 assert.notEqual(el('bearing').className,'tracking','no automatic U-turn after arrival');
 game.keys.add('ArrowDown');advance(90);game.keys.clear();
 assert.equal(game.inspect().saved.id,k,'return through paired gate');
 assert.equal(game.inspect().score,5);
 console.log('Three.js r'+REVISION,world.land.name,meshes,'meshes, 5/5 encounters, cave round-trip');
}
assert.equal(JSON.parse(localStorage.emberFox).bits,2**25-1);
for(const key of ['blackberry','rosehip','winterfruit','cherry','seaberry','mouse'])assert(game.inspect().saved.notes.includes(key),key);
press('KeyM');assert.equal(el('total').textContent,'25 / 25');press('Escape');
// Keep the mobile and controller routes on the actual player state machine.
assert.deepEqual(stick(.04,-.05),[0,0]);
assert.deepEqual(stick(NaN,1),[0,0]);
assert(Math.abs(Math.hypot(...stick(1,1))-1)<1e-8);
press('KeyM','Digit1');
const origin=game.inspect().z;
game.pollPad(.016,{axes:[.14,-.96],buttons:[]});advance(14);game.pollPad(.016,null);
assert(game.inspect().z<origin&&Number.isFinite(game.inspect().x));
const {touch,rest,caves}=game.inspect();
touch.toggleCruise();advance(18);assert(touch.forward);
press('KeyM');assert(!touch.forward);press('Escape');
const xbox=i=>{const buttons=[];buttons[i]={pressed:true};game.pollPad(.016,{buttons,axes:[]});game.pollPad(.016,null)};
xbox(3);assert(rest.active&&!rest.guided,'Y sits in free rest');
xbox(5);assert(rest.guided,'RB starts guided breathing');
advance(240);assert.equal(el('phase').textContent,'Adem uit');assert(rest.wave>.999);
xbox(0);const phase=rest.elapsed;advance(45);assert.equal(rest.elapsed,phase);
press('KeyH','Escape');assert(rest.paused&&!rest.info);
press('Space','KeyC','KeyE');assert.equal(rest.pattern,1);
for(let i=2;i<5;i++){press('KeyE');assert.equal(rest.pattern,i);assert.equal(el('moreLink').href,patterns[i][8])}
for(let i=0;i<1201;i++)rest.step(.05);
assert(rest.finished&&rest.active&&!rest.guided);
press('KeyX');assert(!rest.active);
press('KeyM','ArrowLeft',...Array(5).fill('ArrowDown'),'KeyG','KeyE');
assert(caves.active,'enter on foot from the atlas landing');advance(5);game.draw();
press('KeyM','KeyR');assert(!caves.active&&game.inspect().actor.parent===game.inspect().scene);
press('KeyM','Digit6');advance(3);game.draw();
const urban=game.inspect();
assert(urban.saved.city&&urban.saved.id===1);
assert.equal(urban.world.land.name,'Stadsrand');assert.equal(urban.orchard.length,37);
checkMeshFile('land-city',urban.scene);checkPaths(urban.world,1);
assert.equal(urban.world.lanterns.length,6);
assert(urban.world.lanterns.every(([x,y,z])=>y-height(x,z,1,true)>2.6));
for(let i=0;i<5;i++){
 assert(urban.scene.getObjectByName('park-number-'+(i+1)),'numbered city discovery');
 press('KeyM',...Array(i).fill('ArrowDown'),'KeyG');
 // Fast travel faces the find. Walk along that bearing on the final approach.
 game.keys.add('ArrowUp');advance(38);game.keys.clear();advance(15);
 assert(urban.saved.notes.includes('city_'+'abcde'[i]),'city discovery '+i);
}
assert(JSON.parse(localStorage.emberFox).city);
assert.equal(urban.orchard[0].fruitKey,'blackberry');
assert.equal(urban.orchard[29].fruitKey,'apple');
urban.orchard[29].ripe[0]=urban.fruitClock+120;
press('KeyM','Digit2');assert(!game.inspect().saved.city);
assert.equal(game.inspect().orchard[29].fruitKey,'pear');
assert.notEqual(game.inspect().orchard[29].ripe[0],urban.orchard[29].ripe[0]);
press('KeyM','Digit6');assert.equal(game.inspect().orchard[29].ripe[0],urban.orchard[29].ripe[0]);
press('KeyM','Digit2');
assert.equal(game.inspect().saved.bits,(1<<25)-1);
console.log('Analog, cruise, Y/RB, five rhythms, pause, timer, descent, Stadsrand and return verified.');
// A 0.1 journal keeps all 15 memories, with the two new pages untouched.
localStorage.emberFox=JSON.stringify({id:2,bits:32767,fox:'fire',language:2,quality:1,wasd:true});
globalThis.matchMedia=query=>({matches:query.includes('prefers-reduced-motion')});
const legacy=boot();
delete globalThis.matchMedia;
assert.equal(legacy.inspect().score,5);
legacy.command('Enter');legacy.command('KeyM');legacy.command('Digit4');
assert.equal(legacy.inspect().score,0);
assert.equal(legacy.inspect().saved.id,3);
legacy.command('KeyM');legacy.command('ArrowLeft');
assert.equal(el('noteTitle').textContent,'Cairn · 01');legacy.command('ArrowLeft');
assert.equal(el('noteTitle').textContent,'Grotte · Lac lunaire');
assert.equal(el('noteBody').textContent,'Entre dans la grotte pour continuer ton voyage.');
legacy.command('ArrowDown');legacy.command('Enter');legacy.draw();
assert(el('bearing').lastChild.textContent.startsWith('Grotte · Baie des dunes'));
for(const [key,value] of Object.entries({bits:32767,fox:'fire',language:2,quality:1,wasd:true}))assert.equal(JSON.parse(localStorage.emberFox)[key],value);
legacy.travel(0);
legacy.keys.add('KeyW');legacy.keys.add('KeyD');
for(let i=0;i<90;i++){if(i===72)legacy.keys.clear();legacy.walk(1/60)}
assert.equal(legacy.inspect().nearCrop,1);
legacy.command('KeyE');
for(let i=0;i<36;i++)legacy.walk(1/60);
assert(legacy.inspect().orchard[1].ripe.some(t=>t>legacy.inspect().fruitClock));
assert(cameraOffset(legacy)<.001,'reduced motion keeps the follow camera when picking');
console.log('First-load crop transforms, side view, manual override and reduced motion verified.');
const html=fs.readFileSync('build/Ember.html','utf8');
assert.equal((html.match(/data:audio\/wav;base64,/g)||[]).length,8+lands.length*3+Object.keys(clips).length+cityClips.length);
for(const id of cityClips)assert(html.includes('"'+id+'":"data:audio/wav;base64,'),id);
for(const id of Object.keys(clips))assert(html.includes('"Sound/'+id+'":"data:audio/wav;base64,'),id);
for(let i=0;i<lands.length;i++)for(const type of ['music','den','river'])assert(html.includes('"'+type+i+'":"data:audio/wav;base64,'));
assert(!html.includes("from './play.mjs'"));assert(html.includes('start();</script>'));
assert(html.includes('window.emberField='+JSON.stringify(field)));
assert(html.includes('window.emberModels='+JSON.stringify(models)));
const imports=JSON.parse(html.match(/<script type="importmap">(.*?)<\/script>/)[1]).imports;
for(const name of ['three','three/core','world','city','sound','rest','touch','motion','visitors','residents','caves','atmosphere'])assert(imports[name].startsWith('data:text/javascript;base64,'));
assert.equal(html.split('data:audio/ogg;base64,').length-1,51);
assert(!html.includes('<link rel="stylesheet"'),'styles must work offline');
assert(!Buffer.from(imports.three.split(',')[1],'base64').toString().includes("'./three.core.js'"));
console.log('Verified embedded modules, all recordings and saved progress.');
