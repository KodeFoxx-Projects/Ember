// Ember 0.2 / 0.3. No shell, no passwords and no implicit submission.
import {spawnSync} from 'node:child_process';
import {openSync,readSync,closeSync,realpathSync,lstatSync,readdirSync,mkdirSync,writeFileSync,unlinkSync,existsSync} from 'node:fs';
import {basename,dirname,join,relative,resolve,sep} from 'node:path';
import {fileURLToPath} from 'node:url';
import {checkDeployment} from './deployment.mjs';

const [mode='audit',input='build/Ember.app',destination,option]=process.argv.slice(2);
const host=fileURLToPath(new URL('./host.entitlements',import.meta.url));
const godot='Contents/Resources/Godot_mono.app';
const engine=godot+'/Contents/MacOS/Godot';
const cli='Contents/Resources/dotnet/dotnet';
const launcher='Contents/MacOS/Ember';
// Apple TN3127. Require both the Developer ID issuer and the Application leaf.
const developer='anchor apple generic and certificate 1[field.1.2.840.113635.100.6.2.6] exists and certificate leaf[field.1.2.840.113635.100.6.1.13] exists';
const magic=new Set(['feedface','feedfacf','cefaedfe','cffaedfe','cafebabe','cafebabf','bebafeca','bfbafeca']);

