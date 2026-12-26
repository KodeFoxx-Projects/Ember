// node tools/orchard-visual.mjs — same local Chromium and playwright-core as mobile-test.mjs.
// The browser loads four local modules. No running server, asset build or game profile required.
import {createRequire} from 'node:module';
import {resolve} from 'node:path';
import {mkdirSync,writeFileSync} from 'node:fs';
const {chromium}=createRequire(resolve('.tools/webtest/browser.cjs'))('playwright-core');
const angle=process.env.EMBER_ANGLE??(process.platform==='win32'?'d3d11':'');
const browser=await chromium.launch({args:['--mute-audio','--enable-unsafe-swiftshader',...(angle?['--use-angle='+angle]:[])]});
const out='artifacts/orchard';
mkdirSync(out,{recursive:true});
try{
 const page=await browser.newPage();
 const errors=[];
 page.on('console',m=>{if(m.type()==='error')errors.push(m.text())});
 await page.route('**/*',route=>{
  const file=new URL(route.request().url()).pathname.slice(1);
  if(!file)return route.fulfill({contentType:'text/html',body:'<!doctype html><meta charset=utf-8>'});
  if(!/^(tools\/(valley|city)\.mjs|web\/vendor\/three\.(module|core)\.js)$/.test(file))return route.abort();
  return route.fulfill({path:file,contentType:'text/javascript'});
 });
 await page.goto('http://127.0.0.1/');
 const sheets=await page.evaluate(render);
 if(errors.length)throw Error(errors.join('\n'));
 for(const [name,data] of Object.entries(sheets)){
  const path=out+'/'+name+'.png';
  writeFileSync(path,Buffer.from(data.split(',')[1],'base64'));
  console.log(path);
 }
}finally{await browser.close()}

