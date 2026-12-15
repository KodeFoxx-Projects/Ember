// The web build keeps its original WAVs. Only package the desktop mix once.
import fs from 'node:fs';
import path from 'node:path';
const src='game/Data',dest=path.join(process.argv[2],'Data');
fs.cpSync(src,dest,{recursive:true,filter:file=>{
 if(path.basename(file)==='Ember.png')return false;
 if(!/^(music|zen|echo|harp|dawn|dusk|night|storm)\d\.wav$/.test(path.basename(file)))return true;
 const ogg=file.slice(0,-4)+'.ogg';
 return !fs.existsSync(ogg);
}});
fs.copyFileSync('build/Ember.png',path.join(dest,'Ember.png'));
