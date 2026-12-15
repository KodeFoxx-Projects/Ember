// Shared geometry. Positions are metres, +Y up, the fox looks down -Z.
const {sin, cos, sqrt, abs, atan2, exp, hypot, min, max, PI} = Math, TAU=2*PI;
const add=(a,b)=>a.map((v,i)=>v+b[i]), sub=(a,b)=>a.map((v,i)=>v-b[i]);
const mul=(a,s)=>a.map(v=>v*s), mix=(a,b,t)=>add(mul(a,1-t),mul(b,t));
const cross=([x,y,z],[i,j,k])=>[y*k-z*j,z*i-x*k,x*j-y*i], unit=a=>mul(a,1/(hypot(...a)||1));
const dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2], clamp=t=>min(1,max(0,t));
const tint=c=>typeof c==='number'?[c>>16,(c>>8)&255,c&255]:c;
let seed=1;
function rand(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296}
const range=(a,b)=>a+(b-a)*rand(), pick=a=>a[Math.floor(rand()*a.length)];
export const lands=[
 {name:'Zonvallei',time:'Gouden uur',track:'Geel gras',sky:['1d709f','ffbd7e','ffdfa2'],sun:[.21,.224,-1],fog:'bfd0d2',
  meadow:[0x385d35,0x85a536,0xdda52e],path:0xbf8352,bloom:[0xffeaae,0xfffcf6,0xff8353,0xafa0fb],leaf:[0xf6a835,0xc45c26,0x70a02b],fir:[0x104a44,0x0c363a,0x36654a],stone:0x727475,water:0x147f91,
  points:[[-4.8,5.6,'Zoete bramen','Snoep van de bramen','Onder de stekels hangen de rijpste vruchten.'],[1.2,0,'Aan de oever','Drink uit het meer','Een kring in het water. Even zie je je eigen snuit.'],[-17,-10,'Geritsel','Spring in het gras','Onder je poten schiet een veldmuis haar hol in.'],[24,8,'Wintervoorraad','Begraaf een bes','Je onthoudt de geur van deze plek voor later.'],[12,29,'Veilig thuis','Kruip in je hol','Je staart past precies over je neus.']]},
 {name:'Koperwoud',time:'Ochtendmist',track:'Onder het bladerdak',sky:['6080a1','ffb497','fff1ca'],sun:[-.38,.28,-1],fog:'edbdac',
  meadow:[0x753e33,0xb05d2c,0xe19a39],path:0xedb675,bloom:[0xf86824,0xffdc5b,0xfffaf0,0xfd8b4e],leaf:[0xd22813,0xff6d1d,0xffb523],fir:[0x214341,0x2a5452,0x7d6134],stone:0x755c58,water:0x397d89,
  points:[[4,8,'Rozenbottels','Proef een rozenbottel','Langs de bosrand hangen de vruchten vol dauw.'],[-7,-1,'Bronwater','Drink bij de bron','De mist trekt op. Je oren draaien naar de overkant.'],[18,-19,'Bladerritsel','Duik in de bladeren','Een wolk koperkleurige bladeren stuift omhoog.'],[-25,12,'Eikenwortels','Verstop je buit','Je duwt met je neus het laatste blad op zijn plek.'],[-4,33,'De oude burcht','Rust onder de wortels','Onder de eik ruikt het naar droge aarde.']]},
 {name:'Maanmeer',time:'Poolnacht',track:'Licht op het ijs',sky:['102052','648ab2','c1f7ff'],sun:[.24,.32,-1],fog:'42638e',
  meadow:[0x92b0cd,0xdde8fa,0xb2dfe8],path:0x94b7d1,bloom:[0xd2fcff,0xa9dfe9,0xc8bcff,0xffffff],leaf:[0xa2c8d6,0x92c1d9,0xe8ecff],fir:[0x265073,0x315066,0x244662],stone:0x596385,water:0x276297,
  points:[[-5,7,'Rode vossenbes','Zoek onder de sneeuw','Onder het ijs is de schil nog rood.'],[10,-1,'Smeltwater','Drink tussen de schotsen','Een dun stroompje zoekt zijn weg over het ijs.'],[-22,-8,'Onder de sneeuw','Maak een muizensprong','Je oren hoorden precies waar het bewoog.'],[21,16,'Geheim plekje','Graaf een kuiltje','De eerste vlokken wissen je sporen alweer uit.'],[-14,21,'Winternest','Rol je op','Het noorderlicht danst boven je hol.']]}
];
const sq=a=>a*a;
export function pathX(z,k){return 3.2*sin((z-13)*.24)-.21*(13-z)+k*.65*sin(z*.37)}
export function height(x,z,k){
 const r=hypot(x,z);
 const lake=hypot((x-9+5*k)/(14-1.6*k),(z+11)/(12+1.4*k));
 const island=3.6*exp(-sq((x-9+5*k)/4)-sq((z+13)/3.2));
 const rolling=.66*sin(x*.145+k)*cos(z*.147)+.5*sin(z*.224+k)+.29*sin(x*.29+z*.12)+.12*sin(z*.55-x*.43);
 return 1.65+rolling+1.2*exp(-sq((z-14)/8)) - 4.1/(1+exp((lake-1)*7))+island
 +max(0,r-28)*(.078+.065*sin(atan2(z,x)*8+k))+max(0,r-50)*.035;
}
// A stream of coloured vertices. The fourth colour channel encodes wind weight.
let data,n,groups;
function begin(){data=new ArrayBuffer(1024*1024);n=0}
function vertex(p,col,normal,w=0){
 if(n*20+20>data.byteLength){const b=new ArrayBuffer(data.byteLength*2);new Uint8Array(b).set(new Uint8Array(data));data=b}
 const pos=new Float32Array(data,n*20,3),v=new Uint8ClampedArray(data,n*20+12,8);
 for(let i=0;i<3;i++){pos[i]=p[i];v[i]=normal[i]*127+128;v[4+i]=col[i]}
 v[7]=w*255;n++;
}
function end(name,kind='solid',instances=[]){
 groups.push({name,kind,instances,count:n,bytes:new Uint8Array(data,0,n*20)});begin();
}
function tri(a,b,c,col,dir=null,smooth=0,ns=null){
 let normal=unit(cross(sub(b,a),sub(c,a)));
 const flip=dir&&dot(normal,dir)<0;
 if(flip)normal=mul(normal,-1);
 const rgb=tint(col);
 for(let i of flip?[0,2,1]:[0,1,2])vertex([a,b,c][i],rgb,ns?unit(mix(normal,ns[i],smooth)):normal)
}
function ball(p,s,col,l=9,m=6,soft=.4,jag=0){
 const rows=[];
 for(let i=0;i<=m;i++){
  const t=PI*(i/m-.5), row=[];
  for(let j=0;j<l;j++){
   const a=TAU*(j+.45*(i%2))/l,dir=[cos(a)*cos(t),sin(t),sin(a)*cos(t)];
   const d=(i&&i<m&&jag)?range(1-jag,1+jag):1;
   row.push([add(p,dir.map((v,h)=>v*s[h]*d)),unit(dir.map((v,h)=>v/s[h]))])
  }
  rows.push(row)
 }
 for(let i=0;i<m;i++)for(let j=0;j<l;j++){
  const k=(j+1)%l;
  const [a,b,c,d]=[rows[i][j],rows[i][k],rows[i+1][j],rows[i+1][k]];
  const face=(a,b,c)=>tri(a[0],b[0],c[0],col,add(add(a[1],b[1]),c[1]),soft,[a[1],b[1],c[1]]);
  if(i)face(a,b,i%2?d:c);
  if(i<m-1)face(c,d,i%2?a:b)
 }
}
function stick(a,b,r,s,col,L=7){
 const v=unit(sub(b,a)),u=unit(cross(v,abs(v[0])<.9?[1,0,0]:[0,0,1])),w=cross(v,u);
 const vec=j=>add(mul(u,cos(TAU*j/L)),mul(w,sin(TAU*j/L)));
 for(let j=0;j<L;j++){
  const h=vec(j),i=vec(j+1),A=add(a,mul(h,r)),B=add(a,mul(i,r)),C=add(b,mul(h,s)),D=add(b,mul(i,s));
  tri(A,B,C,col,h);if(s)tri(B,C,D,col,i);
  if(s)tri(b,C,D,col,v)
 }
}
// Cross sections along Z. Local widths, heights and offsets shape the coat.
function coat(rings,paint,L=16){
 const ring=([z,y,w,h,x=0])=>Array.from({length:L},(_,i)=>{
   const a=TAU*i/L;
   return [[x+w*sin(a),y+h*cos(a),z],[sin(a),cos(a),0]]
 });
 for(let q=1;q<rings.length;q++){
  const row=ring(rings[q-1]),next=ring(rings[q]);
  for(let i=0;i<L;i++){
   const j=(i+1)%L,[a,b,c,d]=[row[i],row[j],next[i],next[j]];
   const col=paint(q,i,cos(TAU*(i+.5)/L)), f=(a,b,c)=>tri(a[0],b[0],c[0],col,add(a[1],b[1]),.46,[a[1],b[1],c[1]]);
   f(a,b,c);f(b,c,d)
  }
 }
}
// Character names, descriptions and geometry are shared by both game clients.
// IDs stay stable in saved journals, independent of the order in this list.
export const foxes=[
 {id:'red',name:'Rode vos',latin:'Vulpes vulpes',detail:'Een roestkleurige vacht, donkere poten en een witte staartpunt.',scale:1,colors:['e8500f','f86013','fff0cc','291e25','ae3816','d64b10','eb976b','ffbc65']},
 {id:'fire',name:'Vuurvos',latin:'Fantasievos',detail:'Uit de gloeiende staart dwarrelen kleine vonken omhoog.',scale:1,colors:['ff4219','ff9427','ffdd7c','341348','c21f63','ee2352','ff764c','ffdb55']},
 {id:'arctic',name:'Poolvos',latin:'Vulpes lagopus',detail:'Kleine ronde oren verdwijnen bijna in de dikke wintervacht.',scale:.92,colors:['dfecfa','ffffff','fffdf3','263346','cddeef','c3d6e8','96a8c6','f8fcff']},
 {id:'fennec',name:'Fennek',latin:'Vulpes zerda',detail:'De grote oren helpen deze kleine woestijnvos om warmte kwijt te raken.',scale:.72,colors:['e9ad66','ffda94','fff3cf','412331','f9d49b','e9b377','f59a81','fff2cb']},
 {id:'gray',name:'Grijze vos',latin:'Urocyon cinereoargenteus',detail:'Een donkere streep loopt over de staart van deze behendige klimmer.',scale:.91,colors:['777982','adaea9','fff2dd','26242f','5b5250','b5774d','c28365','eee2ca']}
];
function fox(spec){
 const [fur,light,cream,soot,rust,side,inner,brow]=spec.colors.map(x=>parseInt(x,16));
 const ice=spec.id==='arctic',sand=spec.id==='fennec',gray=spec.id==='gray',fire=spec.id==='fire';
 const finish=name=>end(spec.id+'.'+name,'fox');
 const wide=ice?1.27:sand?.93:1, deep=ice?1.15:1;
 const bib=fur;
 coat([[-.7,.79,.02,.02],[-.56,.75,.22,.33],[-.35,.72,.28,.34],[.04,.71,.237,.27],[.33,.72,.265,.29],[.5,.71,.21,.23],[.59,.7,.04,.05]]
  .map(([z,y,w,h])=>[z,y,w*wide,h*deep]),
  (q,i,h)=>h<-.66&&q<5?cream:gray?h>.7?0x656771:h<-.32?side:i%3===0?0x87898c:fur:h>.68?light:h<-.32?side:fur);
 ball([0,.89,-.47],[.268*wide,.407*deep,.28],bib,14,10,.65);
 ball([0,.775,-.591],[.239*wide,.32*deep,.18*deep],cream,13,9,.75);
 for(let s of [-1,1])for(let i=0;i<4;i++)stick([s*.19*wide,.73+i*.084,-.51],[s*(.225+i*.016)*wide,.55+i*.086,-.38],.083,0,i===0?cream:bib);
 if(ice)for(let i=0;i<16;i++){
  const a=TAU*i/16;
  ball([.249*sin(a),.925,-.414+.22*cos(a)],[.126,.223,.118],i%3?fur:cream,8,6,.86)
 }
 if(fire)for(let s of [-1,1])for(let i=0;i<5;i++){
  stick([s*.125,1.016-.024*i,-.41+.075*i],[s*.23,1.337-.062*i,-.136+.098*i],.103,0,i%2?light:0xff5d1c,8)
 }
 finish('body');
 const muzzle=ice?.77:sand?.86:1;
 coat([[-.533,-.055,0,0],[-.45,-.04,.1,.077],[-.328,-.019,.172,.143],[-.207,.035,.262,.241],[-.032,.04,.323,.289],[.136,.056,.285,.262],[.244,.041,.19,.19],[.302,.02,.001,.001]]
  .map(([z,y,w,h])=>[z*muzzle,y,w*(ice?1.11:1),h*(ice?1.09:1)]),
  (q,i,h)=>h<((q<=3)?-.21:-.49)?cream:gray?h<-.09?cream:h>.7?light:q<3?0x60595b:fur:h>.7?light:fur,20);
 for(let s of [-1,1]){
  const X=x=>x*s*(ice?1.11:1);
  for(let i=0;i<3;i++){
   stick([X(.19),-.053+i*.041,-.045],[X(.326+.023*i),-.152+i*.068,.058],.101,0,i===2?fur:cream,8)
  }
  if(gray){
   stick([X(.208),.05,-.253],[X(.096),-.034,-.43],.038,.009,soot,8);
   ball([X(.216),-.038,-.185],[.074,.059,.095],cream,10,7,.7);
   stick([X(.265),.055,-.132],[X(.267),-.052,.102],.055,.084,0x95614a);
  }
  const ey=sand?1.25:1;
  ball([X(.192),.051,-.257*muzzle],[.044*ey,.059*ey,.044*ey],0x191727,12,8,.95);
  ball([X(.195),.064,-.257*muzzle-.039*ey],[.012*ey,.014*ey,.01*ey],fire?0xffbe35:0xfffdfa);
  ball([X(.21),.142,-.204*muzzle],[.042,.017,.024],brow);
  stick([X(.038),-.099,-.492*muzzle],[X(.139),-.104,-.372*muzzle],.009,.004,soot);
 }
 ball([0,-.013,-.509*muzzle],[.077,.046,.048],soot,11,7,.82);
 ball([0,.012,-.509*muzzle-.023],[.031,.01,.015],0x78605d);
 // Scale the skull, muzzle and ears as a unit about the neck socket.
 const skull=gray?.88:spec.id==='red'?.845:1;
 function headPart(name){
  const view=new DataView(data);
  for(let i=0;i<n;i++)for(let axis=0;axis<3;axis++){
   const off=i*20+axis*4,v=view.getFloat32(off,true);
   view.setFloat32(off,axis===2?v*(.5+.5*skull):v*skull,true);
  }
  finish(name)
 }
 headPart('head');
 for(let s of [-1,1]){
  if(ice){
   ball([s*.218,.254,.006],[.112,.16,.099],fur,14,8,.79);
   ball([s*.218,.281,-.057],[.07,.098,.048],inner,12,8,.79)
  }else if(sand||fire){
   // A shallow concave ear with a lifted rim and soft inner lining.
   const contour=sand?[[.066,.197],[.152,.49],[.405,.833],[.474,.857],[.503,.756],[.485,.483],[.389,.217],[.277,.102]]
                     :[[.07,.19],[.136,.371],[.326,.62],[.327,.468],[.385,.515],[.35,.241],[.287,.125]];
   const center=[s*(sand?.298:.227),sand?.392:.29,-.026];
   const edge=contour.map(([x,y])=>[s*x,y,-.097+.1*y]);
   const inside=edge.map(v=>add(mix(v,center,.196),[0,0,-.026]));
   for(let j=0;j<edge.length;j++){
    const u=(j+1)%edge.length,front=[0,0,-1];
    const rim=sand?light:soot;
    tri(edge[j],edge[u],inside[j],rim,front);tri(inside[j],inside[u],edge[u],rim,front);
    tri(inside[j],inside[u],center,j%3===0?0xffc299:inner,front);
    tri(edge[j],edge[u],add(center,[0,0,.179]),sand?fur:j<3?soot:rust,[0,0,1])
   }
  }else{
   const a=[s*.078,.213,-.106],b=[s*.311,.117,-.008],c=[s*.245,.522,.031],d=[s*.169,.196,.14],e=[s*.234,.247,-.053];
   const rim=gray?0x4d4644:soot;
   for(let [x,y,z,k] of [[a,b,e,rim],[a,e,c,rim],[b,c,e,rim],[a,d,c,rim],[b,d,c,rim],[a,b,d,fur]])
    tri(x,y,z,k,sub(mix(x,y,.5),[s*.193,.22,.038]));
   tri([s*.12,.22,-.113],[s*.282,.163,-.043],[s*.235,.438,-.024],inner,[0,0,-1]);
   stick([s*.094,.213,.05],[s*.237,.389,.065],.074,.016,light);
  }
  headPart(s>0?'earR':'earL')
 }
 const tail=[[0,0,.106,.106],[.21,-.087,.147,.145],[.43,-.195,.191,.19],[.68,-.277,.21,.21],[.89,-.307,.188,.19],[1.04,-.299,.174,.17],[1.19,-.252,.139,.128],[1.33,-.176,.085,.081],[1.462,-.067,.001,.001]];
 if(fire){
  coat([[0,0,.105,.105],[.26,-.1,.166,.182],[.54,-.185,.222,.242],[.79,-.172,.254,.28],[1.09,-.093,.285,.339],[1.34,.1,.248,.291],[1.47,.38,.174,.208],[1.53,.61,.112,.128],[1.44,.817,.004,.004]],
   (q,i,h)=>q>6?0xffdf53:q>4?h<-.1?0xff6027:0xffad29:q>2?h<-.25?0xcf145a:0xff431b:h<0?0x6a1a7d:rust);
  for(let s of [-1,1]){
   stick([s*.177,.02,1.21],[s*.307,.422,1.371],.14,0,0xff8423);
   stick([s*.094,.184,1.34],[s*.164,.716,1.187],.141,0,0xffbc28);
   stick([s*.105,-.18,.85],[s*.224,.278,1.011],.14,0,0xff6a21);
  }
 }else{
  coat(tail.map(([z,y,w,h])=>[z*(ice?.91:1),y,w*wide,h*wide]),(q,i,h)=>{
   if(gray)return q>6||h>.79?soot:h<-.41?light:fur;
   if(sand)return q>6?soot:h<-.29?cream:fur;
   if(ice)return h<-.31?side:h>.33?light:fur;
   return q>6||(q===6&&i%3!==0)?cream:q===1?rust:h<-.25?0xcf4315:h>.4?light:fur
  });
 }
 finish('tail');
 for(let rear of [false,true]){
  const knee=rear?-.093:.046,ankle=rear?.091:.012;
  const paw=ice?fur:sand?cream:gray?0x7d5039:soot,leg=fur;
  ball([0,-.08,0],[.109*wide,.203,rear?.159:.12],leg,10,7,.68);
  stick([0,0,0],[0,-.288,knee],.107*wide,.071*wide,leg,10);
  stick([0,-.28,knee],[0,-.436,ankle],.079*wide,.058*wide,gray?side:rust,9);
  ball([0,-.292,knee],[.074*wide,.082,.08*wide],gray?side:rust);
  stick([0,-.42,ankle*.94],[0,-.617,ankle-.036],.059*wide,.047*wide,paw);
  ball([0,-.621,ankle-.052],[.072*wide,.061,.11*wide],paw);
  finish(rear?'hind':'fore')
 }
}
export function generateFoxes(){
 groups=[];begin();
 for(const spec of foxes)fox(spec);
 return {foxes,groups}
}
function pine(color,snow){
 const trunk=0x5c3a2e;
 stick([0,-.33,0],[.07,8,0],.215,.024,trunk,8);
 for(let i=0;i<8;i++){
  const y=1+i*.84, r=(8.6-y)*.221+.18, c=mul(tint(color),.75+i*.072),L=16;
  const row=Array.from({length:L},(_,j)=>{
   const a=TAU*(j+.41*i)/L,d=r*range(.87,1.08)*(j%2?.67:1);
   return [sin(a)*d,y+(j%2?.36:0)+range(-.16,.16),cos(a)*d]
  });
  const peak=[.11,min(8.7,y+2.55),-.08];
  for(let j=0;j<L;j++){
   const a=row[j],b=row[(j+1)%L];
   tri(a,b,peak,mul(c,range(.9,1.15)),sub(a,[0,y-1,0]));
   tri(a,b,[0,y+.34,0],mul(c,.61),[0,-1,0]);
   if(snow)tri(add(a,[0,.09,0]),add(b,[0,.09,0]),add(peak,[0,.21,0]),0xd2edff,[0,1,0]);
   else if(j%2===0){
    const t=mix(a,peak,.46),u=add(mul([a[0],0,a[2]],1.18),[0,a[1]+.28,0]);
    tri(t,u,b,c,sub(a,[0,y-1,0]));
    tri(t,u,row[(j+L-1)%L],mul(c,.82),sub(a,[0,y-1,0]));
   }
  }
 }
}
function maple(color,winter){
 const bark=0x503232;
 const base=[0,-.26,0],mid=[.21,2.25,-.11];
 stick(base,mid,.39,.251,bark,9);
 for(let i=0;i<6;i++)stick([0,.42,0],[cos(i)*1.12,-.11,sin(i)*1.12],.215,.058,bark);
 for(let i=0;i<10;i++){
  const a=i*2.39, r=i===9?0:range(1.6,2.64)-i*.088;
  const p=[r*cos(a),3.7+i*.285,r*sin(a)],joint=mix(mid,p,.54);joint[1]-=.43;
  stick(mid,joint,.155,.095,bark);stick(joint,p,.109,.04,bark);
  const c=mul(tint(color),range(.77,1.04)+i*.013);
  ball(p,[1.55,1.15,1.39],c,8,5,.24,.2);
  for(let k=0;k<6;k++){
   const b=add(p,[cos(k*2.4)*1.18,range(-.43,.68),sin(k*2.4)*1.24]);
   ball(b,[.73,.63,.79],mul(c,range(.88,1.15)),6,4,.34,.23)
  }
  for(let j=0;j<61;j++){
   const a=rand()*TAU,d=range(1.19,2.09),q=add(p,[d*cos(a),range(-1.04,1.09),d*sin(a)]),o=range(.07,.24);
   tri(q,add(q,[o,.13,-o]),add(q,[-o,.21,o*.24]),mul(c,range(.78,1.31)),[0,1,0])
  }
 }
}
function flora(k,l){
 let inst=Array.from({length:6},()=>[]),trees=[],rocks=[];
 const plant=(m,x,z,s)=>{inst[m].push([x,height(x,z,k),z,s,rand()*TAU]);if(hypot(x,z)<48)trees.push([x,z,s*(m<3?.25:.41)])};
 if(!k){
  plant(0,-6,9,1.43);plant(3,6.4,8.35,1.35);plant(1,-8.7,4.2,1.15);plant(4,-11,-1,1.06);
  plant(1,9,4,.94);plant(0,12,4,1.3);
 } else {plant(4,-5.7,9,1.1);plant(1,6,9,1.3);plant(3,8.1,4,1.23)}
 plant(k===2?0:4,9-5*k,-13,1.03);
 for(let i=0;i<1520;i++){
  const x=range(-70,70),z=range(-70,70),r=hypot(x,z),d=abs(x-pathX(z,k));
  if(r>72||height(x,z,k)<.42||d<2.1||l.points.some(([u,v])=>hypot(u-x,v-z)<2.6))continue;
  if((z<21&&z>-21&&abs(x)<(k===1?4:6.5)+max(0,11-z)*.33)||hypot(x,z-13)<6)continue;
  const close=r<36;
  if(close&&rand()<(k===1?.39:.67))continue;
  const decid=rand()<(k===1?.53:k===2?.06:.17)&&r<36;
  plant((decid?3:0)+Math.floor(rand()*3),x,z,range(.47,close?1.26:1.75));
 }
 for(let i=0;i<6;i++){
  if(i<3)pine(l.fir[i],k===2);else maple(l.leaf[i-3],k===2);
  end('tree'+i,'tree',inst[i])
 }
 for(let i=0;i<560;i++){
  const x=range(-44,44),z=range(-44,44),y=height(x,z,k),s=range(.19,1.29)*(y<.65?1.27:.66);
  if(y<-.3||abs(x-pathX(z,k))<1.38||hypot(x,z-13)<3||l.points.some(([u,v])=>hypot(u-x,v-z)<1.9))continue;
  rocks.push([x,y-.16*s,z,s,TAU*rand()]);if(s>.55)trees.push([x,z,s*.75]);
 }
 ball([0,0,0],[1,.93,.8],l.stone,8,5,.07,.29);
 ball([.7,0,.37],[.44,.45,.57],mul(tint(l.stone),.77),7,4,.17,.22);
 end('boulders','solid',rocks);
 let plants=[[],[],[],[],[],[]];
 for(let i=0;i<25000;i++){
  const x=range(-43,43),z=range(-43,43),y=height(x,z,k),d=abs(x-pathX(z,k));
  if(y<0||d<.82||hypot(x,z)>45)continue;
  const patch=sin(x*1.41+z)+cos(z*2.1)+sin(x*.65-z*.33);
  let which=patch>1&&rand()>.21?Math.floor(4*rand()):4;
  if(y<.32||rand()<.023)which=5;
  if(which===4&&rand()<.71)continue;
  plants[which].push([x,y-.029,z,range(.45,1.28)*min(1,d-.42),rand()*TAU])
 }
 for(let i=0;i<6;i++){
  for(let j=0;j<(i===4?10:i===5?7:4);j++){
   const a=TAU*j/4.2,r=range(.045,.275),u=r*sin(a),v=r*cos(a),h=range(.17,.55);
   const p=[u,h,v],b=[u*.34,-.03,v*.34];
   if(i<4){
    tri(b,add(b,[.023,0,.01]),p,0x53813a,[0,1,0]);
    const size=range(.046,.089);
    for(let k=0;k<5;k++){
     const a=TAU*k/5;
     tri(p,add(p,[size*sin(a),.045,size*cos(a)]),add(p,[size*sin(a+1.24),.03,size*cos(a+1.24)]),l.bloom[i],[0,1,0])
    }
    tri(add(p,[-.021,.021,-.02]),add(p,[.035,.021,0]),add(p,[0,.021,.036]),0xffb429,[0,1,0])
   }else if(i===4){
    const c=mul(tint(l.meadow[0]),range(.92,1.3));
    tri(b,[u*2,h*.91,v*2],[u+.11*cos(a),h*.79,v-.11*sin(a)],c,[0,1,0]);
    tri(b,[u*2,h*.91,v*2],[u-.11*cos(a),h*.79,v+.11*sin(a)],mul(c,1.25),[0,1,0])
   }else{
    tri(b,add(b,[.025,0,.016]),[u,h*1.9,v],l.meadow[1],[0,1,0]);
    stick([u,h*1.64,v],[u*1.07,h*2.03,v*1.07],.029,.01,k===2?0xd4e7ef:0xfadb85,4)
   }
  }
  end('flower'+i,'plant',plants[i])
 }
 return trees
}
function soil(k,l){
 const L=168, step=.43, rows=[];
 function sample(x,z){
  const y=height(x,z,k),d=abs(x-pathX(z,k))+.19*sin(z*2.86)+range(-.115,.115);
  const variation=clamp(.42+.24*cos(z*.8+x*.365)+.28*sin(x*.344-z*.51)+range(-.11,.11));
  let c=mix(tint(l.meadow[0]),tint(l.meadow[1]),variation);
  c=mix(c,tint(l.meadow[2]),clamp(.27+.25*sin(x*.9+z)+.17*cos(z*.57)));
  c=mix(c,tint(l.path),max(clamp((1.28-d)*3.2),clamp((.36-y)*4)));
  if(y>4)c=mix(c,tint(l.stone),clamp((y-4)/8));
  let normal=unit([height(x-.18,z,k)-height(x+.18,z,k),.36,height(x,z-.18,k)-height(x,z+.18,k)]);
  return [[x,y,z],mul(c,range(.94,1.05)),normal]
 }
 for(let j=-L;j<=L;j++){
  const row=[];
  for(let i=-L;i<=L;i++)row.push(sample(i*step,j*step));
  if(j>-L)for(let i=0;i<2*L;i++){
   const a=rows[i],b=rows[i+1],c=row[i],d=row[i+1];
   for(let p of [a,c,b,b,c,d])vertex(...p)
  }
  rows.splice(0,rows.length,...row)
 }
 end('terrain','ground');
 // Bands of alpine rock, each crest is broken into ridges with snow on steep faces.
 for(let ring=0;ring<2;ring++){
  const len=420, layers=14, cells=[];
  for(let i=0;i<len;i++){
   const a=TAU*i/len, peak=ring===0?36:18;
   const h=peak+7*sin(9*a+2)+5*sin(17*a)+4*cos(32*a)+range(-1.9,1.9)-15*exp(-sq((a-.28)/.32));
   const row=[];
   for(let j=0;j<=layers;j++){
    const t=j/layers,r=57+37*t+28*(1-ring)+range(-2,2)+3*cos(40*a),u=a+t*.017;
    row.push([r*sin(u),-7+h*t+range(-1.1,1.1),-r*cos(u)])
   }
   cells.push(row)
  }
  for(let i=0;i<len;i++)for(let j=0;j<layers;j++){
   const [a,b]=[cells[i],cells[(i+1)%len]];
   for(let f of [[a[j],b[j],a[j+1]],[a[j+1],b[j],b[j+1]]]){
    const snow=f[0][1]>(k===2?12:19)+range(-2,2);
    tri(...f,mul(tint(snow?0xffead9:ring?0x34576a:0x65819a),range(.87,1.1)),mul(f[0],-1))
   }
  }
 }
 end('alps','mountain');
 const blades=[];
 for(let i=0;i<72000;i++){
  const x=range(-45,45),z=range(-45,45),y=height(x,z,k),d=abs(x-pathX(z,k));
  if(y<.08||d<.77||hypot(x,z)>46)continue;
  blades.push([x,y-.037,z,range(.39,1.32)*min(1.15,d-.34),rand()*TAU])
 }
 for(let j=0;j<9;j++){
  const a=rand()*TAU,x=range(-.19,.19),z=range(-.19,.19),w=range(.015,.047),h=range(.135,.415);
  const c=mul(tint(j%3===0?l.meadow[2]:l.meadow[1]),range(.86,1.17));
  vertex([x-w*cos(a),-.02,z-w*sin(a)],mul(c,.58),[.15,.88,.25]);
  vertex([x+w*cos(a),-.02,z+w*sin(a)],mul(c,.64),[.15,.88,.25]);
  vertex([x+.124*sin(a),h,z-.124*cos(a)],mul(c,1.19),[.12,.94,.13],1)
 }
 end('grass','grass',blades)
}
function dens(k,l){
 const loc=[];
 for(let i=0;i<5;i++){
  let [x,z]=l.points[i];
  for(let a=0;a<90&&height(x,z,k)<.24;a++)z+=.15;
  if(i===1)while(height(x,z-.12,k)>.16&&z>-6)z-=.12;
  const y=height(x,z,k);loc.push([x,y,z]);
  if(i===0){
   // Separate fruit instances so a cluster can be picked without stripping the leaves.
   const berries=[];
   const fruit=[0x772052,0xe53026,0xc80e34][k];
   ball([0,0,0],[.078,.087,.078],fruit,9,6,.68);
   for(let i=0;i<6;i++)ball([.056*sin(i),.027,.056*cos(i)],[.034,.041,.034],k?fruit:0xaa2053,6,4,.65);
   ball([0,.076,0],[.04,.018,.041],0x75882f,5,4);
   for(let j=0;j<16;j++){
    const a=TAU*j/16,r=.67+.057*sin(j*5),h=.49+.124*sin(7*j);
    for(let b=0;b<2;b++)berries.push([x+r*cos(a)-.107*b*sin(a),y+h+.096*b,z+r*sin(a)+.107*b*cos(a),.97-.21*b,a]);
   }
   end('fruit0','solid',berries);
   for(let j=0;j<15;j++){
    const a=TAU*j/15,h=.31+.116*sin(j*7);
    const p=[.43*cos(a),h,.43*sin(a)];
    stick([0,0,0],p,.044,.023,0x502f25);
    ball(p,[.253,.254,.242],pick([0x395438,0x66933c,0x92a440]),7,5,.3,.16);
    for(let b=0;b<4;b++){
     const top=[.73*cos(a+b*.1),h+.024*b,.73*sin(a+b*.1)];
     tri(top,add(p,[.094,.12,-.17]),add(p,[-.072,.19,.04]),0x90ae42,[0,1,0]);
    }
   }
   ball([0,.46,0],[.49,.34,.5],0x598535,10,6,.47,.12);
  }else if(i===4){
   ball([0,.04,-1],[2.5,1.58,2.1],l.meadow[0],14,8,.35,.08);
   ball([0,.32,1.01],[.81,.69,.36],0x211c23,12,8);
   for(let a=0;a<3.2;a+=.39)ball([.97*cos(a),.17+1.01*sin(a),1.01],[.37,.36,.33],l.stone,7,5,.17,.14)
  }else if(i===3){
   stick([-.8,0,-.25],[.86,.19,-.46],.22,.19,0x724524);
   stick([.85,.19,-.46],[.87,.19,-.46],.16,.15,0xde9144);
   for(let j=0;j<12;j++)ball([range(-.44,.45),.072,range(-.2,.34)],[.19,.124,.24],0x895337,6,4)
  }else if(i===2){
   for(let j=0;j<42;j++){
    const u=range(-.66,.66),v=range(-.6,.6);
    tri([u,0,v],[u+.13,0,v+.02],[u+.19,range(.12,.38),v+.12],l.meadow[2],[0,1,0])
   }
  }else for(let j=0;j<9;j++)ball([sin(j),0,-.26+cos(j)*.42],[.27,.18,.24],l.stone,6,4,.2,.12);
  end('place'+i,'solid',[[x,y,z,1,0]])
 }
 return loc
}
// All clients use the same orchard layout. Cluster IDs persist across world changes.
function orchard(k,points,obstacles){
 const sites=[[points[0][0],points[0][2],0]];
 const anchors=[[3,10],[-4,12],[10,15],[-12,8],[18,4],[-14,-3],[7,24],[-20,18],[25,-11],[-8,-24],[13,-24],[-5,26]];
 for(const [x0,z0] of anchors){
  const type=1+(sites.length-1)%3,tree=type===2;
  for(let i=0;i<190;i++){
   const x=x0+cos(2.4*i)*i*.093,z=z0+sin(2.4*i)*i*.093,y=height(x,z,k);
   if(y<.55||hypot(x,z)>38||hypot(x,z-13)<(tree?6.6:3.3)||abs(x-pathX(z,k))<2.1||
     obstacles.some(([u,v,r])=>hypot(x-u,z-v)<r+2.6)||
     points.some(([u,,v])=>hypot(x-u,z-v)<4.4))continue;
   const id=sites.length;sites.push([x,z,type]);obstacles.push([x,z,tree?.32:.61]);
   const fruit=[];
   if(tree){
    stick([0,-.3,0],[.09,2.38,0],.198,.099,0x684431,10);
    for(let i=0;i<7;i++){
     const a=i*2.39,y=1.87+i*.21,u=1.12*cos(a),v=1.12*sin(a);
     stick([0,1.08+i*.13,0],[u,y+.13,v],.093,.037,0x674137,8);
     ball([u,y+.24,v],[.93,.55,.95],k===2?0xa9bbc0:i%2?lands[k].leaf[2]:0x648236,9,6,.45,.16);
     for(const b of [-.39,0,.39])fruit.push([x+u+.58*cos(a+b*2),height(x,z,k)+y-.31+b*.29,z+v+.58*sin(a+b*2),1+b*.25,a]);
    }
   }else{
    for(let j=0;j<12;j++){
     const a=TAU*j/12,h=.39+.115*cos(7*j);
     ball([.34*cos(a),h-.118,.34*sin(a)],[.31,.277,.304],k===2?0x527976:j%2?0x507039:0x829e40,7,5,.3,.19);
     stick([0,-.05,0],[.58*cos(a),h+.12,.58*sin(a)],.046,.012,0x70462c,6);
     for(const b of [0,.151])fruit.push([x+.625*cos(a+b),y+h+.096+b*.5,z+.625*sin(a+b),.82+b,a]);
    }
   }
   end('orchard'+id,tree?'tree':'solid',[[x,y,z,1,0]]);
   const r=tree?.131:.095;
   const color=[[0x5154b6,0xe6421c,0xfeaf20],[0x723374,0xffbb27,0xd02830],[0x53549f,0xeb4133,0xf9801b]][k][type-1];
   ball([0,0,0],[r,r,r],color,9,6,.76);
   stick([0,r*.78,0],[.033,r+.068,0],.012,.009,0x514326,5);
   ball([.056,r+.018,.025],[.06,.012,.038],0x819f35,6,4);
   end('fruit'+id,'solid',fruit);
   break
  }
 }
 return sites
}
export function generate(k){
 seed=8704+k;groups=[];begin();const l=lands[k];
 soil(k,l);const obstacles=flora(k,l),points=dens(k,l);
 const sites=orchard(k,points,obstacles);
 return {land:l,obstacles,points,sites,groups,route:tour(k,obstacles,points)}
}

