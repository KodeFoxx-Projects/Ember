// Phases, voice cues and source links come from the shared breathing.json.
const modes=['Vrije rust','Ademlicht','Bosklanken','Winterdroom','Bloesemblik','Duinvlucht'];
const pairs=[null,null,['forest','far'],['dream','warm'],['petal','near'],['flight','wide']];
export function createRest({$,tr,saved,command,discoveries,patterns}){
 const s={active:false,mode:0,elapsed:0,wave:0,paused:false,guided:false,info:false,finished:false,pattern:0,minutes:0,
  sit,handle,step,labels,stopVoice};
 let voice,last,clock,timer,modeTime;
 const has=id=>[...'abcdefghij'].some(c=>discoveries.has('w'+id+c)||id===1&&discoveries.has('city_'+c));
 for(let i=0;i<8;i++){
  const petal=document.createElement('i');
  petal.style.transform='rotate('+i*45+'deg) translateY(-35%)';
  $('petals').append(petal);
 }
 for(const [id,key] of Object.entries({cycleRest:'KeyZ',breathe:'KeyF',cycleBreath:'KeyE',duration:'KeyC',hold:'Space',more:'KeyH',dismiss:'Escape'}))
  $(id).onclick=()=>command(key);
 // Leave the timer tappable even when its only label is ∞.
 $('duration').style.minWidth='44px';
 $('cycleBreath').style.maxWidth='min(44vw, 190px)';
 function stopVoice(){voice?.pause()}
 function cue(id,clip){
  if(last===id)return;
  last=id;
  if(!clip||!globalThis.Audio||saved.muted||!saved.guide)return;
  const key='Guide/'+['nl','en','fr'][saved.language]+'-'+clip;
  voice??=new Audio();voice.src=globalThis.tracks?.[key]||'../game/Data/'+key+'.ogg';
  voice.volume=saved.guide/10;voice.play().catch(()=>{});
 }
 function labels(){
  if(!s.active)return;
  const p=patterns[s.pattern];
  $('modeName').textContent=tr(s.guided?'Ademlicht':modes[s.mode]);
  $('cycleRest').hidden=!modes.some((_,i)=>i&&has(i-1));
  $('invite').textContent=tr(s.guided?'Stoppen':'Samen ademen');
  $('session').hidden=!s.guided;$('pace').hidden=!s.guided&&!s.finished;
  $('explain').hidden=!s.info;
  $('cycleBreath').textContent=(s.pattern+1)+'/'+patterns.length+'  '+tr(p[0])+' '+p[1]+'·'+p[2];
  $('duration').textContent=s.minutes?s.minutes+' min':'∞';
  $('hold').textContent=tr(s.paused?'Hervatten':'Pauze');
  $('routine').textContent=tr(p[0]);
  $('benefit').textContent=tr(p[7])+' '+tr('Volg je eigen tempo. Stop bij ongemak of duizeligheid en adem weer zoals vanzelf.');
  $('moreLink').href=p[8];
  if(s.guided)showPhase(false);
  if(s.finished){
   $('phase').textContent=tr('Oefening afgerond');$('seconds').textContent='';
   $('cue').textContent=tr('Adem op je eigen tempo.');
  }
 }
 function mode(n,guide=n===1){
  stopVoice();last=null;timer=clock=modeTime=0;
  Object.assign(s,{guided:guide,mode:n,paused:false,info:false,wave:0,blend:0,finished:false});
  labels();if(guide)step(0);
 }
 function sit(active){
  s.active=active;s.elapsed=0;s.pattern=s.minutes=0;mode(0);
  document.body.classList?.toggle('resting',active);$('rest').hidden=!active;
 }
 function handle(key){
  if(s.info){
   if(['KeyH','Escape','Enter'].includes(key)){s.info=false;labels()}
   return true;
  }
  if(key==='KeyF')mode(!s.guided&&has(0)?1:0,!s.guided);
  else if(key==='KeyZ'){
   let n=s.mode;
   do{n=(n+1)%modes.length}while(n&&!has(n-1));
   mode(n);
  }else if(!s.guided)return false;
  else if(key==='Space'){s.paused=!s.paused;stopVoice()}
  else if(key==='KeyE'){clock=s.wave=0;s.pattern=(s.pattern+1)%patterns.length;last=null;stopVoice();step(0)}
  else if(key==='KeyC'){s.minutes=s.minutes===0?1:s.minutes===1?5:0;timer=0}
  else if(key==='KeyH'){s.info=true;stopVoice()}
  else if(key==='Escape')mode(0);
  else return false;
  labels();return true;
 }
 function step(dt){
  if(!s.active||s.paused||s.info)return;
  s.elapsed+=dt;modeTime+=dt;
  if(!s.guided){
   s.wave=.5-.5*Math.cos(modeTime*1.41);
   if(s.mode>=2&&modeTime>=2){const n=Number(modeTime>=24);cue(n,pairs[s.mode][n])}
   return
  }
  clock+=dt;timer+=dt;s.blend=Math.min(1,modeTime*.78);
  if(s.minutes&&60*s.minutes-timer<1e-8){mode(0);s.finished=true;labels();cue('done','done');return}
  showPhase(true);
 }
 // Refresh the visual guide immediately on a paused pattern or language
 // change, without playing or consuming the next spoken cue.
 function showPhase(announce){
  const remain=s.minutes?60*s.minutes-timer:Infinity;
  const p=patterns[s.pattern],period=p[1]+p[2],cycle=Math.floor((clock+1e-8)/period),phase=Math.max(0,clock-cycle*period);
  const out=Number(phase>=p[1]-1e-8),duration=p[1+out],t=Math.max(0,phase-out*p[1]);
  s.wave=.5-.5*Math.cos(Math.PI*(out+t/duration));
  if(announce)cue(cycle*2+out,remain<=4||t>.45?null:cycle===0?p[3+out]:cycle===1||cycle%5===4?(out?'out':'in'):null);
  const text=(id,value)=>{if($(id).textContent!==value)$(id).textContent=value};
  text('phase',tr(out?'Adem uit':'Adem in'));
  text('cue',tr(p[5+out]));
  text('seconds',String(Math.ceil(duration-t-1e-8))+(s.minutes?'  ·  '+Math.floor(remain/60)+':'+String(Math.floor(remain%60)).padStart(2,'0'):''));
  $('petals').style.transform='scale('+(.53+.52*s.wave)+') rotate('+(s.wave*22)+'deg)';
 }
 return s;
}
