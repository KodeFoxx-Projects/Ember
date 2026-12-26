// Observe sustained presentation delays, ignoring isolated stalls (tab changes,
// opening a map or compiling a new scene). A headroom window is deliberately
// much longer than the response to overload to avoid changing size constantly.
export function resolution(){
 const levels=[.67,.75,.83,.92,1];
 let index=levels.length-1,elapsed=0,slow=0,stable=0,warm=.5;
 function reset(){elapsed=slow=stable=0;warm=.5}
 return {
  reset,
  scale(quality){return quality===2?levels[index]:[.67,.83,1,1][quality]??1},
  step(dt){
   if(dt<=0||dt>.15){reset();return false}
   if(warm>0){warm-=dt;return false}
   elapsed+=dt;
   if(dt>.021)slow+=dt;
   if(elapsed<1)return false;
   const previous=index;
   if(slow>elapsed*.23){
    stable=0;index=Math.max(0,index-(slow>elapsed*.65?2:1));
   }else if(slow<elapsed*.05){
    stable+=elapsed;
    if(stable>=6){index=Math.min(levels.length-1,index+1);stable=0}
   }else stable=0;
   elapsed=slow=0;
   if(index===previous)return false;
   reset();return true;
  }
 };
}