// Route the demo once during world generation. Half-metre cells leave clearance for
// the fox around stones, trunks and deep water. Shorten straight sections by sight.
function tour(k,obstacles,points){
 const width=177,mid=88,count=width*width,cell=(x,z)=>round(x*2)+mid+(round(z*2)+mid)*width;
 const round=Math.round,at=i=>[(i%width-mid)*.5,(Math.floor(i/width)-mid)*.5];
 const blocked=new Uint8Array(count);
 for(let i=0;i<count;i++){
  const [x,z]=at(i);blocked[i]=hypot(x,z)>40||height(x,z,k)<-.2;
 }
 for(const [a,b,r] of obstacles){
  const reach=r+.62;
  for(let z=round((b-reach)*2);z<=round((b+reach)*2);z++)
   for(let x=round((a-reach)*2);x<=round((a+reach)*2);x++)
    if(hypot(a-x/2,b-z/2)<reach)blocked[cell(x/2,z/2)]=1
 }
 function clear([a,b],[x,z]){
  const n=Math.ceil(hypot(a-x,b-z)*6);
  for(let i=1;i<=n;i++)if(blocked[cell(a+(x-a)*i/n,b+(z-b)*i/n)])return false;
  return true
 }
 let start=cell(0,13);
 return points.map(([u,,v],stop)=>{
  const parent=new Int32Array(count).fill(-1),q=[start];parent[start]=start;
  let end=-1;
  for(let j=0;j<q.length;j++){
   const i=q[j],[x,z]=at(i);
   if(stop===4?hypot(x-u,z-v-2.55)<.65:hypot(x-u,z-v)<(stop===0?1.94:1.36)){end=i;break}
   for(let dir of [1,-1,width,-width,width+1,width-1,1-width,-width-1]){
    let next=i+dir;if(parent[next]===-1&&!blocked[next]){parent[next]=i;q.push(next)}
   }
  }
  if(end===-1)throw Error('No demo route '+k+' / '+stop);
  const road=[];
  for(let j=end;j!==start;j=parent[j])road.unshift(at(j));
  const result=[];let from=at(start);
  for(let i=0;i<road.length;i++){
   let last=road.length-1;
   while(last>i&&!clear(from,road[last]))last--;
   result.push(from=road[last]);i=last;
  }
  start=end;return result
 })
}
