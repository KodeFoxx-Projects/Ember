// soil() in tools/valley.mjs emits independent 67 x 67 vertex grids. Change
// only triangle indices. Even the most distant tile keeps each border vertex
// and its original normal and colour, whatever the neighbouring level is.
const span=66,stride=span+1;
function indices(step){
 const result=[];
 for(let z=0;z<span;z+=step)for(let x=0;x<span;x+=step){
  const a=z*stride+x,b=a+step,c=a+step*stride,d=c+step;
  const west=x===0,north=z===0,east=x+step===span,south=z+step===span;
  if(!(west||north||east||south)){
   result.push(a,c,b,b,c,d);
   continue;
  }
  // Fan from a corner that does not touch either exterior edge. Split
  // only exterior edges, so interior neighbours share one coarse edge.
  const anchor=west&&north?d:east&&south?a:west||south?b:c;
  function edge(from,to,border){
   if(from===anchor||to===anchor)return;
   const n=border?step:1,delta=(to-from)/n;
   for(let i=0;i<n;i++)result.push(anchor,from+i*delta,from+(i+1)*delta);
  }
  edge(a,c,west);edge(c,d,south);edge(d,b,east);edge(b,a,north);
 }
 return Uint16Array.from(result);
}
const reduced=[2,3,6,11].map(indices);
// The two mountain strips from soil() have 420 columns of 14 quads. Keep
// the whole skyline and foot of each strip, reducing only the slope rows.
// tri() may reverse its winding, but never changes the first vertex.
const columns=420,rows=14,column=rows*6;
function ridgeIndices(){
 const result=[];
 for(let ring=0;ring<2;ring++)for(let i=0;i<columns;i++){
  const a=(ring*columns+i)*column,b=(ring*columns+(i+1)%columns)*column;
  for(const [lo,hi] of [[0,8*6],[8*6,column-3]]){
   result.push(a+lo,b+lo,a+hi,a+hi,b+lo,b+hi);
  }
 }
 return Uint32Array.from(result); // The original strips contain 70,560 vertices.
}
function distanceSq(tile,x,z){
 const dx=Math.max(0,tile.left-x,x-tile.right),dz=Math.max(0,tile.top-z,z-tile.bottom);
 return dx*dx+dz*dz;
}
export function terrainLod(T){
 const tiles=[],shared=reduced.map(data=>new T.BufferAttribute(data,1));
 let ridge;
 function add(mesh){
  const full=mesh.geometry,p=full.attributes.position;
  if(mesh.name==='alps'&&!full.index&&p.count===2*columns*column){
   ridge={mesh,full};return;
  }
  if(!mesh.name.startsWith('terrain_')||p.count!==stride*stride||full.index?.count!==span*span*6)return;
  full.computeBoundingSphere();
  tiles.push({mesh,levels:[full],level:0,left:p.getX(0),right:p.getX(p.count-1),top:p.getZ(0),bottom:p.getZ(p.count-1)});
 }
 function reducedView(full,index){
  const view=new T.BufferGeometry();
  for(const name in full.attributes)view.setAttribute(name,full.attributes[name]);
  view.setIndex(index);
  view.boundingSphere=full.boundingSphere;
  return view;
 }
 function update(camera,x,z,detail=1){
  const fallback=detail<=.58,zoom=Math.max(1,camera.zoom);
  const scale=Math.max(.67,detail)*zoom;
  const near=fallback?7*zoom:32*scale,far=fallback?18*zoom:72*scale,p=camera.position;
  if(ridge){
   if(fallback&&!ridge.view)ridge.view=reducedView(ridge.full,new T.BufferAttribute(ridgeIndices(),1));
   ridge.mesh.geometry=fallback?ridge.view:ridge.full;
  }
  for(const tile of tiles){
   const d2=Math.min(distanceSq(tile,x,z),distanceSq(tile,p.x,p.z));
   // Lower detail only when both camera and player leave a band.
   // Even in software mode, keep step 2 or better under the paws.
   const current=tile.level;
   let level;
   if(fallback){
    if(d2<=(near+(current<=1?2:0))**2)level=1;
    else if(d2<=(far+(current<=2?3:0))**2)level=2;
    else level=d2<=(44*zoom+(current<=3?4:0))**2?3:4;
   }else if(d2<=(near+(current===0?5:0))**2)level=0;
   else level=d2<=(far+(current<2?5:0))**2?1:2;
   if(tile.level!==level){
    tile.levels[level]??=reducedView(tile.levels[0],shared[level-1]);
    tile.mesh.geometry=tile.levels[level];
    tile.level=level;
   }
  }
 }
 function dispose(){
  // Called immediately before scene disposal. The normal scene traversal
  // owns the original geometry and material; we own only the extra views.
  for(const {mesh,levels} of tiles){
   mesh.geometry=levels[0];
   for(let i=1;i<levels.length;i++)levels[i]?.dispose();
  }
  if(ridge){
   ridge.mesh.geometry=ridge.full;
   ridge.view?.dispose();
   ridge=undefined;
  }
  tiles.length=0;
 }
 function original(mesh){return ridge?.mesh===mesh?ridge.full:tiles.find(t=>t.mesh===mesh)?.levels[0]}
 return {add,update,dispose,original};
}
