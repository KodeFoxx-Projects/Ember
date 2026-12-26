// Batch visible cells by model, separately for the eye and the sun. A tree
// behind the camera can still cast a shadow in front of the player.
export function vegetation(T,scene,light){
 const view=new T.Frustum(),matrix=new T.Matrix4();
 const groups=[];
 light.shadow.camera.layers.enable(1);
 function stream(geometry,material,cells,shadow){
  if(!geometry)return null;
  // Bound allocation by the number of grid cells that can fit in range.
  const sorted=cells.map(c=>c.offsets.length).sort((a,b)=>b-a);
  const limit=Math.ceil(2*cells[0].range/cells[0].width)+1;
  const capacity=sorted.slice(0,4*limit*limit).reduce((a,b)=>a+b,0);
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
  const packed=ArrayBuffer.isView(instances);
  let maxScale=0;
  for(let i=0;i<instances.length;i+=packed?5:1){
   const u=packed?instances[i]:instances[i][0],v=packed?instances[i+2]:instances[i][2];
   const x=Math.round(u/width)*width,z=Math.round(v/width)*width;
   // Split each cell for tighter culling without changing its LOD centre or range.
   const key=(x*1024+z)*4+2*Number(u<x)+Number(v<z);
   let cell=grid.get(key);
   if(!cell){cell={x,z,width,range,offsets:[],distant:false};grid.set(key,cell)}
   cell.offsets.push(i);
   maxScale=Math.max(maxScale,Math.abs(packed?instances[i+3]:instances[i][3]));
  }
  const cells=[...grid.values()];
  geo.computeBoundingSphere();
  const model=geo.boundingSphere.clone(),tmp=new T.Sphere();
  if(far){far.computeBoundingSphere();model.union(far.boundingSphere)}
  if(little)model.radius+=.12*(Math.abs(model.center.y)+model.radius);
  function prepare(c){
   const data=new Float32Array(16*c.offsets.length),bounds=new T.Sphere();
   let index=0;
   for(const i of c.offsets){
    const values=packed?instances:instances[i],j=packed?i:0;
    const x=values[j],y=values[j+1],z=values[j+2],s=values[j+3],half=values[j+4]/2;
    // Same yaw quaternion and uniform scale as Object3D.updateMatrix, without
    // recalculating all three Euler angles for every blade of grass.
    const q=Math.sin(half),a=(1-2*q*q)*s,b=2*q*Math.cos(half)*s;
    matrix.set(a,0,b,x, 0,s,0,y, -b,0,a,z, 0,0,0,1);
    matrix.toArray(data,index);index+=16;
    bounds.union(tmp.copy(model).applyMatrix4(matrix));
   }
   c.offsets=null;c.items=data;c.bounds=bounds;
   // A stable subset of each cell. Keep all grass at the fox's feet.
   if(little&&data.length>=64){
    c.sparse=data.subarray(0,16*Math.ceil(data.length/32));
    c.light=data.subarray(0,16*Math.ceil(data.length/128));
   }
  }
  // A merged sphere's centre stays between the transformed model centres.
  // Enlarge the cell by the largest possible horizontal model offset. This
  // makes it safe to defer allocating matrices until the fox is nearby.
  const margin=width*Math.SQRT1_2+Math.hypot(model.center.x,model.center.z)*maxScale+.001;
  groups.push({cells,prepare,margin,nearby:[],little,rock,near:stream(geo,material,cells,false),far:stream(far,material,cells,false),
   shadow:little?null:stream(geo,material,cells,true),
   silhouette:little?null:stream(far,material,cells,true)});
 }
 let lastX,lastZ,lastDetail;
 function update(cam,x,z,detail=1){
  cam.updateMatrixWorld();
  view.setFromProjectionMatrix(matrix.multiplyMatrices(cam.projectionMatrix,cam.matrixWorldInverse));
  light.updateMatrixWorld();light.target.updateMatrixWorld();light.shadow.updateMatrices(light);
  const sun=light.shadow.getFrustum();
  const farRange=116*detail,plantRange=46*detail;
  const full=25*detail*cam.zoom,shade=8+23*detail;
  const p=cam.position;
  const refresh=lastDetail!==detail||(x-lastX)**2+(z-lastZ)**2>25;
  if(refresh){lastX=x;lastZ=z;lastDetail=detail}
  for(const group of groups){
   const range=group.little?plantRange:group.rock?Math.min(farRange,72*detail):farRange;
   if(refresh){
    // Five metres of overlap let us reuse the list between nearby frames.
    const reach=(range+5+group.margin)**2;
    group.nearby.length=0;
    for(const c of group.cells){
     if((x-c.x)**2+(z-c.z)**2>reach)continue;
     if(!c.items)group.prepare(c);
     group.nearby.push(c);
    }
   }
   for(const c of group.nearby){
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
