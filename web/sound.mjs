// Only these short effects travel in the offline edition. Lengths omit trailing
// silence in score.mjs and keep a single complete breath from the purr.
const calls={red:2,arctic:2,gray:1,fire:3,fennec:3};
export const clips={step0:.21,step1:.21,step2:.21,splash:.9,purr:3.2};
export const cityClips=['city-road','city-dusk','city-tram','city-bridge'];
const phrases=[['call',0,.41,0],['yip',2,.245,.173],['howl',1,0,.91],['bark',3,.34,.198],['chirp',2,.52,.313]];
for(const [id,count] of Object.entries(calls))for(const [name,n,gap,len] of phrases)
 clips[id+'-'+name]=.04+gap*((n||count)-1)+(len||.62/Math.sqrt(count));

// Each pair gives a sample and its natural rate. Shared sounds acquire a
// softer, lower onset on the sand and a crisper one on the packed trail.
const meadow=['step0',1],litter=['step1',.91],snow=['step2',.93],petals=['step0',1.14],
 sand=['step2',.79],trail=['step0',1.26],crust=['step1',1.16],water=['splash',1.08];
const terrain=[meadow,litter,snow,petals,sand];
export function footing(region,ground,road){
 if(ground<.04)return water;
 if(road)return region===2?crust:trail;
 return terrain[region];
}

export function foxSounds(play,random=Math.random){
 let phrase=-1,prior=-1,rate=1,notes=1,length=.62,gap=.41,elapsed=2,side=0,cooldown=0,quiet=0;
 let lastStep=-1,airborne=false,purrWait=0;
 function reset(){
  elapsed=2;lastStep=-1;airborne=false;quiet=0;cooldown=0;
 }
 function call(id){
  if(!Object.hasOwn(calls,id)||elapsed<Math.max(.87,(length+gap*(notes-1)+.08)/rate))return;
  const count=calls[id];
  const choices=phrases.map((_,i)=>i).filter(i=>i!==phrase&&i!==prior);
  prior=phrase;phrase=choices[Math.floor(random()*choices.length)];
  const [name,n,spacing,len]=phrases[phrase];
  gap=spacing;length=len||.62/Math.sqrt(count);notes=n||count;
  rate=.96+.08*random();elapsed=quiet=0;
  play(id+'-'+name,.34,rate,0);
 }
 function walk(dt,region,step,speed,lift,ground,road,rest){
  elapsed+=dt;cooldown-=dt;purrWait-=dt;
  const landing=airborne&&lift<=0,beat=Math.floor((step+Math.PI*.5)/Math.PI);
  airborne=lift>0;
  if(!airborne&&cooldown<=0&&(landing||speed>.55&&beat!==lastStep)){
   const [key,pitch]=footing(region,ground,road);
   const wet=key==='splash';
   side=1-side;
   const level=(wet?.099:.125)*(landing?1.32:speed>4?1:.73);
   play(key,level*(.87+.22*random()),pitch*(.91+.14*random()+side*.035),0,side);
   cooldown=wet?.8:.094;
  }
  lastStep=beat;
  if(speed>.4||airborne||ground<.04||elapsed<1)quiet=0;
  else if((quiet+=dt)>(rest?1.2:21)){
   if(purrWait<=0&&(rest||random()<.38)){
    play('purr',.14,[.94,1.01,1.08][Math.floor(random()*3)]);
    purrWait=26+random()*30;
   }
   quiet=0;
  }
  let nod=0;
  for(let i=0;i<notes;i++){
   const phase=(elapsed*rate-.018-i*gap)/length;
   if(phase>0&&phase<1)nod=Math.max(nod,Math.sin(Math.PI*phase));
  }
  return nod;
 }
 return {reset,call,walk};
}

