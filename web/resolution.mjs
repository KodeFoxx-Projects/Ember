// Observe sustained presentation delays, ignoring isolated stalls (tab changes,
// opening a map or compiling a new scene). A headroom window is deliberately
// much longer than the response to overload to avoid changing size constantly.
export function resolution(software=false){
 const levels=[.4,.5,.58,.67,.75,.83,.92,1];
 let index=software?0:levels.length-1,elapsed=0,slow=0,stable=0,warm=.5,stalls=0;
 // On a slow adapter, repeatedly testing a higher scale can itself cause
 // periodic stalls. Lengthen the recovery window after a failed promotion.
 let recovery=6,promoted=false,compact=false;
 function reset(){elapsed=slow=stable=stalls=0;warm=.5}
 function scale(quality){return quality===2?levels[index]:[.67,.83,1,1][quality]??1}
 function ratio(quality,width,height,dpr,mobile){
  const native=Math.min(mobile?1.35:2,dpr);
  const pixels=software?(compact?518400:1440000):mobile?1920000:8294400;
  return scale(quality)*(quality===2?Math.min(native,Math.sqrt(pixels/Math.max(1,width*height))):native);
 }
 function down(steps){
  const previous=index;
  // Keep the 3D view at 640x360 on software until a sustained overload.
  // A second pixel budget avoids shrinking interaction distances even more.
  const shrink=software&&index===0&&!compact;
  if(shrink)compact=true;
  index=Math.max(0,index-steps);
  if(promoted)recovery=Math.min(48,recovery*2);
  promoted=false;
  reset();return shrink||previous!==index;
 }
 return {
  reset,scale,ratio,
  step(dt){
   if(!Number.isFinite(dt)||dt<=0){reset();return false}
   // One world load or focus change must not reduce quality. A series of
   // very late frames, however, must escape the warm-up immediately.
   if(dt>=.065){
    if(++stalls>=3)return down(3);
    if(dt>.15){elapsed=slow=stable=0;warm=.5;return false}
   }else stalls=0;
   if(warm>0){warm-=dt;return false}
   elapsed+=dt;
   if(dt>.021)slow+=dt;
   if(elapsed<1)return false;
   const previous=index;
   if(slow>elapsed*.23){
    return down(slow>elapsed*.65?2:1);
   }else if(slow<elapsed*.05){
    stable+=elapsed;
    if(stable>=recovery){
     if(compact){compact=false;promoted=true;reset();return true}
     index=Math.min(software?2:levels.length-1,index+1);stable=0;
     promoted=index!==previous;
    }
   }else stable=0;
   elapsed=slow=0;
   if(index===previous)return false;
   reset();return true;
  }
 };
}
