// Distinct visitors for each island. The local -Z poses use the
// same proportions and species markings as Hares.cs, Encounters.cs and the
// bird studies. Reuse a single instanced mesh for each set of identical bones.
const hints={deer:'Begroet het ree',hare:'Roep de haas',moth:'Lok de vlinder',gull:'Roep de meeuw',robin:'Roep het roodborstje'};
const {abs,min,max,sin,cos,hypot,atan2,exp,PI}=Math;
const ease=(t,a,b)=>{const u=max(0,min(1,(t-a)/(b-a)));return u*u*(3-2*u)};
const blend=(a,b,t)=>a+(b-a)*t;
// Match the native Catmull-Rom sections, including painted fawn spots.
function hide(T,spec,palette,id){
 const {sections,rings,sides,upright}=spec;
 const raw=hex=>new T.Color().setHex(parseInt(hex,16),T.LinearSRGBColorSpace);
 const coat=raw(palette.coat[id]),white=raw(palette.white),inner=raw(palette.inner);
 const warm=coat.clone().lerp(new T.Color(1,1,1),.19),dark=coat.clone().multiplyScalar(.68);
 const tint=new T.Color(),count=(rings+1)*sides;
 const positions=new Float32Array(count*3),colors=new Float32Array(count*3),indices=new Uint16Array(rings*sides*6);
 function dye(y,z){
  const field=spec.dye;
  if(field==='flank'){
   tint.copy(warm).lerp(coat,ease(y,-.16,.18)).lerp(dark,.52*ease(y,.214,.28))
    .lerp(white,max(ease(y,-.154,-.245),ease(z,.51,.636)));
   if(y>.016&&y<.242&&z>-.43&&z<.51)for(let row=0;row<2;row++)for(let n=0;n<6;n++){
    const x0=-.361+.143*n+.062*row,h=.081+.081*row+.028*sin(n*1.27+row),r=.026+.005*sin(n*2.7+row);
    const spot=((z-x0)/(r*1.44))**2+((y-h)/r)**2;
    if(spot<1.6)return tint.lerp(white,ease(spot,1.6,.37)*(id===2?.39:.82));
   }
  }else if(field==='neck')tint.copy(coat).lerp(warm,.45).lerp(white,ease(y,-.093,-.15)*.88);
  else if(field==='face'){
   const cheek=((z+.22)/.079)**2+((y+.03)/.033)**2,brow=((z+.111)/.077)**2+((y-.094)/.024)**2;
   tint.copy(warm).lerp(coat,ease(y,-.06,.15)).lerp(white,.84*ease(y,-.066,-.13))
    .lerp(dark,.46*ease(cheek,1.38,.04)).lerp(white,.61*ease(brow,1.55,.39));
  }else if(field==='ear')tint.copy(dark).lerp(white,ease(y,.004,.014)).lerp(inner,ease(y,.015,.03));
  else if(field==='thigh')tint.copy(coat).lerp(warm,ease(z,0,1));
  else if(field==='shin')tint.copy(warm).lerp(coat,ease(z,.21,.97));
  else tint.copy(coat).lerp(dark,ease(z,.04,1));
  return tint;
 }
 const at=i=>sections[max(0,min(i,sections.length-1))];
 for(let i=0;i<=rings;i++){
  const u=i*(sections.length-1)/rings,k=Math.floor(u),t=u-k;
  const [z,h,rx,ry]=at(k).map((b,j)=>{
   const a=at(k-1)[j],c=at(k+1)[j],d=at(k+2)[j];
   return b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a)));
  });
  for(let j=0;j<sides;j++){
   const angle=j*2*PI/sides,x=cos(angle)*max(.0001,rx),y=h+sin(angle)*max(.0001,ry),n=i*sides+j;
   positions[n*3]=x;positions[n*3+1]=upright?z:y;positions[n*3+2]=upright?-y:z;
   dye(y,z).convertSRGBToLinear().toArray(colors,n*3);
   if(i===rings)continue;
   const next=i*sides+(j+1)%sides;
   indices.set([n,next,n+sides,next,next+sides,n+sides],n*6);
  }
 }
 const geo=new T.BufferGeometry();
 geo.setAttribute('position',new T.BufferAttribute(positions,3));geo.setAttribute('color',new T.BufferAttribute(colors,3));
 geo.setIndex(new T.BufferAttribute(indices,1));geo.computeVertexNormals();
 return geo;
}

