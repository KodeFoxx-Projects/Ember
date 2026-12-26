// Small, articulated versions of Songbird.cs and Pollinators.cs. Like the
// fox, each animal faces local -Z. All contact points are in head space.
const {PI,sin,cos,atan2,abs,min,max}=Math;
function ease(x,a,b){
 const t=max(0,min(1,(x-a)/(b-a)));
 return t*t*(3-2*t);
}
const turn=(a,b)=>atan2(sin(b-a),cos(b-a));
// Local support heights sampled from the indexed skull and nose meshes.
const perches={
 red:[.249,.023,-.478],fire:[.298,.027,-.521],arctic:[.309,.023,-.398],
 fennec:[.292,.019,-.446],gray:[.260,.020,-.491]
};

export {models as visitorModels};
function models(T){
 const sphere=new T.SphereGeometry(1,14,9),coat=new T.MeshLambertMaterial();
 const joint=new T.Object3D(),color=new T.Color();
 // One instance batch per joint. No geometry changes during flight.
 function part(parent,rows){
  const mesh=new T.InstancedMesh(sphere,coat,rows.length);
  rows.forEach(([tint,x,y,z,w,h,d,pitch=0,yaw=0,roll=0],i)=>{
   joint.position.set(x,y,z);joint.scale.set(w,h,d);joint.rotation.set(pitch,yaw,roll);
   joint.updateMatrix();mesh.setMatrixAt(i,joint.matrix);mesh.setColorAt(i,color.setHex(tint));
  });
  mesh.castShadow=true;parent.add(mesh);return mesh;
 }
 const bird=new T.Group(),moth=new T.Group();
 const mantle=0x806048,bib=0xdf5724,ink=0x282133;
 const legs=[],cheeks=[
  [mantle,0,.004,.007,.11,.109,.113],
  [0x888178,0,-.018,-.024,.107,.101,.096],
  [bib,0,-.013,-.052,.099,.102,.085],
  [0x392727,0,-.006,-.153,.024,.013,.045,-.06],
  [0x392727,0,-.009,-.185,.011,.007,.025,-.09]
 ];
 const silk=[[ink,0,0,.026,.009,.009,.053],[ink,0,0,-.013,.014,.014,.032],[ink,0,.002,-.044,.015,.014,.014]];
 const chest=part(bird,[
  [mantle,0,.012,.026,.119,.122,.181,.15],[0xffe6c3,0,-.024,-.009,.117,.116,.162,.06],
  [bib,0,.036,-.074,.112,.111,.116,.24]
 ]);
 const tail=part(chest,[[0x53382d,-.018,0,.067,.029,.012,.099,0,-.12],[0x674433,.018,0,.067,.029,.012,.099,0,.12]]);
 tail.position.set(0,.026,.15);
 const wings=[],petals=[];
 for(const side of [-1,1]){
  cheeks.push([0xd7b68d,.086*side,.006,-.077,.014,.029,.03],
   [0x1b1115,.093*side,.006,-.08,.015,.026,.026],[0xfffef2,.103*side,.015,-.09,.006,.006,.006]);
  legs.push([0x603e2a,side*.048,.054,.009,.008,.056,.008,.19],
   [0x4c3021,side*.048,.007,-.014,.011,.007,.035]);
  const feathers=[[mantle,side*.094,0,.017,.14,.042,.093],[0xab8054,side*.118,.022,.035,.111,.024,.069]];
  for(let j=0;j<5;j++)feathers.push([j%2?0x76513a:0x503832,side*(.289-j*.018),-.004*j,.028*j-.019,
   .131-j*.013,.014,.029,0,-side*(.09+.078*j)]);
  const wing=part(chest,feathers);
  wing.position.set(.085*side,.04,-.023);wings.push(wing);
  silk.push([0xfbc573,side*.045,.048,-.104,.004,.004,.004],[ink,side*.026,.028,-.074,.002,.002,.043,.6,-side*.61]);
  for(let j=0;j<3;j++)silk.push([ink,side*.011,-.011,.007-j*.014,.002,.014,.002,.33,0,side*.54]);
 }
 const face=part(chest,cheeks),beak=part(face,[[0x834328,0,0,-.039,.021,.009,.047]]);
 beak.position.set(0,-.019,-.119);
 part(bird,legs);
 const insect=part(moth,silk);insect.position.y=.024;
 // Scalloped outer border, dark radial veins and two rows of light spots.
 const points=[],colors=[];
 function triangle(a,b,c,tint){
  points.push(...a,...b,...c);color.setHex(tint);
  for(let i=0;i<3;i++)colors.push(color.r,color.g,color.b);
 }
 function lobe(y,z,outline){
  const root=[0,y,z];
  for(let i=1;i<outline.length;i++){
   const [ax,az]=outline[i-1],[bx,bz]=outline[i],x=(ax+bx)/2,h=(az+bz)/2;
   const a=[ax,y,az],b=[bx,y,bz],rim=[x*1.04,y,h*1.04];
   const near=[.84*ax+.024*(bx-ax),y,z+.84*(az-z)+.024*(bz-az)];
   const far=[.84*bx+.024*(ax-bx),y,z+.84*(bz-z)+.024*(az-bz)];
   triangle(a,rim,near,ink);triangle(near,rim,far,ink);triangle(far,rim,b,ink);
   triangle(root,a,near,ink);triangle(root,far,b,ink);
   const lo=[.38*ax,y,z+.38*(az-z)],hi=[.38*bx,y,z+.38*(bz-z)];
   triangle(root,lo,hi,0x3461bb);triangle(lo,near,far,i%2?0x55deef:0x84ebff);triangle(lo,far,hi,0x379edf);
   if(i>1&&i<outline.length-1)for(const side of [-1,1]){
    const px=x*.928,py=y+.0004*side,pz=z+(h-z)*.928;
    for(let n=0;n<8;n++){
     const dot=t=>[px+.004*cos(t*PI/4),py,pz+.004*sin(t*PI/4)];
     triangle([px,py,pz],dot(n),dot(n+1),i%3?0xfff8d9:0xffcb65);
    }
   }
  }
 }
 lobe(.001,-.024,[[.025,-.055],[.074,-.094],[.121,-.124],[.159,-.139],[.181,-.126],[.188,-.091],[.169,-.048],[.148,-.012],[.122,.012],[.066,.021],[.011,.018]]);
 lobe(0,.001,[[.102,-.009],[.139,.023],[.134,.055],[.101,.088],[.076,.092],[.053,.108],[.018,.081],[.004,.041]]);
 const geometry=new T.BufferGeometry();
 geometry.setAttribute('position',new T.Float32BufferAttribute(points,3));
 geometry.setAttribute('color',new T.Float32BufferAttribute(colors,3));
 const membrane=new T.MeshBasicMaterial({side:T.DoubleSide,vertexColors:true});
 for(const side of [-1,1]){
  const wing=new T.Mesh(geometry,membrane);
  wing.scale.x=side;wing.position.y=.025;moth.add(wing);petals.push(wing);
 }
 function animate(robin,t,fold,bank,press,side){
  const air=1-fold;
  if(robin){
   const beat=sin(t*29+.63*sin(t*3)),peek=sin(t*2.9)>.1?ease(sin(t*2.9),.1,.75):0;
   chest.position.y=.185+.006*sin(6*t)-.026*press-.016*beat*air;
   chest.rotation.set(-.22*air-.12*press,0,bank*air);
   face.position.set(0,.118,-.105);
   const chirp=fold*max(0,sin(t*3.79))**8;
   face.rotation.set(.046*sin(t*4.79)+.23*chirp,.46*side*(peek-.41)*fold,.13*fold*sin(t*2.33));
   beak.rotation.x=-chirp*(.29+.28*sin(t*46));
   tail.rotation.x=-.19-.32*fold-.17*max(0,sin(t*4.8))**12;
   for(let i=0;i<2;i++){
    const s=i?1:-1;
    wings[i].rotation.set(.23*fold,-s*1.41*fold,s*((.44+.91*beat)*air-.08*fold),'YZX');
    wings[i].scale.x=1-.37*fold;
   }
  }else{
   const beat=.55+.79*sin(t*38+.77*sin(7*t)),open=.74+.48*sin(t*4.3);
   petals[0].rotation.z=-(beat*air+open*fold);petals[1].rotation.z=beat*air+open*fold;
   insect.rotation.x=.084*fold*sin(t*5.3);
  }
 }
 return {bird,moth,animate};
}

