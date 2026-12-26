import assert from 'node:assert/strict';
import * as T from '../web/vendor/three.module.js';
import {vegetation} from '../web/vegetation.mjs';
import {resolution} from '../web/resolution.mjs';
const auto=resolution();
const frames=(n,dt)=>{let changes=0;while(n-->0)if(auto.step(dt))changes++;return changes};
assert.equal(frames(180,1/60),0);
assert.equal(frames(1,.8),0);
assert.equal(frames(48,1/30),1);
assert.equal(auto.scale(2),.83);
assert.equal(frames(60,1/30),1);
assert.equal(auto.scale(2),.67);
assert.deepEqual([0,1,3].map(q=>auto.scale(q)),[.67,.83,1]);
assert.equal(frames(300,1/60),0);
assert.equal(frames(1800,1/60),4);
assert.equal(auto.scale(2),1);
const stalled=resolution();
assert.equal(stalled.step(.75),false);
assert.equal(stalled.step(1/60),false);
for(let i=0;i<9;i++)stalled.step(.22);
assert.equal(stalled.scale(2),.4,'even a series of 220ms frames triggers automatic detail reduction');
for(let i=0;i<480;i++)stalled.step(1/60);
assert.equal(stalled.scale(2),.5);
assert.equal(auto.ratio(2,3840,2160,2,false),1,'cap supersampling on very large displays');
assert.equal(auto.ratio(3,3840,2160,2,false),2,'manual native resolution');
assert.equal(auto.ratio(0,1280,720,1,false),.67);
const noGPU=resolution(true);
assert.equal(noGPU.scale(2),.4);
assert.equal(noGPU.scale(3),1);
const softwareWidth=()=>Math.round(1920*noGPU.ratio(2,1920,1080,1,false));
assert.equal(softwareWidth(),640);
for(let i=0;i<35;i++)noGPU.step(.05);
assert.equal(softwareWidth(),384);
assert.equal(noGPU.scale(2),.4,'preserve nearby landmarks');
assert.equal(noGPU.ratio(3,1920,1080,1,false),1);
for(let i=0;i<1800;i++)noGPU.step(1/60);
assert.equal(softwareWidth(),928);
assert.equal(noGPU.scale(2),.58,'software auto never promotes to the expensive geometry');

const scene=new T.Scene(),light=new T.DirectionalLight();
light.castShadow=true;
light.position.set(0,20,1);
Object.assign(light.shadow.camera,{left:-36,right:36,top:36,bottom:-36});
light.shadow.camera.updateProjectionMatrix();
const cam=new T.PerspectiveCamera(54,1,.045,240);
const plants=vegetation(T,scene,light),mat=new T.MeshLambertMaterial();
plants.add(new T.BoxGeometry(),new T.OctahedronGeometry(),mat,
 [[0,0,-6,1,0],[0,0,6,1,0],[0,0,-60,1,0],[0,0,-170,1,0]],false);
const [near,far,shadow]=scene.children;
function check(z){
 plants.update(cam,0,0);
 assert.equal(near.count,1);
 assert.equal(near.instanceMatrix.array[14],z);
 assert.equal(shadow.count,2,'a tree behind the camera still casts its shadow');
 assert(shadow.layers.test(light.shadow.camera.layers)&&!shadow.layers.test(cam.layers));
 assert(!near.castShadow&&near.receiveShadow);
}
check(-6);assert.equal(far.count,1);
const version=near.instanceMatrix.version;
check(-6);assert.equal(near.instanceMatrix.version,version,'unchanged buffers are reused');
cam.rotation.y=Math.PI;check(6);assert.equal(far.visible,false);
cam.rotation.y=0;check(-6);assert.equal(far.count,1);
light.castShadow=false;plants.update(cam,0,0,.4);
assert(!shadow.visible&&!far.visible&&near.visible);
light.castShadow=true;check(-6);
// Cross a cell boundary and teleport to a previously distant patch.
// The wind-expanded bounds and matrices must still match ordinary input.
const patch=new T.Scene(),foliage=vegetation(T,patch,light);
const samples=[[0,0,-6,1,0],[0,0,-50,1,0],[0,0,-170,1,.6]];
foliage.add(new T.BoxGeometry(),null,mat,samples,true);
foliage.add(new T.BoxGeometry(),null,mat,Float64Array.from(samples.flat()),true);
for(const [z,count] of [[0,1],[-5,2],[-10,1],[-166,1],[0,1]]){
 cam.position.z=z;foliage.update(cam,0,z);
 const [a,b]=patch.children;
 assert.equal(a.count,count,'matrix coverage at '+z);
 assert.equal(b.count,a.count);
 assert.deepEqual(b.instanceMatrix.array.subarray(0,count*16),a.instanceMatrix.array.subarray(0,count*16));
 if(z===-166)assert.equal(a.instanceMatrix.array[14],-170);
}
console.log('Adaptive and fixed resolution, stalls, recovery, camera, trees, LOD, shadow and buffer reuse OK');
