// De Stadsrand. Original geometry, shared by Three.js and the two native builds.
// The skyline uses two draw calls. Windows and bulbs share an emissive pass.
export function city({tri,end,ball,height,obstacles,groups,secrets,sites,points,markers}){
 const {sin,cos,hypot,PI,abs,max,min,floor}=Math;
 let seed=19370918;
 const random=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
 const pick=a=>a[floor(random()*a.length)];
 const lights=[],lanterns=[],clear=[],added=[],brass=0xc28b47,iron=0x304554,ink=0x1d303e;
 let ox=0,oy=0,oz=0,c=1,s=0;
 function frame(x,y,z,angle=0){ox=x;oy=y;oz=z;c=cos(angle);s=sin(angle)}
 const p=(x,y,z)=>[ox+c*x+s*z,oy+y,oz+c*z-s*x];
 const dir=(x,y,z)=>[c*x+s*z,y,c*z-s*x];
 function quad(a,b,d,e,color,normal,lit=false){
  if(lit){lights.push([a,b,d,e,color,normal]);return}
  tri(a,b,d,color,normal);tri(a,d,e,color,normal);
 }
 function face(x,y,z,w,h,color,side=1,lit=false){
  const u=w/2,v=h/2;
  quad(p(x-u,y-v,z),p(x+u,y-v,z),p(x+u,y+v,z),p(x-u,y+v,z),color,dir(0,0,side),lit);
 }
 function wall(x,y,z,w,h,color,side=1,lit=false){
  const u=w/2,v=h/2;
  quad(p(x,y-v,z-u),p(x,y-v,z+u),p(x,y+v,z+u),p(x,y+v,z-u),color,dir(side,0,0),lit);
 }
 function box(x,y,z,w,h,d,color,lit=false){
  for(const side of [-1,1]){
   face(x,y,z+side*d/2,w,h,color,side,lit);
   wall(x+side*w/2,y,z,d,h,color,side,lit);
   const v=y+side*h/2;
   quad(p(x-w/2,v,z-d/2),p(x+w/2,v,z-d/2),p(x+w/2,v,z+d/2),p(x-w/2,v,z+d/2),color,[0,side,0],lit);
  }
 }
 // A tapered shaft, pipe or feather with the end caps wound outwards.
 function rod(a,b,r,R,color,n=7){
  const A=p(...a),B=p(...b),x=B[0]-A[0],y=B[1]-A[1],z=B[2]-A[2],d=hypot(x,y,z),h=hypot(x,z);
  const u=h?[z/h,0,-x/h]:[1,0,0];
  const v=h?[-x*y/(h*d),h/d,-z*y/(h*d)]:[0,0,1];
  const ring=i=>u.map((q,j)=>q*cos(2*PI*i/n)+v[j]*sin(2*PI*i/n));
  const off=(o,q,t)=>o.map((f,j)=>f+t*q[j]);
  for(let i=0;i<n;i++){
   const j=ring(i),k=ring(i+1),a0=off(A,j,r),a1=off(A,k,r),b0=off(B,j,R),b1=off(B,k,R);
   tri(a0,a1,b0,color,j);tri(A,a0,a1,color,[-x,-y,-z]);
   if(R){tri(b0,a1,b1,color,k);tri(B,b0,b1,color,[x,y,z])}
  }
 }
 function dot(x,y,z,r,color){ball(p(x,y,z),[r,r,r],color,7,5,.65)}
 function footprint(x,z,r){
  const [a,,b]=p(x,0,z);
  if(secrets.some(([u,,v])=>hypot(a-u,b-v)<r+1.12)||points.some(([u,,v])=>hypot(a-u,b-v)<r+1.5)||
     sites.some(([u,v])=>hypot(a-u,b-v)<r+1.1))throw Error('Stadsrand: blocked discovery at '+[a,b]);
  added.push([a,b,r]);clear.push([a,b,r+.44]);
 }
 function lamp(x,z,y,H=3){
  rod([x,y-.55,z],[x,y+.39,z],.17,.109,iron,9);
  rod([x,y,z],[x,y+H,z],.087,.052,ink,8);
  for(const h of [.4,H-.13])rod([x,y+h,z],[x,y+h+.073,z],.114,.114,brass);
  box(x,y+H,z,.46,.085,.46,iron);
  box(x,y+H+.273,z,.31,.49,.31,0xffdb91,true);
  for(const a of [-1,1])for(const b of [-1,1])box(x+a*.167,y+H+.27,z+b*.167,.037,.57,.037,ink);
  rod([x,y+H+.54,z],[x,y+H+.8,z],.398,.031,iron,4);
  dot(x,y+H+.821,z,.056,brass);
 }

 // Two staggered streets outside the island. Each façade has its own dark
 // floors, occupied suites and occasional continuous bands of reflected sky.
 const dusk=[0x304b60,0x334155,0x455b70,0x45495f,0x4f5363,0x375667,0x505369];
 const windows=[0xffbf73,0xffdd9d,0xffcb82,0xffe6bc,0xe29d68,0x9fe0dd,0xffdda7];
 function highrise(x,z,w,d,H,style){
  frame(x,0,z);
  const paint=pick(dusk),trim=pick([0x70849a,0x5e7181,0x887264,0x728889]);
  box(0,H/2-2,0,w,H+4,d,paint);
  const floorH=style===0?3.27:3.58,n=max(3,floor((w-1)/2.23)),m=max(3,floor((d-1)/2.32));
  // Keep the windows separate from the façade even at the opposite shore.
  const front=d/2+.145;
  for(let i=0,y=14;y<H-1.6;y+=floorH,i++){
   const stripe=style===2&&i%5===1;
   const lit=random()>.16;
   const tone=pick(windows);
   if(stripe){
    face(0,y,front,w-.68,1.66,trim);
    for(let j=0;j<3;j++)face((j-1)*w*.301,y,front+.037,w*.284,.76,tone,1,true);
   }else{
    for(let j=0;j<n;j++){
     const on=lit&&random()>.46;
     if(!on&&random()>.64)continue;
     face((j-(n-1)/2)*(w-1)/n,y,front,(w-1)/n*(style===1?.49:.72),style===1?1.98:1.33,
      on?(random()>.21?tone:pick(windows)):ink,1,on);
    }
   }
   for(const side of [-1,1])for(let j=0;j<m;j++){
    if(random()>.49||!lit)continue;
    wall(side*(w/2+.143),y,(j-(m-1)/2)*(d-1)/m,1.09,1.38,tone,side,true);
   }
  }
  if(style===1)for(const side of [-1,1]){
   box(side*(w/2-.23),H*.55,front,.57,H*.91,.38,trim);
   face(side*(w/2-.23),H*.83,front+.206,.17,H*.3,0xffc77b,1,true);
  }
  box(0,H+.39,0,w+.48,.78,d+.48,trim);
  box(0,H+1.79,0,w*.51,2.1,d*.56,paint);
  if(style===3){
   box(0,H+3.4,0,w*.44,2.7,d*.42,trim);
   box(0,H+4.82,0,w*.46,.31,d*.45,0xf5bd82,true);
   box(0,H+5.9,0,w*.23,2,d*.24,iron);
   rod([0,H+6,0],[0,H+11.5,0],.37,.094,iron);
   box(0,H+11.46,0,.47,.56,.47,0xff7153,true);
  }else if(style===2){
   for(const side of [-1,1]){
    rod([side*w*.32,H,0],[side*w*.32,H+5,0],.26,.15,trim);
    box(side*w*.32,H+5,0,.34,.43,.34,0xff8461,true);
   }
  }else{
   box(0,H+.45,d/2+.25,w*.86,.22,.1,style?0xffbe7a:0x9fefed,true);
  }
 }
 for(let i=-11;i<=11;i++){
  const h=37+random()*32+max(0,26-abs(i-2)*5);
  highrise(i*16+4,-194-random()*9,11+random()*4,10+random()*5,h,(i+13)%4);
 }
 for(let i=-10;i<=10;i++){
  if(i===-2||i===1||i===6)continue;
  const h=23+random()*28+(i===-5||i===4?20:0);
  highrise(i*17,-169+min(30,abs(i)*4.3)-random()*4,11+random()*4,11+random()*6,h,(i+12)%4);
 }
 // A copper clock tower, a tapered observation spire and a water tower.
 highrise(-34,-171,13,13,61,1);
 frame(-34,0,-171);
 box(0,66.1,0,11.8,11.74,11.8,0x5a5260);
 for(const side of [-1,1]){
  for(let i=0;i<40;i++){
   const a=i*PI/20,b=(i+1)*PI/20;
   const at=(t,r)=>p(r*cos(t),66.1+r*sin(t),6.02*side);
   quad(at(a,.09),at(a,4.2),at(b,4.2),at(b,.09),0xffd392,dir(0,0,side),true);
  }
  for(let i=0;i<12;i++){
   const a=i*PI/6;
   rod([3.52*cos(a),66.1+3.52*sin(a),6.1*side],[3.96*cos(a),66.1+3.96*sin(a),6.1*side],.123,.123,ink,4);
  }
  rod([0,66.1,6.17*side],[-2.08,67.1,6.17*side],.32,.19,ink);
  rod([0,66.1,6.17*side],[2.12,68.79,6.17*side],.27,.13,ink);
 }
 box(0,72,0,12.6,.69,12.6,brass);
 rod([0,72.3,0],[0,83,0],8.21,2.18,0x42736f,8);
 rod([0,83,0],[0,93,0],1.46,0,0x35575c,8);
 box(0,92.4,0,.79,1,.79,0xffcd74,true);
 frame(17,0,-173);
 rod([0,-3,0],[0,82,0],6.82,1.86,0x6a7280,12);
 for(const side of [-1,1])rod([side*8,3,0],[0,74,0],1.58,.89,0x3e5164,8);
 for(const [h,r,R,tone] of [[69,3,9,iron],[72,9,9.7,0x798692],[75,9.7,7,ink],[78,7,4,0x566879]]){
  rod([0,h,0],[0,h+3,0],r,R,tone,24);
 }
 for(let i=0;i<32;i++){
  const a=i*PI/16,b=a+.17;
  const pt=(t,h,r)=>p(r*cos(t),h,r*sin(t));
  quad(pt(a,72.3,9.21),pt(b,72.3,9.21),pt(b,74.62,9.75),pt(a,74.62,9.75),i%4?0xffc472:0x90d8e8,[cos(a),0,sin(a)],true);
 }
 rod([0,80,0],[0,99,0],1.04,.12,ink);box(0,99,0,.61,.89,.61,0xff6863,true);
 frame(102,0,-148);
 for(const a of [-1,1])for(const b of [-1,1]){
  rod([a*6,7,b*6],[a*3.8,47,b*3.8],.46,.36,iron,5);
  rod([a*4.8,26,b*4.8],[-a*3.8,43,b*3.8],.21,.17,iron,5);
 }
 rod([0,43,0],[0,54,0],7.65,7.65,0x985e45,16);
 for(const h of [43,48,53])rod([0,h,0],[0,h+.5,0],7.84,7.84,ink,16);
 rod([0,54,0],[0,58,0],8.1,0,0x47566c,16);

 // The old fair on the opposite bank, framed between the clock and the
 // observation spire. The lit rim and gondolas share the window pass.
 // At this distance flat ribbons are steadier than thin round tubes.
 frame(-4,43,-155);
 function ribbon(a,b,w,z,color,lit=false){
  const u=b[0]-a[0],v=b[1]-a[1],t=w*.5/hypot(u,v);
  const pt=(q,s)=>p(q[0]+s*t*v,q[1]-s*t*u,z);
  quad(pt(a,-1),pt(a,1),pt(b,1),pt(b,-1),color,dir(0,0,1),lit);
 }
 for(const side of [-1,1]){
  rod([side*10,-39,-1],[0,1,-1],1.28,.6,ink,5);
  ribbon([side*8.6,-34],[0,0],.22,.15,0x70c7ce,true);
 }
 const rim=(i,r)=>[r*cos(i*PI/24),r*sin(i*PI/24)];
 for(let i=0;i<48;i++){
  ribbon(rim(i,13.8),rim(i+1,13.8),.9,0,ink);
  ribbon(rim(i,14.01),rim(i+1,14.01),.31,.1,i%3?0xffab5d:0xffe6bc,true);
  ribbon(rim(i,13.19),rim(i+1,13.19),.17,.1,0x78eee3,true);
  if(i%3)continue;
  const [u,v]=rim(i,13.8);
  ribbon([0,0],[u,v],.215,0,iron);
  ribbon(rim(i,2.1),rim(i,12.74),.101,.2,i%6?0xff8862:0x9fe0dd,true);
  box(u,v-.76,.81,1.66,1.66,1.05,i%6?0x902f31:0x215057);
  face(u,v-.6,1.37,1.35,.67,0xffd692,1,true);
 }
 box(0,0,.4,1.9,1.9,.45,0xffcf75,true);
 end('skyline','citysky');

 // Three walk-through arches. The piers follow the rising bank, while the
 // rail bed stays level. Only the masonry at ground level blocks the fox.
 const [via,heron,tram,bench,garden]=secrets;
 function place(site,dx,dz,angle=0){
  const x=site[0]+dx,z=site[2]+dz;
  frame(x,height(x,z),z,angle);
 }
 place(via,3.6,0,PI/2);
 const stone=0xc9a483,brick=[0x944839,0x9c5541,0x8c493e,0x995039,0xb46a4b];
 const spring=2.59,arch=2.58,deck=5.96;
 for(const x of [-9.6,-3.2,3.2,9.6]){
  for(const z of [-.61,.61])footprint(x,z,.77);
  box(x,(spring-2.53)/2,0,1.24,spring+2.53,2.2,0x763e36);
  for(const y of [spring-.28,spring])box(x,y,0,1.45,.16,2.44,stone);
  for(let i=0;i<17;i++)for(const side of [-1,1]){
   const y=spring-.5-i*.262;
   const split=i%2?.78:.46;
   face(x-.62+split/2,y,1.106*side,split-.032,.229,pick(brick),side);
   face(x+split/2,y,1.106*side,1.21-split,.229,pick(brick),side);
   for(const tip of [-1,1])wall(x+tip*.626,y,0,2.18,.229,pick(brick),tip);
  }
 }
 for(const x of [-6.4,0,6.4]){
  // Suspended lamps in the vaults, clear of the walking path.
  rod([x,spring+arch+.04,0],[x,4.52,0],.035,.035,ink,4);
  rod([x,4.53,0],[x,4.32,0],.099,.39,brass,6);
  box(x,4.16,0,.32,.34,.32,0xffb956,true);
  box(x,3.98,0,.34,.05,.34,iron);
  lanterns.push(p(x,3.82,0));
  for(let i=0;i<26;i++){
   const a=PI*i/26,b=PI*(i+1)/26;
   const arc=(t,r,z)=>p(x+r*cos(t),spring+r*sin(t),z);
   for(const side of [-1,1]){
    const upper=t=>p(x+arch*cos(t),deck,side*1.1);
    quad(arc(a,arch,side*1.1),arc(b,arch,side*1.1),upper(b),upper(a),0x914837,dir(0,0,side));
    const lip=side*1.13;
    quad(arc(a,arch,lip),arc(b,arch,lip),arc(b,arch+.37,lip),arc(a,arch+.37,lip),
     i%2?stone:0xab7655,dir(0,0,side));
   }
   quad(arc(a,arch,-1.1),arc(b,arch,-1.1),arc(b,arch,1.1),arc(a,arch,1.1),
    i%2?0x754439:0x813e34,dir(-cos(a),-sin(a),0));
  }
  for(const side of [-1,1]){
   box(x,spring+arch+.11,side*1.16,.52,.79,.19,stone);
   box(x,spring+arch-.24,side*1.28,.162,.26,.12,brass);
   const cable=t=>[x+t,spring+1.5+.113*t*t,side*1.28];
   for(let i=-5;i<5;i++){
    const t=i*.61;
    rod(cable(t),cable(t+.61),.021,.021,ink,4);
    const [u,v,w]=cable(t+.305);
    rod([u,v,w],[u,v-.173,w],.014,.014,ink,4);
    box(u,v-.221,w,.093,.149,.093,i%3?0xffd48a:0xff9f64,true);
   }
  }
 }
 for(const x of [-9.6,-3.2,3.2,9.6])box(x,(spring+deck)/2,0,1.24,deck-spring,2.2,0x914837);
 box(0,deck,0,20.78,.41,2.51,stone);
 for(const side of [-1,1]){
  box(0,deck+.31,side*.62,20.68,.112,.12,iron);
  for(const h of [.46,1])box(0,deck+h,side*1.13,20.68,.087,.078,ink);
  for(let i=-10;i<=10;i++)box(i,deck+.63,side*1.13,.062,.88,.062,iron);
 }
 for(let i=-17;i<=17;i++)box(i*.58,deck+.236,0,.175,.1,1.72,0x563c31);
 for(const x of [-9.6,9.6])lamp(x,0,deck+.18,1.68);
 clear.push([ox,oz,2.3]);
 end('park-viaduct');

 // A heron in weathered copper. Folded sheet feathers, slender legs and a
 // curved neck keep the outline readable against the copper woodland.
 place(heron,1,-3,.46);
 footprint(0,0,1.03);
 const verdigris=[0x397d75,0x57a18b,0x79bda4,0x4c9586],bronze=0xb27646;
 for(const [a,b,r,R,col] of [[-.48,.16,1.07,1.07,0x5e6563],[.16,.27,1.09,1,stone],
  [.27,.68,.92,.84,0x716966],[.68,.79,.87,.91,stone],[.79,.86,.78,.71,bronze]])rod([0,a,0],[0,b,0],r,R,col,14);
 face(0,.485,.936,.66,.23,brass);
 for(const side of [-1,1]){
  const a=[side*.146,.85,.042],b=[side*.18,1.55,-.085],d=[side*.14,2.23,.035];
  rod(a,b,.038,.053,bronze);rod(b,d,.054,.072,0x6a7861);
  for(const spread of [-1,0,1])rod(a,[a[0]+spread*.12,.873,.31-abs(spread)*.039],.036,.01,bronze);
 }
 ball(p(0,2.34,0),[.43,.414,.65],0x36766d,13,9,.34);
 const neck=[[0,2.23,.35],[0,2.51,.68],[0,2.8,.66],[0,3.02,.37],[0,3.29,.21],[0,3.48,.41],[0,3.56,.64]];
 for(let i=1;i<neck.length;i++){
  const r=.206-.019*i;
  rod(neck[i-1],neck[i],r+.025,r,verdigris[i%4],9);dot(...neck[i],r,verdigris[i%4]);
 }
 ball(p(0,3.57,.711),[.177,.172,.245],0x68a795,11,7);
 rod([0,3.57,.88],[0,3.51,1.42],.105,0,brass,6);
 for(const side of [-1,1]){
  dot(side*.147,3.607,.759,.044,0xf8c16c);
  rod([side*.077,3.69,.67],[side*.144,3.58,-.06],.049,0,iron,5);
  for(let i=0;i<11;i++){
   const f=i/10;
   const base=[side*(.21+.53*f),2.34+.42*f,.26-.68*f];
   const tip=[side*(1.12+.92*sin(f*1.97)),3.82-.89*f+.16*sin(4*f),.23-1.42*f];
   const rib=[base[0]*.37+tip[0]*.63,base[1]*.45+tip[1]*.55+.24,base[2]*.5+tip[2]*.5];
   rod(base,rib,.138,.141,verdigris[(i+1)%4],5);
   rod(rib,tip,.151,.009,verdigris[i%4],5);
   rod([base[0],base[1],base[2]+.113],[rib[0],rib[1],rib[2]+.126],.021,.012,bronze,4);
  }
 }
 end('park-heron');

 // Retired line 8. Inset timber doors, slatted roof, a folded pantograph,
 // paired wheelsets, brass destination boards and one last light inside.
 place(tram,.25,3.8,-.25);
 const green=0x1e6158,cream=0xe6d4ad,wood=0x774632,glass=0x324d59;
 for(let i=-3;i<=3;i++)for(const side of [-1,1])footprint(i*1.05,side*.54,.64);
 box(0,-.19,0,8.48,1.58,2.38,0x645c54);
 for(let i=-8;i<=8;i++)box(i*.51,.638,0,.25,.107,2.14,wood);
 for(const side of [-1,1]){
  for(let i=0;i<34;i++){
   const x=i*.249-4.1,z=side*(1.15+.076*sin(i*1.41));
   ball(p(x,.482-.103*random(),z),[.22,.188,.19],pick([0x897358,0x68594d,0x786355]),5,3,.12);
  }
  box(0,.719,side*.766,8.51,.158,.095,iron);
  for(const x of [-2.49,-1.62,1.62,2.49]){
   for(const [w,r,tint] of [[.72,.408,ink],[.878,.32,0x874737],[.919,.127,brass]])
    rod([x,1.18,side*w],[x,1.18,side*(w+.068)],r,r,tint,13);
   box(x,1.07,side*.967,.38,.119,.1,iron);
  }
 }
 box(0,1.58,0,7.18,.34,2.13,iron);
 box(0,2.07,0,7.4,.941,2.14,green);
 box(0,2.553,0,7.47,.097,2.21,brass);
 box(0,3.069,0,7.34,1.035,2.09,cream);
 box(0,3.621,0,7.53,.129,2.26,green);
 box(0,3.749,0,7.67,.147,2.385,0x475757);
 box(0,3.886,0,6.83,.21,1.99,0x738581);
 for(let i=-10;i<=10;i++)box(i*.32,4,0,.116,.067,1.93,iron);
 for(const side of [-1,1]){
  const glassZ=side*1.063;
  for(let i=-2;i<=2;i++){
   const x=i*.908;
   face(x,3.067,glassZ,.81,.876,wood,side);
   const on=i===1||i===0;
   face(x,3.067,glassZ+side*.009,.727,.789,on?(i===1?0xffba70:0xff934d):glass,side,on);
   if(on){
    // Inside the last lit compartment, the silhouettes of empty seats
    // and a hanging strap are just visible against the amber windows.
    const pane=glassZ+side*.026;
    for(const a of [-1,1])face(x+a*.246,2.763,pane,.173,.178,wood,side);
    face(x,3.208,pane,.024,.185,ink,side);
    face(x,3.108,pane,.133,.031,ink,side);
   }
   face(x,3.322,glassZ+side*.019,.744,.042,wood,side);
   face(x,2.033,side*1.081,.83,.681,0x2d7565,side);
   face(x,2.033,side*1.088,.766,.629,green,side);
  }
  face(0,2.07,side*1.101,.56,.58,brass,side);
  face(0,2.07,side*1.111,.498,.521,ink,side);
  for(const j of [-1,0,1])face(0,2.07+j*.173,side*1.122,.245,.039,0xffdc89,side,true);
  for(const j of [-1,1])face(.106*j,2.07,side*1.122,.036,.378,0xffdc89,side,true);
  for(const corner of [-1,1]){
   const x=corner*2.88;
   box(x,2.577,side*1.109,1.08,1.98,.119,wood);
   for(const a of [-1,1]){
    const u=x+a*.242;
    face(u,2.11,side*1.177,.39,.85,0x915e3c,side);
    face(u,3.064,side*1.177,.39,.816,glass,side);
    box(u-.144*a,2.434,side*1.204,.046,.179,.06,brass);
   }
   box(x,1.467,side*1.181,1.13,.14,.275,iron);
   box(x,1.29,side*1.278,1.16,.116,.263,wood);
  }
  for(let j=0;j<3;j++)wall(side*3.679,3.048,(j-1)*.623,.552,.752,glass,side);
  rod([side*3.688,2.107,0],[side*3.831,2.107,0],.245,.23,brass,12);
  rod([side*3.829,2.107,0],[side*3.85,2.107,0],.189,.169,0xffd48d,12);
  wall(side*3.858,2.107,0,.197,.197,0xffd895,side,true);
  lanterns.push(p(.42,2.98,side*1.52));
  for(const k of [-1,1])dot(side*3.733,1.88,k*.8,.074,0xb74931);
  box(side*3.774,1.595,0,.13,.177,2.29,iron);
  box(side*3.871,1.418,0,.32,.156,.4,ink);
  box(side*3.789,3.75,0,.243,.651,.68,green);
  wall(side*3.922,3.75,0,.584,.547,ink,side);
  for(const j of [-1,0,1])wall(side*3.94,3.75+j*.191,0,.286,.041,0xffcd6c,side,true);
  for(const j of [-1,1])wall(side*3.94,3.75,.132*j,.038,.403,0xffcd6c,side,true);
  const a=[-.48,4.14,side*.36],b=[.82,4.75,side*.36],d=[-.44,5.57,side*.36];
  rod(a,b,.051,.051,iron);rod(b,d,.051,.051,iron);
  for(let i=0;i<5;i++)box(-.71+i*.328,4.074,side*.36,.167,.143,.18,0x895543);
  // Ivy has found the corners, leaving the glass and route plates visible.
  for(let i=0;i<18;i++){
   const x=-3.37+.072*sin(i*.88)+.027*i;
   ball(p(x,1.61+.102*i,side*1.22),[.151,.12,.068],pick([0x596c35,0x587844,0x97a353]),6,4,.34);
  }
 }
 box(-.44,5.59,0,.11,.08,1.44,brass);
 end('park-tram');

 // The seat faces the skyline. Leave the discovery and view north open.
 place(bench,-1.9,3.11,.16);
 for(const a of [-1,0,1])footprint(a*.99,0,.58);
 for(const side of [-1,1]){
  for(const z of [-.32,.32])rod([side*1.065,-.46,z],[side*1.065,.64,z],.081,.068,ink);
  box(side*1.065,.56,0,.14,.12,.926,iron);
  rod([side*1.065,.45,.26],[side*1.065,1.52,.62],.071,.063,iron);
  rod([side*1.285,.67,-.29],[side*1.285,.991,-.29],.047,.057,iron);
  box(side*1.285,1,.053,.104,.094,.815,iron);
 }
 for(let i=0;i<5;i++)box(0,.675,(i-2)*.178,2.826,.115,.163,i%2?0xa66944:0x9a5637);
 for(let i=0;i<3;i++){
  box(0,.951+i*.212,.347+i*.067,2.76,.18,.102,i%2?0x9d5a39:0xb67e50);
  for(const side of [-1,1])dot(1.065*side,.951+i*.212,.292+i*.067,.028,brass);
 }
 box(0,1.16,.345,.46,.136,.049,brass);
 const post=p(-1.98,0,0);lamp(-1.98,0,height(post[0],post[2])-oy,2.72);footprint(-1.98,0,.22);
 lanterns.push([post[0],height(post[0],post[2])+2.99,post[2]]);
 end('park-overlook');

 // Three raised beds run along the slope. A rain barrel collects water
 // at the low end, away from the meadow's original fruit sites.
 const greens=[0x5f934d,0x8eae54,0x50854c,0x9ab060];
 for(let i=-1;i<=1;i++){
  place(garden,i*2.124,-3.12+i*.44,-.72);
  for(const d of [-.55,.55])footprint(d,0,.749);
  box(0,-.043,0,1.966,.98,1.12,0x56352a);
  for(let row=0;row<3;row++)for(const side of [-1,1]){
   box(0,.04+.18*row,.59*side,2.1,.165,.082,row%2?0xa06543:0x926346);
   box(side*1.003,.04+.18*row,0,.09,.165,1.156,wood);
  }
  for(const a of [-1,1])for(const b of [-1,1])box(a*.947,.183,b*.581,.126,.816,.125,0x79462d);
  for(const side of [-1,1])for(let n=0;n<4;n++){
   const x=(n-1.5)*.443,z=side*.277;
   if(i===1){
    rod([x,.447,z],[x,1.47,z],.023,.014,wood,5);
    for(let j=0;j<5;j++){
     const a=j*2.4+n;
     ball(p(x+.09*cos(a),.602+j*.143,z+.09*sin(a)),[.136,.056,.104],pick(greens),6,4,.23);
     if(j%2)dot(x-.074*cos(a),.598+j*.13,z-.081*sin(a),.093,n%3?0xdd4d2e:0xf29938);
    }
   }else if(i===0){
    for(let j=0;j<7;j++){
     const a=j*PI*2/7;
     ball(p(x+.074*cos(a),.604,z+.074*sin(a)),[.116,.153,.116],j%2?0xf08a24:0xd36824,6,4,.57);
    }
    rod([x,.72,z],[x+.037,.823,z],.04,.028,0x6a7740);
   }else{
    for(let j=0;j<5;j++)ball(p(x+.098*cos(j*2.4),.563+.011*j,z+.086*sin(j*2.4)),[.134,.115,.126],pick(greens),6,4,.46);
   }
  }
 }
 place(garden,3.955,-1.52);footprint(0,0,.55);
 rod([0,-.31,0],[0,1.02,0],.47,.494,wood,16);
 for(const y of [.12,.78,1.015])rod([0,y,0],[0,y+.056,0],.513,.513,iron,16);
 rod([0,1.07,0],[0,1.08,0],.465,.465,0x488d96,16);
 rod([0,.27,.42],[0,.27,.66],.05,.05,brass);
 end('park-allotment');

 // Enamel trail numbers match the five pins on the map. The posts share
 // the footprint of the existing stone piles, leaving the scent route free.
 const glyphs=[
  [[-.13,.12,0,.24],[0,.24,0,-.24],[-.13,-.24,.13,-.24]],
  [[-.15,.19,0,.25],[0,.25,.15,.19],[.15,.19,.15,.09],[.15,.09,-.16,-.24],[-.16,-.24,.16,-.24]],
  [[-.15,.24,.14,.24],[.14,.24,-.04,.02],[-.04,.02,.15,-.06],[.15,-.06,.1,-.22],[.1,-.22,-.13,-.24]],
  [[.09,.24,-.18,-.07],[-.18,-.07,.18,-.07],[.09,.24,.09,-.24]],
  [[.15,.24,-.11,.24],[-.11,.24,-.15,.03],[-.15,.03,.12,.03],[.12,.03,.15,-.17],[.15,-.17,.03,-.25],[.03,-.25,-.13,-.21]]
 ];
 for(const [i,[a,h,b]] of markers.slice(0,5).entries()){
  const angle=Math.atan2(-a,13-b);
  frame(a,h,b,angle);
  rod([0,.66,-.34],[0,3.8,-.34],.073,.047,iron,9);
  for(const y of [1.94,2.1,3.49])rod([0,y,-.34],[0,y+.055,-.34],.103,.103,brass);
  dot(0,3.82,-.34,.101,brass);
  box(0,2.82,-.34,.98,1.08,.14,brass);
  for(const d of [1,-1]){
   face(0,2.82,-.34+d*.083,.9,.99,0x0d4041,d);
   face(0,3.205,-.34+d*.093,.72,.065,0xffbd56,d,true);
   for(const [u,v,w,h] of glyphs[i]){
    const r=.034/hypot(w-u,h-v),dx=r*(h-v),dy=r*(u-w);
    const pt=(X,Y)=>p(d*X,2.81+Y,-.34+d*.105);
    quad(pt(u-dx,v-dy),pt(u+dx,v+dy),pt(w+dx,h+dy),pt(w-dx,h-dy),0xffecb2,dir(0,0,d),true);
   }
  }
  end('park-number-'+(i+1));
 }
 for(const q of lights)quad(...q);
 end('city-lights','citylight');

 // Keep two framed views open, sparing the orchard and both portal routes.
 // Remove a collision disc only when its matching natural instance is gone.
 const removed=new Set(),parks=secrets.slice(0,5);
 const approach=[[88,29,5.85],[95,27,6.1],[-85,38,5.36],[-90,-45.5,6.52],[41,-61,5.72],[9,78,5.84]];
 const key=(x,z)=>x+','+z;
 function inView(x,y,z,scale,a,b,reach,width){
  const d=b-z;
  return d>0&&d<reach&&y+10*scale>4+d*.17&&abs(x-a*(1-d/(b+170)))<2.8+width*min(d,34);
 }
 for(const g of groups){
  const tree=/^tree\d+$/.test(g.name),rock=g.name==='boulders';
  if(!(tree||rock||g.kind==='plant'||g.kind==='grass'))continue;
  g.instances=g.instances.filter(([x,y,z,scale])=>{
   // The view from the hill opens west to the copper clock and east to
   // the water tower. Keep the low trees in the valley below the sightline.
   const crest=-60-z;
   const overlook=crest>0&&crest<55&&y+10*scale>13+crest*.12&&
    x>37-min(crest,32)*1.1&&x<50+min(crest,32)*.46;
   const sight=tree&&(inView(x,y,z,scale,0,13,71,.48)||overlook||
    approach.some(([a,b,r])=>hypot(a-x,b-z)<r));
   if(!sight){
    if(!parks.some(([a,,b])=>abs(a-x)<14&&abs(b-z)<14))return true;
    if(!clear.some(([a,b,r])=>hypot(a-x,b-z)<r+(tree?1.32:rock?.45:0)))return true;
   }
   if(tree||rock)removed.add(key(x,z));
   return false;
  });
 }
 for(let i=obstacles.length-1;i>=0;i--){
  const [x,z]=obstacles[i];
  if(removed.has(key(x,z)))obstacles.splice(i,1);
 }
 obstacles.push(...added);
 return lanterns;
}
