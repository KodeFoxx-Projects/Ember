// The same joint labels and bind pose as Paws.cs and land.gdshader.
// Only joint endpoints travel to the GPU. Depth and colour use one deformation.
const legShader=`
 float k=mix(-.093,.046,fore), h=mix(.091,.012,fore);
 vec2 a=vec2(0.), b=vec2(-.288,k), c=vec2(0.), d=bend.xy;
 if(rigTag>212.){
  a=vec2(-.621,h-.052);b=a-vec2(1.,0.);c=paw.xy;
  d=c-vec2(cos(paw.z),sin(paw.z));
 }else if(rigTag>127.){
  a=vec2(-.436,h);b=vec2(-.617,h-.036);
  c=bend.zw;d=paw.xy+vec2(.004,.016);
 }else if(rigTag>42.){
  a=b;b=vec2(-.436,h);c=bend.xy;d=bend.zw;
 }
 vec2 src=normalize(b-a), dst=(d-c)/max(length(d-c),.0001);
 mat2 localAxes=mat2(src.x,-src.y,src.y,src.x);
 mat2 poseAxes=mat2(dst.x,dst.y,-dst.y,dst.x);
 vec2 point=localAxes*(p.yz-a);
 point.x*=length(d-c)/length(b-a);
 p.x+=paw.w*smoothstep(0.,.56,-p.y);
 p.yz=c+poseAxes*point;
 n.yz=poseAxes*(localAxes*n.yz);`;
const tailShader=`
 float z=p.z,a=z*bend.x;
 if(abs(bend.x)>.001){
  p.xz=vec2((1.-cos(a))/bend.x+p.x*cos(a),sin(a)/bend.x-p.x*sin(a));
  n.xz=mat2(cos(a),-sin(a),sin(a),cos(a))*n.xz;
 }
 p.x+=bend.y*z*z*sin(bend.z-3.1*z);
 p.y+=bend.w*z*z;`;
const headShader=`
 if(rigTag>127.){
  float corner=rigTag>239.?-.18:clamp((rigTag-186.)/49.,-1.,1.);
  float lid=bend.z-.006+.01*corner-.014*corner*corner;
  p.y=mix(p.y,lid,bend.y*.925);
  if(rigTag>239.){p.z+=bend.y*.038;p.x*=1.-.12*bend.y;}
 }
 p.y-=bend.x*smoothstep(.15,.43,-p.z)*(1.-smoothstep(-.095,-.038,p.y));`;

function rig(T,mesh,kind,fore=false){
 const leg=kind==='leg',uniforms={bend:{value:new T.Vector4(0,0,0,0)}};
 if(leg){
  uniforms.paw={value:new T.Vector4()};
  uniforms.fore={value:Number(fore)};
  mesh.material=mesh.material.clone();
 }
 const shader=kind==='tail'?tailShader:leg?legShader:headShader;
 const source='uniform vec4 bend;\n'+(kind!=='tail'?'attribute float rigTag;\n':'')+
  (leg?'uniform vec4 paw;\nuniform float fore;\n':'')+
  'void foxVertex(inout vec3 p,inout vec3 n){\n'+shader+'\n}\n';
 function attach(material,depth){
  const previous=material.onBeforeCompile,key=material.customProgramCacheKey();
  material.customProgramCacheKey=()=>key+'-fox-'+kind;
  material.onBeforeCompile=function(program,renderer){
   previous.call(this,program,renderer);
   Object.assign(program.uniforms,uniforms);
   const vertex=program.vertexShader;
   program.vertexShader=source+(depth?
    vertex.replace('#include <begin_vertex>','#include <begin_vertex>\nvec3 ignored=normal;foxVertex(transformed,ignored);'):
    vertex.replace('#include <beginnormal_vertex>','#include <beginnormal_vertex>\nvec3 posed=position;foxVertex(posed,objectNormal);')
     .replace('#include <begin_vertex>','#include <begin_vertex>\ntransformed=posed;'));
  };
 }
 mesh.frustumCulled=false;
 attach(mesh.material,false);
 mesh.customDepthMaterial=new T.MeshDepthMaterial({depthPacking:T.RGBADepthPacking});
 attach(mesh.customDepthMaterial,true);
 return uniforms;
}

