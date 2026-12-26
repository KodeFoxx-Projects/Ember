// Four original field effects. These use a private random stream so that
// changing the number of cars never changes the rest of the game's audio.
export function cityAudio(sr,emit){
 const {sin,cos,exp,round,PI}=Math,tau=2*PI;
 let seed=0xa51cdef;
 const noise=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/2147483648)-1;
 let tape;
 // Wrap a whole pass around the seam. The two independent surroundings
 // repeat together only every 17 x 13 seconds.
 function print(time,duration,signal){
  const start=round(time*sr),n=round(sr*duration);
  for(let i=0;i<n;i++)tape[(start+i)%tape.length]+=signal(i/sr,i/n);
 }
 function wheels(time,duration,rpm,level){
  let low=0,air=0,dust=0,phase=0;
  print(time,duration,(t,u)=>{
   const at=sin(PI*u)**2;
   const n=noise();
   low+=.032*(n-low);air+=.28*(n-air);dust+=.009*(low-dust);
   // Air over tyres and muffled combustion, dropping in pitch as it recedes.
   phase+=tau*rpm*(1+.065*cos(PI*u)+.004*sin(5*t))/sr;
   return level*at*(1.9*(low-dust)+.13*air*at+.06*sin(phase)+.035*sin(2*phase));
  });
 }
 tape=new Float32Array(17*sr);
 for(let i=0;i<11;i++)wheels(1.51*i,6.1+noise()*1.7,94+noise()*33,.72+.26*noise());
 emit('city-road',tape,.61);

 // Two distant patches of field crickets, with unequal syllable spacing.
 tape=new Float32Array(13*sr);
 for(let family=0;family<2;family++){
  let onset=family*.84;
  while(onset<13){
   const pulses=4+round(noise()),hz=family?3440:2820,gain=family?.46:.69;
   for(let p=0;p<pulses;p++){
    const f=hz+noise()*71;
    print(onset,.026+.004*noise(),(t,u)=>gain*sin(PI*u)**2*
     (sin(tau*f*t+.89*sin(11*u))+.18*noise()));
    onset+=.043+.007*noise();
   }
   onset+=.92+.64*noise();
  }
 }
 emit('city-dusk',tape,.31);

 // Steel-wheel whine and two mechanical strokes on the same tram bell.
 // Inharmonic overtones and a separate striker transient, no score notes.
 tape=new Float32Array(sr*5);
 wheels(0,5,121,.46);
 print(.28,4.35,(t,u)=>.053*sin(PI*u)**3*sin(tau*(413*t+15*t*t)+.18*sin(38*t)));
 for(const [when,gain] of [[.81,1],[1.16,.77],[1.027,.1],[1.377,.08]]){
  print(when,2.4,(t,u)=>{
   const body=.69*sin(tau*875*t)*exp(-3.3*t)+.31*sin(tau*893*t)*exp(-4.2*t)
    +.42*sin(tau*1907*t)*exp(-6*t)+.24*sin(tau*3112*t)*exp(-8*t);
   return gain*(1-exp(-1700*t))*(.36*noise()*exp(-240*t)+body)*(1-u);
  });
 }
 emit('city-tram',tape,.65);

 // A truck crosses expansion joints. Each axle excites the viaduct twice,
 // followed by a low reflection from the stone vault.
 tape=new Float32Array(sr*6);
 wheels(0,6,69,.85);
 for(const [when,gain] of [[1.82,.8],[2.12,.62],[3.41,1],[3.71,.71]]){
  for(const [delay,echo] of [[0,1],[.119,.32],[.225,.17]]){
   print(when+delay,.83,(t,u)=>gain*echo*(1-exp(-670*t))*(1-u)*(
     .66*sin(tau*79*t)*exp(-8*t)+.31*sin(tau*131*t)*exp(-10*t)+noise()*.3*exp(-65*t)));
  }
 }
 emit('city-bridge',tape,.63);
}
