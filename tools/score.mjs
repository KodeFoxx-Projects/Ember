// Original scores. Render a continuous stereo loop with tails wrapped across the seam.
import fs from 'node:fs';
import {execFileSync} from 'node:child_process';
import {desktopTool} from './desktop-tools.mjs';
import {cityAudio} from './city-audio.mjs';
const ffmpeg=process.argv.includes('--ogg')?desktopTool('ffmpeg'):null;
const worldBeats=[.86,.755,1.055,.928,1.12];
const sr=24000,tau=Math.PI*2,{sin,cos,exp,pow,round,floor,abs,min,max}=Math;
let L,R,N,seed=521;
function noise(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/2147483648-1}
function begin(seconds){N=round(sr*seconds); L=new Float32Array(N);R=new Float32Array(N)}
function note(start,midi,dur,volume,pan=0,mode=0){
 const f=440*pow(2,(midi-69)/12)*tau,off=round(start*sr),len=round(sr*dur);
 const l=volume*Math.sqrt(.5-.5*pan),r=volume*Math.sqrt(.5+.5*pan);
 for(let j=0;j<len;j++){
  const t=j/sr,p=f*t,i=(j+off)%N;
  let v=0;
  if(mode===1){
   // Bowed glass, slow attack and gentle beating.
   v=(sin(p+.1*sin(t*4.5))+sin(p*1.003)*.54+.19*sin(2*p+.6*sin(3*t)))*sin(Math.PI*j/len)**1.8;
  }else if(mode===2){
   v=(sin(p)+.31*sin(2.012*p)*exp(-t*3)+.21*sin(p*3.955)*exp(-t*5))*(1-exp(-t*57))*exp(-t*1.32);
  }else if(mode===3){
   // Fingertip harp. The upper partials die away first, leaving the soundboard ringing.
   const body=sin(p)+.17*sin(p*1.0016)+.37*sin(2.001*p)*exp(-t*1.9);
   const tip=.13*sin(p*3.007)*exp(-t*3.2)+.052*sin(p*4.014)*exp(-t*5);
   v=(body+tip)*(1-exp(-t*112))*exp(-t*(.86+.013*(midi-48)));
  }else{
   v=(sin(p)+.38*sin(2.002*p)*exp(-t*2.7)+.19*sin(3.008*p)*exp(-t*6)+.14*sin(p*.997))*(1-exp(-t*118))*exp(-t*.96);
  }
  v*=min(1,(len-j)/(.24*sr));
  L[i]+=v*l;R[i]+=v*r;
 }
}
function save(name,level=.78,space=true,compact=false){
 let peak=.001;
 if(space){
  for(const [a,b,g] of [[.147,.204,.155],[.343,.291,.13],[.459,.497,.13],[.733,.698,.12],[1.193,1.255,.093],[2.12,2.01,.058]]){
   const x=round(a*sr),y=round(b*sr);
   for(let i=0;i<N;i++){L[i]+=R[(i+N-x)%N]*g;R[i]+=L[(i+N-y)%N]*g}
  }
 }
 // The harp and spatial city effects use compact mono. Retain the exact duration.
 const frames=compact?N/2:N,rate=compact?sr/2:sr,channels=compact?1:2,stride=channels*2;
 for(let i=0;i<frames;i++){
  if(compact)L[i]=(L[2*i]+R[2*i]+L[2*i+1]+R[2*i+1])*.25;
  peak=max(peak,abs(L[i]),compact?0:abs(R[i]));
 }
 const b=Buffer.alloc(frames*stride+44);
 b.write('RIFF',0);b.writeUInt32LE(b.length-8,4);b.write('WAVEfmt ',8);
 b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(channels,22);
 b.writeUInt32LE(rate,24);b.writeUInt32LE(stride*rate,28);b.writeUInt16LE(stride,32);b.writeUInt16LE(16,34);
 b.write('data',36);b.writeUInt32LE(b.length-44,40);
 for(let i=0;i<frames;i++){
  b.writeInt16LE(round(32760*level*L[i]/peak),44+i*stride);
  if(!compact)b.writeInt16LE(round(32760*level*R[i]/peak),46+i*stride);
 }
 const base='game/Data/'+name;
 fs.writeFileSync(base+'.wav',b);
 if(ffmpeg&&/^(music|Sound\/(zen|echo|harp|dawn|dusk|night|storm))\d$/.test(name)){
  execFileSync(ffmpeg,['-nostdin','-v','error','-y','-i',base+'.wav','-map_metadata','-1',
    '-c:a','libvorbis','-q:a','3','-fflags','+bitexact',base+'.ogg'],{stdio:'inherit'});
 }
}
const scores=[
 [[38,45,52,54,57],[35,42,50,54,57],[31,38,47,50,57],[33,40,47,52,57],[35,42,50,54,57],[30,37,45,52,57],[31,38,45,50,54],[33,40,47,50,52]],
 [[33,40,48,52,55],[29,36,45,48,55],[36,43,47,50,55],[31,38,47,50,57],[33,40,48,52,59],[29,36,45,52,57],[26,33,45,48,52],[28,35,44,50,52]],
 [[39,46,53,55,58],[34,41,48,53,58],[32,39,48,51,58],[36,43,51,55,58],[32,39,46,51,55],[39,46,53,55,58],[41,48,51,56,60],[34,41,48,51,53]]
];
scores.push(
 [[41,48,53,57,60],[36,43,52,55,60],[38,45,53,57,62],[34,41,50,53,57],[31,38,46,50,53],[33,40,48,52,57],[34,41,50,53,58],[36,43,48,55,60]],
 [[40,47,52,56,59],[35,42,51,54,59],[37,44,52,56,59],[33,40,49,52,57],[30,37,45,49,54],[35,42,51,54,59],[33,40,49,52,56],[35,42,49,54,59]]);