const {sin,cos,hypot,max,min,abs,sqrt,PI,exp}=Math;
const clamp=(x,lo,hi)=>max(lo,min(hi,x));
function ease(x,a,b){
 const u=clamp((x-a)/(b-a),0,1);
 return u*u*(3-2*u);
}
function blink(t){
 t%=11.31;
 return max(ease(t,2.52,2.61)*ease(t,2.79,2.65),ease(t,6.11,6.19)*ease(t,6.36,6.23),ease(t,6.49,6.55)*ease(t,6.69,6.57));
}

// Keep snow patches in the original coat coordinates. Weight accumulation by
// the animated surface normal, so cheeks, eyes and the underside stay clear.
function coatShader(mesh,level,face){
 const material=mesh.material,previous=material.onBeforeCompile,key=material.customProgramCacheKey();
 material.customProgramCacheKey=()=>key+'-coat';
 material.onBeforeCompile=function(program,renderer){
  previous.call(this,program,renderer);
  program.uniforms.coatWeather={value:level};
  program.vertexShader='varying vec4 furSample;\n'+program.vertexShader.replace('#include <normal_vertex>',
   '#include <normal_vertex>\nfurSample=vec4(position,normalize(mat3(modelMatrix)*objectNormal).y);'+
   (face?'if(rigTag>127.)furSample.w=-2.;':''));
  program.fragmentShader='varying vec4 furSample;uniform vec2 coatWeather;\n'+program.fragmentShader
   .replace('#include <color_fragment>',`#include <color_fragment>
    float dampCoat=coatWeather.x*smoothstep(-1.9,-1.,furSample.w);
    diffuseColor.rgb*=1.-.39*dampCoat;
    if(coatWeather.y>.01&&furSample.w>.05){
     vec3 grain=furSample.xyz*vec3(53.,47.,61.);
     grain+=.38*sin(grain.yzx*1.77+grain.zxy);
     vec3 seed=fract(floor(grain)*vec3(.1031,.103,.0973));
     seed+=dot(seed,seed.yzx+33.33);
     float fleck=fract((seed.x+seed.y)*seed.z);
     vec3 centre=fract(grain)-.5+.22*(fract(seed*.724)-.5);
     float glint=1.-smoothstep(.018,.24,dot(centre,centre));
     float clumps=.5+.24*sin(19.*furSample.x+28.*furSample.z)+.26*sin(33.*furSample.y-22.*furSample.z);
     float settled=smoothstep(.09,.87,furSample.w)*coatWeather.y;
     float powder=clamp(settled*(.28+.58*settled+.15*clumps)+glint*sqrt(settled)*(.22+.53*fleck),0.,1.);
     diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.79,.89,1.),powder*.91);
    }`)
   .replace('#include <opaque_fragment>',`
    float rim=1.-abs(dot(normal,normalize(vViewPosition)));
    outgoingLight+=vec3(.12,.17,.22)*dampCoat*rim*rim*rim;
    #include <opaque_fragment>`);
 };
}

