// The same survey as Caverns.cs / CavePassages.cs. Finds keep their identity
// across visits. The mine reuses the root survey on the way back.
const {sin,cos,abs,min,max,PI,hypot,exp,atan2}=Math, tau=2*PI;
const clamp=(v,l,h)=>max(l,min(h,v));
const ease=(a,b,x)=>{const t=clamp((x-a)/(b-a),0,1);return t*t*(3-2*t)};
const dist=(a,b)=>hypot(a.x-b.x,a.z-b.z);
const names=['Het vossenhol','Het wortelgewelf','De ijsgrot','De kristalgrot','De zeegrot','De verlaten mijn'];
// Seeded System.Random (the desktop plan uses NextSingle and Next).
function sequence(seed){
 const s=new Int32Array(56);
 let mj=161803398-abs(seed),mk=1,a=0,b=21;s[55]=mj;
 for(let i=1;i<55;i++){
  const j=21*i%55;s[j]=mk;mk=mj-mk;if(mk<0)mk+=2147483647;mj=s[j]
 }
 for(let k=0;k<4;k++)for(let i=1;i<56;i++){
  let n=s[i]-s[1+(i+30)%55];if(n<0)n+=2147483647;s[i]=n
 }
 return ()=>{a=a%55+1;b=b%55+1;let n=s[a]-s[b];if(n<0)n+=2147483647;s[a]=n;return n/2147483647}
}
export function planCave(id,mine=false,seed=Math.floor(Math.random()*150000000)){
 if(!Number.isInteger(id)||id<0||id>4||(mine&&id!==1))throw RangeError('Cave');
 const rng=sequence(seed),phase=rng()*tau,depth=id===3?42:23,destination=[3,4,1,2,0][id];
 const center=z=>mine?.85*sin(.16*z):1.36*sin(.21*z+phase)+.58*cos(.39*z-phase)+
  (id===0?2.6*sin(.23*z)+1.2*sin(.37*z):id===1?3.6*sin(.20*z+.48):id===2?2.1*sin(.15*z)+z*.14:id===3?3.3*cos(.18*z):4.8*sin(.13*z-.6));
 const width=z=>mine?7.3+.55*cos(.32*z):.44+.83*cos(.33*z+phase)+
  (id===0?4.9+1.23*cos(.36*z):id===1?6.3+.92*sin(.43*z):id===2?5.3+1.55*cos(.28*z):
   id===3?6.9+1.8*cos(.25*z)+3.6*ease(23,31,-z)-2.15*ease(7,0,abs(z+20)):6.4+1.6*sin(.29*z+.7));
 const ridge=z=>id===3?2.45*ease(5,18,-z)*(1-ease(19,30,-z)):0;
 const floor=(x,z)=>.93+.016*max(-23,z)+ridge(z)+.1*sin(x*.72+id)+.16*cos(.46*z)+.045*sin(z*1.1+x*.9);
 const roof=z=>mine?8.7:.31*cos(z*.32+phase)+(id===0?4.65+.42*cos(z*.62):id===1?7.4+1.5*cos(z*.4):
  id===2?9.5+1.9*sin(z*.24):id===3?9.3+ridge(z)-3.4*ease(8,0,abs(z+20)):8.4+2.35*cos((z-9)*.26));
 const sites=[{x:center(21),z:21}],motif=[],bells=[];
 for(let i=1;i<=4;i++){
  const z=21-9.6*i+(mine?0:(rng()-.5)*2.65);
  const side=mine?(i%2===0?1:-1):i===1||rng()<.5?-1:1;
  sites.push({x:center(z)+side*(width(z)-2.15),z,key:'w'+id+(mine?'qrst':'lmno')[i-1]})
 }
 const far={x:center(3-depth),z:3-depth};
 if(id===3){
  const first=Math.floor(rng()*3),second=(first+1+Math.floor(rng()*2))%3;
  motif.push(first,second,3-first-second,rng()<.5?first:second);
  for(let i=0;i<3;i++)bells.push({x:center(-33)+(i-1)*4.65,z:i===1?-35:-32})
 }
 sites.push(id===3?{x:center(-33),z:-33}:far);
 return {id,mine,seed,depth,destination,center,width,ridge,floor,roof,sites,far,bells,motif,style:mine?5:id}
}