function model(T,kind,worldId,models,floor,software){
 const mesh=new T.Group(),skeleton=new T.Object3D(),parts=[],temp=new T.Object3D(),skin=[];
 function joint(parent,x=0,y=0,z=0){
  const node=new T.Object3D();node.position.set(x,y,z);node.rotation.order='YXZ';parent.add(node);return node;
 }
 function add(bone,color,x,y,z,w,h,d,pitch=0,yaw=0,roll=0){
  temp.position.set(x,y,z);temp.scale.set(w,h,d);temp.rotation.set(pitch,yaw,roll,'YXZ');temp.updateMatrix();
  parts.push({bone,color:new T.Color(color),local:temp.matrix.clone()});
 }
 function batch(geometry,material,count){
  const group=new T.InstancedMesh(geometry,material,count);
  group.castShadow=group.receiveShadow=true;group.instanceMatrix.setUsage(T.DynamicDrawUsage);
  group.boundingSphere=new T.Sphere(new T.Vector3(0,deer?1:0,0),deer?1.87:1.26);
  mesh.add(group);return group;
 }
 const hare=kind==='hare',deer=kind==='deer';
 const body=joint(skeleton),neck=joint(body,0,.068,-.396),face=joint(deer?neck:body),tail=joint(body);
 const ears=[],eyes=[],wings=[],bones=[body,face,tail];
 if(hare){
  tail.position.set(0,.044,.288);bones[3]=joint(face,0,-.029,-.209);
  for(let i=0;i<2;i++){
   const s=i?1:-1;
   eyes[i]=bones[4+i]=joint(face,s*.118,.032,-.094);
   ears[i]=bones[6+i]=joint(face,s*.067,.09,.016);
   bones[8+i]=joint(skeleton,s*.077,.201,-.155);
   bones[10+i]=joint(body,s*.098,.002,.151);
   bones[12+i]=joint(skeleton,s*.109,.047,.221);
  }
 }else if(deer){
  face.position.z=-.66;tail.position.set(0,.134,.585);
  bones[1]=neck;bones[2]=face;bones[3]=tail;bones[6]=joint(face);
  for(let i=0;i<2;i++){
   const s=i?1:-1;
   const eye=eyes[i]=joint(face,s*.144,.035,-.135);eye.rotation.set(0,s*.49,-s*.081);
   for(const [color,x,...data] of models.roe.eyes)add(eye,'#'+color,s*x,...data);
   ears[i]=bones[4+i]=joint(face,s*.096,.131,.01);
  }
  for(let i=7;i<23;i++)bones[i]=joint(skeleton);
  const material=new T.MeshLambertMaterial({vertexColors:true});
  for(const spec of models.roe.lofts){
   const group=batch(hide(T,spec,models.roe.palette,worldId),material,spec.joints.length);
   skin.push({group,joints:spec.joints});
  }
 }else{
  add(body,0x8394a5,0,.025,.02,.165,.141,.327);
  add(body,0xf5f4ed,0,-.026,-.032,.164,.133,.296);
  add(face,0xfffcf4,0,0,0,.112,.116,.143);
  add(face,0xffbb39,0,-.014,-.169,.043,.039,.106);
  add(face,0xb44d39,0,-.036,-.236,.024,.021,.022);
  for(let i=-2;i<=2;i++)add(tail,0xe9ebee,.052*i,0,.089,.059,.022,.19*i);
  tail.position.set(0,.016,.208);
  for(const s of [-1,1]){
   const eye=joint(face,s*.088,.02,-.061);eyes.push(eye);
   add(eye,0x291e23,0,0,0,.019,.019,.024);
   add(eye,0xffdc83,s*.007,0,-.007,.014,.016,.019);
   add(eye,0x291e23,s*.012,0,-.01,.01,.01,.014);
   add(eye,0xfffce9,s*.021,.006,-.019,.004,.004,.004);
   const wing=joint(body,s*.12,.028,-.052);wings.push(wing);
   add(wing,0xa0adbc,s*.23,0,.012,.305,.054,.165,0,-s*.12);
   for(let j=0;j<7;j++){
    const tip=.622-.024*j,z=.018+j*.046;
    add(wing,j<4?0x29354a:0x718298,s*tip,0,z,.238,.024,.046,0,-s*(.08+.068*j));
    if(j<4)add(wing,0xf4f3ef,s*(tip+.17),.014,z+.036,.049,.015,.029);
   }
  }
 }
 if(deer||hare){
  const data=hare?models.hare:models.roe;
  for(const [n,color,...shape] of data.parts){
   const value=data.palette[color]??color;
   add(bones[n],'#'+(Array.isArray(value)?value[worldId]:value),...shape);
  }
 }
 const markings=batch(new T.SphereGeometry(1,software?7:12,software?5:8),new T.MeshLambertMaterial(),parts.length);
 parts.forEach((v,i)=>markings.setColorAt(i,v.color));
 function localFloor(x,z){
  const c=cos(mesh.rotation.y),s=sin(mesh.rotation.y),p=mesh.position;
  return floor(p.x+c*x+s*z,p.z+c*z-s*x)-p.y;
 }
 function bone(i,x,y,z,Y,Z){
  const node=bones[i];
  node.position.set(x,y,z);node.rotation.x=atan2(Z-z,Y-y);node.scale.y=hypot(Y-y,Z-z);
 }
 function poseDeer(t,attention,cover,pace,phase,nod){
  const grade=max(-.38,min(.38,atan2(localFloor(0,-.45)-localFloor(0,.45),.9)));
  body.position.y=.997+.012*sin(2.56*t)+.024*pace*sin(phase*2)-.049*nod-.066*cover;
  body.rotation.x=grade-.14*nod;
  const pitch=.054*sin(2*t)-.085-.92*nod+.12*attention;
  const lift=body.position.y+.068*cos(body.rotation.x)+.396*sin(body.rotation.x);
  const target=localFloor(0,-1)+.081+.014*sin(11*t)-.364*sin(pitch)+.074*cos(pitch);
  const reach=Math.asin(max(-.97,min(.97,(target-lift)/.66)));
  const tilt=blend(.978+.05*sin(2.33*t)+.21*attention,reach,nod)-.23*cover;
  neck.rotation.x=tilt-body.rotation.x;
  face.rotation.set(pitch-tilt,.2*sin(t*1.4),.088*attention*sin(t*2.4));
  bones[6].rotation.x=-nod*(.036+.042*sin(14*t));
  tail.rotation.set(.83-pace,.31*sin(t*5),0);
  for(let i=0;i<4;i++){
   const front=i<2,side=i%2?1:-1,first=7+i*4;
   const cycle=(phase/(2*PI)+(front?0:.73)+(i%2)*.5)%1,a=ease(cycle,.63,1);
   const stride=pace*(cycle<.63?cycle-.315:.315-.63*a),up=.145*pace*sin(a*PI);
   const x=.144*side,z0=front?-.376:.367,fz=z0+stride+(front?-.071-.11*nod:.052);
   const fy=localFloor(x,fz)+up;
   const y=body.position.y-.013*cos(body.rotation.x)-z0*sin(body.rotation.x),z=z0*cos(body.rotation.x)-.013*sin(body.rotation.x);
   const dy=fy+.095-y,dz=fz+.012-z,fold=max(0,1-hypot(dy,dz))+.54*up;
   const ky=y+dy*.42,kz=z+dz*.42+(front?.031+fold*.19:-.073-fold*.36);
   const hy=y+dy*.7,hz=z+dz*.7+(front?-.026-fold*.19:.082+fold*.53);
   bone(first,x,y,z,ky,kz);bone(first+1,x,ky,kz,hy,hz);bone(first+2,x,hy,hz,fy+.095,fz+.012);
   bones[first+3].position.set(x,fy,fz);bones[first+3].rotation.x=grade-up*1.7;
  }
 }
 function animate(t,attention,cover,pace,phase,wingbeat,bank){
  const nod=(1-attention)*max(0,sin(t*.94))**4,blink=1-.94*max(0,sin(t*1.74))**110;
  for(const eye of eyes)eye.scale.y=blink;
  if(hare){
   const hop=pace*max(0,sin(phase));
   body.position.y=.214+.006*sin(4*t)-.041*cover;
   body.rotation.x=.125*attention-.135*nod+.17*hop*cos(phase);
   face.position.set(0,.127+.037*attention-.092*nod,-.232);
   face.rotation.set(-.93*nod+.053*sin(t*3),.15*sin(t*2),.114*sin(t*2)*attention);
   tail.rotation.set(-.29-.74*hop,.25*sin(t*4),0);
   bones[3].position.y=-.029+.005*sin(t*23);
   for(let i=0;i<2;i++){
    bones[8+i].rotation.x=hop*(phase/PI*1.94-.38);bones[10+i].rotation.x=-.51*hop;
    bones[12+i].rotation.x=-hop*(2.27-1.71*phase/PI);bones[12+i].position.z=.221+.103*hop;
    bones[12+i].position.y=.047+.041*hop;
   }
  }else if(deer)poseDeer(t,attention,cover,pace,phase,nod);
  else{
   body.rotation.set(-.057+.04*wingbeat,0,bank);
   face.position.set(0,.084,-.293);
   face.rotation.x=.036*sin(4*t)+.21*attention;
   tail.rotation.x=-.14+.093*wingbeat;
   for(let i=0;i<2;i++)wings[i].rotation.z=(i?1:-1)*(.13+.72*wingbeat);
  }
  for(let i=0;i<ears.length;i++){
   const side=i?1:-1,flick=max(0,sin(t*3.1+i*2.6))**20;
   if(hare)ears[i].rotation.set(.39-.3*attention+.39*flick+.54*cover,side*.41,-side*(.22+.34*flick+.083*sin(t*3)));
   else ears[i].rotation.set(.18+.21*cover,side*.37,-side*(.83+.31*flick-.56*attention));
  }
  skeleton.updateMatrixWorld(true);
  for(const {group,joints} of skin){
   for(let i=0;i<joints.length;i++)group.setMatrixAt(i,bones[joints[i]].matrixWorld);
   group.instanceMatrix.needsUpdate=true;
  }
  for(let i=0;i<parts.length;i++){
   const part=parts[i];markings.setMatrixAt(i,temp.matrix.multiplyMatrices(part.bone.matrixWorld,part.local));
  }
  markings.instanceMatrix.needsUpdate=true;
 }
 return {mesh,animate};
}

