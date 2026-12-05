"""Trace serialized asset references into the animation archive (read-only)."""
from pathlib import Path
import re, json
root=Path(__file__).resolve().parents[1]
assets=root/'Assets'
guid_paths={}
for p in assets.rglob('*.meta'):
    m=re.search(r'^guid: (\w+)',p.read_text(errors='ignore'),re.M)
    if m: guid_paths[m[1]]=p.with_suffix('')
archive={g:p for g,p in guid_paths.items() if 'AnimationArchive' in p.parts and p.is_file()}
refs={g:[] for g in archive}
for p in assets.rglob('*'):
    if p.suffix not in {'.controller','.overrideController','.asset','.prefab','.unity','.anim','.meta'}: continue
    if 'AnimationArchive' in p.parts: continue
    data=p.read_text(errors='ignore')
    for g in set(re.findall(r'guid: ([a-f0-9]{32})',data)) & archive.keys():
        refs[g].append(str(p.relative_to(root)).replace('\\','/'))
report=[{'path':str(p.relative_to(root)).replace('\\','/'),'guid':g,'references':refs[g]} for g,p in archive.items()]
out=root/'Artifacts/AnimationArchiveAudit';out.mkdir(exist_ok=True)
(out/'references.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report,indent=2))