// Stone, ground, striation, timber and crystal share one low-cost lighting
// pass. Only the repeated primitive, never each individual pebble, costs a draw.
const palettes=[
 // fog, rock, floor, veins, glints, portal
 [0x271724,0x985442,0xd39860,0xe68c45,0xffb43d,0xffed9b],
 [0x0d2329,0x344c47,0x776044,0x865037,0x95ffe1,0x82ffe0],
 [0x122549,0x4584af,0x86b7d9,0xc0eaff,0x72ffff,0xc4eaff],
 [0x241439,0x544175,0x967ea1,0xb780ff,0xff8ad3,0xffd5ec],
 [0x082436,0x375364,0x899e8f,0x327a8a,0x64ffed,0x85ecff],
 [0x1d1b28,0x66515a,0x79594b,0x449a83,0xffac43,0xffe6ac]
];
function build(T,p){
 const {style,center,width,floor,roof,depth,sites,bells}=p;
 const rng=sequence(p.seed%100000000+1234),rand=(a,b)=>a+(b-a)*rng();
 const [haze,rock,soil,vein,light,sun]=palettes[style],scene=new T.Scene();
 scene.background=new T.Color(haze);scene.fog=new T.FogExp2(haze,.047);
 const positions=[],colors=[],tint=new T.Color();
 function tri(a,b,c,base,shade){
  tint.setHex(base).multiplyScalar(shade);
  for(const pt of [a,b,c]){positions.push(...pt);colors.push(tint.r,tint.g,tint.b)}
 }
 function quad(a,b,c,d,base,shade=1){
  tri(a,b,c,base,shade);tri(a,c,d,base,shade*rand(.88,1.1))
 }
 // A closed vault. Share the vertices on the floor seam, so even the
 // steepest bend and the ridge at the mouth of the choir stay watertight.
 const cols=18;
 let previous;
 for(let z=23;z>=-depth;z-=.5){
  const cx=center(z),w=width(z),ring=[],ground=[];
  for(let i=0;i<=cols;i++){
   const x=cx+w*(2*i/cols-1);ground.push([x,floor(x,z),z]);
   const t=i*PI/cols,u=cos(t),y=sin(t),r=i===0||i===cols?1:rand(.97,1.068)+.04*sin(z*2+i);
   const wallX=cx-w*u*r,base=floor(wallX,z);
   ring.push([wallX,base+(roof(z)-base)*y*r,z])
  }
  for(let i=1;i<=cols;i++){
   const a=ground[i-1],b=ground[i],c=ring[i-1],d=ring[i];
   if(previous){
    const l=previous.ring,g=previous.ground;
    const seam=sin(.7*i+sin(.73*z))>.91;
    quad(c,d,l[i],l[i-1],seam?vein:rock,rand(.48,1.05));
    quad(a,b,g[i],g[i-1],soil,(.53+.47*sin(i*PI/cols))*rand(.8,1))
   }
   if(z===23||z===-depth)quad(a,b,d,c,rock,rand(.45,.7))
  }
  previous={ring,ground}
 }
 const geometry=new T.BufferGeometry();
 geometry.setAttribute('position',new T.Float32BufferAttribute(positions,3));
 geometry.setAttribute('color',new T.Float32BufferAttribute(colors,3));geometry.computeVertexNormals();
 scene.add(new T.Mesh(geometry,new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide,flatShading:true})));
 const batches=new Map(),tmp=new T.Object3D(),axis=new T.Vector3(0,1,0),dir=new T.Vector3(),glints=[];
 // Bin the chunky props along the passage once. A camera sample only
 // tests the pieces in its metre of tunnel, not the whole instanced mesh.
 const occluders=Array.from({length:depth+24},()=>[]);
 let tips=0;
 function obstructed(x,y,z){
  for(const q of occluders[Math.floor(z)+depth]){
   if(y<q.bottom||y>q.top)continue;
   if((x-q.x)**2+(z-q.z)**2<q.r2)return true
  }
  return false
 }
 const primitives={boulder:()=>new T.DodecahedronGeometry(1),slab:()=>new T.BoxGeometry(),
  shaft:()=>new T.CylinderGeometry(.9,1,1,6),peak:()=>new T.ConeGeometry(1,1,5),gem:()=>new T.OctahedronGeometry()};
 function place(type,color,x,y,z,w,h,d,rx=0,ry=0,rz=0,glow=false){
  const key=type+(glow?'*':'');
  if(glow&&(w>.08||type==='peak'&&tips++%5===0))glints.push(x,y,z);
  if(!glow&&max(w,d)>.27){
   const r=(type==='slab'?max(w,d)*.58:max(w,d))+.14;
   const half=(type==='boulder'?h:h*.5)+.1,block={x,z,bottom:y-half,top:y+half,r2:r*r};
   for(let j=Math.floor(z-r);j<=z+r;j++)occluders[j+depth]?.push(block)
  }
  if(!batches.has(key))batches.set(key,{type,glow,items:[]});
  tmp.position.set(x,y,z);tmp.scale.set(w,h,d);
  if(rx===null)tmp.quaternion.setFromUnitVectors(axis,dir);else tmp.rotation.set(rx,ry,rz);
  tmp.updateMatrix();batches.get(key).items.push([tmp.matrix.clone(),new T.Color(color)])
 }
 function link(a,b,r,color,type='shaft',glow=false){
  const [x,y,z]=a,[X,Y,Z]=b;dir.set(X-x,Y-y,Z-z);const len=dir.length();dir.normalize();
  place(type,color,(x+X)/2,(y+Y)/2,(z+Z)/2,r,len,r,null,0,0,glow)
 }
 function crystal(x,y,z,h,r,ink,sign=1,lean=0){
  const m=x+lean*.7;
  link([x,y,z],[m,y+h*.7*sign,z],r,ink);
  link([m,y+h*.7*sign,z],[x+lean,y+h*sign,z],r*.95,ink,'peak');
  link([m,y+h*.7*sign,z+r*.72],[x+lean,y+h*sign,z],r*.085,light,'peak',true)
 }
 for(let j=0;j<320;j++){
  const z=rand(-depth,23),s=rng()<.5?-1:1;
  const r=rand(.08,.98),x=center(z)+s*(width(z)-rand(-.16,1.3));
  place('boulder',rng()<.22?vein:rock,x,floor(x,z),z,r,r*rand(.45,1.8),r*1.24,rand(0,1),z);
  if(j<150)place('boulder',rock,x-s*rand(.3,1.45),floor(x,z),z,.19,.09,.16,.2,z)
 }
 for(const s of [-1,1])for(let z=-depth+1;z<22;z+=rand(1.05,2.1)){
  const w=width(z),cx=center(z),x=cx+s*(w-1.08),y=floor(x,z),h=roof(z)-y;
  switch(style){
   case 0:{
    // Ochre ledges, smooth wind-eroded sandstone and amber nodules.
    for(let i=0;i<4;i++)place('boulder',i%2?rock:vein,x+s*.53,y+i*h*.19,z,rand(.58,1.1),rand(.29,.55),1.72,.05,z*.1);
    place('gem',light,x-s*.56,y+1,z,.1,.18,.12,0,z,.4,true);break
   }
   case 1:{
    // Intertwined roots descend from the canopy into glowing shelf fungi.
    let prev=[x,y-.35,z];
    for(let i=1;i<=9;i++){
     const a=i/9,q=z+.42*sin(i*.88+z),b=[x-s*(a*a*w*.68+.27*sin(i+z)),y+a*h+.18,q];
     link(prev,b,.12+a*.25,vein);prev=b
    }
    for(let i=0;i<4;i++){
     const u=x-s*rand(.38,.93),v=z+rand(-.5,.5),g=floor(u,v),r=rand(.1,.3);
     place('shaft',soil,u,g+r,v,r*.24,2*r,r*.24);
     place('boulder',i===0?light:0x59ad8e,u,g+2*r,v,r,r*.49,r,0,0,.2,i===0)
    }break
   }
   case 2:{
    // Fractured blue ice. Spires descend well beyond the walls.
    for(let i=0;i<4;i++){
     const q=z+rand(-.45,.45),u=cx+s*rand(.13,.84)*w;
     crystal(u,roof(q)-h*(.5*(u-cx)**2/w**2)+.18,q,rand(.99,3.8),rand(.16,.39),i%2?vein:0x81d0e7,-1,.18*s)
    }
    crystal(x,y,z,rand(1.7,3.9),.47,vein,1,-s*.59);break
   }
   case 3:{
    for(let i=-1;i<=1;i++)crystal(x,y-.16,z+.4*i,rand(1,3.8)*(i===0?1.42:.75),rand(.16,.52),i===0?vein:0xee76c7,1,-s*rand(.2,1.52));
    break
   }
   case 4:{
    const tall=rand(.27,.75)*h;
    place('shaft',rock,x+s*.4,y+tall*.5,z,1.04,tall,1.04);
    if(rng()<.45)break;
    for(let i=0;i<rand(2,5);i++){
     const tip=x-s*rand(.88,1.39),q=z+.26*i,ink=i===1?0xe07161:0xfdba7e;
     const len=rand(.47,1.1),lean=rand(-.16,.16);
     link([tip,y,q],[tip+lean,y+len,q],.057,ink);
     for(const side of [-1,1]){
      const b=[tip+side*.24,y+.86*len,q+.18];
      link([tip+lean*.45,y+.45*len,q],b,.04,ink);
      link(b,[b[0]+side*.07,b[1]+.17,b[2]-.03],.031,ink);
      place('gem',light,...b,.05,.08,.05,0,0,0,true)
     }
    }break
   }
   case 5: crystal(x,y,z,rand(.8,1.6),.33,vein,1,-s*.32)
  }
 }