export function restVisitors(T,random=Math.random){
 const target=new T.Vector3(),offset=new T.Vector3(),previous=new T.Vector3(),depart=new T.Vector3();
 let rig,guest,opening=random()<.5,robin,side,clock,arrival,leave,delay,arc,phase,active=false;
 let head,perch,root,guide,exiting=0,heading,first=true,style=Math.floor(random()*4);
 let startYaw,landYaw,exitYaw,exitScale,exitFold;
 const state={look:0,nod:0,tilt:0,eyes:0};
 function bind(actor,face,fox){
  guest?.removeFromParent();guest=null;root=actor;head=face;perch=perches[fox];active=false;exiting=0;
  state.look=state.nod=state.tilt=state.eyes=0;
 }
 function begin(initial){
  if(initial){opening=!opening;robin=opening;style=(style+1+Math.floor(random()*3))%4}
  else robin=!robin;
  side=random()<.5?-1:1;
  delay=initial?.91+random()*.46:2.6+random()*3;
  arrival=delay+2.56+random()*.81;leave=arrival+4.85+random()*2;
  arc=.42+random()*.68;phase=random()*PI*2;clock=0;first=true;
  startYaw=atan2(side*2.8-(robin?0:.22*PI*sin(phase)),3.8);
  landYaw=exitYaw=null;
 }
 function prepare(dt,rest){
  const now=Boolean(rest?.active&&!rest.underground);
  if(rest){rest.visitor='';rest.perched=false}
  if(now&&!active){guest?.removeFromParent();guest=null;begin(true);exiting=0}
  if(!now&&active&&guest){
   // Keep the departure in world space if the player immediately turns or runs.
   root.localToWorld(depart.copy(guest.position));heading=guest.rotation.y+root.rotation.y;
   exitScale=guest.scale.x;exiting=.001;
  }
  active=now;guide=rest;
  if(!active){
   if(exiting)exiting+=dt;
   const decay=Math.exp(-10*dt);
   state.look*=decay;state.nod*=decay;state.tilt*=decay;state.eyes*=decay;return state;
  }
  if(!rest.paused&&!rest.info)clock+=dt;
  if(clock>leave+2.6){guest?.removeFromParent();guest=null;begin(false)}
  const interest=ease(clock,delay,arrival)*ease(clock,leave+2,leave);
  const age=rest.elapsed??clock,sit=ease(age,.5,1.56);
  state.look=sit*((style-1.5)*.11+.095*sin(age*.85+style))+.18*interest*side;
  state.nod=sit*(style===1?-.113:style===3?.08:0)+(robin?.265:.195)*interest;
  state.tilt=sit*.066*sin(age*.74+style)+.067*interest*side;
  state.eyes=style===1?.67*sit*(1-interest):0;
  if(clock>=delay){rest.visitor=robin?'robin':'moth';rest.perched=clock>=arrival&&clock<=leave}
  return state;
 }
 function update(){
  if(!active&&!exiting||active&&clock<delay)return;
  rig??=models(T);
  if(!guest){
   guest=robin?rig.bird:rig.moth;guest.name=robin?'robin':'moth';
   root.add(guest);
  }
  const size=robin?.67:.72;
  if(exiting){
   if(exiting>1.49){guest.removeFromParent();guest=null;exiting=0;return}
   const u=exiting/1.49,forward=3.9*u*u;
   target.set(-forward*sin(heading),2.3*u,-forward*cos(heading)).add(depart);
   guest.position.copy(root.worldToLocal(target));guest.rotation.y=heading-root.rotation.y;
   guest.scale.setScalar(exitScale*ease(u,1,.76));rig.animate(robin,clock+exiting,exitFold*ease(u,.18,0),0,0,side);return;
  }
  const landing=clock<arrival,perched=guide.perched,elapsed=clock-arrival;
  const t=landing?(clock-delay)/(arrival-delay):perched?0:(clock-leave)/2.6;
  const u=landing?1-ease(t,0,.83):ease(t,.115,1);
  const height=landing?ease(t,1,.02):ease(t,0,.87);
  const wiggle=sin(PI*u);
  // Approach the crown from above and behind. For the nose, stay in front
  // of the muzzle. Fold before descending between the ears. Lift before turning.
  offset.set(side*((landing?1:-1)*u*2.8+arc*wiggle*wiggle),
   1.94*height+wiggle*(robin?.83:.39+.19*sin(14*u+phase)),
   (robin&&landing?3.5:-3.8)*u);
  if(!robin)offset.x+=.22*wiggle*sin(13*u+phase);
  const dx=offset.x-previous.x,dz=offset.z-previous.z;
  if(first)guest.rotation.y=atan2(side,robin?1:-1);
  else if(abs(dx)+abs(dz)>.00001)guest.rotation.y=atan2(-dx,-dz);
  else if(perched){
   landYaw??=guest.rotation.y;
   const desired=head.rotation.y+(robin?.17*side:PI+.2*side);
   guest.rotation.y=landYaw+turn(landYaw,desired)*ease(elapsed,.08,1.35);
  }else if(!landing&&t<=.115){
   exitYaw??=guest.rotation.y;
   guest.rotation.y=exitYaw+turn(exitYaw,startYaw)*ease(t,0,.115);
  }
  previous.copy(offset);first=false;
  head.updateMatrix();
  if(robin)target.set(0,perch[0],-.126);
  else target.set(0,perch[1],perch[2]);
  target.applyMatrix4(head.matrix).applyMatrix4(head.parent.matrix);
  guest.position.copy(target).add(offset);
  guest.scale.setScalar(size*(landing?ease(t,0,.16):ease(t,1,.78)));
  const fold=landing?ease(t,.53,.81):ease(t,.29,.12);
  exitFold=fold;
  const press=ease(elapsed,-.08,.12)*ease(elapsed,.35,.12)+ease(clock,leave-.33,leave-.08)*ease(clock,leave+.12,leave);
  rig.animate(robin,clock+phase,fold,side*.21*wiggle,press,side);
 }
 return {bind,prepare,update};
}