const motifs=[
 [[0,69],[1.5,73],[2,74],[3.75,69],[5,66],[6.5,64],[9,62],[11,66],[12.5,69],[14,71]],
 [[.75,72],[1.5,71],[2.75,69],[5.5,64],[7,60],[9.75,62],[10.5,64],[12.25,67],[13.75,62]],
 [[.5,70],[2.5,77],[3,79],[6,75],[8.5,72],[11,70],[13.5,65],[15,67]]
];
motifs.push(
 [[.25,69],[1.5,72],[2,77],[3.25,76],[5,72],[7,67],[8,69],[10,74],[11.5,77],[12,72],[14,70],[15.5,69]],
 [[0,64],[2,71],[3,68],[5,66],[6.25,63],[8,64],[10.5,73],[12,71],[13.5,69],[14,68]]);
for(let w=0;w<scores.length;w++){
 const beat=worldBeats[w],bar=beat*4;
 begin(bar*16);
 for(let m=0;m<16;m++){
  const chord=scores[w][m%8],at=m*bar;
  for(let i=0;i<5;i++)note(at+i*.071,chord[i],bar*1.94,i<2?.112:.066,noise()*.66,1);
  note(at,chord[0]+12,3,.126,-.23);
  const pattern=[[1,3,4,2,3],[2,4,3,2,1,3],[1,2,4],[4,2,3,1,2],[2,4,3,2]][w];
  pattern.forEach((v,i)=>{if((m+i)%7!==4)note(at+(.49+i*(w===2?.99:.53))*beat+noise()*.019,chord[v]+12,3.8,.076+noise()*.015,.34,w===2?2:0)});
 }
 for(let m=0;m<4;m++)motifs[w].forEach(([t,key],i)=>{
  if(m===2&&i>2)return;
  note((m*16+t)*beat,key+(m===1&&i%3===0?-12:0),4.4,.15+noise()*.033,noise()*.22,w===0?0:2)
 });
 save('music'+w,.65)
}
begin(24);
for(let ch of [L,R]){
 let lo=0,hi=0;
 for(let i=0;i<N;i++){
  lo+=.016*(noise()-lo);hi+=.153*(noise()-hi);
  ch[i]=(lo*.83+hi*.15)*(.78+.14*sin(i/N*tau*4)+.09*sin(i/N*tau*7))*min(1,i/300,(N-i)/300);
 }
}
for(let t of [2.4,2.62,3.1,10.2,10.5,11.3,17.1,17.32,17.54,18.1]){
 let phase=0;
 for(let j=0;j<4400;j++){
  const x=j/4400;
  phase+=tau*(1700+350*sin(7*x+t)+300*sin(t))/sr;
  const y=sin(phase)*sin(x*Math.PI)**2*.038;
  L[round(t*sr)+j]+=y;R[round(t*sr)+j]+=y*.51
 }
}
save('breeze',.58,false);
begin(12);
for(let ch of [L,R]){
 let v=0;
 for(let i=0;i<N;i++){
  v+=.35*(noise()-v);
  ch[i]=v*.065*(1+.18*sin(12*tau*i/N))*min(1,i/200,(N-i)/200);
 }
}
for(let i=0;i<142;i++)note(i*.081,76+noise()*13,.15,.014,noise(),2);
save('brook',.53,false);
cityAudio(sr,(name,samples,level)=>{
 begin(samples.length/sr);L.set(samples);R.set(samples);
 save(name,level,false,true);
});
for(let i=0;i<6;i++){
 begin(3.8);
 for(let j=0;j<(i?3:2);j++)note(j*.153,[74,81,86][j]+[0,0,-2,3,5,-5][i],2.2,.25,0,2);
 save('bell'+i,.48)
}
// Short, sparse variations on each theme. The river and den blend these in on approach.
for(let w=0;w<scores.length;w++){
 const root=[62,57,63,65,64][w];
 begin(16);
 for(const [offset,n] of [[.13,12],[.45,19],[1.12,26],[4.36,19],[5.16,14],[7.2,12],[10.45,19],[11.3,26],[11.8,24],[13.2,19]])
  note(offset,root+n,3,.12,noise()*.65,2);
 save('river'+w,.38);
 begin(16);
 for(let i=0;i<4;i++){
  const n=[0,7,12,19][i];
  note(i*.123,root+n-12,9,.22,-.3,1);
  note(7+i*.092,root+n-12,10,.23,.35,1);
 }
 for(let i=0;i<5;i++)note(1+i*2.7,root+[12,7,0,2,7][i],4,.17,noise()*.41);
 save('den'+w,.53)
}

