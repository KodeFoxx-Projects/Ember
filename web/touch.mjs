// A radial dead zone keeps the first step gentle and bounds diagonals.
export function stick(x,y,dead=.16){
 const d=Math.hypot(x,y);
 if(!Number.isFinite(d)||d<=dead)return [0,0];
 const k=Math.min(1,(d-dead)/(1-dead))/d;
 return [x*k,y*k];
}
export function touchInput({$,surface,playing,look,command,tr}){
 const base=$('stick'),thumb=$('thumb'),forward=$('cruise'),run=$('sprint');
 const input={x:0,y:0,run:false,forward:false,enabled:false,reset,labels,stopCruise,toggleCruise};
 let steering=null,view=null;
 function enable(){
  if(input.enabled)return;
  input.enabled=true;
  document.body.classList?.add('touch');
 }
 if(globalThis.matchMedia?.('(any-pointer: coarse)').matches||globalThis.navigator?.maxTouchPoints>0)enable();
 addEventListener('pointerdown',e=>{if(e.pointerType==='touch')enable()},{capture:true});
 function labels(){
  forward.textContent=tr(input.forward?'Stoppen':'Doorlopen');
  forward.setAttribute('aria-pressed',String(input.forward));
  run.setAttribute('aria-pressed',String(input.run));
  base.setAttribute('aria-label',tr('Bewegen'));
 }
 function stopCruise(){if(input.forward){input.forward=false;labels()}}
 function toggleCruise(){if(playing()){input.forward=!input.forward;labels()}}
 function center(){
  steering=null;input.x=input.y=0;
  thumb.style.transform='translate(0,0)';
  base.style.left=base.style.top=base.style.bottom='';
 }
 function reset(){view=null;center();input.run=input.forward=false;labels()}
 function steer(e){
  const {x,y,r}=steering,dx=(e.clientX-x)/r,dy=(e.clientY-y)/r;
  const scale=r/Math.max(1,Math.hypot(dx,dy));
  [input.x,input.y]=stick(dx,dy,.11);
  thumb.style.transform='translate('+dx*scale+'px,'+dy*scale+'px)';
 }
 function begin(e){
  if(e.pointerType==='mouse'&&e.button!==0)return;
  const id=e.pointerId;
  if(playing()&&(e.currentTarget===base||(e.pointerType==='touch'&&e.clientX<innerWidth*.42&&e.clientY>innerHeight*.32))){
   if(steering)return;
   stopCruise();
   const b=base.getBoundingClientRect(),floating=e.currentTarget!==base;
   const x=floating?e.clientX:b.left+b.width/2,y=floating?e.clientY:b.top+b.height/2;
   if(floating){
    base.style.left=(x-b.width/2)+'px';base.style.top=(y-b.height/2)+'px';base.style.bottom='auto';
   }
   steering={x,y,r:b.width*.34,id};steer(e);
  }else if(!view&&e.currentTarget===surface)view={x:e.clientX,y:e.clientY,id};
  else return;
  e.currentTarget.setPointerCapture?.(id);
 }
 function move(e){
  if(e.pointerId===steering?.id)steer(e);
  if(e.pointerId===view?.id){
   look(e.clientX-view.x,e.clientY-view.y,e.pointerType==='touch');
   view.x=e.clientX;view.y=e.clientY;
  }
 }
 function end(e){
  if(e.pointerId===steering?.id)center();
  if(e.pointerId===view?.id)view=null;
 }
 for(const target of [base,surface]){
  target.onpointerdown=begin;target.onpointermove=move;
  target.onpointerup=target.onlostpointercapture=end;
  target.onpointercancel=reset;
  target.oncontextmenu=e=>e.preventDefault();
 }
 forward.onclick=toggleCruise;
 run.onclick=()=>{input.run=!input.run;labels()};
 for(const [id,key] of Object.entries({jump:'Space',sit:'KeyX',sniff:'KeyF',speak:'KeyT',use:'KeyE',atlas:'KeyM',stand:'KeyX'}))
  $(id).onclick=()=>command(key);
 labels();
 return input;
}
