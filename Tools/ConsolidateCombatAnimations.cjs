const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
function walk(dir) {
  return fs.readdirSync(dir, {withFileTypes:true}).flatMap(e => e.isDirectory() ? walk(`${dir}/${e.name}`) : [`${dir}/${e.name}`]);
}
const base = 'Assets/Animations/Player/Combat';
const moves = [];
for (const from of walk('Assets/Animations/Player').filter(p => /\.(fbx|anim)$/i.test(p))) {
  let category;
  if (from.startsWith(`${base}/Axe/`)) category = 'Parashu';
  else if (from.startsWith(`${base}/Unarmed/`)) category = 'Unarmed';
  else if (from.startsWith(`${base}/Archery/`) || (from.includes('/Equipment/') && path.basename(from).includes('Bow'))) category = 'Bow';
  else if (from.includes('/Equipment/') && path.basename(from).includes('Underarm')) category = 'Parashu';
  if (!category) continue;
  const to = `${base}/${category}/${path.basename(from)}`;
  if (from !== to) moves.push({from,to,meta:fs.readFileSync(from+'.meta','utf8')});
}
for (const {from,to} of moves) {
  if (!fs.existsSync(from+'.meta') || fs.existsSync(to) || fs.existsSync(to+'.meta')) throw Error(`Unsafe destination: ${to}`);
}
for (const {from,to} of moves) {
  const folder = path.dirname(to);
  if (!fs.existsSync(folder)) {
    fs.mkdirSync(folder, {recursive:true});
    fs.writeFileSync(folder+'.meta', `fileFormatVersion: 2\nguid: ${crypto.randomBytes(16).toString('hex')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
  }
  fs.renameSync(from,to); fs.renameSync(from+'.meta',to+'.meta');
}
const updated = [];
for (const dir of ['Assets','Tools','Documentation']) for (const p of walk(dir)) {
  if (!/\.(cs|md|ps1|py|json|tsv|cjs)$/i.test(p) || p.endsWith('/ConsolidateCombatAnimations.cjs')) continue;
  const old = fs.readFileSync(p,'utf8'); let next = old;
  for (const {from,to} of moves) next = next.replaceAll(from,to);
  if (old !== next) { fs.writeFileSync(p,next); updated.push(p); }
}
for (const {to,meta} of moves) if (fs.readFileSync(to+'.meta','utf8') !== meta) throw Error(`Metadata changed: ${to}`);
fs.mkdirSync('Artifacts/PlayerAnimationOrganization',{recursive:true});
fs.writeFileSync('Artifacts/PlayerAnimationOrganization/consolidated.json',JSON.stringify({moves:moves.map(({from,to})=>({from,to})),updated},null,2));
console.log(`Moved ${moves.length} animation assets; original metadata preserved. Updated ${updated.length} path consumers.`);