function coatWeather(T){
 const RAIN=1,SNOW=2,DIVE=3;
 const level=new T.Vector2(),drop=new T.Object3D();
 const air=Array.from({length:48},()=>({start:new T.Vector3(),velocity:new T.Vector3()}));
 let root,spray,elapsed,carry,kind,delay,cooldown,duration;
 const pose={pulse:0,turn:0,roll:0,nod:0,ears:0};
 function bind(actor){
  root=actor;spray?.removeFromParent();level.set(0,0);
  elapsed=carry=kind=delay=cooldown=duration=0;
 }
 function shed(which){
  kind=which;duration=kind===DIVE?1.18:kind===SNOW?.82:.97;
  elapsed=delay=carry=0;cooldown=8;
  spray??=new T.InstancedMesh(new T.IcosahedronGeometry(1,0),new T.MeshBasicMaterial(),air.length);
  spray.frustumCulled=false;
  const snow=kind===SNOW,dive=kind===DIVE;
  spray.count=dive?48:snow?30:36;
  spray.material.color.setHex(snow?0xf8fdff:0x9ed8f7);
  root.parent?.add(spray);root.updateWorldMatrix(true,false);
  for(let i=0;i<spray.count;i++){
   const p=air[i],side=i%2?1:-1,z=Math.random()*1.28-.74;
   p.start.set(side*.14,.96-.18*z,z).applyMatrix4(root.matrixWorld);
   p.velocity.set(side*(.83+Math.random()*(dive?2.36:1.55)),.58+Math.random()*(snow?.86:1.94),Math.random()*2.2-1.1)
    .applyQuaternion(root.quaternion).multiplyScalar(root.scale.x);
   p.lag=.08+.43*Math.random()+.064*z;
   p.radius=(.007+.012*Math.random())*root.scale.x;
  }
 }
 function scatter(){
  const snow=kind===SNOW;
  for(let i=0;i<spray.count;i++){
   const p=air[i],t=max(0,elapsed-p.lag),fade=ease(t,0,.048)*ease(t,snow?1.02:.68,snow?.76:.5);
   drop.position.copy(p.start).addScaledVector(p.velocity,snow?t/(1+t):t);
   drop.position.y-=(snow?2.18:4.91)*t*t;
   if(snow)drop.position.x+=.12*t*sin(9*t+i);
   const r=drop.position.y<root.position.y?0:p.radius*fade;
   drop.scale.set(r,r*(snow?.84:1.59),r*(snow?.32:1));
   drop.rotation.set(snow?t*9:0,0,snow?t*4+i:Math.atan2(-p.velocity.x,p.velocity.y-9.82*t));
   drop.updateMatrix();spray.setMatrixAt(i,drop.matrix);
  }
  spray.instanceMatrix.needsUpdate=true;
 }
 function step(dt,rest,speed,clear,swimming){
  const w=rest?.weather,inside=rest?.underground;
  const rain=inside?0:w?.rain??0,snow=inside?0:w?.snow??0;
  const water=w?.swim??swimming;
  const wet=max(.91*rain,water,inside?0:.15*(w?.wet??0)*min(1,speed/3));
  const shaking=elapsed<duration;
  level.x+=((shaking&&kind!==SNOW?wet*.18:wet)-level.x)*(1-exp(-dt*(shaking&&kind!==SNOW?1.7:wet>level.x?1.37:.095)));
  level.y+=((shaking?0:snow*(1-water))-level.y)*(1-exp(-dt*(shaking||water>.35||rain>.24?2.15:snow>level.y?.29:.063)));
  if(rest?.active&&shaking)duration=elapsed;
  cooldown-=dt;
  if(water>.59){carry=DIVE;delay=0}
  else if(cooldown<=0&&!carry&&snow>.51&&level.y>.46)carry=SNOW;
  else if(cooldown<=0&&!carry&&rain>.53&&level.x>.51)carry=RAIN;
  if(carry)delay+=dt;
  const ready=carry===DIVE?water<.12:carry===SNOW?snow<.26||delay>13:rain<.28||delay>11;
  if(carry&&ready&&!kind&&clear&&!rest?.active)shed(carry);
  pose.pulse=pose.turn=pose.roll=pose.nod=pose.ears=0;
  if(!kind)return pose;
  elapsed+=dt;
  if(elapsed>duration+.97){spray.removeFromParent();kind=0;return pose}
  scatter();
  const t=elapsed/duration;
  if(t>=1)return pose;
  const pulse=ease(t,0,.12)*ease(t,1,.65),dive=kind===DIVE,flakes=kind===SNOW;
  const phase=elapsed*(dive?35:flakes?24:31),wave=pulse*sin(phase);
  pose.pulse=pulse;
  pose.turn=(dive?.52:flakes?.23:.39)*wave;
  pose.roll=(dive?.19:flakes?.082:.14)*pulse*sin(phase-.79);
  pose.nod=pulse*(flakes?.16*sin(phase*.5):dive?-.16+.075*cos(phase):.056*cos(phase));
  pose.ears=pulse*(flakes?.31*sin(phase*1.72):-.17+.09*sin(phase));
  return pose;
 }
 return {bind,step,level};
}

// Two links in the sagittal plane, then the hock and a separately rolled paw.
function solve(joints,fore,goal,roll,up){
 const y=min(-.09,goal.y),z=goal.z,fold=ease(-y,.46,.18);
 const hy=y+.18-.114*fold,hz=z+(fore?.038-.11*fold:.074+.091*fold+.16*up);
 const a=fore?.309:.325,b=fore?.183:.24,dist=max(.001,hypot(hy,hz));
 const reach=clamp(dist,a-b+.007,a+b-.002),along=(a*a-b*b+reach*reach)/(2*reach);
 const bend=sqrt(max(0,a*a-along*along))*(fore?1:-1);
 const dy=dist<.018?-1:hy/dist,dz=dist<.018?0:hz/dist;
 joints.bend.value.set(dy*along*dist/reach+dz*bend,dz*along*dist/reach-dy*bend,hy,hz);
 joints.paw.value.set(y,z,roll,clamp(goal.x,-.11,.11));
}

