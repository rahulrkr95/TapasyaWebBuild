"""Package a verified combat recording with readable titles and MP4 chapters."""
from pathlib import Path
import csv, json, subprocess
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Artifacts/CombatShowcase'
SRC = Path((OUT / 'latest.txt').read_text().strip())
FF = str(ROOT / 'Artifacts/VideoReviewTools/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe')
verification = (SRC / 'verification.txt').read_text()
assert verification.startswith('PASS:'), verification
entries = [line.split('\t') for line in (SRC / 'animations.tsv').read_text(encoding='utf-8-sig').splitlines()]
spans = {}
for row in csv.DictReader((SRC / 'events.csv').open()):
    i, frame = int(row['entry']), int(row['frame'])
    if i >= 0:
        spans.setdefault(i, [frame, frame])[1] = frame
assert len(spans) == len(entries)
font = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30)
small = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 21)
panels, titles = [], []
for i, (title, role, kind) in enumerate(entries):
    label = role.split(' | Clip:')[0]
    if kind == 'combo':
        label = title
    label = label.replace('Remaining / Axe / ', 'Armed / ').replace('Remaining moves / ', '')
    titles.append(label)
    panel = Image.new('RGB', (1280, 140), '#101820')
    d = ImageDraw.Draw(panel)
    d.rectangle((0, 0, 1280, 5), fill='#d49b4c')
    d.text((28, 17), f'TAPASYA  /  {i+1:02d} OF {len(entries):02d}', font=small, fill='#d49b4c')
    d.text((28, 51), label, font=font, fill='white')
    subtitle = role if kind == 'combo' else 'Timed guard → automatic counter' if kind == 'counter' else 'LMB: Light   E: Heavy   RMB: Guard   R: Axe / Fists   W/A/S/D: Direction'
    d.text((28, 100), subtitle, font=small, fill='#c1ccd7')
    panels.append(panel)
metadata = [';FFMETADATA1', 'title=Tapasya - Attacks, Counters and Combos']
chapters = []
for i, title in enumerate(titles):
    start = spans[i][0] if i else 0
    end = spans[i+1][0] if i+1 < len(entries) else spans[i][1]+1
    metadata += ['[CHAPTER]', 'TIMEBASE=1/30', f'START={start}', f'END={end}', 'title='+title]
    chapters.append(f'{start//1800:02d}:{start//30%60:02d}  {title}')
(OUT / 'chapters.txt').write_text('\n'.join(chapters), encoding='utf-8')
(OUT / 'chapters.ffmeta').write_text('\n'.join(metadata), encoding='utf-8')
decode = subprocess.Popen([FF, '-v', 'error', '-i', str(SRC/'all-attacks-hitboxes.mp4'), '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], stdout=subprocess.PIPE)
encode = subprocess.Popen([FF, '-y', '-v', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', '1280x720', '-r', '30', '-i', '-', '-i', str(OUT/'chapters.ffmeta'), '-map_metadata', '1', '-map_chapters', '1', '-c:v', 'libx264', '-preset', 'fast', '-crf', '19', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', str(OUT/'attacks-counters-combos.mp4')], stdin=subprocess.PIPE)
n = current = 0
while True:
    raw = decode.stdout.read(1280*720*3)
    if not raw: break
    assert len(raw) == 1280*720*3
    while current+1 < len(entries) and n >= spans[current+1][0]: current += 1
    im = Image.frombytes('RGB', (1280,720), raw)
    im.paste(panels[current], (0,0))
    encode.stdin.write(im.tobytes())
    if n == spans[current][0]+35 and current in (6, 12, 18, 27, 32):
        im.save(OUT/f'preview-{current:02d}.jpg')
    n += 1
encode.stdin.close()
assert encode.wait() == 0 and decode.wait() == 0
assert n == max(v[1] for v in spans.values())+1
(OUT/'verification.json').write_text(json.dumps(dict(demonstrations=len(entries), frames=n, fps=30, seconds=n/30, source=str(SRC), verification=verification.splitlines()[0]), indent=2))
print(f'Created {n/30:.2f}s video with {len(entries)} chapters')
