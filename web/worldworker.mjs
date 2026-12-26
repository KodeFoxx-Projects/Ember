import {generate,packWorld} from '../tools/valley.mjs';

// One job at a time. Transfer the underlying arrays rather than copying the
// terrain or sharing a mutable scene with the renderer.
self.onmessage=({data:{id,k,city}})=>{
 const {world,buffers}=packWorld(generate(k,city));
 self.postMessage({id,world},buffers);
};