function requireThat(condition,message){if(!condition)throw Error(message)}
function invoke(tool,...args){
  const path=tool==='spctl'?'/usr/sbin/spctl':'/usr/bin/'+tool;
  const r=spawnSync(path,args,{encoding:'utf8',env:{...process.env,LC_ALL:'C'}});
  if(r.error)throw r.error;
  return r;
}
function run(tool,...args){
  const r=invoke(tool,...args);
  requireThat(r.status===0,r.stderr.trim()||r.stdout.trim()||tool+' mislukt');
  return r.stdout;
}
function inventory(root){
  const files=[];
  function walk(dir){
    for(const entry of readdirSync(dir,{withFileTypes:true})){
      const path=join(dir,entry.name);
      const name=relative(root,path);
      if(entry.isDirectory()){
        const runtime='Contents/Resources/dotnet/shared/Microsoft.NETCore.App';
        requireThat(name===godot||name===runtime||!/\.(app|framework|bundle|xpc|appex)$/i.test(name),'Onbekende geneste bundel '+name);
        walk(path);
      }else{
        requireThat(entry.isFile(),'Onverwachte link of speciaal bestand '+name);
        const fd=openSync(path,'r');
        try{
          const head=Buffer.alloc(4);
          if(readSync(fd,head)===4&&magic.has(head.toString('hex')))files.push(name);
        }finally{closeSync(fd)}
      }
    }
  }
  walk(root);
  for(const name of [launcher,engine,cli])requireThat(files.includes(name),'Ontbrekende host '+name);
  for(const item of [launcher,engine]){
    const plist=join(root,dirname(dirname(item)),'Info.plist');
    requireThat(run('plutil','-extract','CFBundleExecutable','raw',plist).trim()===basename(item),'Onverwachte hoofdapp '+item);
  }
  requireThat(run('plutil','-extract','CFBundleIdentifier','raw',join(root,'Contents/Info.plist')).trim()==='be.ember.foxvalley','Geen Ember-app');
  return files.sort();
}
function audit(root,distribution=false){
  const files=inventory(root);
  const minimum=run('plutil','-extract','LSMinimumSystemVersion','raw',join(root,'Contents/Info.plist')).trim();
  const nested=run('plutil','-extract','LSMinimumSystemVersion','raw',join(root,godot,'Contents/Info.plist')).trim();
  checkDeployment(root,files,minimum,nested);
  let failed=0,local=0,team;
  for(const name of [...files,godot,'.']){
    const path=join(root,name);
    try{
      run('codesign','--verify','--strict','--all-architectures',...(name==='.'||name===godot?['--deep']:[]),
        ...(distribution?['-R='+developer]:[]),path);
      const details=invoke('codesign','--display','--verbose=3',path).stderr;
      const owner=/^TeamIdentifier=(\w{10})$/m.exec(details)?.[1];
      const adhoc=details.includes('Signature=adhoc');
      if(adhoc&&name!=='.'&&name!==godot)local++;
      if(distribution){
        team??=owner;
        requireThat(team&&owner===team&&/^Authority=Developer ID Application:/m.test(details)
          &&/^Timestamp=/m.test(details)&&/flags=.*runtime/.test(details),'Developer ID, team, timestamp of Hardened Runtime ontbreekt');
        const rights=run('codesign','--display','--xml','--entitlements','-',path);
        requireThat(!rights.includes('com.apple.security.get-task-allow'),'Debug-entitlement aanwezig');
        if(name===engine||name===cli)
          requireThat(/<key>com\.apple\.security\.cs\.allow-jit<\/key>\s*<true\s*\/>/.test(rights),'JIT ontbreekt');
      }
      console.log('OK',adhoc?'ad hoc':owner??'ondertekend',name);
    }catch(error){failed++;console.error('FOUT',name,error.message)}
  }
  console.log(files.length+' Mach-O-bestanden, '+local+' ad hoc, 2 appbundels, '+failed+' fouten.');
  requireThat(!failed,'Controle mislukt.');
  return files;
}
function sign(root,files,identity){
  const flags=['--force','--sign',identity,'--options','runtime','--timestamp'];
  const jit=['--entitlements',host];
  // An old ticket belongs to the upstream signature. Only touch this stage.
  for(const bundle of [root,join(root,godot)]){
    const ticket=join(bundle,'Contents/CodeResources');
    if(existsSync(ticket))unlinkSync(ticket);
  }
  for(const name of files){
    if(name===launcher||name===engine||name===cli)continue;
    run('codesign',...flags,join(root,name));
  }
  run('codesign',...flags,...jit,join(root,cli));
  run('codesign',...flags,...jit,join(root,godot));
  run('codesign',...flags,root);
  audit(root,true);
}
function notarize(root,output,profile){
  const auth=['--keychain-profile',profile];
  const zip=file=>run('ditto','-c','-k','--keepParent',root,join(output,file));
  zip('submission.zip');
  const response=invoke('xcrun','notarytool','submit',join(output,'submission.zip'),...auth,'--wait','--output-format','json');
  writeFileSync(join(output,'submission.json'),response.stdout);
  requireThat(response.stdout.trim(),response.stderr||'Geen ontvangstbewijs van Apple.');
  const result=JSON.parse(response.stdout);
  requireThat(/^[a-f0-9-]{36}$/i.test(result.id),'Ongeldig inzendnummer.');
  console.log('Apple',result.id,result.status);
  run('xcrun','notarytool','log',result.id,...auth,join(output,'notary-log.json'));
  requireThat(response.status===0&&result.status==='Accepted','Apple heeft de inzending niet aanvaard. Zie notary-log.json.');
  run('xcrun','stapler','staple',root);
  run('xcrun','stapler','validate',root);
  audit(root,true);
  run('spctl','--assess','--type','execute','--verbose=4',root);
  zip('Ember-notarized.zip');
}
function main(){
  requireThat(process.platform==='darwin','Alleen voor macOS.');
  const argc=process.argv.length-2;
  requireThat((mode==='audit'&&argc<=2)||(['sign','notarize'].includes(mode)&&argc===4),
    'Gebruik: node tools/mac/sign.mjs audit APP | sign APP NIEUWE_MAP SHA1 | notarize APP NIEUWE_MAP PROFIEL');
  requireThat(lstatSync(input).isDirectory(),'Gebruik een gewone appmap.');
  const source=realpathSync(input);
  if(mode==='audit')return audit(source);
  if(mode==='sign'){
    requireThat(/^[a-f0-9]{40}$/i.test(option),'Geef de volledige SHA-1 van een Developer ID Application-identiteit.');
    const identities=run('security','find-identity','-v','-p','codesigning');
    requireThat(identities.split('\n').some(line=>line.toUpperCase().includes(option.toUpperCase()+' "DEVELOPER ID APPLICATION:')),
      'Geen geldige Developer ID Application-identiteit met deze SHA-1.');
  }
  if(mode==='notarize'){
    requireThat(/^[A-Za-z0-9][A-Za-z0-9._-]*$/.test(option),'Geef een profielnaam uit Sleutelhangertoegang.');
    run('xcrun','--find','notarytool');run('xcrun','--find','stapler');
  }
  const path=resolve(destination);
  const output=join(realpathSync(dirname(path)),basename(path));
  requireThat(!output.toLowerCase().startsWith(source.toLowerCase()+sep),'De uitvoer moet buiten de bronapp staan.');
  audit(source,mode==='notarize');
  mkdirSync(output,{mode:0o700});
  const root=join(output,'Ember.app');
  run('ditto',source,root);
  const files=audit(root,mode==='notarize');
  if(mode==='notarize')notarize(root,output,option);
  else sign(root,files,option);
  console.log(root);
}
try{main()}catch(error){console.error(error.message);process.exitCode=1}