export function residents({models,T,scene,saved,world,floor,learn,visitorModels,robinTarget,software=false}){
 let visitor,near,foxX=0,foxZ=13;
 const free=(x,z,r,obstacles)=>floor(x,z)>.23&&obstacles.every(([a,b,q])=>(x-a)**2+(z-b)**2>(q+r)**2);
 const animals=world.residents.map(([kind,x,z])=>{
  const winged=kind==='moth'||kind==='robin'||kind==='gull';
  let mesh,animate;
  if(kind==='moth'||kind==='robin'){
   visitor??=visitorModels(T);
   mesh=kind==='moth'?visitor.moth:visitor.bird;
   mesh.scale.setScalar(kind==='moth'?1.31:1.16);
  }else ({mesh,animate}=model(T,kind,saved.id,models,floor,software));
  mesh.name='resident-'+kind;mesh.visible=false;
  mesh.position.set(x,floor(x,z),z);mesh.rotation.y=atan2(x,z-13);scene.add(mesh);
  const obstacles=world.obstacles.filter(([a,b])=>hypot(a-x,b-z)<15);
  let coverX=x,coverZ=z,closest=8;
  for(const [a,,b] of world.trees??[]){
   const d=hypot(a-x,b-z);
   if(d<1.6||d>=closest)continue;
   const u=a+(x-a)*1.46/d,v=b+(z-b)*1.46/d;
   if(free(u,v,.76,obstacles)){coverX=u;coverZ=v;closest=d}
  }
  return {x,z,kind,mesh,animate,winged,obstacles,side:1,visits:0,time:0,duration:0,cover:0,
   fromX:x,fromZ:z,toX:x,toZ:z,coverX,coverZ,sheltered:false,bearing:mesh.rotation.y,wait:0,phase:0,age:0};
 });
 // Test the whole line of travel, so a response cannot cross a trunk or pond.
 function goal(a,x,z){
  const p=a.mesh.position;
  a.fromX=p.x;a.fromZ=p.z;
  const d=min(hypot(x-p.x,z-p.z),a.kind==='robin'?7:3.75),angle=atan2(z-p.z,x-p.x);
  for(const turn of [0,.49,-.49,.98,-.98,1.47,-1.47])for(const reach of [1,.62,.34]){
   const dx=d*reach*cos(angle+turn),dz=d*reach*sin(angle+turn);
   let clear=true;
   for(let i=1;i<=12;i++){
    const u=p.x+dx*i/12,v=p.z+dz*i/12;
    if(hypot(u-a.x,v-a.z)>8||!free(u,v,a.kind==='deer'?.68:.39,a.obstacles)){clear=false;break}
   }
   if(clear){a.toX=p.x+dx;a.toZ=p.z+dz;return}
  }
  a.toX=p.x;a.toZ=p.z;
 }
 function call(){
  if(!near)return false;
  const a=near,p=a.mesh.position;
  near=null;
  a.visits++;a.side=-a.side;a.time=0;
  a.duration=a.kind==='deer'?5.4:a.kind==='hare'?3.74:a.kind==='moth'?7.34:6.25;
  const dx=foxX-p.x,dz=foxZ-p.z,d=max(.01,hypot(dx,dz)),distance=max(0,d-(a.kind==='deer'?1.86:1.54));
  const arc=(.71+.28*(a.visits%3))*a.side;
  if(a.kind==='robin'){
   const target=a.visits>1?robinTarget?.():null;
   goal(a,target?.x??foxX+arc,target?.z??foxZ-1.6);
  }else if(!a.winged){
   goal(a,p.x+(dx*distance+arc*dz)/d,p.z+(dz*distance-arc*dx)/d);
  }
  if(a.kind!=='gull')learn(a.kind);
  learn('meet_'+a.kind);
  return true;
 }
 function step(dt,x,z,weather,rest,age){
  const speed=hypot(x-foxX,z-foxZ)/max(.001,dt);
  foxX=x;foxZ=z;near=null;
  const rain=ease(max(weather.rain,weather.snow),.23,.73);
  let best=8.5;
  for(const a of animals){
   const {mesh,kind,winged}=a,p=mesh.position;
   const dist=hypot(x-p.x,z-p.z),homeDist=hypot(a.x-x,a.z-z);
   mesh.visible=homeDist<42&&!rest.underground;
   if(!mesh.visible){
    a.duration=a.time=0;a.sheltered=false;
    a.fromX=a.toX=a.x;a.fromZ=a.toZ=a.z;
    if(p.x!==a.x||p.z!==a.z)p.set(a.x,floor(a.x,a.z),a.z);
    continue;
   }
   a.age+=dt;
   if(homeDist>15&&a.age<.067)continue;
   const delta=a.age;a.age=0;
   a.time+=delta;a.wait-=delta;
   a.cover+=(rain-a.cover)*(1-exp(-delta*(rain>a.cover?1.55:.57)));
   if((rest.active||a.cover>.42)&&a.duration>a.time+1.6)a.duration=a.time+1.6;
   const invited=a.time<a.duration;
   if(!invited&&!rest.active&&a.cover<.36&&rain<.5&&dist<best){best=dist;near=a}
   const callEase=invited?ease(a.time,0,.49)*ease(a.duration-a.time,0,1.42):0;
   const attention=max(callEase,ease(dist,7,2.4)*(rest.active?.23:.87))*(1-a.cover);
   const prevX=p.x,prevZ=p.z,t=age+a.x*.41;
   let fh=0,bank=0,pace=0;
   if(winged){
    const gull=kind==='gull',moth=kind==='moth';
    const u=t*(gull?.67:moth?1.57:1.23),radius=(gull?2.16:moth?.74:.53)*(1-a.cover);
    let destX=blend(a.x,a.coverX,a.cover)+radius*cos(u),destZ=blend(a.z,a.coverZ,a.cover)+radius*.67*sin(u*1.49);
    const blendIn=ease(a.time,0,2.25)*ease(a.duration-a.time,0,1.72);
    if(invited){
     if(kind==='robin'){
      const progress=ease(a.time,.42,3.8)*ease(a.duration-a.time,0,1.87);
      destX=blend(destX,a.toX+.56*sin(t*2.4),progress);
      destZ=blend(destZ,a.toZ+.43*cos(t*2.4),progress);
     }else{
      const orbit=a.side*(a.time*(gull?1.39:2.34)+a.visits*.86),r=(gull?2.42:1.31)+.27*sin(a.time*3);
      destX=blend(destX,x+r*cos(orbit),blendIn);destZ=blend(destZ,z+r*sin(orbit),blendIn);
     }
    }
    const rate=1-exp(-delta*(gull?6:9));
    p.x=blend(p.x,destX,rate);p.z=blend(p.z,destZ,rate);
    const hover=gull?2.23+.46*sin(u):moth?.88+.29*sin(t*3.1):1.21+.21*sin(t*3.5);
    fh=blend(hover,gull?1.66:moth?1.22+.29*sin(t*4.3):1.63+.29*sin(t*2.49),callEase);
    fh=blend(fh,gull?1.28:.15,a.cover);
    if((!moth||invited)&&hypot(x-p.x,z-p.z)<1.17)fh=max(fh,2.19);
    bank=.27*sin(u*1.61)+a.side*callEase*.28;
    if(!gull)visitor.animate(!moth,t,a.cover,bank,0,a.side);
   }else{
    const hare=kind==='hare';
    const shy=dist<1.27||speed>4.5&&dist<2.86&&!rest.active;
    if(!a.sheltered&&a.cover>.52){
     a.duration=a.time=0;a.sheltered=true;a.wait=1.86;
     goal(a,a.coverX,a.coverZ);
    }else if(shy&&a.wait<=0){
     a.duration=0;a.time=0;a.wait=2.1;
     goal(a,p.x+2.6*(p.x-x)/max(.008,dist),p.z+2.6*(p.z-z)/max(.008,dist));
    }else if(!invited&&a.cover<.22&&a.time>a.duration+1.12&&a.wait<=0&&hypot(p.x-a.x,p.z-a.z)>.32&&homeDist>2.6){
     a.time=a.duration=0;a.wait=2.22;goal(a,a.x,a.z);
    }
    if(a.cover<.22)a.sheltered=false;
    const start=invited?(hare?.58:.31):0;
    const duration=hare?1.41:invited?2.48:1.85;
    const u=max(0,min(1,(a.time-start)/duration));
    const travel=hare?(Math.floor(u*3)+ease(u*3%1,.08,.91))/3:ease(u,0,1);
    p.x=blend(a.fromX,a.toX,travel);p.z=blend(a.fromZ,a.toZ,travel);
    const stride=hypot(p.x-prevX,p.z-prevZ);
    if(hare){
     a.phase=(u*3%1)*PI;
     pace=min(1,hypot(a.toX-a.fromX,a.toZ-a.fromZ));
     fh=.34*pace*max(0,sin(a.phase));
    }else{
     a.phase+=stride*5.36;pace=min(1,stride/max(.001,delta));
    }
   }
   p.y=floor(p.x,p.z)+fh;
   const dx=p.x-prevX,dz=p.z-prevZ;
   if(hypot(dx,dz)>.0005)a.bearing=atan2(-dx,-dz);
   else if(attention>.14)a.bearing=atan2(p.x-x,p.z-z);
   const turn=a.bearing-mesh.rotation.y;
   mesh.rotation.y+=atan2(sin(turn),cos(turn))*(1-exp(-delta*(winged?16:9)));
   a.animate?.(t,attention,a.cover,pace,a.phase,sin(t*7.7)*(.46+.44*callEase),bank);
  }
 }
 return {step,call,get hint(){return near?hints[near.kind]:''},get guides(){return near?.kind==='robin'&&near.visits>0}};
}