if(style===5){
  for(let z=-20;z<=21;z+=.75){
   const x=center(z),g=floor(x,z);place('slab',0x563325,x,g+.035,z,2.4,.09,.26);
   for(const s of [-1,1]){
    const a=x+s*.75,b=center(z+.75)+s*.75;
    link([a,floor(a,z)+.13,z],[b,floor(b,z+.75)+.13,z+.75],.11,0x899aa5,'slab')
   }
  }
  for(let z=-17;z<22;z+=5){
   const x=center(z),y=floor(x,z);
   for(const s of [-1,1]){
    place('slab',0xa46845,x+3.45*s,y+2.35,z,.48,5,.46);
    link([x+3.45*s,y+3,z],[x+2*s,y+4.5,z],.33,0x714026,'slab');
    place('slab',light,x+2.4*s,y+3.45,z,.34,.51,.34,0,0,0,true)
   }
   place('slab',0x925436,x,y+4.81,z,8.48,.46,.54)
  }
  const {x,z}=sites[1],y=floor(x,z);
  for(const s of [-1,1])for(const q of [-1,1])place('shaft',0x322c34,x+s*.54,y+.23,z+q*.58,.29,.2,.29,0,0,PI/2);
  place('slab',0x783c28,x,y+.82,z,1.28,.92,1.92);
  for(let j=0;j<20;j++)place('boulder',j%3?vein:rock,x+rand(-.48,.48),y+1.33,z+rand(-.75,.75),.36,.3,.28,0,j)
 }
 // Door lintels and daylight. The far arch of the echo chamber fills with
 // light only when the fourth stone rings.
 let portal;
 for(const n of [0,5]){
  const {x,z}=n?p.far:sites[0],g=n?-2.18:1.16,y=floor(x,z+g);
  for(let i=0;i<15;i++){
   const a=PI*i/14;
   place('boulder',i%3?rock:vein,x+cos(a)*1.95,y+sin(a)*3.2,z+g,.63,.54,.56,0,z,a);
   if(i%2===1)place('gem',light,x+cos(a)*1.64,y+sin(a)*2.87,z+g*.3,.13,.2,.14,0,0,a-PI/2,true)
  }
  const door=new T.Mesh(new T.CircleGeometry(1,28,0,PI),new T.MeshBasicMaterial({color:n?sun:0xffe7a5,side:T.DoubleSide}));
  door.scale.set(1.81,3.06,1);door.position.set(x,y-.22,z+g);scene.add(door);if(n)portal=door
 }
 for(let i=1;i<=4;i++){
  const {x,z}=sites[i],y=floor(x,z);
  if(style!==5||i!==1){
   for(let j=0;j<3;j++)place('boulder',j%2?soil:rock,x,y+.15+j*.23,z,.7-j*.12,.25,.69-j*.11,0,j);
   crystal(x,y+.67,z,.47,.16,light)
  }
  for(let j=0;j<6;j++){
   const a=j*PI/3;place('gem',light,x+cos(a)*.95,y+.18,z+sin(a)*.95,.05,.12,.05,0,0,0,true)
  }
 }
 const bellColors=[0x86feff,0xffbc62,0xff89bd],markers=[];
 for(const [i,{x,z}] of bells.entries()){
  const y=floor(x,z);
  place('shaft',rock,x,y+.22,z,1,.6,1);
  place('shaft',bellColors[i],x,y+.44,z,.97,.07,.97,0,0,0,true);
  for(let j=0;j<5;j++)crystal(x+.66*cos(j*tau/5),y+.51,z+.66*sin(j*tau/5),rand(.7,1.21),.19,bellColors[i],1,cos(j*tau/5)*.24);
  for(let j=0;j<=i;j++)place('gem',bellColors[i],x+(j-i*.5)*.41,y+1.92,z,.15,.25,.15,0,0,0,true)
 }
 for(const {type,glow,items} of batches.values()){
  const material=glow?new T.MeshBasicMaterial():new T.MeshLambertMaterial({flatShading:true});
  const mesh=new T.InstancedMesh(primitives[type](),material,items.length);
  for(let i=0;i<items.length;i++){
   mesh.setMatrixAt(i,items[i][0]);mesh.setColorAt(i,items[i][1])
  }
  scene.add(mesh)
 }
 const accents=new T.InstancedMesh(new T.OctahedronGeometry(1),new T.MeshBasicMaterial(),4+bells.length);
 scene.add(accents);accents.frustumCulled=false;
 for(let i=0;i<accents.count;i++){
  const site=i<4?sites[i+1]:bells[i-4];
  markers.push({...site,y:floor(site.x,site.z)+(i<4?1.98:1.28)})
 }
 const scent=new T.InstancedMesh(new T.OctahedronGeometry(),new T.MeshBasicMaterial({color:0xffdd85}),68);
 scent.frustumCulled=false;scene.add(scent);
 const dust=[];
 for(let i=0;i<540;i++){
  const z=rand(-depth,23),x=center(z)+rand(-.79,.79)*width(z);
  dust.push(x,rand(floor(x,z)+.45,roof(z)-1.4),z)
 }
 // One tiny radial mask softens the lanterns, drifting motes and paw shadow.
 const pixels=new Uint8Array(32*32*4);
 for(let i=0;i<1024;i++){
  const d=hypot((i%32)-15.5,(i>>5)-15.5)/15.5;
  pixels.set([255,255,255,255*max(0,1-d*d)**3],i*4)
 }
 const mask=new T.DataTexture(pixels,32,32);mask.needsUpdate=true;
 mask.magFilter=mask.minFilter=T.LinearFilter;
 function lights(points,size,opacity){
  const geometry=new T.BufferGeometry().setAttribute('position',new T.Float32BufferAttribute(points,3));
  const material=new T.PointsMaterial({map:mask,color:light,transparent:true,opacity,size,depthWrite:false,blending:T.AdditiveBlending});
  const set=new T.Points(geometry,material);scene.add(set);return set
 }
 for(const {x,y,z} of markers)glints.push(x,y,z);
 const motes=lights(dust,.064,.83),glow=lights(glints,2.1,.18);
 // Shallow reflective tide pools cling to the banks in the marine cave.
 // A single ribbon follows the actual floor, with animated foam edges.
 let tide;
 if(style===4){
  const verts=[],colors=[],indices=[];
  for(const s of [-1,1])for(let i=0;i<=168;i++){
   const z=-21+i*.25,r=width(z),edge=max(1.7,r-2.26+sin(.83*z+s)*.83+.28*sin(z*2));
   const row=verts.length/3;
   for(let j=0;j<=8;j++){
    const x=center(z)+s*(edge+(r-edge)*j/8);
    verts.push(x,floor(x,z)+.065+.015*sin(z*3+j),z);
    tint.setHex(j===0?0xb7fff0:j===1?0x4abdbc:0x146279).multiplyScalar(.84+.13*sin(z*8+j));
    colors.push(tint.r,tint.g,tint.b);
    if(i&&j){const n=row+j;indices.push(n-1,n-10,n,n-10,n-9,n)}
   }
  }
  const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(verts,3));
  g.setAttribute('color',new T.Float32BufferAttribute(colors,3));g.setIndex(indices);
  tide=new T.Mesh(g,new T.MeshBasicMaterial({side:T.DoubleSide,vertexColors:true,transparent:true,opacity:.73,depthWrite:false}));
  scene.add(tide)
 }
 // One movable lantern and one distant source. No dynamic shadow maps.
 const flame=new T.PointLight(0xffdfae,11,8),daylight=new T.PointLight(sun,60,10);
 daylight.position.copy(portal.position);daylight.position.y+=1.67;daylight.position.z+=1.1;
 const sky=new T.HemisphereLight(style===2?0xa9dfff:0xdbcaff,soil,.89);
 const rake=new T.DirectionalLight(light,1.17);rake.position.set(-5,7,-4);
 scene.add(flame,daylight,sky,rake);
 const shadow=new T.Mesh(new T.PlaneGeometry(1,1,6,9),new T.MeshBasicMaterial({map:mask,color:0x130e21,transparent:true,opacity:.7,depthWrite:false}));
 const base=shadow.geometry.getAttribute('position'),flat=base.array.slice();shadow.frustumCulled=false;scene.add(shadow);
 function update({actor,time,flash,lit,hint,opening,target,has}){
  const pos=actor.position,scale=actor.scale.x;
  flame.position.copy(pos);flame.position.y+=1.88;flame.position.z+=.45;
  flame.intensity=10+sin(time*4)*.5+flash*6;
  const a=actor.rotation.y,u=cos(a),v=sin(a);
  for(let i=0;i<base.count;i++){
   const dx=flat[i*3]*1.6*scale,dz=-flat[i*3+1]*3.05*scale;
   const x=pos.x+u*dx+v*dz,z=pos.z+u*dz-v*dx;
   base.setXYZ(i,x,floor(x,z)+.042,z)
  }
  base.needsUpdate=true;
  glow.material.opacity=.16+flash*.17+.03*sin(time*2.35);
  if(tide)tide.position.y=.019*sin(time*1.6);
  motes.position.set(.13*sin(time),.26*cos(.6*time),0);
  portal.scale.y=3.06*max(.001,opening);daylight.intensity=3+opening*57;
  for(const [i,m] of markers.entries()){
   const known=i<4&&has(m.key),active=i>=4&&(i-4===hint||i-4===lit);
   const size=i<4?(known?.09:.21):active?.45:.29;
   tmp.position.set(m.x,m.y+.105*sin(i+time*2),m.z);tmp.rotation.set(.16,time*.86,0);tmp.scale.set(size,size*1.52,size);tmp.updateMatrix();
   accents.setMatrixAt(i,tmp.matrix);accents.setColorAt(i,tint.setHex(active?0xffffff:i<4?(known?vein:light):bellColors[i-4]))
  }
  accents.instanceMatrix.needsUpdate=accents.instanceColor.needsUpdate=true;
  scent.visible=!!target;
  if(target){
   const n=min(68,max(1,Math.ceil(dist(pos,target)*1.49)));scent.count=n;
   for(let i=0;i<n;i++){
    const a=(i+(time*1.55)%1)/n,z=pos.z+(target.z-pos.z)*a,c=center(z),r=width(z)-1.42;
    const x=clamp(pos.x+(target.x-pos.x)*a,c-r,c+r);
    tmp.position.set(x,floor(x,z)+.4+.12*sin(time*4-i*.64),z);tmp.scale.set(.067,.093,.067);tmp.updateMatrix();scent.setMatrixAt(i,tmp.matrix)
   }
   scent.instanceMatrix.needsUpdate=true
  }
 }
 return {scene,update,obstructed}
}