// Desktop Foley and chamber scores. Keep the lightweight offline web mix separate.
fs.mkdirSync('game/Data/Sound',{recursive:true});
function bow(start,key,dur,gain,pan,detune=1){
 const f=440*pow(2,(key-69)/12)*detune,off=round(start*sr),len=round(sr*dur);
 const a=gain*Math.sqrt(.5-.5*pan),b=gain*Math.sqrt(.5+.5*pan);
 // Low string body resonances, softened high partials and independent vibrato.
 const weights=Array.from({length:10},(_,i)=>{
  let hz=(i+1)*f;
  return (.63+.56*exp(-(((hz-292)/92)**2))+.4*exp(-(((hz-517)/158)**2)))/(i+1)**1.39
 });
 let phase=0,rosin=0;
 const rate=tau*(4.67+noise()*.47),offset=noise()*3;
 for(let j=0;j<len;j++){
  const t=j/sr,i=(j+off)%N;
  phase+=tau*f/sr*(1+.0033*sin(t*rate+offset)*min(1,t*1.6)+.0011*sin(t*3)-.009*exp(-t*15));
  let tone=0,s=sin(phase),c=2*cos(phase),prev=0;
  for(let w of weights){tone+=s*w;const v=s*c-prev;prev=s;s=v}
  rosin+=.27*(noise()-rosin);
  const energy=sin(Math.PI*j/len)**.65*(.9+.08*cos(t*3.3+offset));
  const value=energy*(tone+rosin*(.019+.087*exp(-t*6)));
  L[i]+=a*value;R[i]+=b*value;
 }
}
const restBeats=[1.11,1.02,1.32,1.18,1.36];
for(let w=0;w<scores.length;w++){
 const beat=restBeats[w],bar=beat*4;
 begin(bar*16);
 for(let m=0;m<16;m++){
  const at=m*bar, c=scores[w][m%8],answer=m>=8;
  bow(at,c[0]+(c[0]<36?12:0),bar*1.28,.25,-.32);
  bow(at+.24,c[2],bar*1.15,.13,.43,.998);
  bow(at+.36,c[3]+(answer?12:0),bar*1.18,.096,.2,1.001);
  if(m%4!==3){
   const keys=[c[3],c[4],c[2]];
   for(let j=0;j<3;j++){
    const n=keys[(j+w+m)%3]+12;
    note(at+beat*(.48+j*.85),n,3.8,.064,noise()*.51,w===2?2:0);
   }
  }
  if(m%2===0)bow(at+beat*2,c[4]+12,bar*1.74,.071,-.53,1.002);
 }
 for(let m=0;m<4;m++)motifs[w].forEach(([t,key],i)=>{
  if(m===1&&i>3||m===3&&t>=12)return;
  const span=(motifs[w][i+1]?.[0]??16)-t;
  bow((m*16+t)*beat,key-(m%2?12:0),span*beat+.53,.154,.07);
 });
 // A quiet cello response and a plucked figure rising into the aerial passage.
 for(let m=0;m<16;m++){
  const chords=scores[w][m%8],at=m*bar;
  if(m%4===2||m%4===3)bow(at+.27,chords[1]+12,bar*.92,.096,.19,.9993);
  if(m>=7&&m<=13){
   [1,2,3,4,3,2].forEach((degree,j)=>{
    note(at+beat*(.21+j*.53),chords[degree]+(j<2?12:24),3.7,.046+.012*sin(m),.37*cos(m+j),2);
   });
   if(m%2)bow(at-.12,chords[0],bar*1.52,.118,-.27,.999);
  }
 }
 save('Sound/zen'+w,.71)
}
// Short nonlooping voices. Each fox has its own pitch, texture and call rhythm.
for(const [id,f,rasp,count] of [['red',508,.21,2],['fire',637,.31,3],['arctic',402,.12,2],['fennec',824,.16,3],['gray',357,.37,1]]){
 for(let mood of ['call','no','bite','full','whine']){
  begin(1.48);
  const pulses=mood==='call'?count:mood==='bite'?3:mood==='full'?2:1;
  for(let j=0;j<pulses;j++){
   const len=round(sr*(mood==='bite'?.14:mood==='no'?.32:mood==='full'?.38:.62/Math.sqrt(count)));
   const off=round(sr*(.018+j*(mood==='bite'?.218:mood==='full'?.41:.41)));
   let p=0,air=0;
   for(let i=0;i<len;i++){
    const x=i/len,t=i/sr;
    const curve=mood==='whine'?1.09+.59*sin(x*3.93):mood==='call'?.87+.47*sin(x*3.8)-.066*j:mood==='no'?.72-.38*x:mood==='full'?.56+.19*sin(4*x)-.11*j:.42+.22*sin(x*3);
    p+=tau*f*curve*(1+.034*sin(t*67)+noise()*rasp*.16)/sr;
    air+=.39*(noise()-air);
    const throat=sin(p+.32*sin(p*2))+.38*sin(2*p)+.19*sin(3*p)+rasp*sin(.51*p)+air*rasp;
    const crunch=(noise()*.59+air)*(.21+.79*abs(sin(t*113)))*exp(-x*3);
    const v=(mood==='whine'?sin(p)+.25*sin(2*p)+air*.11:mood==='bite'?throat*.19+crunch*2:throat)*sin(Math.PI*x)**.81*(.88+.12*sin(t*143));
    L[i+off]+=v;R[i+off]+=v*.97;
   }
  }
  save('Sound/'+id+'-'+mood,.54,false)
 }
 // Four separate performances. Keep this noise stream isolated from music.
 const prevSeed=seed;
 for(const [name,n,gap,length,start,end,arch,breath] of [
   ['yip',2,.245,.173,1.37,.76,.28,.21],
   ['howl',1,0,.91,.65,.82,.59,.08],
   ['bark',3,.34,.198,.91,.42,.18,.79],
   ['chirp',2,.52,.313,.73,1.49,.07,.15]
 ]){
  begin(1.48);
  for(let j=0;j<n;j++){
   const off=round((.018+j*gap)*sr),len=round(length*sr);
   let phase=0,air=0;
   for(let i=0;i<len;i++){
    const x=i/len,t=i/sr;
    const hz=f*(start+(end-start)*x+arch*sin(Math.PI*x))*(1+(j%2?.125:0)-.048*j);
    phase+=tau*hz*(1+.037*sin(t*49)+.022*noise())/sr;
    air+=.32*(noise()-air);
    const pulse=sin(phase+.26*sin(phase*2))+.28*sin(2*phase)+(.16+rasp)*sin(.5*phase);
    const env=sin(Math.PI*x)**(name==='howl'?1.25:.72)*exp(-x*breath*2);
    const v=(pulse*(1-breath*.42)+breath*air*2.7+.12*rasp*sin(3*phase))*env*(1-.18*j);
    L[off+i]+=v;R[off+i]+=v*.97;
   }
  }
  save('Sound/'+id+'-'+name,.56,false)
 }
 seed=prevSeed;
}
for(let k=0;k<4;k++){
 begin(1.7);
 for(let j=0;j<[3,4,9,6][k];j++){
  let phase=0,r=0;
  const len=round(sr*[.135,.19,.12,.32][k]),off=round(sr*(.045+j*[.19,.25,.085,.131][k]));
  for(let i=0;i<len;i++){
   const x=i/len;
   phase+=tau*[3010+x*1300,1740+640*sin(x*4+j),287+j*34+460*x,194][k]/sr;
   r+=.29*(noise()-r);
   const v=(k===3?r:k===2?sin(phase)*.3+r:sin(phase))*sin(x*Math.PI)**1.6;
   L[off+i]+=v;R[off+i]+=v;
  }
 }
 save('Sound/'+['mouse','bird','splash','leaves'][k],.38,false);
}
// Short pad impact followed by turf, dry leaves or powder snow.
for(let ground=0;ground<3;ground++){
 begin(.21);
 let soft=0,grain=0;
 for(let i=0;i<N;i++){
  const t=i/sr;
  soft+=.062*(noise()-soft);
  grain+=[.23,.56,.14][ground]*(noise()-grain);
  const scatter=.31+.69*abs(sin(t*[63,123,81][ground]));
  const hit=sin(tau*(133-335*t)*t)*exp(-t*47);
  const v=(.42*hit+(soft+grain*scatter)*exp(-t*[34,21,28][ground]))*min(1,t*260)*min(1,(N-i)/240);
  L[i]=v;R[i]=v*.98;
 }
 save('Sound/step'+ground,.43,false);
}

