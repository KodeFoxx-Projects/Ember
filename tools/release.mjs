// Single-source beta version and release bundles. Run pack on Apple Silicon after both builds.
import fs from 'node:fs';
import {execFileSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';
process.chdir(fileURLToPath(new URL('../',import.meta.url)));
const mode=process.argv[2]||'check';
const meta='game/Data/release.json';
const read=p=>fs.readFileSync(p,'utf8');
const run=(exe,...args)=>execFileSync(exe,args,{stdio:'inherit'});
const prior=fs.existsSync(meta)?JSON.parse(read(meta)):null;
const version=mode==='stamp'?process.argv[3]||prior?.version:prior?.version;
assert(/^0\.[1-9]\d*$/.test(version),'Use node tools/release.mjs stamp 0.1');
const parts=new Intl.DateTimeFormat('sv-SE',{timeZone:'Europe/Brussels',year:'numeric',month:'2-digit',day:'2-digit',hour:'2-digit',minute:'2-digit',hourCycle:'h23'}).formatToParts(new Date());
const n=key=>parts.find(p=>p.type===key).value;
const build=mode==='stamp'?n('year')+n('month')+n('day')+'-'+n('hour')+n('minute'):prior.build;
assert(/^\d{8}-\d{4}$/.test(build));
const tag='v'+version+'-beta.'+build;
const info={version,channel:'beta',build,tag};
const branch='codex/release/'+version+'-beta';
const prefix='Ember-'+version+'-beta-'+build;
const days=Math.floor((Date.UTC(+build.slice(0,4),+build.slice(4,6)-1,+build.slice(6,8))-Date.UTC(2020,0,1))/86400000);
function sync(file,regexp,value){
 const current=read(file);
 assert(regexp.test(current),file);
 const next=current.replace(regexp,value);
 if(mode==='stamp')fs.writeFileSync(file,next);
 else assert.equal(next,current,'Stamp '+file+' first');
}
if(mode==='stamp'){
 if(prior)assert(+version.split('.')[1]>=+prior.version.split('.')[1],'Do not downgrade a beta');
 fs.writeFileSync(meta,JSON.stringify(info,null,2)+'\n');
}else assert.deepEqual(prior,info);
sync('game/Ember.csproj',/<Version>[^<]+<\/Version>/,'<Version>'+version+'.0-beta.'+build+'</Version>');
sync('tools/mac/Info.plist',/<key>CFBundleVersion<\/key><string>[^<]+<\/string>/,
 '<key>CFBundleVersion</key><string>'+days+'.'+Number(build.slice(9,11))+'.'+Number(build.slice(11))+'</string>');
sync('tools/mac/Info.plist',/<key>CFBundleShortVersionString<\/key><string>[^<]+<\/string>/,
 '<key>CFBundleShortVersionString</key><string>'+version+'.0</string>');
sync('tools/mac/Info.plist',/<key>EmberBuild<\/key><string>[^<]+<\/string>/,
 '<key>EmberBuild</key><string>'+build+'</string>');
if(mode==='branch')console.log(branch);
else if(mode==='draft')console.log('codex/draft/'+version+'-beta');
else if(mode==='verify-draft'){
 const draft=JSON.parse(read(process.argv[3]));
 assert(draft.isDraft&&draft.isPrerelease,'Expected a draft prerelease');
 assert.equal(draft.targetCommitish,process.env.GITHUB_SHA,'Unexpected commit');
 const out='build/releases/'+tag;
 const files=fs.readdirSync(out).sort();
 assert.equal(files.length,4);
 assert.deepEqual(draft.assets.map(a=>a.name).sort(),files);
 for(const a of draft.assets){
  const file=out+'/'+a.name;
  assert.equal(a.size,fs.statSync(file).size,a.name);
  if(a.digest)assert.equal(a.digest,'sha256:'+createHash('sha256').update(fs.readFileSync(file)).digest('hex'),a.name);
  console.log(a.name,a.size);
 }
 console.log('Verified draft',draft.url);
 if(process.env.GITHUB_STEP_SUMMARY)fs.appendFileSync(process.env.GITHUB_STEP_SUMMARY,
  '[Ember '+tag+' · concept met vier bestanden]('+draft.url+')\n');
}
else if(mode==='tag')console.log(tag);
else if(mode==='pack'){
 const out='build/releases/'+tag;
 fs.mkdirSync(out,{recursive:true});
 const app='build/Ember.app',pc='build/Ember-Windows-x64.zip';
 assert.equal(read(app+'/Contents/Resources/Valley/Data/release.json'),read(meta),'Rebuild Mac');
 assert.equal(execFileSync('unzip',['-p',pc,'Ember/Valley/Data/release.json'],{encoding:'utf8'}),read(meta),'Rebuild Windows');
 assert(read('build/Ember.html').includes(tag),'Rebuild web');
 run('codesign','--verify','--strict','--deep',app);
 const mac=prefix+'-macOS-arm64.zip',windows=prefix+'-Windows-x64.zip',web=prefix+'-Web.html';
 run('ditto','-c','-k','--sequesterRsrc','--keepParent',app,out+'/'+mac);
 fs.copyFileSync(pc,out+'/'+windows);
 fs.copyFileSync('build/Ember.html',out+'/'+web);
 for(const zip of [mac,windows])run('unzip','-tq',out+'/'+zip);
 const sums=[mac,windows,web].map(file=>createHash('sha256').update(fs.readFileSync(out+'/'+file)).digest('hex')+'  '+file);
 fs.writeFileSync(out+'/SHA256SUMS.txt',sums.join('\n')+'\n');
 console.log(out);
}else if(['check','stamp'].includes(mode))console.log('Ember',tag,branch);
else throw Error('Use stamp, check, tag, branch, draft, verify-draft or pack');
