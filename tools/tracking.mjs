// Run from the repository with an authenticated GitHub CLI. Reuse matching tickets and project.
import {execFileSync} from 'node:child_process';
import fs from 'node:fs';
const repo='KodeFoxx-Projects/Ember',owner=repo.split('/')[0],title='Ember · bèta';
const gh=(...args)=>execFileSync('gh',args,{encoding:'utf8'}).trim();
const tickets=JSON.parse(fs.readFileSync(new URL('../docs/tickets.json',import.meta.url)));
const mode=process.argv[2]||'list';
if(!['list','issues','board'].includes(mode))throw Error('Use list, issues or board');
if(mode==='list'){
 for(const ticket of tickets)console.log(ticket.title);
}else{
 const existing=JSON.parse(gh('issue','list','--repo',repo,'--state','all','--limit','500','--json','title,url'));
 const urls=tickets.map(ticket=>{
  const found=existing.find(t=>t.title===ticket.title);
  return found?.url||gh('issue','create','--repo',repo,'--title',ticket.title,'--body',ticket.body)
 });
 console.log(urls.join('\n'));
 if(mode==='board'){
  const all=JSON.parse(gh('project','list','--owner',owner,'--format','json','--limit','100')).projects;
  const project=all.find(p=>p.title===title)||JSON.parse(gh('project','create','--owner',owner,'--title',title,'--format','json'));
  gh('project','link',String(project.number),'--owner',owner,'--repo',repo);
  const items=JSON.parse(gh('project','item-list',String(project.number),'--owner',owner,'--format','json','--limit','500')).items;
  for(const url of urls)if(!items.some(i=>i.content?.url===url))gh('project','item-add',String(project.number),'--owner',owner,'--url',url);
  console.log(project.url||'https://github.com/orgs/'+owner+'/projects/'+project.number)
 }
}
