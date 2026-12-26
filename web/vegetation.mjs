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
   add(cell){
    if(previous[used]!==cell)dirty=true;
    previous[used++]=cell;
   },
   flush(){
    if(dirty||previous.length!==used){
     const attr=mesh.instanceMatrix;
     let offset=0;
     for(let i=0;i<used;i++){
      const src=previous[i].items;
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
 function add(geo,far,material,instances,little){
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
  }
  groups.push({cells,near:stream(geo,material,cells,false),far:stream(far,material,cells,false),
   shadow:little?null:stream(geo,material,cells,true)});
 }
 function update(cam,x,z){
  cam.updateMatrixWorld();
  view.setFromProjectionMatrix(matrix.multiplyMatrices(cam.projectionMatrix,cam.matrixWorldInverse));
  light.updateMatrixWorld();light.target.updateMatrixWorld();light.shadow.updateMatrices(light);
  const sun=light.shadow.getFrustum();
  for(const group of groups){
   for(const c of group.cells){
    if((x-c.x)**2+(z-c.z)**2>c.range*c.range)continue;
    if(group.far){
     const p=cam.position,d2=(p.x-c.x)**2+p.y*p.y+(p.z-c.z)**2;
     c.distant=d2>=(36*(c.distant?.92:1)*cam.zoom)**2;
    }
    if(view.intersectsSphere(c.bounds))(c.distant?group.far:group.near).add(c);
    if(group.shadow&&!c.distant&&sun.intersectsSphere(c.bounds))group.shadow.add(c);
   }
   group.near.flush();group.far?.flush();group.shadow?.flush();
  }
 }
 return {add,update};
}