export function foxMotion(){
 const cache=new WeakMap();
 let actor,body,head,tail,feet,glow,id,joints,gait,sprint,sitting,neck,swim,visitors,coat;
 function bind(T,root,spec,legs,light,restVisitors){
  actor=root;body=legs[0].parent;[head,tail]=body.children;feet=legs;glow=light;id=spec.id;
  visitors??=restVisitors(T);
  visitors.bind(actor,head,id);
  coat??=coatWeather(T);
  coat.bind(actor);
  if(!cache.has(body)){
   cache.set(body,{
    head:rig(T,head,'head'),tail:rig(T,tail,'tail'),
    legs:feet.map((mesh,i)=>rig(T,mesh,'leg',i<2)),
    support:feet.map(()=>new T.Vector3()),inverse:new T.Matrix4(),goal:new T.Vector3()
   });
   for(const mesh of [body,head,tail,...head.children,...feet])coatShader(mesh,coat.level,mesh===head);
  }
  joints=cache.get(body);
  for(const p of joints.support)p.planted=false;
  gait=sprint=sitting=neck=swim=0;
 }
 function stride(dt,speed){
  gait+=(min(1,speed/3)-gait)*(1-exp(-14*dt));
  sprint+=(ease(speed,3.55,6.6)-sprint)*(1-exp(-9*dt));
  return speed*dt*(3.92-1.09*sprint)/actor.scale.x;
 }
 function pose(dt,t,step,speed,lift,vy,floor,ground,rest,sleep,rise,sniff,bite,bark,dig,portrait=false){
  const visitor=visitors.prepare(dt,rest);
  const size=actor.scale.x,sy=actor.scale.y,x=actor.position.x,z=actor.position.z;
  const s=sin(actor.rotation.y),c=cos(actor.rotation.y),dx=s*.53*size,dz=c*.53*size;
  const slope=floor?(max(-.44,floor(x-dx,z-dz))-max(-.44,floor(x+dx,z+dz)))/sy:0;
  sitting=clamp(sitting+(rest?.active?dt/1.18:-dt/.65),0,1);
  const sit=ease(sitting,0,1)*(1-sleep),curl=max(sleep,sit),guided=rest?.guided?sit:0;
  const breath=sin(t*2.7)*(1-guided)+(guided?guided*(rest.wave*2-1):0);
  neck+=(sniff-neck)*(1-exp(-13*dt));
  swim+=((floor?(rest?.weather?.swim??ease(-ground,.17,.48)):0)-swim)*(1-exp(-8*dt));
  const shake=coat.step(dt,rest,speed,lift<=0&&!rise&&!sleep&&!sniff&&!bite&&!bark&&!dig&&!portrait,swim);
  const air=ease(lift,0,.39),run=sin(step),g=gait*(1-air)*(1-sit);
  const pitch=clamp(slope*.83,-.46,.46)*(1-air)*(1-.84*sit)+vy*.054*air+.14*swim+
   .54*sit+.78*rise+g*sprint*.109*cos(step);
  const bob=.029*g*(1-cos(step*2))*(1-sprint)+g*sprint*(.025+.09*run);
  body.position.set(0,-.015+(.011+.012*guided)*breath+bob-.369*sleep-.078*sit+.35*rise,.086*sit-.478*rise);
  body.rotation.set(pitch,shake.turn*.19,.04*g*run+shake.roll);
  const look=portrait?.16+.15*sin(t*1.1):(-.13+.27*sin(t*1.51))*(1-gait)*(1-curl)*(1-neck)*(1-rise)+1.2*sleep+.11*sit*sin(t*.58);
  head.position.set(0,1.085-.267*neck-.23*sleep+.018*bite,-.656-.045*neck);
  head.rotation.set(.039*breath-.77*neck-.47*sleep-.34*pitch+.055*run*g+.11*bite+.27*bark-.33*rise-.29*sit+visitor.nod+shake.nod,
   look+.12*bark+visitor.look+shake.turn,.046*sin(t*1.25)+.128*bark+visitor.tilt+1.62*shake.roll);
  head.children[0].rotation.set(-.41*sprint+shake.ears,.36*look,.06+.24*max(0,sin(t*3.51))**16+.14*bark);
  head.children[1].rotation.set(-.41*sprint+.79*shake.ears,.34*look,-.04-.2*max(0,sin(t*2.33))**12);
  joints.head.bend.value.set(.063*bite+.066*bark,max(blink(t),sleep,.9*guided,visitor.eyes,shake.pulse),.051*(id==='red'?.845:id==='gray'?.88:1),0);
  const fire=id==='fire',curve=.15*sin(t*1.46)+.31*g*sin(step-1)+1.67*curl;
  tail.scale.setScalar(fire?.85:1);
  tail.rotation.set((fire?.15:-.071)-.15*g-.28*swim+.06*breath+.092*run*g-.53*sit-.99*rise,
   .19*(1-g)-(fire?.33:0)+.12*sin(t*1.91)+.17*run*g+curl*(fire?1.64:1.31)+shake.roll*1.36,0);
  joints.tail.bend.value.set(curve,.042+.036*g,t*3.8+step*.27,.071*air+.05*g*sin(step-1));
  if(fire){
   const tip=1.23*curve;
   if(abs(curve)>.001)glow.position.set((1-cos(tip))/curve,.32,sin(tip)/curve);
   else glow.position.set(0,.32,1.23);
  }
  body.updateMatrix();
  visitors.update();
  const {inverse,goal,support}=joints;
  inverse.copy(body.matrix).invert();
  const contact=.45-.155*sprint,span=contact*2*PI/(3.92-1.09*sprint);
  for(let i=0;i<4;i++){
   const fore=i<2,side=i%2?1:-1,hip=feet[i].position.set(.148*side,.674,fore?-.386:.332);
   const lag=i===0?0:i===1?.5-.38*sprint:i===2?.5+.08*sprint:-.3*sprint;
   const phase=(step/(2*PI)-lag+1)%1,swing=ease(phase,contact,1);
   const arc=phase<contact?0:sin(PI*(phase-contact)/(1-contact)),tuck=max(0,1-abs(vy)/5.8)*air;
   let up=g*arc*(.172+.099*sprint)+.127*tuck+.052*air;
   let reach=span*((phase<contact?phase/contact:1-swing)-.5)*g;
   reach+=fore?-.32*air+.49*tuck+.47*sleep:.34*air-.47*tuck-.31*sleep-.23*sit;
   if(dig&&fore){
    const scratch=dig*19+side*1.57;
    up+=max(0,sin(scratch))*.251*neck;reach+=.171*cos(scratch)*neck;
   }
   const padZ=fore?-.426+reach:(.371+reach)*(1-rise)+.29*rise;
   let px=x+size*(c*hip.x+s*padZ),pz=z+size*(c*padZ-s*hip.x);
   const plant=support[i],anchor=phase<contact&&speed>.9&&!air&&swim<.05&&!curl&&!rise;
   if(anchor&&!plant.planted)plant.set(px,0,pz);
   plant.planted=anchor;
   if(anchor){
    const w=1-ease(hypot(plant.x-px,plant.z-pz),.085,.32);
    px+=(plant.x-px)*w;pz+=(plant.z-pz)*w;
   }
   const surface=floor?clamp((floor(px,pz)-ground)/sy,-.31,.31)*(1-air)*(1-swim):0;
   goal.set((c*(px-x)-s*(pz-z))/size,.062+up+surface,(s*(px-x)+c*(pz-z))/size);
   if(fore&&rise){goal.y+=(1.02+.061*side-goal.y)*rise;goal.z+=(-1.12+.169/size-goal.z)*rise}
   goal.applyMatrix4(inverse).sub(hip);
   solve(joints.legs[i],fore,goal,-pitch+.63*arc*g*(1-2*swing)+.59*tuck+(fore?1.38*rise:0),up);
  }
 }
 function portrait(dt,t){pose(dt,t,0,0,0,0,null,0,null,0,0,0,0,0,0,true)}
 return {bind,stride,pose,portrait};
}