// A seamless field of soft rain with isolated impacts on broad leaves.
begin(19);
let mist=0,rumble=0;
for(let i=0;i<N;i++){
 const t=i/sr;
 mist+=.37*(noise()-mist);rumble+=.022*(noise()-rumble);
 const v=(mist*.19+rumble*.43)*(.87+.13*sin(t*tau/19));
 L[i]=v+.029*noise();R[i]=v+.029*noise();
}
for(let j=0;j<620;j++){
 let pan=noise(),at=round(rand01()*N),freq=440+rand01()*1230;
 for(let i=0;i<960;i++){
  const t=i/sr,v=(sin(t*tau*freq*(1+.55*t))*.22+noise()*.78)*.19*min(1,t*900)*exp(-t*138);
  L[(at+i)%N]+=v*(1-pan);R[(at+i)%N]+=v*(1+pan);
 }
}
function rand01(){return (noise()+1)*.5}
save('Sound/rain',.53,false);

// Soft breathing for the grooming and sleeping passages.
for(const doze of [false,true]){
 begin(6.4);
 let phase=0,air=0;
 for(let i=0;i<N;i++){
  const t=i/sr,f=t%3.2;
  const breath=sin(Math.PI*f/3.2)**1.7;
  phase+=tau*(doze?69+14*breath:93+6*breath)/sr;
  air+=.11*(noise()-air);
  const purr=sin(t*tau*(doze?17:23)+sin(t*3));
  const v=breath*(.6+.39*purr)*(sin(phase)+.39*sin(phase*2)+air*(doze?4:.94));
  L[i]=v;R[i]=v*.94;
 }
 save('Sound/'+(doze?'snore':'purr'),.42,false);
}

