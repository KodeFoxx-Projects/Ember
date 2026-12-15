// Only these short effects travel in the offline edition. Lengths omit trailing
// silence in score.mjs and keep a single complete breath from the purr.
const calls={red:2,arctic:2,gray:1,fire:3,fennec:3};
export const clips={step0:.21,step1:.21,step2:.21,splash:.9,purr:3.2};
for(const [id,count] of Object.entries(calls))
 clips[id+'-call']=.04+.41*(count-1)+.62/Math.sqrt(count);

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
 let phrase=-1,rate=1,notes=1,length=.62,elapsed=2,side=0,cooldown=0,quiet=0;
 let lastStep=-1,airborne=false,purrWait=0;
 function reset(){
  elapsed=2;lastStep=-1;airborne=false;quiet=0;cooldown=0;
 }
 function call(id){
  if(!Object.hasOwn(calls,id)||elapsed<Math.max(.87,(length+.41*(notes-1)+.08)/rate))return;
  const count=calls[id];
  phrase=phrase<0?Math.floor(random()*4):(phrase+1+Math.floor(random()*3))%4;
  rate=[1,.89,1.08,.96][phrase]+.048*(random()-.5);
  length=.62/Math.sqrt(count);
  // Only the three-note samples have a completely silent gap at .41 s.
  const skip=count===3?[0,2,1,0][phrase]:0;
  notes=count-skip;elapsed=quiet=0;
  play(id+'-call',[.35,.24,.31,.29][phrase],rate,.41*skip);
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
   const phase=(elapsed*rate-.018-i*.41)/length;
   if(phase>0&&phase<1)nod=Math.max(nod,Math.sin(Math.PI*phase));
  }
  return nod;
 }
 return {reset,call,walk};
}
