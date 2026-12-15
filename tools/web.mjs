import fs from 'node:fs';
const read=p=>fs.readFileSync(p,'utf8');
const moduleUri=code=>'data:text/javascript;base64,'+Buffer.from(code).toString('base64');
const imports={
 'three/core':moduleUri(read('web/vendor/three.core.js')),
 three:moduleUri(read('web/vendor/three.module.js').replaceAll("'./three.core.js'","'three/core'")),
 world:moduleUri(read('tools/valley.mjs'))
};
const tracks=Object.fromEntries(fs.readdirSync('game/Data').filter(s=>s.endsWith('.wav')).map(s=>[s.slice(0,-4),'data:audio/wav;base64,'+fs.readFileSync('game/Data/'+s).toString('base64')]));
const catalog=read('game/Data/locale.txt');
const field=read('game/Data/fieldnotes.txt');
const play=read('web/play.mjs').replace("'./vendor/three.module.js'", "'three'").replace("'../tools/valley.mjs'", "'world'");
const html=read('web/index.html').replace('<head>','<head><meta name="version" content="'+JSON.parse(read('game/Data/release.json')).tag+'">').replace('<!-- importmap -->',()=>'<script type="importmap">'+JSON.stringify({imports})+'</script>')
 .replace(/<script type="module">import .*<\/script>/,()=>'<script>window.emberCatalog='+JSON.stringify(catalog)+';window.emberField='+JSON.stringify(field)+';window.tracks='+JSON.stringify(tracks)+'</script><script type="module">'+play+'\nstart();</script>')
 .replace('</body>',()=>'<!-- '+read('web/vendor/LICENSE')+' -->\n</body>');
fs.mkdirSync('build',{recursive:true});fs.writeFileSync('build/Ember.html',html);