// Each pair is a beat and a chord tone. Three eight-bar answers over the two
// string verses realign every 48 bars without changing the harmony or the tempo.
const harpFigures=[
 [[.08,1],[.89,2],[1.75,4],[2.86,3]],           // open, rising
 [[.13,2],[.74,4],[1.75,3],[2.66,1],[3.22,2]], // a little woodland lilt
 [[.84,4],[1.86,3],[3.11,2]],                   // spaced descending harmonics
 [[.09,2],[.27,3],[.81,4],[1.91,2],[2.86,3]],  // a quickly rolled chord
 [[.15,1],[1.02,3],[2.73,4],[3.34,2]]          // slow double wave
];
for(let w=0;w<scores.length;w++){
 const beat=restBeats[w],figure=harpFigures[w];
 begin(beat*4*24);
 for(let m=0;m<24;m++){
  const c=scores[w][m%8],verse=floor(m/8),at=m*4*beat;
  if(m%8===7)continue; // room for the string cadence
  for(let j=0;j<figure.length;j++){
   const [time,tone]=figure[j];
   if((m%4===1&&j%2===0)||(verse===1&&j%2===1)||(m%4===3&&j>1))continue;
   const degree=verse===2?figure[figure.length-1-j][1]:tone;
   const octave=verse===1&&degree>=3?24:12;
   const strength=(1-.085*j)*(.81+.16*cos(m*1.8+w));
   note(at+beat*time+.018*sin(m+j),c[degree]+octave,4.1,strength,0,3);
  }
  if(m%4===3||verse===1&&m%2===1)note(at+2.55*beat,c[0]+12,3.8,.61,0,3);
 }
 save('Sound/harp'+w,.56,true,true);
}