// Mono city effects share their exact samples with Godot. Decode on the
// first visit only. Source panning follows the camera, gain follows the fox.
function smooth(a,b,n){
 const t=Math.max(0,Math.min(1,(n-a)/(b-a)));
 return t*t*(3-2*t);
}
export function citySounds(){
 const Context=globalThis.AudioContext??globalThis.webkitAudioContext;
 const voices=cityClips.map(()=>({buffer:null,node:null,tail:null,wait:0}));
 let context=null,active=false,fading=false,elapsed=0,broken=false;
 async function prepare(){
  try{
   context=new Context();
   await Promise.all(cityClips.map(async(id,i)=>{
    const response=await fetch(globalThis.tracks?.[id]||'../game/Data/'+id+'.wav');
    if(!response.ok)throw Error(id);
    const voice=voices[i];
    voice.gain=context.createGain();
    voice.gain.gain.value=0;
    voice.pan=context.createStereoPanner();
    voice.pan.connect(voice.gain).connect(context.destination);
    voice.buffer=await context.decodeAudioData(await response.arrayBuffer());
   }));
  }catch(e){
   stop();broken=true;context?.close().catch(()=>{});
   console.warn('Stadsrand audio unavailable',e);
  }
 }
 function resume(){
  if(active&&context?.state==='suspended')context.resume().catch(()=>{});
 }
 function stop(fade=false){
  if(!active&&(!fading||fade))return;
  active=false;elapsed=0;fading=fade;
  const now=context?.currentTime??0;
  for(const v of voices){
   v.wait=0;
   if(v.tail&&!fade){v.tail.onended=null;v.tail.stop();v.tail=null}
   if(!v.node)continue;
   const gain=v.gain.gain;
   gain.cancelScheduledValues(now);
   if(fade){
    gain.setTargetAtTime(0,now,.095);
    v.tail=v.node;
    v.node.onended=()=>{v.tail=null};
   }
   else gain.setValueAtTime(0,now);
   v.node.stop(now+(fade?.65:0));
   v.node=null;
  }
 }
 function mix(dt,city,x,z,yaw,sites,sitting,below,rain,volume,night=.55){
  if(!Context||broken)return;
  if(!city||!volume){stop(volume>0);return}
  if(!active){
   if(fading)stop();
   active=true;
   if(!context)prepare();
   resume();
  }
  // Interpolation runs on the audio thread, with new targets at most 20 Hz.
  elapsed+=dt;
  if(elapsed<.05||context?.state!=='running')return;
  const now=context.currentTime,c=Math.cos(yaw),s=Math.sin(yaw);
  const quiet=below?.025:sitting?.19:1;
  for(let i=0;i<voices.length;i++){
   const v=voices[i];
   if(!v.buffer)continue;
   const site=sites[i===0?3:i===1?4:i===2?2:0];
   let dx=site.x-x,dz=site.z-z;
   const d=Math.hypot(dx,dz);
   let level,spread;
   if(i===0){
    level=(.035+.084*smooth(91,-85,z)+.046*(1-smooth(5,42,d)))*(1-.36*night)*(1+.22*rain);
    spread=.32;dx=-x;dz=-198-z;
   }else if(i===1){
    level=(.012+.102*night)*(1-.9*rain)*(.58+.54*(1-smooth(4,68,d)));
    spread=.43;
   }else{
    level=i===2?.31*(1-smooth(5,57,d)):.34*(1-smooth(6,63,d));
    spread=.88;
    dx+=i===2?.25:3.6;
    if(i===2)dz+=3.8;
    v.wait-=elapsed;
    if(!v.node&&(level<=.12||quiet<1||v.wait>0))continue;
   }
   if(!v.node){
    const node=context.createBufferSource();
    node.buffer=v.buffer;node.loop=i<2;
    node.connect(v.pan);
    if(!node.loop){
     node.playbackRate.value=.94+.12*Math.random();
     v.wait=(i===2?23:14)+17*Math.random()+8*night;
     node.onended=()=>{if(v.node===node)v.node=null};
    }
    v.node=node;
    v.gain.gain.setValueAtTime(0,now);
    node.start();
   }
   v.pan.pan.setTargetAtTime(spread*(dx*c-dz*s)/Math.max(1,Math.hypot(dx,dz)),now,.062);
   v.gain.gain.setTargetAtTime(level*quiet*volume,now,i<2?.21:.08);
  }
  elapsed=0;
 }
 return {mix,stop,resume};
}
