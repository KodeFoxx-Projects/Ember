// Batch visible cells by model, separately for the eye and the sun. A tree
// behind the camera can still cast a shadow in front of the player.
export function vegetation(T,scene,light){
 const view=new T.Frustum(),matrix=new T.Matrix4(),pose=new T.Object3D();
 const groups=[];
 light.shadow.camera.layers.enable(1);
 function stream(geometry,material,cells,shadow){
  if(!geometry)return null;
  // Bound allocation by the number of grid cells that can fit in range.
  const sorted=cells.map(c=>c.items.length).sort((a,b)=>b-a);
  const limit=Math.ceil(2*cells[0].range/cells[0].width)+1;
  const capacity=sorted.slice(0,4*limit*limit).reduce((a,b)=>a+b,0)/16;
  const mesh=new T.InstancedMesh(geometry,material,capacity);
  mesh.count=0;mesh.visible=false;mesh.frustumCulled=false;
  mesh.instanceMatrix.setUsage(T.DynamicDrawUsage);
  mesh.receiveShadow=!shadow;mesh.castShadow=shadow;
  if(shadow)mesh.layers.set(1);
  scene.add(mesh);
  const previous=[];
  let used=0,dirty=false;
  return {
   add(items){
    if(previous[used]!==items)dirty=true;
    previous[used++]=items;
   },
   flush(){
    if(dirty||previous.length!==used){
     const attr=mesh.instanceMatrix;
     let offset=0;
     for(let i=0;i<used;i++){
      const src=previous[i];
      attr.array.set(src,offset);offset+=src.length;
     }
     mesh.count=offset/16;mesh.visible=offset>0;
     if(offset){
      attr.clearUpdateRanges();attr.addUpdateRange(0,offset);attr.needsUpdate=true;
     }
     previous.length=used;dirty=false;
    }
    used=0;
   }
  };
 }
 function add(geo,far,material,instances,little,rock=false){
  const grid=new Map(),width=little?18:24,range=little?46:116;
  for(const p of instances){
   const x=Math.round(p[0]/width)*width,z=Math.round(p[2]/width)*width;
   // Split each cell for tighter culling without changing its LOD centre or range.
   const key=x+','+z+','+Number(p[0]<x)+Number(p[2]<z);
   if(!grid.has(key))grid.set(key,{x,z,width,range,items:[],distant:false});
   grid.get(key).items.push(p);
  }
  const cells=[...grid.values()];
  geo.computeBoundingSphere();
  const model=geo.boundingSphere.clone(),tmp=new T.Sphere();
  if(far){far.computeBoundingSphere();model.union(far.boundingSphere)}
  if(little)model.radius+=.12*(Math.abs(model.center.y)+model.radius);
  for(const c of cells){
   const data=new Float32Array(16*c.items.length),bounds=new T.Sphere();
   let index=0;
   for(const [x,y,z,s,r] of c.items){
    pose.position.set(x,y,z);pose.rotation.y=r;pose.scale.setScalar(s);pose.updateMatrix();
    pose.matrix.toArray(data,index);index+=16;
    bounds.union(tmp.copy(model).applyMatrix4(pose.matrix));
   }
   c.items=data;c.bounds=bounds;
   // A stable subset of each cell. Keep all grass at the fox's feet.
   if(little&&data.length>=64){
    c.sparse=data.subarray(0,16*Math.ceil(data.length/32));
    c.light=data.subarray(0,16*Math.ceil(data.length/128));
   }
  }
  groups.push({cells,little,rock,near:stream(geo,material,cells,false),far:stream(far,material,cells,false),
   shadow:little?null:stream(geo,material,cells,true),
   silhouette:little?null:stream(far,material,cells,true)});
 }
 function update(cam,x,z,detail=1){
  cam.updateMatrixWorld();
  view.setFromProjectionMatrix(matrix.multiplyMatrices(cam.projectionMatrix,cam.matrixWorldInverse));
  light.updateMatrixWorld();light.target.updateMatrixWorld();light.shadow.updateMatrices(light);
  const sun=light.shadow.getFrustum();
  const farRange=116*detail,plantRange=46*detail;
  const full=25*detail*cam.zoom,shade=8+23*detail;
  const p=cam.position;
  for(const group of groups){
   const range=group.little?plantRange:group.rock?Math.min(farRange,72*detail):farRange;
   for(const c of group.cells){
    const centre=c.bounds.center;
    const d2=(x-centre.x)**2+(z-centre.z)**2;
    if(d2>range*range)continue;
    if(group.far){
     const eye2=(p.x-centre.x)**2+(p.y-centre.y)**2+(p.z-centre.z)**2;
     c.distant=eye2>=(full*(c.distant?.9:1))**2;
    }
    if(view.intersectsSphere(c.bounds)){
     const thin=c.sparse&&d2>(24*detail*(c.thin?.88:1))**2;
     c.thin=!!thin;
     const items=c.light&&detail<=.58?(d2<64?c.sparse:c.light):thin?c.sparse:c.items;
     (c.distant?group.far:group.near).add(items);
    }
    if(light.castShadow&&group.shadow&&d2<shade*shade&&sun.intersectsSphere(c.bounds)){
     const stream=group.silhouette&&d2>(5+8*detail)**2?group.silhouette:group.shadow;
     stream.add(c.items);
    }
   }
   group.near.flush();group.far?.flush();group.shadow?.flush();group.silhouette?.flush();
  }
 }
 return {add,update};
}