// Seamless polymetric mood stems for exploration. Exact world beat, co-prime bar counts:
// music (16 bars) + dawn (24 bars, lcm 48) + night (20 bars, lcm 80) => 240-bar macro cycle.
function flute(start,midi,dur,volume,pan=0){
 const f=440*pow(2,(midi-69)/12),off=round(start*sr),len=round(sr*dur);
 const a=volume*Math.sqrt(.5-.5*pan),b=volume*Math.sqrt(.5+.5*pan);
 let phase=0,air=0;
 const vibRate=tau*(4.4+noise()*.35),vibOff=noise()*3;
 for(let j=0;j<len;j++){
  const t=j/sr,u=j/len,i=(j+off)%N;
  phase+=tau*f/sr*(1+.0042*sin(t*vibRate+vibOff)*min(1,t*1.8));
  air+=.19*(noise()-air);
  const env=sin(Math.PI*u)**1.45*min(1,t*3.2)*min(1,(len-j)/(.32*sr));
  const v=env*(sin(phase)+.24*sin(2*phase)+.06*sin(3*phase)+air*(.045+.05*exp(-t*4)));
  L[i]+=a*v;R[i]+=b*v;
 }
}
const dawnPatterns=[
 [[.25,4],[1.5,2],[2.75,3]],
 [[.5,3],[1.75,4],[3.0,2]],
 [[.5,2],[2.25,4]],
 [[.25,4],[1.25,3],[2.5,2],[3.25,4]],
 [[.5,3],[2.0,4],[3.25,1]]
];
for(let w=0;w<scores.length;w++){
 const beat=worldBeats[w],bar=beat*4;
 // 24-bar Dawn & Daylight pastoral layer (realigns with 16-bar music every 48 bars).
 begin(bar*24);
 for(let m=0;m<24;m++){
  const c=scores[w][m%8],verse=floor(m/8),at=m*bar;
  if(m%4===0||m%4===2)flute(at+beat*.5,c[verse===1?4:3]+12,bar*1.15,.16,verse===2?.25:-.25);
  if(m%8!==7){
   for(const [t,deg] of dawnPatterns[w]){
    if(verse===2&&t>2.4)continue;
    const shift=verse===1&&deg>=3?24:12;
    note(at+beat*t,c[deg]+shift,3.6,.095,.2*sin(m+t),3);
   }
  }
  if(m%8===3||m%8===6)flute(at+beat*1.5,c[2]+24,bar*.82,.11,.15*cos(m));
 }
 save('Sound/dawn'+w,.54);

 // 20-bar Nightfall & Deep Night nocturnal layer (realigns with 16-bar music every 80 bars).
 begin(bar*20);
 for(let m=0;m<20;m++){
  const c=scores[w][m%8],at=m*bar;
  note(at,c[0],bar*1.92,.21,-.18,1);
  note(at+beat*.25,c[1]+12,bar*1.65,.12,.22,1);
  if(m%2===0){
   const starDeg=m%4===0?4:3;
   note(at+beat*(.75+(m%3)*.6),c[starDeg]+24,4.2,.115,.35*sin(m*1.7),2);
  }
  if(m%5===2||m%5===4){
   note(at+beat*2.5,c[2]+24,4.6,.085,-.3,2);
  }
 }
 save('Sound/night'+w,.54);
 // Evening answers the dawn flute from the other side of the stereo field.
 const colors=[6,3,7,9,2];
 begin(bar*16);
 for(let m=0;m<16;m++){
  const c=scores[w][m%8],at=m*bar;
  bow(at,c[2],bar*1.35,.105,.36);
  if(m%4!==3)flute(at+beat*1.25,c[3]+12,bar*.93,.094,-.38);
  if(m%4===2)note(at+beat*2.7,c[0]+24+colors[w],3,.06,.26,2);
 }
 save('Sound/dusk'+w,.50);
 // Low open fifths and irregular glass drops sit behind rain and snow.
 begin(bar*8);
 for(let m=0;m<8;m++){
  const c=scores[w][m],at=m*bar;
  note(at,c[0],bar*1.75,.14,-.25,1);
  note(at+beat*.4,c[1],bar*1.6,.096,.23,1);
  for(let j=0;j<3;j++)note(at+(j+.3+noise()*.19)*beat,c[2+j]+24,2.1,.024,noise()*.76,2);
 }
 save('Sound/storm'+w,.50);
 // Second sixteen-bar rest arrangement. Same tempo and phrase boundaries.
 const slow=restBeats[w]*4;
 begin(slow*16);
 for(let m=0;m<16;m++){
  const c=scores[w][m%8],at=m*slow;
  bow(at,c[0]+12,slow*1.42,.19,-.29);
  bow(at+.32,c[3],slow*1.16,.11,.38);
  if(m%4!==3)flute(at+slow*.32,c[m%2?4:2]+12,slow*.93,.094,.1);
  if(m%2===1)note(at+slow*.72,c[1]+24,4,.063,-.41,3);
 }
 save('Sound/echo'+w,.66);
}
