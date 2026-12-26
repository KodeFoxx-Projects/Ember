// Shared geometry. Positions are metres, +Y up, the fox looks down -Z.
import {city} from './city.mjs';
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
lands.push(
 {name:'Bloesemdal',time:'Lentelicht',track:'Een bloem op het water',sky:['6796c1','ffc1cc','fff1d2'],sun:[.54,.35,-1],fog:'f9cedd',
  meadow:[0x406951,0x93bd57,0xe5cc82],path:0xe9b58e,bloom:[0xffabc2,0xffffef,0xfc7778,0xc0adff],leaf:[0xe8788d,0xffbecd,0xffe6dc],fir:[0x294e53,0x3e7666,0x7d8546],stone:0x95889e,water:0x3c9b9f,
  points:[[5,6,'Voorjaarsfruit','Proef een kers','Een bloemblaadje blijft aan je snuit kleven.'],[-4,1,'Lotusvijver','Drink bij de lotus','De bladeren deinen op de rimpels.'],[17,-11,'Tussen de bloemen','Duik in de bloesem','Een staartje verdwijnt in het roze gras.'],[-22,16,'De kersenboom','Begraaf een kers','De boom wijst je straks de weg terug.'],[16,30,'Onder de takken','Slaap onder de bloesem','Er valt een deken van blaadjes over het hol.']]},
 {name:'Duinbaai',time:'Avondgloed',track:'Zout op de wind',sky:['347ba8','ff9064','ffe2ac'],sun:[-.13,.155,-1],fog:'ffc59a',
  meadow:[0x8a8550,0xe6b566,0xffdc99],path:0xf9dbac,bloom:[0xe8a475,0xfff2bf,0xb88163,0xffbe53],leaf:[0xc48e51,0xe7a342,0x829e62],fir:[0x425349,0x476953,0x887444],stone:0xb48468,water:0x0b9ba0,
  points:[[-6,8,'Duindoorn','Proef een duindoornbes','Zuur vanbinnen en warm van de zon.'],[7,1,'De lagune','Drink bij de duinbron','De wind blaast belletjes over de lagune.'],[-19,-18,'Sporen in het zand','Spring in het duingras','De muis laat een spoor van stipjes achter.'],[26,10,'Schelpenpad','Verstop je voorraad','Een schelp markeert de plek.'],[-11,34,'Het duinhol','Rust in het zand','De wind ruist door het helmgras.']]}
);
const sq=a=>a*a;
// The map, player boundary and outer ridgeline share one irregular contour.
export function boundary(a,k,urban=false){
 const r=113+17*sin(2*a+k*1.1)+13*sin(3*a+k*1.72)+8*cos(5*a+.6*k)+5*sin(9*a-.84*k)+2.4*cos(13*a+k);
 const accent=k===0?12*cos(2*a+.5)+5*sin(5*a):k===1?8-11*cos(2*a-.18):
  k===2?7*sin(11*a)+3*cos(18*a-.8):k===3?8+11*cos(5*a-2):8+10*cos(3*a-4);
 const rim=1.21*(r+accent*(154-r)/(162-r))+6*sin(7*a+.4*k)+4*cos(11*a-2*k);
 // Add woodland on three sides while keeping the north skyline outside the map.
 return urban?rim+min(186-rim,15)*min(1,1+sin(a)):rim;
}
// Stable field-guide order. Coordinates lie in clearings, beside a path or on
// the shore of the outlying pool. The third value is added from height().
const clearings=[
 [[85,-12],[-82,18],[pathX(-95,0)+2.5,-95],[57,82],[-58,54],
  [-76,-34],[20,-82],[44,-64],[8,-74],[91,45]],
 [[95,27],[-86,41],[-90,-49],[43,-65],[8,81],
  [-81,-16],[85,-32],[77,15],[62,58],[-56,72]],
 [[58,-86],[-45,81],[-85,11],[86,14],[-77,-48],
  [-110,-39],[85,-65],[109,-50],[-70,68],[15,81]],
 [[49,76],[-76,-24],[-76,45],[57,-81],[-17,78],
  [-64,75],[57,51],[-42,-68],[16,-82],[-85,1]],
 [[64,57],[12,-104],[-73,-11],[-59,94],[-31,94],
  [48,-77],[42,74],[-80,-39],[-55,-92],[19,75]]
];
const pools=[null,null,[-99,11],[-90,45],[-45,94]];
// Ordered strokes in metres, shared verbatim with the desktop height sampler.
// Each segment is [start X,Z, end X,Z, radius, bank slope, crest or bed Y].
function terrainStrokes(k){
 const result=[];
 function draw(radius,slope,level,...points){
  if(points.length===1)points.push(points[0]);
  for(let i=1;i<points.length;i++)result.push([...points[i-1],...points[i],radius,slope,level]);
 }
 switch(k){
 case 0:
  // Two sunlit terraces split by the ravine, a spring and a stony runnel.
  draw(28,.61,10.8,[-34,-94],[9,-79],[34,-71]);
  draw(25,.46,8.7,[71,32],[94,60]);
  draw(19,.58,9.3,[-55,39],[-65,71]);
  draw(4.3,.51,-1.6,[5,-13],[-6,-13],[-11,-17]);
  draw(4.5,.67,-1.7,[26,-82]);
  draw(2.4,.74,-1.1,[26,-82],[26,-72],[35,-63],[46,-60],[40,-51],[37,-37]);
  draw(2.3,.55,.42,[30,-53],[49,-53]);
  draw(23,.55,10.2,[-113,-36],[-93,-62]);
  draw(19,.62,8.5,[126,8],[133,29]);
  draw(8,.42,-1.7,[71,108],[86,107]);
  draw(2.8,.52,-1.2,[71,108],[61,101],[57,124]);
  break;
 case 1:
  // A braided river. Branches join again below two gravel fords.
  draw(24,.56,10,[42,64],[56,47]);
  draw(4.1,.42,-1.9,[58,-53],[63,-40],[79,-32],[76,-16],[64,-1],
    [78,15],[86,42],[72,55],[67,65],[43,67],[31,76]);
  draw(2.9,.45,-1.3,[63,-40],[55,-20],[59,-8],[64,-1]);
  draw(1.95,.43,-1,[10,-9],[25,-4],[38,-14],[47,-7],[64,-1]);
  // The central fork passes the starting meadow instead of a worn trail.
  draw(1.85,.56,-1.2,[-1,-10],[-2,1],[-5,8],[-4,15],[-9,21],[-15,33],[-14,46],[-21,61]);
  draw(3.2,.39,-1.5,[-21,61],[-42,82],[-39,99],[-47,107],[-42,119]);
  draw(3.5,.4,-1.7,[58,-53],[49,-75],[62,-87],[56,-99]);
  draw(21,.48,8.4,[-119,-69],[-110,-93]);
  draw(3.2,.36,-1.4,[78,15],[64,29],[69,43],[72,55]);
  draw(1.9,.55,.49,[-10,12],[0,12]);
  draw(2.6,.48,.54,[60,18],[93,13]);
  draw(2.4,.54,.42,[41,56],[57,79]);
  break;
 case 2:
  // Glacial trough: two moraines enclose a chain of deep tarns.
  draw(25,.76,13,[7,-62],[48,-88],[91,-79]);
  draw(22,.69,12,[25,-33],[57,-23],[97,-21]);
  draw(10,.47,-2.5,[37,-59],[44,-56]);
  draw(4.3,.47,-2.1,[2,-17],[3,-30]);
  draw(2.8,.57,-1.6,[3,-28],[9,-40],[21,-43],[33,-55],[45,-56],[54,-49],[60,-51]);
  draw(11.5,.46,-2.7,[70,-54]);
  draw(8,.46,-2.6,[98,-50],[99,-58]);
  draw(12,.46,-2.1,[-68,25],[-50,19]);
  draw(12,.41,-1.9,[3,66],[21,64]);
  draw(16,.49,6.6,[2,85],[21,87]);
  draw(27,.63,11.8,[-118,55],[-129,17]);
  draw(9,.52,-1.9,[-126,29],[-116,35]);
  draw(21,.67,12.5,[113,-73],[132,-60]);
  break;
 case 3:
  // A blossom archipelago with narrow links to the original valley.
  draw(11,.39,-2,[-85,-22],[-71,-54],[-34,-68],[11,-76],[47,-65],[65,-28],[68,9],[52,42],[20,66],[-17,64],[-56,57],[-77,30],[-85,-22]);
  draw(10,.42,-1.8,[11,-76],[42,-97],[65,-83]);
  draw(9,.41,-1.7,[-56,57],[-72,91],[-89,71]);
  draw(4,.48,-1.6,[-15,-14],[-20,-20],[-28,-15],[-19,-10]);
  draw(12,.39,3.8,[-42,-68]);
  draw(7,.42,2.4,[16,-82]);
  draw(10,.38,3,[57,51]);
  draw(8,.43,2.4,[-76,-24],[-93,-27]);
  draw(7,.45,2.2,[33,47]);
  draw(7,.45,2.2,[57,-81]);
  draw(7,.45,2.5,[-41,42]);
  draw(7,.46,2.2,[-8,49]);
  draw(3.2,.49,.79,[-79,-46],[-76,-24]);
  draw(3.4,.51,.73,[-76,45],[-53,29]);
  draw(3.1,.49,.67,[57,-81],[78,-79]);
  draw(3.1,.5,.61,[33,47],[25,32]);
  draw(3.6,.46,.78,[-104,1],[-56,1]);
  draw(3.1,.48,.68,[-48,-85],[-42,-68],[-29,-42]);
  draw(2.9,.55,.72,[22,-101],[16,-82],[7,-45]);
  draw(3.1,.49,.66,[80,68],[57,51],[36,19]);
  draw(3.3,.47,.71,[-26,83],[-31,43]);
  draw(13,.31,-1.9,[-134,24],[-116,48],[-112,84]);
  draw(5,.49,1.56,[-124,54]);
  draw(3.2,.5,.66,[-103,59],[-124,54],[-145,45]);
  draw(7,.42,-1.4,[61,-129],[78,-112]);
  break;
 case 4:
  // Submerged headlands, low dune ridges and a sand spit across the bay.
  draw(21,.28,4.7,[16,44],[44,88],[66,108]);
  draw(16,.35,5.3,[-53,-97],[-36,-50]);
  draw(21,.29,-2.2,[139,55],[83,45],[47,65],[25,69]);
  draw(15,.33,-2.6,[-131,-75],[-76,-64],[-53,-75],[-26,-65]);
  draw(15,.32,-1.8,[-166,62],[-90,46],[-59,63]);
  draw(5.3,.36,-1.4,[-87,-40]);
  draw(4.9,.41,-1.8,[-11,-9],[-32,-11],[-42,-17],[-58,-16]);
  draw(4.4,.44,1.1,[42,82],[42,67],[73,50]);
  draw(6,.38,1.8,[8,86],[23,75]);
  draw(5,.42,1.3,[64,54],[76,77]);
  draw(6,.38,1.8,[31,47],[26,35]);
  draw(18,.3,-1.6,[-65,141],[-26,132],[-8,155]);
  draw(7,.31,1.3,[-60,112],[-75,140]);
  draw(18,.34,4.7,[19,-147],[44,-122]);
  draw(10,.33,-1.5,[88,87],[116,58]);
  break;
 }
 return result;
}
const relief=lands.map((_,k)=>terrainStrokes(k));
// A level shoulder for the bench and a gentle climb above the treetops.
const urbanRelief=[...relief[1],[41,-62,43,-66,40,.44,13.8]];
function sculpt(y,x,z,k,urban){
 const ripple=.31*sin(x*.53+z*.27)+.14*sin(z*.49);
 for(const s of urban?urbanRelief:relief[k]){
  const pad=s[4]+1+max(0,(s[6]<0?y:-y)/s[5]);
  if(x<min(s[0],s[2])-pad||x>max(s[0],s[2])+pad||z<min(s[1],s[3])-pad||z>max(s[1],s[3])+pad)continue;
  const u=x-s[0],v=z-s[1],a=s[2]-s[0],b=s[3]-s[1];
  const t=clamp((u*a+v*b)/max(1,a*a+b*b)),d=sqrt(sq(u-a*t)+sq(v-b*t));
  const bank=(d-s[4]+ripple)*s[5];
  y=s[6]<0?min(y,max(bank,s[6])):max(y,min(-bank,s[6]));
 }
 const [u,v]=clearings[k][5],t=clamp((11-sqrt(sq(x-u)+sq(z-v)))/5);
 return y+(3.8-y)*t*t*(3-2*t);
}
function entrances(k,urban){
 return [-2.24+.17*k,.47-.29*k].map((a,i)=>{
  const r=boundary(a,k,urban)-5.2;
  return [r*cos(a),r*sin(a),(k+(i?1:lands.length-1))%lands.length];
 });
}
export function pathX(z,k){
 if(k===0)return 3.2*sin((z-13)*.24)-.21*(13-z);
 if(k===3){
  if(z>39&&z<85)return -31+3*sin((z-64)*.15);
  if(z< -51&&z> -103)return 16-7*sin((z+82)*.15);
 }
 return 1000; // No worn path or clearing on this row of the map.
}
export function onIce(x,z,k){return k===2&&sq(x-70)+sq(z+54)<=144}
export function height(x,z,k,urban=false){
 const r=hypot(x,z),edge=r<70?0:max(0,r-boundary(atan2(z,x),k,urban)+1);
 const pool=pools[k],u=x,region=k;
 if(k>=3){x=-x;k-=3}
 const lake=hypot((x-9+5*k)/(14-1.6*k),(z+11)/(12+1.4*k));
 const island=3.6*exp(-sq((x-9+5*k)/4)-sq((z+13)/3.2));
 const rolling=.66*sin(x*.145+k)*cos(z*.147)+.5*sin(z*.224+k)+.29*sin(x*.29+z*.12)+.12*sin(z*.55-x*.43);
 // Let the first foothills level out into meadows instead of extending
 // the old slope into a high, bare wall across the new terrain.
 let y=1.65+rolling+1.2*exp(-sq((z-14)/8)) - 4.1/(1+exp((lake-1)*7))+island
 +min(30,max(0,r-28))*(.078+.065*sin(atan2(z,x)*8+k))+.66*clamp((r-50)/19);
 if(pool&&abs(u-pool[0])<36&&abs(z-pool[1])<28){
  const q=sq((u-pool[0]+1.6*sin((z-pool[1])*.32))/13)+sq((z-pool[1])/9);
  y=min(y,-1.45+1.92*q+.22*rolling);
 }
 y=sculpt(y,u,z,region,urban);
 if(region===2&&abs(u-70)<14&&abs(z+54)<14){
  const t=clamp((hypot(u-70,z+54)-12)/2);
  y=.46+(y-.46)*t*t*(3-2*t);
 }
 return y+min(13,edge*edge*.265);
}
// A stream of coloured vertices. The fourth colour channel encodes wind weight.
let data,n,groups;
function begin(){data=new ArrayBuffer(16384);n=0}
function vertex(p,col,normal,w=0){
 if(n*20+20>data.byteLength){const b=new ArrayBuffer(data.byteLength*2);new Uint8Array(b).set(new Uint8Array(data));data=b}
 const pos=new Float32Array(data,n*20,3),v=new Uint8ClampedArray(data,n*20+12,8);
 for(let i=0;i<3;i++){pos[i]=p[i];v[i]=normal[i]*127+128;v[4+i]=col[i]}
 v[7]=w*255;n++;
}
// Weld only identical packed vertices. Normals, wind and rig tags are part of the key.
function weld(){
 const words=new Uint32Array(data),indices=new Uint16Array(n),slots=new Map();
 let size=0;
 for(let i=0;i<n;i++){
  const j=5*i,key=String.fromCharCode(...new Uint16Array(data,i*20,10));
  let k=slots.get(key);
  if(k===undefined){k=size++;slots.set(key,k);words.copyWithin(k*5,j,j+5)}
  indices[i]=k;
 }
 return {count:size,bytes:new Uint8Array(data,0,size*20),indices};
}
function end(name,kind='solid',instances=[],indices=null){
 const geo=kind==='fox'&&n<=65535?weld():{count:n,bytes:new Uint8Array(data,0,n*20),indices};
 groups.push({name,kind,instances,...geo});begin();
}
function tri(a,b,c,col,dir=null,smooth=0,ns=null){
 let normal=unit(cross(sub(b,a),sub(c,a)));
 const flip=dir&&dot(normal,dir)<0;
 if(flip)normal=mul(normal,-1);
 const rgb=typeof col==="function"?null:tint(col);
 for(let i of flip?[0,2,1]:[0,1,2])vertex([a,b,c][i],rgb??col([a,b,c][i],ns[i]),ns?unit(mix(normal,ns[i],smooth)):normal)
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
 // The spare wind byte stores a rigid segment ID on the fox.
 function tag(from,id){
  const bytes=new Uint8Array(data);
  for(let i=from;i<n;i++)bytes[20*i+19]=id;
 }
 const finish=name=>end(spec.id+'.'+name,'fox');
 const wide=ice?1.27:sand?.91:1, deep=ice?1.15:sand?.94:1;
 const bib=gray?0xaf6543:fur;
 coat([[-.7,.79,.02,.02],[-.56,.75,.22,.33],[-.35,.72,.28,.34],[.04,.71,.237,.27],[.33,.72,.265,.29],[.5,.71,.21,.23],[.59,.7,.04,.05]]
  .map(([z,y,w,h])=>[z,y,w*wide,h*deep]),
  (q,i,h)=>h<-.66&&q<5?cream:
   gray?h>.7?0x656771:h<-.16?side:i%3===0?0x87898c:fur:
   fire?h>.89||q===2&&h>.02?0x6a2441:h>.53?rust:h<-.32?side:fur:
   h>.68?light:h<-.32?side:fur);
 ball([0,.89,-.47],[.268*wide,.407*deep,.28],bib,14,10,.65);
 ball([0,.775,-.591],[.239*wide,.32*deep,.18*deep],cream,13,9,.75);
 for(let s of [-1,1])for(let i=0;i<4;i++)stick([s*.19*wide,.73+i*.084,-.51],[s*(.225+i*.016)*wide,.55+i*.086,-.38],.083,0,i===0?cream:bib);
 if(ice)for(let i=0;i<16;i++){
  const a=TAU*i/16;
  ball([.249*sin(a),.925,-.414+.22*cos(a)],[.126,.223,.118],i%3?fur:cream,8,6,.86)
 }
 if(fire)for(let s of [-1,1])for(let i=0;i<4;i++){
  stick([s*.111,1.016-.024*i,-.41+.075*i],[s*.17,1.192-.051*i,-.13+.098*i],.094,0,i%2?rust:0xd43a30,8)
 }
 finish('body');
 const muzzle=ice?.77:sand?.86:1;
 const faceWidth=ice?1.11:1;
 const snout=sand?.84:ice?1.05:gray?.96:.92;
 // The last two columns locate the lip seam on each half of a cross-section:
 // angle from the crown and half-width in radians. Both sides meet at the
 // underside of the nose. The seam is skin, so it bends with the jaw.
 const skullRows=[
  [-.538,-.041,0,0,PI-.12,.12],
  [-.519,-.046,.034*snout,.036,PI-.12,.12],
  [-.501,-.044,.059*snout,.054,2.59,.091],
  [-.481,-.042,.078*snout,.066,2.43,.078],
  [-.460,-.040,.092*snout,.073,2.33,.071],
  [-.419,-.036,.117*snout,.087,2.23,.058],
  [-.378,-.032,.142*snout,.102,2.13,.043],
  [-.341,-.024,.164,.125,2.00,.029],
  [-.310,-.011,.185,.157,1.88,0],
  [-.250,.011,.233,.206],[-.207,.035,.262,.241],[-.032,.04,.323,.289],
  [.136,.056,.285,.262],[.244,.041,.19,.19],[.302,.02,.001,.001]
 ].map(([z,y,w,h,a=2.04,d=0])=>[z*muzzle,y,w*faceWidth,h*(ice?1.09:1),a,d]);
 const blend=(a,b,t)=>mix(tint(a),tint(b),clamp(t));
 const lip=ice?0x41404a:gray?0x492f2b:sand?0x663f31:0x472426;
 function cheek(s){
  const rows=skullRows.map(([z,y,w,h,angle,half],i)=>{
   const before=skullRows[max(0,i-1)],after=skullRows[min(skullRows.length-1,i+1)];
   const dz=after[0]-before[0],dw=(after[2]-before[2])/dz,dh=(after[3]-before[3])/dz,dy=(after[1]-before[1])/dz;
   return Array.from({length:20},(_,j)=>{
    const theta=j<=12?(angle-half)*j/12:angle+half+(PI-angle-half)*(j-13)/6;
    const x=sin(theta),up=cos(theta),along=z/muzzle;
    const p=[s*w*x,y+h*up,z];
    const normal=i?unit([s*h*x,w*up,-h*x*x*dw-w*up*(dy+dh*up)]):[0,0,-1];
    // Let russet and cream meet gradually along the whisker pad and cheek.
    const pale=(gray?-.11:-.22)-.25*clamp((along+.21)/.2);
    let c=blend(fur,light,(up-.51)/.45);
    if(gray||fire)c=blend(c,gray?0x635861:0x753048,clamp((-.18-along)/.11)*clamp((.59-up)/.36));
    c=blend(c,cream,(pale+.13-up)/.26);
    return {p,normal,c};
   });
  });
  function face(a,b,c,ink){
   if(a.p[2]===b.p[2]&&abs(a.p[1]-b.p[1])+abs(a.p[0]-b.p[0])<1e-8)return;
   if(a.p[2]===c.p[2]&&abs(a.p[1]-c.p[1])+abs(a.p[0]-c.p[0])<1e-8)return;
   for(const v of s>0?[a,c,b]:[a,b,c])vertex(v.p,ink||v.c,v.normal);
  }
  for(let i=1;i<rows.length;i++)for(let j=0;j<19;j++){
   const a=rows[i-1][j],b=rows[i-1][j+1],c=rows[i][j],d=rows[i][j+1];
   const seam=j===12&&i<=8?tint(lip):null;
   face(a,b,c,seam);face(d,c,b,seam);
  }
 }
 for(let s of [-1,1]){
  cheek(s);
  const X=x=>x*s*faceWidth;
  for(let i=0;i<3;i++){
   stick([X(.19),-.053+i*.041,-.045],[X(.326+.023*i),-.152+i*.068,.058],.101,0,i===2?fur:cream,8)
  }
  if(gray){
   stick([X(.265),.055,-.132],[X(.267),-.052,.102],.055,.084,0xab6137);
  }
  // Local corneal coordinates. The lids taper into two unequal corners.
  // The gray fox has an oval pupil, the fennec a larger, darker eye.
  const ey=sand?.975:ice?.81:gray?.87:.89,eye=n;
  const outward=unit([.786*s/faceWidth,0,-.619/muzzle]),sideways=[.619*s*faceWidth,0,.786*muzzle];
  const slope=sand?.065:ice?.09:gray?.105:fire?.15:.062;
  const eyePoint=(u,v,d)=>[X(.208+ey*(u*.619+d*.786)),.051+(v+u*slope)*ey,(-.257+ey*(u*.786-d*.619))*muzzle];
  const dome=(u,v)=>.033-.016*min(1.55,sq(u/.079)+sq(v/.059));
  const iris=ice?0x967646:fire?0xff9f2d:sand?0x8c4b28:gray?0xae6933:0xdc8329;
  const aperture=sand?1.19:ice?.99:gray?1.035:fire?1.04:1.10;
  const pupil=sand?.031:gray?.027:ice?.023:fire?.019:.023;
  const bands=[[pupil,.034],[.035,.037],[.046,.04],[.059,.044],[.068,.047],[.076,.052],[.087,.059]];
  // Keep the upper lash line, feather the lower lid into the local coat.
  const upper=ice?0x343140:sand?0x543325:gray?0x423338:fire?0x532238:0x572a22;
  const lower=ice?0x6a6774:sand?0x9c6639:gray?0x756158:fire?0x923339:0x99512f;
  const surround=ice?0xadb9ca:gray?0x877979:sand?0xcd8c53:fire?0x892c40:0xb74a1c;
  const normal=(u,v)=>unit(add(outward,add(mul(sideways,5.75*u),[0,10.3*v,0])));
  const ring=(k,t)=>{
   let u=-.006,v=.002;
   if(k>=0){
    const [w,h]=bands[k],corner=cos(t);
    u=w*corner-(k<2?.006:k<4?.003:0);
    v=h*sin(t)*aperture*(1-.46*sq(u/.087));
    if(v<0)v*=.84;
   }
   return [eyePoint(u,v,dome(u,v)-(k===6?.018:0)),normal(u,v)];
  };
  for(let j=0;j<32;j++){
   const a=j*TAU/32,b=(j+1)*TAU/32;
   const lit=.8-.39*sin(a)+.082*sin(a*13)+.061*cos(a*7);
   for(let k=0;k<bands.length;k++){
    const c=k===0?0x130f16:k<4?mul(tint(iris),lit*(k===1?.8:k===2?1:.73)):
     k===4?0x342021:k===5?(sin(a)>0?upper:lower):surround;
    const [p0,n0]=ring(k-1,a),[p1,n1]=ring(k,a),[p2,n2]=ring(k,b),[p3,n3]=ring(k-1,b);
    tri(p0,p1,p2,c,outward,.94,[n0,n1,n2]);if(k>0)tri(p0,p2,p3,c,outward,.94,[n0,n2,n3]);
   }
  }
  // Store the normalised distance along the lid in the spare tag channel.
  // This keeps the blink arc anchored on either skull, including the broad polar face.
  const bytes=new Uint8Array(data),positions=new Float32Array(data);
  for(let i=eye;i<n;i++){
   const u=(abs(positions[5*i])/faceWidth-.208)*.619+(positions[5*i+2]/muzzle+.257)*.786;
   bytes[20*i+19]=Math.round(186+49*u/(ey*.087));
  }
  const gleam=n;
  for(const [u,v,r] of [[-.018,.019,.0108],[.014,-.013,.0047]]){
   // The catchlight follows the cornea so it vanishes at grazing angles.
   // Building a thin patch also removes the two little spheres per eye.
   const glint=(a,b)=>eyePoint(a,b,dome(a,b)+.0014);
   const edge=t=>glint(u+1.15*r*cos(t),v+r*sin(t));
   const center=glint(u,v),axis=normal(u,v);
   for(let j=0;j<12;j++)tri(center,edge(TAU*j/12),edge(TAU*(j+1)/12),0xfffdf4,axis,.95);
  }
  tag(gleam,255);
  // A short, tapered tear mark follows the cheek, ending before the muzzle.
  if(!ice){
   const ink=gray?0x4c3b39:sand?0xb7794b:fire?0x6d263c:0xb04b24;
   const a=[X(.195),.022,-.303*muzzle],b=[X(.19),.04,-.31*muzzle];
   const tip=gray?[X(.145*snout),-.017,-.378*muzzle]:[X(.17),.007,-.335*muzzle];
   tri(a,b,tip,ink,outward);
   tri(a,b,[X(.218),.029,-.277*muzzle],ink,outward);
  }
  for(let w of [-1,0,1]){
   const root=[X(.095*snout),-.064+w*.017,-.418*muzzle],tip=[X(.274+w*.016),-.084+w*.046,-.37*muzzle];
   const arch=add(mix(root,tip,.45),[0,.011,-.016]);
   stick(root,arch,.0018,.0012,ice?inner:soot,4);
   stick(arch,tip,.0012,.0004,ice?fur:cream,4);
  }
  // Taper the light guard hairs into the cheek instead of a separate brow spot.
  stick([X(.183),.124,-.233*muzzle],[X(.243),.148,-.159*muzzle],.016,.005,ice?light:brow,8);
 }
 const nose=sand?.79:ice?.87:gray?.89:1;
 ball([0,-.013,-.509*muzzle],[.071*nose,.043*nose,.046*nose],soot,14,8,.87);
 for(let s of [-1,1])ball([s*.031*nose,-.01,-.509*muzzle-.039*nose],[.017*nose,.012*nose,.007*nose],0x130f16,8,5,.88);
 ball([0,.016*nose,-.509*muzzle-.026*nose],[.026*nose,.005,.009],0x776762,9,5,.94);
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
  // One continuous shell around a recessed ear. Round the outline at the
  // tips without moving the base where each independently pivoting ear joins.
  const outline=ice?[[.091,.191],[.113,.321],[.147,.389],[.207,.407],[.269,.395],[.309,.344],[.318,.256],[.28,.154]]:
   sand?[[.066,.197],[.134,.486],[.334,.735],[.467,.794],[.516,.759],[.545,.61],[.51,.415],[.396,.222],[.277,.102]]:
   fire?[[.07,.19],[.136,.371],[.326,.62],[.327,.468],[.385,.515],[.35,.241],[.287,.125]]:
   gray?[[.074,.203],[.147,.37],[.268,.495],[.296,.483],[.326,.33],[.315,.166],[.26,.105]]:
   [[.072,.207],[.135,.391],[.234,.522],[.251,.518],[.296,.333],[.304,.173],[.251,.106]];
  const rounding=ice?.28:sand?.22:fire?.052:.16;
  const edge=outline.flatMap((p,j)=>{
   const next=outline[(j+1)%outline.length];
   return [mix(p,next,rounding),mix(next,p,rounding)];
  }).map(([x,y])=>[s*x,y,-.126+.21*y+.066*(x-.2)]);
  const center=[s*(sand?.31:fire?.245:.211),sand?.404:ice?.287:.294,ice?-.051:-.025];
  const ridge=edge.map(p=>add(mix(p,center,.108),[0,0,-.029]));
  const inset=edge.map(p=>add(mix(p,center,ice?.39:sand?.185:.26),[0,0,-.027]));
  const rear=edge.map(p=>add(mix(p,center,.32),[0,0,.073]));
  const front=[0,0,-1],back=[0,0,1];
  const trim=ice?light:sand?cream:gray?0x554539:soot;
  const bowl=ice?0xc1c7d0:sand?0xf1b69b:inner;
  for(let j=0;j<edge.length;j++){
   const k=(j+1)%edge.length;
   const low=clamp(1.38-edge[j][1]/(sand?.52:ice?.31:.33));
   const reverse=ice?fur:sand?(j===6||j===7?0xb87040:fur):blend(trim,fire?rust:fur,low);
   const lining=blend(bowl,cream,low*.62);
   const band=(a,b,color,dir)=>{
    tri(a[j],a[k],b[j],color,dir,.44,[dir,dir,dir]);
    tri(b[j],b[k],a[k],color,dir,.44,[dir,dir,dir]);
   };
   band(edge,ridge,trim,front);
   band(ridge,inset,blend(trim,lining,ice?.25:sand?.17:.31),front);
   tri(inset[j],inset[k],center,lining,front,.81,[front,front,front]);
   band(edge,rear,reverse,back);
   tri(rear[j],rear[k],add(center,[0,0,.107]),reverse,back,.65,[back,back,back]);
  }
  headPart(s>0?'earR':'earL')
 }
 const tail=[[0,0,.106,.106],[.21,-.087,.147,.145],[.43,-.195,.191,.19],[.68,-.277,.21,.21],[.89,-.307,.188,.19],[1.04,-.299,.174,.17],[1.19,-.252,.139,.128],[1.33,-.176,.085,.081],[1.462,-.067,.001,.001]];
 if(fire){
  coat([[0,0,.105,.105],[.26,-.1,.166,.182],[.54,-.185,.222,.242],[.79,-.172,.254,.28],[1.09,-.093,.285,.339],[1.32,.081,.234,.279],[1.45,.29,.177,.201],[1.49,.46,.114,.118],[1.44,.636,.011,.014]],
   (q,i,h)=>q>6?0xffaf3c:q>4?h<-.1?0xcb2446:0xff5d1b:q>2?h<-.25?0xcf145a:0xff431b:h<0?0x6a1a7d:rust);
  for(let s of [-1,1]){
   stick([s*.177,.02,1.21],[s*.307,.422,1.371],.14,0,0xff8423);
   stick([s*.094,.184,1.34],[s*.164,.716,1.187],.141,0,0xffbc28);
   stick([s*.105,-.18,.85],[s*.224,.278,1.011],.14,0,0xff6a21);
  }
 }else{
  // Shade shared ring vertices consistently on the two sides of each seam.
  // Leave the last colour change to the fibres at the tip of the brush.
  function brush([x,y,z],normal){
   const h=normal[1];
   if(ice)return blend(side,light,h*.77+.5);
   const hairs=sin(21*x+17*y)*.024;
   if(gray)return blend(blend(light,fur,(h+.64)*2.1),soot,max((h-.7)*4.1,(z+hairs-1.11)*6));
   if(sand)return blend(blend(cream,fur,(h+.53)*2.48),soot,(z+hairs-1.06)*6);
   const gold=blend(blend(rust,fur,(z-.02)*3.2),light,(h+.12)*1.15);
   return blend(gold,cream,(z+hairs-.958)*5.42);
  }
  coat(tail.map(([z,y,w,h])=>[z*(ice?.91:1),y,w*wide,h*wide]),()=>brush);
 }
 finish('tail');
 for(let rear of [false,true]){
  const knee=rear?-.093:.046,ankle=rear?.091:.012;
  const paw=ice?fur:sand?cream:gray?0x7d5039:soot,leg=fur;
  ball([0,-.08,0],[.109*wide,.203,rear?.159:.12],leg,10,7,.68);
  stick([0,0,0],[0,-.288,knee],.107*wide,.071*wide,leg,10);
  let part=n;
  stick([0,-.288,knee],[0,-.436,ankle],.079*wide,.058*wide,gray?side:rust,9);
  ball([0,-.292,knee],[.074*wide,.082,.08*wide],gray?side:rust);
  tag(part,85);part=n;
  ball([0,-.436,ankle],[.056*wide,.063,.058*wide],paw,9,6,.83);
  stick([0,-.436,ankle],[0,-.617,ankle-.036],.059*wide,.047*wide,paw);
  tag(part,170);part=n;
  // A soft instep merges with four closely spaced toes. Keep the sole at
  // the existing IK contact height, with the two centre toes slightly ahead.
  const breadth=wide*(rear?.94:1);
  ball([0,-.617,ankle-.052],[.075*breadth,.062,.105],paw,12,7,.93);
  for(const j of [-1.5,-.5,.5,1.5]){
   const outer=abs(j)>1;
   const toe=blend(paw,ice||sand?cream:fur,outer?.038:.071);
   ball([.032*j*breadth,-.64,ankle-(outer?.108:.126)],
    [.026*breadth,.039,outer?.047:.054],toe,8,5,.96);
  }
  tag(part,255);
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
function maple(color,winter,far=false){
 const bark=0x503232;
 const base=[0,-.26,0],mid=[.21,2.25,-.11];
 stick(base,mid,.39,.251,bark,9);
 if(!far)for(let i=0;i<6;i++)stick([0,.42,0],[cos(i)*1.12,-.11,sin(i)*1.12],.215,.058,bark);
 for(let i=0;i<10;i++){
  const a=i*2.39, r=i===9?0:range(1.6,2.64)-i*.088;
  const p=[r*cos(a),3.7+i*.285,r*sin(a)],joint=mix(mid,p,.54);joint[1]-=.43;
  if(far)stick(mid,p,.15,.035,bark,4);
  else {stick(mid,joint,.155,.095,bark);stick(joint,p,.109,.04,bark)}
  const c=mul(tint(color),range(.77,1.04)+i*.013);
  if(far){
   ball(p,[1.94,1.29,1.88],c,6,4,.34,.19);
   // Consume exactly the same random stream as the detailed crown.
   for(let j=0;j<8*4-6*3+6*20+61*5;j++)rand();
   continue;
  }
  ball(p,[1.55,1.15,1.39],c,8,5,.24,.2);
  for(let k=0;k<6;k++){
   const b=add(p,[cos(k*2.4)*1.18,range(-.43,.68),sin(k*2.4)*1.24]);
   ball(b,[.73,.63,.79],mul(c,range(.88,1.15)),5,3,.34,.23);
   for(let j=0;j<8;j++)rand(); // keep all later landmarks on the original seed
  }
  for(let j=0;j<61;j++){
   const a=rand()*TAU,d=range(1.19,2.09),q=add(p,[d*cos(a),range(-1.04,1.09),d*sin(a)]),o=range(.07,.24);
   tri(q,add(q,[o,.13,-o]),add(q,[-o,.21,o*.24]),mul(c,range(.78,1.31)),[0,1,0])
  }
 }
}
function flora(k,l,urban){
 let inst=Array.from({length:6},()=>[]),trees=[],rocks=[];
 const reserved=(x,z)=>clearings[k].some(([a,b],i)=>sq(a-x)+sq(b-z)<(i===5?49:18))||
  orchards[k].some(([a,b])=>sq(x-a)+sq(z-b)<10.9);
 const plant=(m,x,z,s)=>{
  const spin=rand()*TAU;
  if(reserved(x,z))return;
  inst[m].push([x,height(x,z,k,urban),z,s,spin]);
  if(hypot(x,z)<boundary(atan2(z,x),k,urban)+1)trees.push([x,z,s*(m<3?.25:.41)]);
 };
 if(!k){
  plant(0,-6,9,1.43);plant(3,6.4,8.35,1.35);plant(1,-8.7,4.2,1.15);plant(4,-11,-1,1.06);
  plant(1,9,4,.94);plant(0,12,4,1.3);
 } else {plant(4,k===4?-10.6:-5.7,9,1.1);plant(1,6,9,1.3);plant(3,8.1,4,1.23)}
 plant(k===2?0:4,k<3?9-5*k:5*(k-3)-9,-13,1.03);
 for(let i=0;i<1520;i++){
  const x=range(-70,70),z=range(-70,70),r=hypot(x,z),d=abs(x-pathX(z,k));
  if(r>72||height(x,z,k,urban)<.42||d<2.1||l.points.some(([u,v])=>hypot(u-x,v-z)<2.6))continue;
  if((z<21&&z>-21&&abs(x)<(k===1?4:6.5)+max(0,11-z)*.33)||hypot(x,z-13)<6)continue;
  const close=r<36;
  if(close&&rand()<(k===1?.39:.67))continue;
  const decid=rand()<(k===1?.53:k===2?.06:k===3?.79:k===4?.22:.17)&&r<(k===3?54:36);
  plant((decid?3:0)+Math.floor(rand()*3),x,z,range(.47,close?1.26:1.75));
 }
 // Farther ridges and remote clearings retain the same seed in the central valley.
 const centreSeed=seed;
 const free=(x,z)=>abs(x-pathX(z,k))>2.1&&!clearings[k].some(([a,b])=>sq(x-a)+sq(z-b)<27);
 for(let i=0;i<2940;i++){
  const a=range(0,TAU),r=sqrt(range(72**2,(boundary(a,k,urban)+8)**2));
  const x=r*cos(a),z=r*sin(a),canopy=sin(x*.29)+sin(z*.24+.44*k)+cos((x+z)*.12);
  if(!free(x,z)||canopy<(k===1?-1.4:k===4?.7:-.6)||height(x,z,k,urban)<.5)continue;
  const maple=rand()<[.23,.58,.04,.62,.14][k];
  plant((maple?3:0)+Math.floor(rand()*3),x,z,range(.68,1.66));
 }
 seed=centreSeed;
 for(let i=0;i<6;i++){
  const treeSeed=seed;
  if(i<3)pine(l.fir[i],k===2);else maple(l.leaf[i-3],k===2);
  end('tree'+i,'tree',inst[i]);
  if(i>=3){
   const next=seed;seed=treeSeed;
   maple(l.leaf[i-3],k===2,true);
   if(seed!==next)throw Error('Maple variants use different seeds');
   groups.at(-1).far={count:n,bytes:new Uint8Array(data,0,n*20)};
   begin();
  }
 }
 for(let i=0;i<560;i++){
  const x=range(-44,44),z=range(-44,44),y=height(x,z,k,urban),s=range(.19,1.29)*(y<.65?1.27:.66);
  if(y<-.3||abs(x-pathX(z,k))<1.38||hypot(x,z-13)<3||l.points.some(([u,v])=>hypot(u-x,v-z)<1.9))continue;
  const spin=TAU*rand();
  if(reserved(x,z))continue;
  rocks.push([x,y-.16*s,z,s,spin]);if(s>.55)trees.push([x,z,s*.75]);
 }
 const rockSeed=seed;
 for(let i=0;i<780;i++){
  const a=range(0,TAU),r=sqrt(range(70**2,(boundary(a,k,urban)-1)**2));
  const x=r*cos(a),z=r*sin(a),y=height(x,z,k,urban),s=range(.22,.96);
  if(!free(x,z)||reserved(x,z)||y<-.18)continue;
  rocks.push([x,y-.16*s,z,s,TAU*rand()]);if(s>.55)trees.push([x,z,s*.75]);
 }
 seed=rockSeed;
 ball([0,0,0],[1,.93,.8],l.stone,8,5,.07,.29);
 ball([.7,0,.37],[.44,.45,.57],mul(tint(l.stone),.77),7,4,.17,.22);
 end('boulders','solid',rocks);
 let plants=[[],[],[],[],[],[]];
 for(let i=0;i<25000;i++){
  const x=range(-43,43),z=range(-43,43),y=height(x,z,k,urban),d=abs(x-pathX(z,k));
  if(y<0||d<.82||hypot(x,z)>45)continue;
  const patch=sin(x*1.41+z)+cos(z*2.1)+sin(x*.65-z*.33);
  let which=patch>1&&rand()>.21?Math.floor(4*rand()):4;
  if(y<.32||rand()<.023)which=5;
  if(which===4&&rand()<.71)continue;
  plants[which].push([x,y-.029,z,range(.45,1.28)*min(1,d-.42),rand()*TAU])
 }
 const plantSeed=seed;
 for(let i=0;i<6800;i++){
  const a=rand()*TAU,r=sqrt(range(44**2,70**2)),x=cos(a)*r,z=sin(a)*r;
  if(abs(x-pathX(z,k))<1.6)continue;
  const patch=sin(x*.38)+sin(z*.42);
  const y=height(x,z,k,urban);
  if(y>.08)plants[patch>.2?Math.floor(rand()*4):4].push([x,y-.041,z,range(.67,1.42),TAU*rand()]);
 }
 for(let i=0;i<19000;i++){
  const a=rand()*TAU,r=sqrt(range(70**2,boundary(a,k,urban)**2)),x=cos(a)*r,z=sin(a)*r;
  if(abs(x-pathX(z,k))<1.6)continue;
  const patch=sin(x*.38)+sin(z*.42),y=height(x,z,k,urban);
  if(y>.08&&patch>-.6)plants[y<.39?5:patch>.52?Math.floor(rand()*4):4].push([x,y-.041,z,range(.67,1.42),TAU*rand()]);
 }
 for(const [x,z] of clearings[k])for(let i=0;i<36;i++){
  const a=i*2.4,r=range(1.7,3.8),u=x+r*cos(a),v=z+r*sin(a),y=height(u,v,k,urban);
  if(y>.1&&abs(u-pathX(v,k))>1.3)plants[i%4].push([u,y-.05,v,range(.74,1.3),TAU*rand()]);
 }
 seed=plantSeed;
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
// Sample the rendered triangles for map shading and floating particles. Keep
// just the heights and one axis per world, independent of the mesh buffers.
// Physics, placement and foot contact still use the continuous height().
function visualSurface(xyz,side){
 const axis=new Float32Array(side),y=new Float32Array(side*side);
 for(let i=0;i<side;i++)axis[i]=xyz[i*5];
 for(let i=0;i<y.length;i++)y[i]=xyz[i*5+1];
 function coordinate(value){
  // Spacing increases at the foothills and again at the outside skirt.
  let lo=0,hi=side-1;
  while(hi-lo>1){
   const mid=(lo+hi)>>1;
   if(axis[mid]<=value)lo=mid;else hi=mid;
  }
  return lo+clamp((value-axis[lo])/(axis[hi]-axis[lo]));
 }
 function sample(u,v){
  const i=min(side-2,Math.floor(u)),j=min(side-2,Math.floor(v));
  const a=j*side+i,x=u-i,z=v-j,b=y[a+1],c=y[a+side];
  // Match the tile index order [a,c,b, b,c,d], including on steep banks.
  if(x+z<=1)return y[a]*(1-x-z)+b*x+c*z;
  return y[a+side+1]*(x+z-1)+b*(1-z)+c*(1-x);
 }
 return {
  height:(x,z)=>sample(coordinate(x),coordinate(z)),
  map(n,extent){
   // Both map axes use the same positions, including one extra shade sample.
   const at=new Float64Array(n+1);
   for(let i=0;i<=n;i++)at[i]=coordinate((i-n/2)*extent/n);
   return (i,j)=>sample(at[i],at[j]);
  }
 };
}
function soil(k,l,urban){
 const L=264,side=2*L+1;
 const waterTiles=new Map();
 // Coarser skirt beyond the playable area hides the map edge in aerial shots.
 const axis=i=>.43*i+Math.sign(i)*(.46*max(0,abs(i)-72)+max(0,abs(i)-256)**1.9*.58);
 const paletteSeed=seed;
 function sample(x,z){
  const y=height(x,z,k,urban),d=abs(x-pathX(z,k))+.19*sin(z*2.86)+range(-.115,.115);
  // Include adjacent cells at shorelines so a triangle crossing a tile edge
  // is covered on both sides. One plane per wet tile, no coplanar overlaps.
  if(y<.24){
   for(let a=Math.floor((x-1)/32);a<=Math.floor((x+1)/32);a++)
    for(let b=Math.floor((z-1)/32);b<=Math.floor((z+1)/32);b++)
     waterTiles.set(32*a+b,[32*a+16,32*b+16]);
  }
  const variation=clamp(.42+.24*cos(z*.8+x*.365)+.28*sin(x*.344-z*.51)+range(-.11,.11));
  let c=mix(tint(l.meadow[0]),tint(l.meadow[1]),variation);
  c=mix(c,tint(l.meadow[2]),clamp(.27+.25*sin(x*.9+z)+.17*cos(z*.57)));
  c=mix(c,tint(l.path),max(clamp((1.28-d)*3.2),clamp((.36-y)*4)));
  if(onIce(x,z,k))c=mix([91,157,195],[189,228,251],.29+.29*variation+.32*clamp((hypot(x-70,z+54)-9)/3));
  if(y>4)c=mix(c,tint(l.stone),clamp((y-4)/8));
  return [[x,y,z],mul(c,range(.94,1.05)),[0,1,0]]
 }
 const positions=Float64Array.from({length:side},(_,i)=>axis(i-L));
 for(let j=0;j<side;j++)for(let i=0;i<side;i++)vertex(...sample(positions[i],positions[j]));
 // Compute centred normals directly from the shared height samples, so a
 // browser never has to evaluate another four heights per grid point.
 const xyz=new Float32Array(data),grid=new Uint8Array(data);
 const surface=visualSurface(xyz,side);
 for(let j=1;j<side-1;j++)for(let i=1;i<side-1;i++){
  const v=(j*side+i)*5,dz=side*5;
  const a=(xyz[v-4]-xyz[v+6])/(xyz[v+5]-xyz[v-5]);
  const b=(xyz[v-dz+1]-xyz[v+dz+1])/(xyz[v+dz+2]-xyz[v-dz+2]);
  const scale=127/sqrt(1+a*a+b*b);
  grid[4*v+12]=128+a*scale;grid[4*v+13]=128+scale;grid[4*v+14]=128+b*scale;
 }
 // Keep the 0.4 orchard, demo and tree seeds independent of grid resolution.
 seed=paletteSeed;
 for(let i=0;i<337*337*3;i++)rand();
 // Tile the grid for frustum culling. Border vertices are copied bit-for-bit.
 const span=66,stride=span+1;
 const indices=new Uint16Array(span*span*6);
 for(let z=0,o=0;z<span;z++)for(let x=0;x<span;x++){
  const a=z*stride+x,c=a+stride;
  indices.set([a,c,a+1,a+1,c,c+1],o);o+=6;
 }
 for(let z=0;z<side-1;z+=span)for(let x=0;x<side-1;x+=span){
  n=stride*stride;data=new ArrayBuffer(n*20);
  const tile=new Uint8Array(data);
  for(let j=0;j<stride;j++){
   const offset=((z+j)*side+x)*20;
   tile.set(grid.subarray(offset,offset+stride*20),j*stride*20);
  }
  end('terrain_'+x+'_'+z,'ground',[],indices);
 }
 // Bands of alpine rock, each crest is broken into ridges with snow on steep faces.
 for(let ring=0;ring<2;ring++){
  const len=420, layers=14, cells=[];
  for(let i=0;i<len;i++){
   const a=TAU*i/len,peak=[32,24,51,21,15][k]*(ring===0?1:.52);
   const crags=k===2?1.56:k===0?.84:k===4?.28:.56;
   const h=peak+crags*(7*sin(9*a+2)+5*sin(17*a)+4*cos(32*a)+range(-1.9,1.9))-15*exp(-sq((a-.28)/.32));
   const row=[];
   for(let j=0;j<=layers;j++){
    const t=j/layers,u=a+t*.017;
    const r=boundary(u-PI/2,k,urban)+8+29*t+21*(1-ring)+range(-2,2)+3*cos(40*a);
    row.push([r*sin(u),-7+h*t+range(-1.1,1.1),-r*cos(u)])
   }
   cells.push(row)
  }
  for(let i=0;i<len;i++)for(let j=0;j<layers;j++){
   const [a,b]=[cells[i],cells[(i+1)%len]];
   for(let f of [[a[j],b[j],a[j+1]],[a[j+1],b[j],b[j+1]]]){
    const snow=f[0][1]>(k===2?12:29)+range(-2,2);
    const horizon=[0x65819a,0x769079,0x829fc7,0xae94b0,0xd19380][k];
    tri(...f,mul(tint(snow?0xffead9:ring?0x34576a:horizon),range(.87,1.1)),mul(f[0],-1))
   }
  }
 }
 end('alps','mountain');
 const blades=[];
 for(let i=0;i<72000;i++){
  const x=range(-45,45),z=range(-45,45),y=height(x,z,k,urban),d=abs(x-pathX(z,k));
  if(y<.08||d<.77||hypot(x,z)>46)continue;
  blades.push([x,y-.037,z,range(.39,1.32)*min(1.15,d-.34),rand()*TAU])
 }
 const grassSeed=seed;
 for(let i=0;i<32000;i++){
  const a=rand()*TAU,r=sqrt(range(45**2,70**2)),x=cos(a)*r,z=sin(a)*r;
  if(abs(x-pathX(z,k))<1.1)continue;
  const y=height(x,z,k,urban);
  if(y>.08)blades.push([x,y-.041,z,range(.61,1.51),rand()*TAU]);
 }
 for(let i=0;i<68000;i++){
  const a=rand()*TAU,r=sqrt(range(70**2,(boundary(a,k,urban)+1)**2)),x=cos(a)*r,z=sin(a)*r;
  if(abs(x-pathX(z,k))<1.1||sin(x*.36)+cos(z*.44)<-.94)continue;
  const y=height(x,z,k,urban);
  if(y>.08)blades.push([x,y-.041,z,range(.61,1.51),rand()*TAU]);
 }
 seed=grassSeed;
 for(let j=0;j<9;j++){
  const a=rand()*TAU,x=range(-.19,.19),z=range(-.19,.19),w=range(.015,.047),h=range(.135,.415);
  const c=mul(tint(j%3===0?l.meadow[2]:l.meadow[1]),range(.86,1.17));
  vertex([x-w*cos(a),-.02,z-w*sin(a)],mul(c,.58),[.15,.88,.25]);
  vertex([x+w*cos(a),-.02,z+w*sin(a)],mul(c,.64),[.15,.88,.25]);
  vertex([x+.124*sin(a),h,z-.124*cos(a)],mul(c,1.19),[.12,.94,.13],1)
 }
 end('grass','grass',blades);
 return {waterTiles:[...waterTiles.values()],surface}
}
function dens(k,l,urban){
 const loc=[];
 for(let i=0;i<5;i++){
  let [x,z]=l.points[i];
  for(let a=0;a<90&&height(x,z,k,urban)<.24;a++)z+=.15;
  if(i===1)while(height(x,z-.12,k,urban)>.16&&z>-6)z-=.12;
  const y=height(x,z,k,urban);loc.push([x,y,z]);
  if(i===0){
   // Separate fruit instances so a cluster can be picked without stripping the leaves.
   const berries=[];
   cropMesh(k,0,0);
   for(let j=0;j<16;j++){
    const a=TAU*j/16,r=.67+.057*sin(j*5),h=.49+.124*sin(7*j);
    for(let b=0;b<2;b++)berries.push([x+r*cos(a)-.107*b*sin(a),y+h+.096*b,z+r*sin(a)+.107*b*cos(a),.97-.21*b,a]);
   }
   end('fruit0','solid',berries);
   const [bark,...foliage]=cropPalette[k];
   for(let j=0;j<15;j++){
    const a=TAU*j/15,h=.31+.116*sin(j*7);
    const p=[.43*cos(a),h,.43*sin(a)];
    stick([0,0,0],p,.044,.023,bark);
    ball(p,[.21,.21,.21],pick(foliage),7,5,.3,.16);
    for(let b=0;b<4;b++){
     cropLeaf(p,a+b*1.35,.17,.12+b*.035,foliage[b%3],k===4)
    }
   }
   ball([0,.46,0],[.44,.34,.43],foliage[0],10,6,.47,.12);
   trimCrown(.48,.84,k);
   for(const [u,h,v,size] of berries){
    const tip=[u-x,h-y+cropStem(k,0)*size,v-z],joint=[tip[0]*.63,tip[1]+.045,tip[2]*.63];
    stick(mul(joint,.57),joint,.019,.012,bark,4);
    stick(joint,tip,.014,.006,bark,4)
   }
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
// Coordinates and IDs from the original 0.4 orchard. Changing a river, a
// tree or a cliff must never move a crop in an existing journal.
const orchards=[
 [
  [3,10],[-6.6986,12.7082],[10,15],[-12.145,8.5388],[18.0163,3.8147],[-14,-3],
  [6.8215,22.6165],[-18.8191,17.741],[25.6988,-10.7446],[-7.3012,-23.7446],[10.5759,-25.8821],[-3.0646,26.2619],
  [-46.8628,7.9596],[-33.1712,-25.82],[1.3045,-56.0831],[45,-26],[54,11],[32.9171,48.7651],
  [-3.4994,55.9336],[-39.4789,47.9465],[-23.4241,-52.8821],[116.3807,18.2118],[80.7773,92.2712],[-3.7067,93.0845],
  [-57.5585,71.9469],[-98.5269,18.8717],[-91.7628,-50.5015],[-38.2799,-108.3367],[32.5019,-100.4004],[56.7925,-35.2871],
  [166,30],[32,115],[-100,89],[-117,-79],[0,-125],[94,-57]
 ],
 [
  [0.6191,4.7485],[-8.7077,12.5777],[7.7856,14.2913],[-11.9837,7.8147],[18,4],[-14,-3],
  [8.562,21.5768],[-19.6076,17.7505],[26.562,-13.4232],[-7.83,-19.0739],[2.8151,-26.9446],[-7.6986,26.7082],
  [-47.8303,7.2214],[-31.1489,-44.3304],[7.0513,-60.4571],[43.4203,-25.9357],[56.386,12.2573],[31.8093,45.571],
  [-4.7738,53.3191],[-43.4241,40.1179],[-20.6942,-50.0238],[114.5562,36.6688],[47.0165,82.658],[-6.4956,78.0597],
  [-82.4355,74.3104],[-96.4437,4.0353],[-103.0251,-74.7834],[-16.5965,-87.7985],[34.1711,-62.2825],[106.8588,-48.1924],
  [146,51],[-23,128],[-104,108],[-144,-91],[-17,-140],[147,-42]
 ],
 [
  [0.974,6.7698],[-7.5185,11.669],[9.6337,14.9352],[-12,8],[20.386,5.2573],[-12.8126,-4.18],
  [7,24],[-20,18],[24.0283,-8.6846],[-10.4241,-25.8821],[13,-24],[-5,26],
  [-48.8788,4.5488],[-35.5797,-38.9357],[12.861,-58.7399],[45,-26],[53.8215,9.6165],[36.1515,46.7429],
  [-3.9792,49.6521],[-34.0009,39.2146],[-13.5828,-37.2488],[65.8652,30.3064],[37.8373,89.9759],[-28.3315,91.8953],
  [-84.5961,54.6552],[-121.7753,-15.2427],[-62.4142,-61.5905],[-4.0476,-80.8686],[61.1573,-82.7846],[127.6019,-28.0975],
  [84,81],[-40,133],[-110,88],[-141,-75],[1,-115],[145,-73]
 ],
 [
  [4.108,11.9376],[-6.6986,12.7082],[6.4815,14.669],[-12,8],[20.196,2.9879],[-18.0217,0.309],
  [8.108,25.9376],[-18.892,19.9376],[24.6337,-11.0648],[-11.8627,-25.8386],[12.2506,-22.9353],[-5,26],
  [-48,7],[-34.6712,-35.3411],[4.4393,-54.1798],[47.196,-27.0121],[50.1373,9.1614],[33,47],
  [-7.5179,49.416],[-41,42],[-18.804,-52.0121],[80.1348,53.2597],[-14.7494,81.0647],[-46.3681,93.8105],
  [-101.1388,41.0538],[-91.2904,-26.6563],[-36.9626,-51.6547],[12.6875,-114.8857],[82.5674,-82.1887],[82.9535,-5.3615],
  [102,85],[-32,147],[-139,75],[-130,-31],[73,-144],[120,-116]
 ],
 [
  [4.108,11.9376],[-14.1849,9.0554],[8.8093,13.571],[-11.5288,5.9136],[17.0283,6.3154],[-19.6152,-1.0261],
  [7,24],[-20,18],[28.7859,-8.3002],[-9.1907,-25.429],[10.974,-27.2302],[-5,26],
  [-44.6965,13.5624],[-32.892,-37.0624],[10.386,-54.7427],[44.855,-25.4612],[53.0283,13.3154],[31.4203,47.0643],
  [-3.5288,50.9136],[-37.9504,46.4492],[-19.0646,-50.7381],[69.6222,70.1238],[6.8781,87.6685],[-70.293,98.659],
  [-73.8723,17.708],[-61.5068,-31.3548],[-45.8201,-100.4003],[29.6112,-106.1623],[70.5494,-48.5429],[80.3032,7.6889],
  [111,96],[-42,159],[-119,76],[-121,-43],[24,-147],[117,-41]
 ]
];
// Harvest pivots stay fixed in both clients. Only the geometry changes.
// The seed stream from the original orchard must also survive: the same
// number of jagged crowns feeds the later caves and field-guide landmarks.
const cropPalette=[
 [0x6a462c,0x426031,0x799533,0xbbbd42],
 [0x63302d,0x944029,0xd66d2a,0xffbb39],
 [0x504554,0x305764,0x507f82,0x9ebdce],
 [0x683f46,0x48693f,0x789641,0xffb1b8],
 [0x805646,0x426153,0x7d9955,0xb6c894]
];
function cropLeaf(p,a,len,rise,color,narrow=false){
 const forward=[cos(a),0,sin(a)],edge=mul([-sin(a),0,cos(a)],len*(narrow?.13:.32));
 const q=add(p,[len*forward[0],rise,len*forward[2]]);
 const mid=mix(p,q,.48),spine=add(mid,[0,len*.23,0]);
 for(const side of [-1,1]){
  const u=add(mid,mul(edge,side)),ink=mul(tint(color),side<0?.89:1.04);
  tri(p,u,spine,ink,[0,1,0]);tri(spine,u,q,ink,[0,1,0])
 }
}
function cropStem(k,type){
 return type===2?k===1?.26:.19:type===0&&k===3?.19:.146
}
// Keep the harvest ring free of broad leaves, including overhanging
// neighbouring branches. Only the thin twigs reach the stems.
function trimCrown(radius,height,phase){
 const buffer=new Float32Array(data);
 for(let i=0;i<5*n;i+=5){
  const x=buffer[i],z=buffer[i+2],r=hypot(x,z);
  if(r<radius*.8)continue;
  const limit=radius*(.94+.06*sin(5*atan2(z,x)+phase))+max(0,buffer[i+1]-height);
  if(r<=limit)continue;
  buffer[i]=x*limit/r;buffer[i+2]=z*limit/r
 }
}
function cropMesh(k,type,id){
 const kind=type===0?['blackberry','rosehip','winterfruit','cherry','seaberry'][k]:
  type===1?k===1?'plum':'blueberry':type===2?k===1?'pear':'apple':
  k===1?'dogwood':k===2?'cloudberry':'raspberry';
 const ink={
  blackberry:0x502453,rosehip:0xf14120,winterfruit:0xc4203b,cherry:0xb70e37,seaberry:0xff9b0f,
  blueberry:0x49459a,plum:0x813785,apple:[0xe93f1c,0,0xe94537,0xf25a4a,0xf7891c][k],
  pear:0xdeb52f,raspberry:0xdf2840,dogwood:0xd02431,cloudberry:0xff9129
 }[kind];
 const phase=id*2.39+k*1.43,base=mul(tint(ink),1+.072*cos(phase)),stem=cropStem(k,type);
 // A radial profile gives the pear its narrow neck and tucks the apple
 // stalk into the calyx. A blush follows the skin, not the camera.
 function profile(r,rows,lobes=0){
  const sides=type===2?10:8;
  const bands=rows.map(([y,w],i)=>{
   const previous=rows[max(0,i-1)],next=rows[min(rows.length-1,i+1)];
   const dy=next[0]-previous[0],dr=next[1]-previous[1];
   return Array.from({length:sides},(_,j)=>{
    const a=TAU*j/sides,x=cos(a),z=sin(a),radius=r*w*(1+lobes*cos(5*a+phase));
    const tone=mix(base,[255,224,145],clamp(.17*y+.14*cos(a+phase)));
    return [[radius*x,y*r,radius*z],unit([dy*x,-dr,dy*z]),mul(tone,.92+.16*y)]
   })
  });
  function face(a,b,c){tri(a[0],b[0],c[0],a[2],a[1],.86,[a[1],b[1],c[1]])}
  for(let i=1;i<bands.length;i++)for(let j=0;j<sides;j++){
   const h=(j+1)%sides,a=bands[i-1],b=bands[i];
   if(i>1)face(a[j],a[h],b[j]);if(i+1<bands.length)face(a[h],b[h],b[j])
  }
 }
 if(kind==='pear')profile(.14,[[-1,0],[-.93,.55],[-.51,.98],[.03,.96],[.58,.62],[1.25,.4],[1.42,.22],[1.4,0]],.018);
 else if(kind==='apple')profile(.135,[[-.81,0],[-.93,.48],[-.57,.84],[.04,1],[.54,.95],[.94,.62],[.81,.26],[.67,0]],.043);
 else if(['blackberry','raspberry','cloudberry'].includes(kind)){
  // Two offset rings of individually shaded drupelets.
  const round=kind==='cloudberry';
  for(let j=0;j<10;j++){
   const top=j>=5,a=j*TAU/5+(top?.61:0),d=top||round?.052:.037;
   const col=mul(base,.84+.24*sin(j*2.3+phase)+.12*top);
   ball([d*cos(a),top?.03:-.033,d*sin(a)],[.042,.05,.042],col,5,3,.75)
  }
  ball([0,-.061,0],[.04,.036,.04],base,5,3,.72)
 }else{
  const oval=['plum','rosehip','dogwood','seaberry'].includes(kind);
  const r=oval?.074:.089;
  profile(r,oval?[[-1.42,0],[-1.12,.62],[-.37,1],[.44,.97],[1.13,.64],[1.36,0]]:
    [[-.91,0],[-.68,.67],[0,1],[.59,.84],[.88,.43],[.78,0]]);
  if(kind==='blueberry'||kind==='rosehip'){
   const v=kind==='blueberry'?-.078:-.102;
   for(let j=0;j<5;j++){
    const a=j*TAU/5;
    tri([0,v,0],[.036*cos(a),v-.017,.036*sin(a)],[.023*cos(a+.8),v,.023*sin(a+.8)],0x3e2734,[0,-1,0])
   }
  }
 }
 const start=kind==='pear'?.173:.055;
 stick([0,start,0],[0,stem,0],.011,.006,0x593428,5);
 cropLeaf([0,stem-.018,0],phase,.081,.017,cropPalette[k][2],k===4)
}
function orchard(k,points,obstacles,urban){
 const sites=[[points[0][0],points[0][2],0]];
 for(const [x,z] of orchards[k]){
  const type=1+(sites.length-1)%3,tree=type===2,y=height(x,z,k,urban);
  const id=sites.length;sites.push([x,z,type]);obstacles.push([x,z,tree?.32:.61]);
  const fruit=[],twigs=[],phase=id*2.39996+k*.87,lean=sin(phase),wind=k===4?.31:.11;
  const [bark,dark,mid,tip]=cropPalette[k];
  if(tree){
   const fork=[lean*.14,.96+.09*cos(phase),cos(phase)*.086],top=[wind+lean*.11,2.47,sin(phase)*.15];
   stick([0,-.3,0],fork,.206,.161,bark,9);
   stick(fork,top,.16,.069,bark,8);
   for(let j=0;j<5;j++){
    const a=phase+j*TAU/5;
    stick([.35*cos(a),-.068,.35*sin(a)],mix([0,0,0],fork,.4),.065,.086,bark,5)
   }
   for(let i=0;i<7;i++){
    const a=i*2.39,h=1.87+i*.21,u=1.12*cos(a),v=1.12*sin(a),twist=sin(phase+i*3.1);
    const branch=[u,h+.13,v],elbow=[u*.61+wind,h-.27,v*.58+.19*twist];
    stick(mix(fork,top,.09+i*.105),elbow,.092,.057,bark,6);
    stick(elbow,branch,.059,.03,bark,5);
    const crown=[u+wind+.13*twist,h+.39+.09*twist,v+.16*cos(phase+i)];
    const span=.84+.12*cos(phase+i*.87),rise=(k===1?.64:k===4?.34:.46)+.085*twist;
    ball(crown,[span,rise,.83+.14*twist],i%2?mid:dark,9,6,.45,.16);
    if(k===2)ball(add(crown,[0,rise*.73,0]),[span*.83,.14,.67],0xddebf9,7,4,.75);
    for(let j=0;j<9;j++){
     const t=a+j*TAU/9,p=add(crown,[.67*span*cos(t),rise*.5*cos(j*3),.54*sin(t)]);
     cropLeaf(p,t,.43,.12+sin(phase+j)*.14,j%3?mid:tip,k===4);
     if(k===3&&j%3===0)ball(p,[.13,.1,.132],0xffc6cd,5,3,.55)
    }
    for(const b of [-.39,0,.39]){
     const q=a+b*2,size=1+b*.25,t=[u+.58*cos(q),h-.31+b*.29,v+.58*sin(q)];
     fruit.push([x+u+.58*cos(q),y+h-.31+b*.29,z+v+.58*sin(q),size,a]);
     twigs.push([branch,add(t,[0,cropStem(k,type)*size,0])])
    }
   }
  }else{
   for(let j=0;j<12;j++){
    const a=TAU*j/12,h=.39+.115*cos(7*j),vary=cos(phase+2*a);
    const crown=[.31*cos(a)+wind*.14,h-.139+.06*vary,.31*sin(a)];
    ball(crown,[.252,.227+.07*vary,.246],sin(a+phase)>0?mid:dark,7,5,.3,.19);
    const fork=[.42*cos(a),h+.302,.42*sin(a)];
    stick([0,-.05,0],fork,.044,.012,bark,5);
    cropLeaf(fork,a+1.6,.24,.14+.14*vary,j%3?tip:mid,k===4);
    cropLeaf(crown,a-1.6,.28,.32+.1*vary,mid,k===4);
    if(k===2&&j%2)ball(add(crown,[0,.19,0]),[.22,.08,.19],0xddebf9,6,3,.75);
    for(const b of [0,.151]){
     const q=a+b,size=.82+b;
     fruit.push([x+.625*cos(q),y+h+.096+b*.5,z+.625*sin(q),size,a]);
     twigs.push([fork,[.625*cos(q),h+.096+b*.5+cropStem(k,type)*size,.625*sin(q)]])
    }
   }
  }
  trimCrown(tree?1.39:.5,tree?3.15:.86,phase);
  for(const [joint,tip] of twigs)stick(joint,tip,tree?.024:.014,tree?.008:.006,bark,4);
  end('orchard'+id,tree?'tree':'solid',[[x,y,z,1,0]]);
  cropMesh(k,type,id);
  end('fruit'+id,'solid',fruit);
 }
 return sites
}
function cairns(k,l,obstacles,urban,markers){
 return clearings[k].map(([x,z],i)=>{
  const y=height(x,z,k,urban);
  if(i===5)return [x,y,z]; // The walk-in cavern has its own portal.
  // The target stays walkable. Put the marker beside it on the driest side.
  let best=-Infinity,base;
  for(let n=0;n<12;n++){
   const a=atan2(z,x)+TAU*n/12,u=x+1.85*cos(a),v=z+1.85*sin(a),h=height(u,v,k,urban);
   const score=cos(TAU*n/12)-abs(y-h)-max(0,.5-h)*4;
   if(score>best&&obstacles.every(([a,b,r])=>sq(a-u)+sq(b-v)>sq(r+1.1))){
    best=score;base=[u,h,v];
   }
  }
  if(!base)throw Error('Blocked field site '+k+' / '+i);
  const [u,h,v]=base,stone=tint(l.stone),gold=0xffc64a;
  markers[i]=base;
  obstacles.push([u,v,.56]);
  for(let j=0;j<4;j++){
   const r=.68-.099*j;
   ball([u+.08*sin(j*4),h+.12+.32*j,v+.06*cos(j*4)],[r,.28-j*.022,r*.83],
    mix(stone,tint(l.bloom[1]),.13*j),10,6,.47,.13);
  }
  const stem=[u,h+1.19,v],tip=[u+.08,h+1.77,v];
  stick(stem,tip,.047,.021,gold,6);
  for(let j=0;j<3;j++){
   const a=2.4*j+i,root=mix(stem,tip,.26*j),end=add(root,[.28*cos(a),.38,.28*sin(a)]);
   const mid=add(mix(root,end,.5),[0,.045,0]);
   for(const side of [-1,1]){
    const rim=add(mid,[-side*.115*sin(a),-.055,side*.115*cos(a)]);
    tri(root,rim,mid,gold,[0,1,0]);tri(mid,rim,end,0xffed94,[0,1,0]);
   }
  }
  if(k===0&&i===4){
   const out=unit([x-u,0,z-v]);
   for(const side of [-1,1])ball(add(base,[.57*out[2]*side,.13,-.57*out[0]*side]),[.42,.51,.43],stone,8,5,.31,.12);
   ball(add(base,mul(out,.37)),[.395,.35,.395],0x281f26,9,5);
  }
  end('cairn'+i,'solid');
  return [x,y,z]
 })
}
function caves(k,l,passages,obstacles,urban){
 for(const [x,z,next] of passages){
  const y=height(x,z,k,urban),r=hypot(x,z),u=x/r,v=z/r;
  const local=(a,b,c)=>[x+v*a+u*c,y+b,z-u*a+v*c];
  // Leave the approach and the return landing open even in dense woodland.
  const inside=(a,b)=>abs((a-x)*v-(b-z)*u)<3.8&&abs((a-x)*u+(b-z)*v+2.6)<6.9;
  for(let g of groups)if(g.name.startsWith('tree')||g.name==='boulders')
   g.instances=g.instances.filter(([a,,b])=>!inside(a,b));
  for(let n=obstacles.length-1;n>=0;n--)if(inside(...obstacles[n]))obstacles.splice(n,1);
  const stone=tint(l.stone),crystal=tint(lands[next].bloom[0]);
  for(let j=0;j<3;j++){
   for(let i=0;i<13;i++){
    const a=PI*i/12,w=2.62+j*.33;
    const pos=local(w*cos(a),.21+3.32*sin(a),j*1.68);
    ball(pos,[1.14+rand()*.45,1.27+rand()*.32,1.22+rand()*.31],mul(stone,range(.57,1.21)),9,6,.22,.21);
    if(i===0||i===12)obstacles.push([pos[0],pos[2],1.04]);
    if(j===0&&i>1&&i<11){
     const top=add(pos,[0,1.06,0]);
     ball(top,[1.26,.39,1.13],k===2?0xe0f3ff:l.meadow[0],8,5,.36,.19);
    }
   }
  }
  for(let i=0;i<17;i++){
   const a=PI*i/16;
   tri(local(0,-1,3.8),local(3.12*cos(a),-1+5*sin(a),3.8),local(3.12*cos(a+PI/16),-1+5*sin(a+PI/16),3.8),0x150f21);
  }
  for(let side of [-1,1])for(let i=0;i<8;i++){
   const at=local(side*(1.71+rand()*.52),-.19,-1.62+rand()*.53);
   stick(at,add(at,[.22*rand(),.43+rand()*.85,.15*rand()]),.17,0,mul(crystal,range(.68,1.12)),5);
  }
 }
 end('gate','solid');
}
// A second forest at the city's edge, linked to the Koperwoud survey.
// The original island indices and 25 journal bits stay stable across releases.
export const cityLand={...lands[1],name:'Stadsrand',time:'Schemering',sky:['253860','ef9077','ffd4a2'],
 sun:[.49,.16,-1],fog:'937e97',meadow:[0x344c47,0x52855c,0xaab565],path:0xbe9b82,
 bloom:[0xc3b7ff,0xfbcc51,0xfffcf4,0xe68879],leaf:[0x336760,0x799348,0xa9bd65],
 fir:[0x122839,0x213c41,0x3e6154],stone:0x7d7380,water:0x42567a};
// One plan per region. Desktop reads this from the same generated map
// that Three.js builds in memory. All anchors are in metres, rounded once.
function encounters(k,urban,secrets,obstacles,points){
 const kinds=[['deer','hare','moth'],['hare','robin'],['hare'],['moth','robin','hare'],['gull','hare'],['robin','moth','deer']][urban?5:k];
 const clear=(x,z)=>height(x,z,k,urban)>.41&&hypot(x,z)<boundary(atan2(z,x),k,urban)-1.4
  &&obstacles.every(([a,b,r])=>hypot(a-x,b-z)>r+1.4)
  &&points.every(([a,,b],i)=>hypot(a-x,b-z)>(i===2?5:i===4?3.74:1.69));
 const round=n=>Math.round(n*1e4)/1e4;
 return kinds.map((kind,i)=>{
  const [x,,z]=i?secrets[i*2-1]:[0,0,13],heading=atan2(-z,-x);
  if(i===0){
   const [u,v]=k===0?[-2.7,10]:k===2?[0,8.8]:[2,9.7];
   if(clear(u,v))return [kind,u,v];
  }
  for(const r of [3,4.5,2,6.65,7.2,7.75,8.3,8.85])for(let n=0;n<6;n++){
   const a=heading+n*PI/3,u=round(x+r*cos(a)),v=round(z+r*sin(a));
   if(clear(u,v))return [kind,u,v];
  }
  throw Error('Geen vrije plek voor '+kind+' op kaart '+k);
 });
}
export function generate(k,urban=false){
 if(urban&&k!==1)throw Error('Stadsrand requires the Koperwoud survey');
 seed=8704+k;groups=[];begin();const l=urban?cityLand:lands[k];
 const {waterTiles,surface}=soil(k,l,urban),obstacles=flora(k,l,urban),points=dens(k,l,urban);
 if(k===2){
  const clearIce=(x,z)=>sq(x-70)+sq(z+54)>13**2;
  for(const g of groups)if(g.name==='boulders'||['tree','plant','grass'].includes(g.kind))
   g.instances=g.instances.filter(([x,,z])=>clearIce(x,z));
  for(let i=obstacles.length-1;i>=0;i--)if(!clearIce(...obstacles[i]))obstacles.splice(i,1);
 }
 const sites=orchard(k,points,obstacles,urban);
 const passages=entrances(k,urban);caves(k,l,passages,obstacles,urban);
 const markers=[],secrets=cairns(k,l,obstacles,urban,markers);
 if(urban)city({tri,end,ball,height:(x,z)=>height(x,z,k,urban),obstacles,groups,secrets,sites,points,markers});
 const residents=encounters(k,urban,secrets,obstacles,points);
 let route;
 const world={land:l,passages,obstacles,points,sites,secrets,residents,pool:pools[k],relief:urban?urbanRelief:relief[k],waterTiles,groups,
  get route(){return route??=tour(k,obstacles,points,urban)}
 };
 // Keep the visual cache out of the shared desktop .bin header.
 return Object.defineProperty(world,'surface',{value:surface});
}

// Route the demo on first use or during desktop packaging. Half-metre cells leave clearance for
// the fox around stones, trunks and deep water. Shorten straight sections by sight.
function tour(k,obstacles,points,urban){
 const width=177,mid=88,count=width*width,cell=(x,z)=>round(x*2)+mid+(round(z*2)+mid)*width;
 const round=Math.round,at=i=>[(i%width-mid)*.5,(Math.floor(i/width)-mid)*.5];
 const blocked=new Uint8Array(count);
 for(let i=0;i<count;i++){
  const [x,z]=at(i);blocked[i]=hypot(x,z)>40||height(x,z,k,urban)<-.2;
 }
 for(const [a,b,r] of obstacles){
  if(hypot(a,b)>43)continue;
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
