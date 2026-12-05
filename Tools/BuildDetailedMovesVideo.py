"""Add readable move explanations to a verified Unity combat capture."""
from pathlib import Path
import csv,json,re,subprocess,textwrap,sys
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[1]
SRC=Path(sys.argv[1]) if len(sys.argv)>1 else ROOT/'Artifacts/AllAttacksReview/20261029_084210'
OUT=ROOT/'Artifacts/CompleteMovesGuide';OUT.mkdir(exist_ok=True)
FF=str(ROOT/'Artifacts/VideoReviewTools/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe')
assert (SRC/'verification.txt').read_text().startswith('PASS:')
rows=[]
for line in (SRC/'attack-table.md').read_text(encoding='utf-8-sig').splitlines():
    if line.startswith('| ') and not line.startswith('| Mode'):
        rows.append([s.strip() for s in line.strip('|').split('|')])
animations=[line.split('\t') for line in (SRC/'animations.tsv').read_text(encoding='utf-8-sig').splitlines()]
spans={}; count=0
for e in csv.DictReader((SRC/'events.csv').open()):
    n,f=int(e['entry']),int(e['frame']);count+=1
    if n>=0: spans.setdefault(n,[f,f])[1]=f
fonts={s:ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',s) for s in [20,24,28,36,46]}
def value(data,key,default='0'):
    m=re.search(r'^  '+key+r': (.+)$',data,re.M); return m[1] if m else default
def describe(name,kind):
    if kind=='bowUnequip': return 'Press Q again or Escape while aiming to play the bow unequip animation. The bow hides midway through the clip, then the previous weapon mode returns. Hits, death and menu interruption still cancel immediately.'
    if 'Counter' in name or kind=='counter': return 'Timed defense turns the incoming hit into an automatic riposte. The player does not press a separate counter button. Armed variants are chosen randomly; unarmed uses the kick.'
    if 'finisher' in name: return 'Second attack of an unlocked two-input axe combo. Release movement first: directional attacks take priority. The footage isolates this finisher for animation coverage.'
    if 'Light 2' in name or 'Light 3' in name: return 'Legacy assigned light slot, sharing the neutral light animation. No distinct key sequence reaches this slot through the current combo router. Fixture preview only.'
    if 'Block' in name: return 'Hold guard to defend. Raise guard shortly before impact to parry. Holding it too long gives a normal block, with stamina drain and reduced damage. Guard can break when stamina runs out.'
    if 'dodge' in name.lower(): return 'Roll away from danger using movement direction. Invulnerability applies only within the move asset window, not for the entire roll. The dodge animation is shared across weapon modes.'
    if 'jump' in name.lower(): return 'Unarmed grounded jump. Takeoff, airborne and landing states follow the character motor. This is movement, with no jump attack assigned.'
    if 'Pick up' in name: return 'Stand near an available light object and press pickup. The object attaches to the hand. Pickup does not throw it; aiming and release use separate controls.'
    if 'Throw' in name: return 'While holding a light object, aim with Q and release with T. The shared release control changes to THROW. Q again or Escape cancels aim while keeping the object.'
    if 'Equip' in name or 'Unequip' in name: return 'Switch between axe and fists. The weapon changes hands during the animation. Switching is rejected while busy, guarding, aiming or holding a prop. Axe combat is disabled in Chapter 1.'
    if 'fire arrow' in name: return 'Aim near a fire source to ignite the arrow automatically, then release. Ignition is contextual; there is no separate fire-arrow button.'
    if 'Aim + walk' in name: return 'Keep aiming while moving. The bow holds its drawn pose while lower-body locomotion continues. Aim persists until cancelled or another allowed action changes it.'
    if '/ Aim' in name: return 'Enter bow aim and draw the string. Hold the aiming pose to line up the shot. Press Q again or Escape to cancel. T releases only when the bow is ready.'
    if '/ Shoot' in name: return 'Release a drawn arrow toward the aim target. Projectile collision is swept between frames. The release animation recovers before the next shot.'
    if 'Unarmed / Light' in name: return 'A quick close-range punch using a body hit volume. This is the only unarmed light attack. Unarmed has no combo branches or queued follow-up attacks.'
    if 'Unarmed / Heavy' in name: return 'A heavier roundhouse kick using a body hit volume. This is the only unarmed heavy attack. Wait for recovery before another attack.'
    return 'Axe strike selected by attack type and held movement direction. Damage only applies during the configured strike windows. Reach, recovery and movement can differ even when clips are shared.'
guide=['# Tapasya move guide','', f'{len(rows)} verified player combat demonstrations, recorded 29 October 2026. Covers player attacks, directional variants, counters, defense, equipment, bow, jump, dodge and props. Enemy-specific animations and every imported unused clip are not demonstrated in this video.','', 'Default controls can be overridden by saved rebinding. Chapter 1 disables axe switching and visuals; fists remain available. Footage comes from the combat arena.','', 'Counters: raise RMB within 0.28 seconds before a blockable impact; parry cooldown is 0.6 seconds and impact hold is 0.16 seconds. Guard pose must be ready. The fixture selects each counter variant so both are visible. Guard requires at least 20 stamina by default.','', 'Combos: HH = Mountain breaker; LH = Rising cleave; HL = Retreating cleave. Unlock the corresponding upgrade, release directional movement, then queue the second attack during the first attack or its continuation window. Finisher footage is isolated, not a full input-chain verification.','']
panels=[]
for i,(row,anim) in enumerate(zip(rows,animations)):
    name,keys,clip,frames,fps,seconds=row
    kind=anim[2];details=describe(name,kind)
    extra=''
    if kind.endswith('.asset'):
        data=(ROOT/kind).read_text(encoding='utf-8-sig')
        extra=f"Damage: {value(data,'damage')}   Speed: {value(data,'playbackSpeed','1')}x\nStrike window: {float(value(data,'hitStart'))*100:.0f}-{float(value(data,'hitEnd'))*100:.0f}% of clip\nCombo window: {float(value(data,'comboStart'))*100:.0f}-{float(value(data,'comboEnd'))*100:.0f}%\nKnockback: {value(data,'knockbackDistance')} m\nKnockdown: {value(data,'knockdownDuration')} s"
        windows=re.findall(r'  - start: ([\d.]+)\n    end: ([\d.]+)',data)
        if windows: extra+='\nExtra strike phases: '+', '.join(f'{float(a)*100:.0f}-{float(b)*100:.0f}%' for a,b in windows)
        if value(data,'unblockable')=='1':extra+='\nUnblockable strike'
        if value(data,'dualAxes')=='1':extra+=' / dual axes'
    t=spans[i][0]/30
    guide += [f'## {i+1:02d}. {name}',f'Video: {int(t//60):02d}:{t%60:05.2f} · Trigger: **{keys}**','',details,'',f'Clip: `{clip}` · Source: {frames} frames at {fps} FPS · Nominal playback: {seconds}s.', '', extra.replace('\n','  \n'),'',f'Asset / action: `{kind}`','']
    im=Image.new('RGB',(1920,1080),'#101820');d=ImageDraw.Draw(im)
    d.rectangle((0,0,1920,10),fill='#d49b4c'); d.text((36,34),'TAPASYA  /  COMBAT MOVE GUIDE',font=fonts[28],fill='#d49b4c')
    d.text((36,86),f'{i+1:02d} / {len(rows):02d}   '+name.replace('Remaining / ','')[:80],font=fonts[36],fill='white')
    d.rectangle((1340,165,1884,1038),fill='#1c2935')
    y=190
    def write(label,txt,size=24):
        global y
        d.text((1360,y),label,font=fonts[20],fill='#d49b4c');y+=32
        for para in txt.split('\n'):
            for line in textwrap.wrap(para,width=38 if size==24 else 44):
                d.text((1360,y),line,font=fonts[size],fill='#edf3f7');y+=size+9
        y+=22
    write('TRIGGER',keys);write('WHAT IT DOES',details,20)
    write('ANIMATION',f'{clip}\n{frames} source frames / {fps} FPS\n{seconds}s nominal playback',20)
    if extra: write('MOVE DATA',extra,20)
    d.text((36,938),'LMB = Light   E = Heavy   RMB = Guard   R = Axe / Fists',font=fonts[24],fill='white')
    d.text((36,979),'W/A/S/D = Direction   Ctrl = Dodge   Space = Jump   F = Pickup   Q = Aim   T = Release',font=fonts[20],fill='#b7c7d5')
    panels.append(im)
(OUT/'move-guide.md').write_text('\n'.join(guide),encoding='utf-8')
(OUT/'chapters.txt').write_text('\n'.join(f'{spans[i][0]/30:.3f} {r[0]}' for i,r in enumerate(rows)),encoding='utf-8')
decode=subprocess.Popen([FF,'-v','error','-i',str(SRC/'all-attacks-hitboxes.mp4'),'-f','rawvideo','-pix_fmt','rgb24','-'],stdout=subprocess.PIPE)
encode=subprocess.Popen([FF,'-y','-v','error','-f','rawvideo','-pix_fmt','rgb24','-s','1920x1080','-r','30','-i','-','-c:v','libx264','-preset','fast','-crf','21','-pix_fmt','yuv420p','-movflags','+faststart',str(OUT/'all-moves-explained.mp4')],stdin=subprocess.PIPE)
current=0;n=0
while True:
    raw=decode.stdout.read(1280*720*3)
    if not raw: break
    if len(raw)!=1280*720*3: raise RuntimeError('Truncated frame')
    while current+1<len(rows) and n>=spans[current+1][0]:current+=1
    im=panels[current].copy();im.paste(Image.frombytes('RGB',(1280,720),raw),(36,180))
    encode.stdin.write(im.tobytes())
    if n in [spans[j][0]+25 for j in [5,16,20,26]]:im.save(OUT/f'preview-{current:02d}.jpg')
    n+=1
encode.stdin.close();assert encode.wait()==0;assert decode.wait()==0
assert n==count,(n,count)
(OUT/'validation.json').write_text(json.dumps({'frames':n,'fps':30,'seconds':n/30,'demonstrations':len(rows),'sourceVerification':(SRC/'verification.txt').read_text().splitlines()[0]},indent=2))
print(f'Created {n} frames, {len(rows)} demonstrations')
