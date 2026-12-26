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

const scene=new T.Scene(),light=new T.DirectionalLight();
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
console.log('Adaptive and fixed resolution, stalls, recovery, camera, trees, LOD, shadow and buffer reuse OK');