function discard(scene){
 const maps=new Set();
 scene.traverse(child=>{
  if(child.isInstancedMesh)child.dispose();
  if(child.material?.map)maps.add(child.material.map);
  child.geometry?.dispose();child.material?.dispose()
 });
 for(const map of maps)map.dispose()
}
// The atlas and the guidance strip are independent of the surface HUD. Keep
// rendering optional so the navigation and puzzles run in the dry-path test.
function overlay(send,select){
 if(!globalThis.document?.createElementNS)return null;
 const element=(parent,tag,kind,text='')=>{
  const e=document.createElement(tag);e.className=kind;e.textContent=text;parent.appendChild(e);return e
 };
 const button=(host,kind,action)=>{
  const e=element(host,'button',kind);e.type='button';
  e.onclick=event=>{event.stopPropagation();action()};return e
 };
 const hud=element(document.body,'div','caveHud');
 const title=button(hud,'caveTitle',()=>send('KeyM'));
 const actions=element(hud,'div','caveActions');
 const note=button(actions,'caveNote',()=>send(note.dataset.key));
 const call=button(actions,'caveCall',()=>send('KeyT'));
 const keys=element(hud,'div','caveNotes');
 const stones=Array.from({length:3},(_,i)=>element(hud,'span','caveStone',String(i+1)));
 const map=element(document.body,'div','caveAtlas');
 map.setAttribute('role','dialog');map.setAttribute('aria-modal','true');
 const panel=element(map,'section','caveSheet');
 const heading=element(panel,'header','caveTop');
 const name=element(heading,'strong','caveName');
 const close=button(heading,'caveClose',()=>send('KeyM'));
 const contents=element(panel,'div','caveContents');
 const svg=(where,tag,attrs,text='')=>{
  const e=document.createElementNS('http://www.w3.org/2000/svg',tag);
  for(const [key,value] of Object.entries(attrs))e.setAttribute(key,value);
  e.textContent=text;where.appendChild(e);return e
 };
 const chart=svg(contents,'svg',{'aria-hidden':'true',viewBox:'0 0 170 320'});
 const list=element(contents,'div','caveRows');
 const rows=Array.from({length:6},(_,i)=>button(list,'caveRow',()=>select(i)));
 const nav=element(panel,'footer','caveNav');
 const track=button(nav,'caveTrack',()=>send('Enter'));
 const go=button(nav,'caveJump',()=>send('KeyG'));
 const exit=button(nav,'caveExit',()=>send('KeyR'));
 function showMap(p,row,labels,pos,tr,prompt){
  map.hidden=false;hud.hidden=true;
  const title=tr(names[p.style]);name.textContent=title;map.setAttribute('aria-label',title);
  close.textContent=tr('Klaar ×');go.textContent=prompt('G','R3','Snelreizen');
  track.textContent=prompt('↵','A','Volgen');exit.textContent=prompt('R','X','Naar buiten');
  const scale=282/(23+p.depth),x=q=>85+q*scale,y=z=>19+(z+p.depth)*scale;
  const coords=[];
  for(const s of [-1,1])for(let i=0;i<=p.depth+23;i++){
   const z=s===1?23-i:i-p.depth;coords.push(x(p.center(z)+s*p.width(z))+','+y(z))
  }
  chart.replaceChildren();svg(chart,'polygon',{points:coords.join(' '),fill:'#244342',stroke:'#507672','stroke-width':1.4});
  for(let i=0;i<6;i++){
   const q=p.sites[i],cx=x(q.x),cy=y(q.z),active=row===i,marker=['↩',1,2,3,4,'↑'][i];
   svg(chart,'circle',{cx,cy,r:active?12:9,fill:active?'#ffcd79':'#122622',stroke:active?'#fff5cd':'#749a8d'});
   svg(chart,'text',{x:cx,y:cy+4,'text-anchor':'middle','font-size':12,fill:active?'#1e2b27':'#e9ead8'},marker);
   rows[i].textContent=marker+'   ·   '+labels[i];rows[i].setAttribute('aria-pressed',String(active))
  }
  svg(chart,'circle',{cx:x(pos.x),cy:y(pos.z),r:5,stroke:'#21252a','stroke-width':1.5,fill:'#fff9dc'})
 }
 function setText(el,t){if(el.textContent!==t)el.textContent=t}
 function draw({heading,description,key,reply,melody,highlight,p,choir,cam,T,rest,paused,lit,hint}){
  map.hidden=!paused;hud.hidden=paused||rest;if(hud.hidden)return;
  setText(title,heading);setText(note,description);note.hidden=!description;note.dataset.key=key;
  call.hidden=!reply;if(reply)setText(call,reply);
  keys.hidden=!choir;
  if(choir)setText(keys,melody.map((n,i)=>i===highlight?'【'+(1+n)+'】':n+1).join('   '));
  for(let i=0;i<3;i++){
   const el=stones[i];el.hidden=!choir;if(el.hidden)continue;
   const {x,z}=p.bells[i];
   const q=new T.Vector3(x,p.floor(x,z)+2.64,z).project(cam);
   el.hidden=q.z>1||q.z< -1||abs(q.x)>.95||abs(q.y)>.92;
   el.classList.toggle('highlight',i===lit||i===hint);
   el.style.left=(q.x+1)*50+'%';el.style.top=(1-q.y)*50+'%'
  }
 }
 function hide(){hud.hidden=map.hidden=true}
 hide();return {showMap,draw,hide}
}

