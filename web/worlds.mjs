// Cache survey data only. Meshes, materials, fruit timers and animal poses
// belong to the live scene. City and Copperwood use distinct destination IDs.
function spawn(){
 if(!globalThis.emberWorldWorker)return new Worker(new URL('./worldworker.mjs',import.meta.url),{type:'module'});
 // file:// cannot fetch a sibling module. The standalone page embeds the
 // same entry point and dependencies as a single self-contained script.
 const url=URL.createObjectURL(new Blob([globalThis.emberWorldWorker],{type:'text/javascript'}));
 try{
  const worker=new Worker(url);
  const release=()=>URL.revokeObjectURL(url);
  worker.addEventListener('message',release,{once:true});
  worker.addEventListener('error',release,{once:true});
  worker.release=release;
  return worker;
 }catch(error){URL.revokeObjectURL(url);throw error}
}
export function worldShelf({cityId,generate,packWorld,unpackWorld,light,launch=spawn}){
 const cache=new Map();
 const memory=globalThis.navigator?.deviceMemory;
 const low=light||memory<=2;
 const limit=low?2:memory>=8?cityId+1:3;
 let worker,job,waiting,timer,active,disabled=typeof Worker==='undefined';
 function store(id,data){
  cache.delete(id);cache.set(id,data);
  if(cache.size>limit){
   for(const key of cache.keys())if(key!==active&&key!==id){cache.delete(key);break}
  }
 }
 function here(id){
  // Keep the original synchronous path when the platform blocks workers.
  const k=id===cityId?1:id,city=id===cityId;
  if(!cache.has(id)){
   const world=generate(k,city);
   store(id,packWorld(world).world);
  }
  const packet=cache.get(id);store(id,packet);
  return unpackWorld(packet);
 }
 function stop(){
  clearTimeout(timer);
  worker?.release?.();worker?.terminate();worker=job=undefined;
 }
 function fallback(){
  stop();disabled=true;
  const next=waiting;waiting=null;
  next?.done(here(next.id));
 }
 function request(id){
  if(disabled||cache.has(id)||job===id)return;
  if(job!=null){
   if(!waiting)return;
   stop(); // A deliberate trip takes priority over an unrelated prediction.
  }
  clearTimeout(timer);
  try{
   if(!worker){
    const w=worker=launch();
    w.onmessage=({data})=>{
     if(w!==worker||data.id!==job)return;
     job=undefined;
     store(data.id,data.world);
     if(waiting){
      const next=waiting;waiting=null;
      next.done(here(next.id));
     }
     fill();
    };
    w.onerror=w.onmessageerror=e=>{
     if(w!==worker)return;
     e.preventDefault?.();fallback();
    };
   }
   job=id;worker.postMessage({id,k:id===cityId?1:id,city:id===cityId});
   timer=setTimeout(fallback,12000);
  }catch{fallback()}
 }
 function fill(){
  if(disabled||job!=null)return;
  clearTimeout(timer);
  if(!document.hidden&&cache.size<limit){
   const order=[(active+1)%cityId,cityId,...Array.from({length:cityId},(_,i)=>i)];
   const id=order.find(i=>i!==active&&!cache.has(i));
   if(id!=null){request(id);return}
  }
  // Release the generator's scratch buffers once the bounded cache is full.
  timer=setTimeout(stop,low?400:1600);
 }
 function visit(id,done){
  if(disabled||cache.has(id))return done(here(id));
  waiting={id,done};request(id);
 }
 return {
  here,visit,
  start(id){if(!low&&navigator.hardwareConcurrency>=6){active=id;fill()}},
  arrived(id){active=id;fill()},
  anticipate(id){if(!waiting&&id!==active)request(id)},
  resume:fill
 };
}
