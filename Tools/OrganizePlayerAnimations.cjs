const fs = require('fs');
const path = require('path');
const root = process.cwd();
function walk(dir) { return fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(path.join(dir,e.name)):[path.join(dir,e.name)]); }
const files=walk('Assets').map(p=>p.replaceAll('\\','/'));
const byGuid=new Map();
for(const p of files.filter(p=>p.endsWith('.meta'))) { const m=fs.readFileSync(p,'utf8').match(/^guid: (\w+)/m); if(m) byGuid.set(m[1],p.slice(0,-5)); }
const controllers=['Assets/Animations/Player/ShastraCombat.controller','Assets/Animations/Player/Arena.overrideController'];
const moveAssets=files.filter(p=>p.endsWith('.asset') &&
  /^Assets\/(Tapasya\/Combat|Tapasya\/Resources|Resources)\//.test(p) &&
  /^  m_EditorClassIdentifier: .*::Tapasya\.Combat\.CombatMove\s*$/m.test(fs.readFileSync(p,'utf8')));
const used=new Set(), visited=new Set();
function trace(p) {
 if(visited.has(p))return; visited.add(p);
 const s=fs.readFileSync(p,'utf8');
 for(const m of s.matchAll(/guid: ([a-f0-9]{32})/g)) {
  const ref=byGuid.get(m[1]); if(!ref)continue;
  if(/\.(anim|fbx)$/i.test(ref))used.add(ref);
  else if(/\.(controller|overrideController|asset)$/i.test(ref))trace(ref);
 }
}
[...controllers, ...moveAssets].forEach(trace);
const current=files.filter(p=>p.startsWith('Assets/Animations/Player/')&&/\.(anim|fbx)$/i.test(p));
const sharedDependency=p=>p.startsWith('Assets/Animations/Enemies/');
const report={controllers,used:[...used].filter(p=>!sharedDependency(p)).sort(),incoming:[...used].filter(p=>!p.startsWith('Assets/Animations/Player/')&&!sharedDependency(p)).sort(),outgoing:current.filter(p=>!used.has(p)).sort()};
if (!process.argv.includes('--check')) {
 fs.mkdirSync('Artifacts/PlayerAnimationOrganization',{recursive:true});
 fs.writeFileSync('Artifacts/PlayerAnimationOrganization/plan.json',JSON.stringify(report,null,2));
}
console.log(JSON.stringify({used:report.used.length,incoming:report.incoming,outgoing:report.outgoing},null,2));
if(process.argv.includes('--check') && (report.incoming.length || report.outgoing.length)) {
 process.exitCode=1;
}
if(process.argv.includes('--apply')) {
 const moves=new Map();
 for(const p of report.incoming) {
  let folder;
  if(p.includes('Martial Art Animations Sample/')) folder='Combat/Unarmed/MartialArt/';
  else if(p.includes('Human Animations/Animations/Male/Combat/Bow/')) folder='Combat/Archery/HumanArcher/';
  else throw Error('Choose a player category before moving: '+p);
  moves.set(p,'Assets/Animations/Player/'+folder+path.basename(p));
 }
 for(const p of report.outgoing) moves.set(p,p.replace('Assets/Animations/Player/','Assets/AnimationArchive/Unused/Player/'));
 for(const [from,to] of moves) {
  if(!fs.existsSync(from+'.meta'))throw Error('Missing metadata: '+from);
  if(fs.existsSync(to)||fs.existsSync(to+'.meta'))throw Error('Destination exists: '+to);
  if(!path.resolve(to).startsWith(path.resolve('Assets')+path.sep))throw Error('Outside Assets');
 }
 function folder(p) {
  if(fs.existsSync(p))return;
  folder(path.dirname(p)); fs.mkdirSync(p);
  fs.writeFileSync(p+'.meta',`fileFormatVersion: 2\nguid: ${require('crypto').randomBytes(16).toString('hex')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
 }
 for(const [from,to] of moves) { folder(path.dirname(to));fs.renameSync(from,to);fs.renameSync(from+'.meta',to+'.meta'); }
 // Asset GUIDs remain unchanged; update textual path consumers as well.
 const changed=[];
 for(const dir of ['Assets','Tools','Documentation']) for(const p of walk(dir)) {
  if(!/\.(cs|md|ps1|py|json|tsv)$/i.test(p))continue;
  let old=fs.readFileSync(p,'utf8'), s=old;
  for(const [from,to] of moves)s=s.replaceAll(from,to);
  if(s!==old){fs.writeFileSync(p,s);changed.push(p.replaceAll('\\','/'));}
 }
 fs.writeFileSync('Artifacts/PlayerAnimationOrganization/moves.json',JSON.stringify({moves:[...moves].map(([from,to])=>({from,to})),updatedPathConsumers:changed},null,2));
 console.log(`Moved ${moves.size} animation assets with original metadata. Updated ${changed.length} path consumers.`);
}
if(process.argv.includes('--write-inventory')) {
 const rows=report.used.map(p=>`| ${path.posix.dirname(p).replace('Assets/Animations/Player/','')} | [${path.basename(p)}](<../${p}>) |`);
 fs.writeFileSync('Documentation/PlayerAnimationLocations.md',`# Player animation locations\n\nThe player Animator, Arena override, and combat move assets reference ${report.used.length} current animation source assets in \`Assets/Animations/Player\`. No unreferenced animation assets are kept in that folder. This includes all clips referenced by controller states and blend trees.\n\nUnused former player animations are preserved in \`Assets/AnimationArchive/Unused/Player\`. The shared Animator also references two clips kept in the enemy library. Moves preserve their original Unity GUIDs and clip IDs.\n\nRun \`node Tools/OrganizePlayerAnimations.cjs --check\` to audit the folder. Use \`--write-inventory\` to refresh this inventory.\n\n| Category | Animation file |\n|---|---|\n${rows.join('\n')}\n`);
}
if(process.argv.includes('--check')) {
 let clips=0;
 for(const p of report.used) {
  if(!fs.existsSync(p)||!fs.existsSync(p+'.meta'))throw Error('Missing asset or metadata: '+p);
  if(p.endsWith('.fbx')) {
   const meta=fs.readFileSync(p+'.meta','utf8');
   const guid=meta.match(/^guid: (\w+)/m)[1];
   const controllerText=[...visited].map(p=>fs.readFileSync(p,'utf8')).join('\n');
   for(const clip of meta.matchAll(/      name: (.+)\r?\n      takeName: .+\r?\n      internalID: (-?\d+)/g)) {
    let id=clip[2];
    if(id==='0') {
     const entry=[...meta.matchAll(/      74: (-?\d+)\r?\n    second: (.+)/g)].find(m=>m[2].trim()===clip[1].trim());
     if(!entry)throw Error(`Cannot resolve clip ID: ${p}: ${clip[1]}`);
     id=entry[1];
    }
    if(!controllerText.includes(`fileID: ${id}, guid: ${guid}`))throw Error(`Unused imported clip: ${p}: ${clip[1]}`);
   }
  }
  clips++;
 }
 console.log(`Verified ${clips} referenced animation assets. ${report.incoming.length} outside Player; ${report.outgoing.length} unreferenced inside Player.`);
}