export function createCaves({T,cam,canvas,learn,tr,audio,notes,lands,language,has,leave,orient,command:send,controls}){
 let p,view,actor,outside,roots,time,paused,row,vx,vz,heading,target,pin,played,melody,echoStep,echoDelay,flash,lit,hint,opening,announce;
 const ui=overlay(k=>(send??command)(k),i=>{row=i;showMap()});
 const touch=globalThis.matchMedia?.('(pointer:coarse)').matches;
 let mode=touch?'touch':'keyboard';
 const prompt=(key,pad,text)=>(mode==='touch'?'':(mode==='pad'?pad:key)+' · ')+tr(text);
 const aim=new T.Vector3(),safe=new T.Vector3();
 const choir=()=>p.id===3&&actor.position.z< -24;
 const unlocked=()=>!p.motif.length||played===4;
 const mineDoor=()=>p.id===1&&!p.mine;
 const label=i=>{
  if(!i)return tr(p.mine?'Naar het wortelgewelf':'Naar buiten');
  if(i===5)return mineDoor()?tr(names[5]):!unlocked()?tr('De klankkamer'):tr('Doorgang naar')+' '+tr(lands[p.destination].name);
  const key=p.sites[i].key;
  return has(key)?notes.get(key)[2+language()]:tr('Vindplaats')+' '+i
 };
 function moveTo({x,z},yaw=0){
  actor.position.set(x,p.floor(x,z),z);actor.rotation.y=heading=yaw;vx=vz=0;orient?.(yaw)
 }
 function mount(plan,resume=false){
  if(view){actor.removeFromParent();discard(view.scene)}
  p=plan;view=build(T,p);view.scene.add(actor);
  time=played=flash=echoDelay=0;announce=3.8;hint=lit=echoStep=pin=-1;target=null;paused=false;row=1;
  melody=[];opening=unlocked()?1:0;
  if(resume)moveTo({x:p.center(-20),z:-16.45},PI);
  else moveTo({x:p.center(17),z:17});
  if(p.mine)learn('w1p')
 }
 function enter(id,fox,seed){
  if(p)close();
  actor=fox;outside={parent:actor.parent,pos:actor.position.clone(),rot:actor.rotation.clone()};
  roots=planCave(id,false,seed);mount(roots)
 }
 function close(){
  if(!p)return;
  actor.removeFromParent();discard(view.scene);ui?.hide();outside.parent?.add(actor);
  actor.position.copy(outside.pos);actor.rotation.copy(outside.rot);
  p=view=actor=outside=roots=target=null;paused=false
 }
 function finish(id=null){close();leave(id)}
 function showMap(){
  paused=true;
  ui?.showMap(p,row,p.sites.map((_,i)=>label(i)),actor.position,tr,prompt)
 }
 function track(i){
  row=i;pin=i;target=p.sites[i];hint=-1;paused=false;announce=0;
  audio('bell0',.26,false)
 }
 function nearestBell(){
  return choir()?p.bells.findIndex(q=>dist(actor.position,q)<Math.sqrt(4.4)):-1
 }
 function interact(){
  const pos=actor.position;
  if(dist(pos,p.sites[0])<Math.sqrt(10))return 0;
  if(unlocked()&&dist(pos,p.far)<Math.sqrt(11))return 5;
  if(nearestBell()>=0)return 6;
  return p.sites.findIndex(q=>q.key&&dist(pos,q)<3)
 }
 function ring(i){
  lit=i;flash=1;audio('bell'+(1+2*i),.32,false)
 }
 function answer(){echoStep=0;echoDelay=.66}
 function guideBell(){
  hint=p.motif[played];pin=row=5;target=p.bells[hint]
 }
 function playBell(i){
  echoStep=-1;ring(i);
  if(unlocked()){
   melody.push(i);if(melody.length>4)melody.shift();announce=0;return
  }
  if(p.motif[played]!==i){guideBell();return}
  played++;target=null;hint=pin=-1;
  if(unlocked()){
   p.sites[5]=p.far;target=p.far;pin=row=5;announce=3.5;answer()
  }
 }
 function sniff(){
  if(choir()&&!unlocked()){guideBell();return}
  if(target)return;
  let next=5,d=Infinity;
  for(let i=1;i<=4;i++){
   const q=p.sites[i],r=dist(q,actor.position);
   if(!has(q.key)&&r<d){next=i;d=r}
  }
  track(next)
 }
 function command(key){
  if(!p)return false;
  mode=controls?.()??mode;
  if(key==='KeyM'||key==='Escape'){
   if(paused)paused=false;else showMap();return true
  }
  if(paused){
   if(key==='KeyR'){finish();return true}
   if(key==='ArrowUp'||key==='ArrowDown'){row=(row+(key==='ArrowUp'?5:1))%6;showMap()}
   if(key==='Enter'||key==='KeyE')track(row);
   if(key==='KeyG'){
    moveTo(p.sites[row],row===0?PI:0);pin=hint=-1;target=null;paused=false;announce=0
   }
   return true
  }
  if(key==='KeyF'){sniff();return true}
  if(key==='KeyT'){
   if(choir())answer();
   else{flash=1;lit=-1}
   return true
  }
  if(key!=='KeyE')return false;
  const i=interact();
  if(i===0){if(p.mine)mount(roots,true);else finish()}
  else if(i===5){if(mineDoor())mount(planCave(1,true));else finish(p.destination)}
  else if(i===6)playBell(nearestBell());
  else if(i>0){learn(p.sites[i].key);audio('bell'+i,.25,false)}
  else sniff();
  return true
 }
 function walk(dt,{h=0,v=0,yaw=0,run=false,lift=0}={}){
  if(!p||paused)return 0;
  time+=dt;announce-=dt;flash=max(0,flash-dt);if(flash===0)lit=-1;
  if(unlocked())opening=min(1,opening+.74*dt);
  const rate=(run?6.75:3.37)/max(1,hypot(h,v)),f=1-exp(-11*dt);
  vx+=((h*cos(yaw)+v*sin(yaw))*rate-vx)*f;vz+=((v*cos(yaw)-h*sin(yaw))*rate-vz)*f;
  const pos=actor.position,z=clamp(pos.z+vz*dt,1.92-p.depth,21),c=p.center(z),r=p.width(z)-1.42;
  const x=clamp(pos.x+vx*dt,c-r,c+r),speed=dt>0?hypot(x-pos.x,z-pos.z)/dt:0;
  if(speed>.025){
   const angle=atan2(pos.x-x,pos.z-z)-heading;
   heading+=atan2(sin(angle),cos(angle))*f;actor.rotation.y=heading
  }
  pos.set(x,p.floor(x,z)+lift,z);
  if(target&&dist(pos,target)<2.1){target=null;pin=-1}
  for(let i=1;i<=4;i++){
   const q=p.sites[i];if(dist(pos,q)<=3&&!has(q.key)){learn(q.key);audio('bell'+i,.21,false)}
  }
  if(!choir())echoStep=-1;
  if(echoStep>=0&&(echoDelay-=dt)<=0){
   const song=melody.length?melody:p.motif;
   if(echoStep>=song.length)echoStep=-1;
   else{ring(song[echoStep++]);echoDelay+=.58}
  }
  return speed
 }
 function draw(yaw,pitch,distance,rest=false){
  if(!p)return;
  const scale=actor.scale.x,zoom=distance*(.43+.57*scale)*(rest?.72:1);
  aim.copy(actor.position);aim.y+=(rest?.88:1.23)*(.3+.7*scale);
  safe.copy(aim);
  for(let i=1;i<=36;i++){
   const d=i*zoom/36,z=aim.z+cos(yaw)*cos(pitch)*d,x=aim.x+sin(yaw)*cos(pitch)*d,y=aim.y+sin(pitch)*d;
   // The daylight planes are inside the end caps. Stay in front of both
   // arches even at full zoom or while the resting camera circles the fox.
   if(z>21.13||z<1.96-p.depth)break;
   const ground=p.floor(x,z);
   if(y<ground+.22)break;
   const radius=abs(x-p.center(z))/p.width(z),top=ground+(p.roof(z)-ground)*Math.sqrt(max(0,1-radius*radius));
   if(radius>.9||y>top-.44||view.obstructed(x,y,z))break;
   safe.set(x,y,z)
  }
  if(safe.distanceToSquared(aim)<.5){
   safe.copy(aim);safe.y+=.74;aim.x-=.7*sin(yaw);aim.z-=.7*cos(yaw)
  }
  cam.position.copy(safe);cam.lookAt(aim);
  view.update({actor,time,flash,lit,hint,opening:ease(0,1,opening),target,has});
  canvas.render(view.scene,cam);
  if(!ui)return;
  const action=interact(),bell=nearestBell(),inChoir=choir();
  let title=tr(names[p.style]),description='',reply='',key='KeyM';
  if(action===0||action===5){description=prompt('E','X',label(action));key='KeyE'}
  else if(inChoir){
   title=tr(unlocked()?melody.length?'Jouw melodie':'De berg zingt terug':'Speel de reeks op de drie klankstenen');
   if(bell!==-1){description=prompt('E','X','Klanksteen')+' '+(bell+1);key='KeyE'}
   else if(unlocked()&&announce>0)description=tr('Blijf spelen of loop door de boog.');
   else if(unlocked()||echoStep>=0){description=prompt('T','B','Laat terugklinken');key='KeyT'}
   else{description=prompt('F','RB','Hint');reply=prompt('T','B','Laat terugklinken');key='KeyF'}
  }
  else if(target){description=label(pin)+' · '+Math.ceil(dist(actor.position,target))+' m'}
  else if(action>0){description=label(action);key='KeyE'}
  else if(announce>0)description=tr('Volg de lichtjes of open de kaart.');
  ui.draw({heading:title,description,key,reply,melody:melody.length?melody:p.motif,highlight:unlocked()?echoStep-1:played,
    p,choir:inChoir,cam,T,rest,paused,lit,hint})
 }
 return {enter,walk,draw,command,close,get scene(){return view?.scene},get active(){return !!p},
  get canInteract(){return !!p&&!paused&&interact()>=0},get paused(){return !!paused},
  get plan(){return p},get progress(){return {played,melody:[...melody],hint,target}}}
}