async function render(){
 const T=await import('/web/vendor/three.module.js');
 const {generate,lands}=await import('/tools/valley.mjs');
 const names={blackberry:'Braam',raspberry:'Framboos',blueberry:'Blauwe bes',plum:'Pruim',rosehip:'Rozenbottel',
  dogwood:'Kornoelje',cloudberry:'Kruipbraam',winterfruit:'Vossenbes',cherry:'Kers',seaberry:'Duindoornbes',apple:'Appel',pear:'Peer'};
 const plots=Array.from({length:lands.length+1},(_,i)=>{
  const world=i<lands.length?generate(i):generate(1,true);
  const {sites,crops,groups}=world;
  if(sites.length!==37||crops?.length!==sites.length)throw Error('Onvolledige oogst in '+world.land.name);
  const byName=new Map(groups.map(g=>[g.name,g]));
  return {name:world.land.name,sites:sites.map(([x,z,kind],id)=>{
   const plant=byName.get(id?'orchard'+id:'place0'),fruit=byName.get('fruit'+id);
   if(!plant?.instances.length||!fruit?.instances.length||!names[crops[id]])throw Error(world.land.name+' · plek '+id);
   return {id,tree:kind===2,plant,fruit,crop:crops[id]};
  })};
 });
 const gl=new T.WebGLRenderer({antialias:true,alpha:true});
 gl.toneMapping=T.ACESFilmicToneMapping;gl.toneMappingExposure=1.09;
 gl.shadowMap.enabled=true;gl.shadowMap.type=T.VSMShadowMap;
 const scene=new T.Scene(),camera=new T.OrthographicCamera(-1,1,1,-1,.1,45);
 camera.position.set(.45,.34,1).setLength(20);camera.lookAt(0,0,0);camera.updateMatrixWorld();
 const view=new T.Matrix4().extractRotation(camera.matrixWorldInverse);
 const sun=new T.DirectionalLight(0xffefd7,1.2),rim=new T.DirectionalLight(0xdff9ff,1.3);
 const keyLight=new T.DirectionalLight(0xffefd7,1.3);
 sun.position.set(-2,15,1);rim.position.set(1,3,-4);keyLight.position.set(-4,6,5);sun.castShadow=true;
 sun.shadow.mapSize.set(512,512);sun.shadow.radius=7;sun.shadow.blurSamples=12;
 scene.add(new T.HemisphereLight(0xfffbf4,0xc3b7ab,1.75),sun,rim,keyLight);
 const floor=new T.Mesh(new T.PlaneGeometry(24,24),new T.ShadowMaterial({opacity:.25}));
 floor.rotation.x=-Math.PI/2;floor.receiveShadow=true;scene.add(floor);
 const material=new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide});
 const linear=Float32Array.from({length:256},(_,i)=>(i/255)**2.2);
 // Decode the same 20-byte vertex and [x,y,z,scale,yaw] transforms as web/play.mjs.
 function mesh(g,instances,origin,bounds){
  const {count,bytes,indices}=g,xyz=new Float32Array(bytes.buffer,bytes.byteOffset,count*5);
  const geo=new T.BufferGeometry(),p=new Float32Array(count*3),n=new Float32Array(count*3),c=new Float32Array(count*3);
  for(let i=0;i<count;i++)for(let j=0;j<3;j++){
   p[3*i+j]=xyz[5*i+j];n[3*i+j]=(bytes[i*20+12+j]-128)/127;c[3*i+j]=linear[bytes[20*i+16+j]];
  }
  for(const [name,data] of Object.entries({position:p,normal:n,color:c}))geo.setAttribute(name,new T.BufferAttribute(data,3));
  if(indices)geo.setIndex(new T.BufferAttribute(indices,1));
  const obj=new T.InstancedMesh(geo,material,instances.length),v=new T.Vector3(),m=new T.Matrix4();
  obj.castShadow=obj.receiveShadow=true;
  instances.forEach(([x,y,z,s,r],i)=>{
   m.makeRotationY(r).scale(v.setScalar(s)).setPosition(x-origin[0],y-origin[1],z-origin[2]);
   obj.setMatrixAt(i,m);
   for(let q=0;q<p.length;q+=3)bounds.expandByPoint(v.fromArray(p,q).applyMatrix4(m).applyMatrix4(view));
  });
  return obj;
 }
 function specimen(site,detail){
  const {fruit,plant}=site,box=new T.Box3(),model=new T.Group();
  if(detail){
   const first=fruit.instances[0];
   model.add(mesh(fruit,[first],first,box));
  }else{
   const root=plant.instances[0];
   for(const g of [plant,fruit])model.add(mesh(g,g.instances,root,box));
  }
  return {...site,model,center:box.getCenter(new T.Vector3()),size:box.getSize(new T.Vector3())};
 }
 // Start at place0, show every distinct crop before adding other fixed sites.
 function sheet(title,filter,minimum,w,h,detail=false){
  const available=plots.map(row=>row.sites.filter(filter));
  const columns=Math.max(minimum,...available.map(row=>new Set(row.map(s=>s.crop)).size));
  const scale=new Map(),key=card=>detail?card.crop:title;
  const rows=available.map(sites=>{
   const first=sites.filter((s,i)=>sites.findIndex(o=>o.crop===s.crop)===i);
   const samples=[...first,...sites.filter(s=>!first.includes(s))].slice(0,columns);
   if(samples.length!==columns)throw Error('Te weinig plekken voor '+title);
   return samples.map(site=>{
    const card=specimen(site,detail),k=key(card);
    scale.set(k,Math.max(scale.get(k)??0,card.size.y,card.size.x*h/w));
    return card;
   });
  });
  const left=225,top=120,gap=12,rowHeight=h+64;
  const canvas=document.createElement('canvas'),ctx=canvas.getContext('2d');
  canvas.width=left+(w+gap)*columns+20;canvas.height=top+rowHeight*rows.length+20;
  ctx.fillStyle='#132927';ctx.fillRect(0,0,canvas.width,canvas.height);
  function label(text,x,y,size,color='#fffaed',align='left'){
   ctx.textAlign=align;ctx.font='600 '+size+'px Arial';ctx.fillStyle=color;ctx.fillText(text,x,y);
  }
  label('EMBER    /    OOGST',30,37,17,'#fac480');label(title,28,90,42);
  label(detail?'Vaste schaal per vruchtsoort':'Vaste schaal voor alle zes gebieden',canvas.width-32,86,20,'#b4cebf','right');
  gl.setSize(w*2,h*2,false);
  floor.visible=!detail;
  gl.clippingPlanes=detail?[]:[new T.Plane(new T.Vector3(0,1,0),.001)];
  for(const [i,row] of rows.entries()){
   const y=top+i*rowHeight;
   label('0'+(i+1),28,y+h/2-12,19,'#ebb678');
   label(plots[i].name,28,y+h/2+27,28);
   for(const [j,card] of row.entries()){
    const {model,center,id,crop}=card,x=left+j*(w+gap);
    const ry=scale.get(key(card))*.56,rx=ry*w/h;
    Object.assign(camera,{left:center.x-rx,right:center.x+rx,bottom:center.y-ry,top:center.y+ry});
    camera.updateProjectionMatrix();
    const reach=2*Math.max(rx,ry);
    Object.assign(sun.shadow.camera,{left:-reach,right:reach,top:reach,bottom:-reach});
    sun.shadow.camera.updateProjectionMatrix();sun.shadow.normalBias=.002*reach;
    scene.add(model);gl.render(scene,camera);scene.remove(model);
    ctx.save();ctx.beginPath();ctx.roundRect(x,y,w,h+50,16);ctx.clip();
    const shade=ctx.createLinearGradient(x,y,x+w*.25,y+h);
    shade.addColorStop(0,'#f9f4e5');shade.addColorStop(1,'#c7d4ca');
    ctx.fillStyle=shade;ctx.fillRect(x,y,w,h);
    ctx.drawImage(gl.domElement,x,y,w,h);
    ctx.fillStyle='#24423f';ctx.fillRect(x,y+h,w,50);
    label(names[crop],x+17,y+h+33,22);
    label(id?'Plek '+String(id).padStart(2,'0'):'Start · 00',x+w-15,y+h+32,17,'#fac480','right');
    ctx.restore();
    for(const obj of model.children){obj.geometry.dispose();obj.dispose()}
   }
  }
  return canvas.toDataURL('image/png');
 }
 const result={
  shrubs:sheet('Struiken',s=>!s.tree,5,392,284),
  trees:sheet('Fruitbomen',s=>s.tree,4,440,406),
  fruit:sheet('Vruchten',()=>true,4,320,290,true)
 };
 gl.dispose();
 return result;
}
