"""Build the attack controls table and visual index from a completed Unity capture."""
import csv
import re
import json
import struct
import sys
from pathlib import Path
from PIL import Image, ImageDraw

folder = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(Path('Artifacts/AllAttacksReview/latest.txt').read_text().strip())
verification = (folder / 'verification.txt').read_text()
if not verification.startswith('PASS:'):
    raise SystemExit('Capture has not completed successfully.')

rows = []
for line in (folder / 'attack-table.md').read_text(encoding='utf-8-sig').splitlines():
    if line.startswith('| '):
        cells = [c.strip() for c in line.strip('|').split('|')]
        if len(cells) >= 6 and cells[0] not in ('Mode / move', 'Move'):
            rows.append(cells[:6])

spans = {}
recorded_frames = 0
with (folder / 'events.csv').open(newline='') as f:
    for event in csv.DictReader(f):
        recorded_frames += 1
        index, frame = int(event['entry']), int(event['frame'])
        if index >= 0:
            spans.setdefault(index, [frame, frame])[1] = frame

for row in rows:
    if row[0] in ('Remaining / Axe / Light 2', 'Remaining / Axe / Light 3'):
        row[1] = 'Assigned legacy slot; no distinct key in current combo router'
    if row[0] == 'Remaining / Axe / HH finisher':
        row[0] = 'Armed / Mountain breaker finisher'
    if row[0] == 'Remaining / Axe / HL finisher':
        row[0] = 'Armed / Retreating cleave finisher'
    if row[0] == 'Remaining / Axe / LH finisher':
        row[0] = 'Armed / Rising cleave finisher'

def timestamp(frames):
    secs = frames / 30
    return f'{int(secs // 60):02d}:{secs % 60:06.3f}'

headers = ['Move', 'Default key sequence', 'Animation', 'Source frames', 'Source FPS', 'Playback seconds', 'Video start']
output = []
for i, row in enumerate(rows):
    output.append(row + [timestamp(spans[i][0])])

intro = '''# All attacks: controls and frame counts

Recorded live in MeleeEnemyArena at 1280 × 720, 30 FPS, with a moving arc camera and actual damage-query overlays. All frame counts below are source clip frames (clip duration × clip FPS), not the length of the demonstration segment. Playback seconds account for the CombatMove playback multiplier. Held guards, aim, and walking can last longer than their clips. Jump lists the takeoff clip, not the whole airborne action.

R equips/sheathe the axe. LMB is light; E is heavy; RMB holds guard. Hold W/A/S/D with an attack for a directional variant. Q toggles bow aim; T fires; Escape cancels aiming. Fire arrows ignite automatically near fire. The draw is 31 frames and the shot is 21 frames. Combo finishers require their tech-tree upgrade; enter the second attack during the first move or its continuation window. A successful timed RMB guard automatically chooses a counter variant.

The capture uses the normal light/heavy request methods for directional attacks, actual bow/projectile updates, and actual timed-parry handling. Assigned combo finishers and counter alternatives are isolated by the fixture so every animation is visible; this is animation coverage, not proof of a full unlocked combo input chain. The two legacy light slots are still captured but have no distinct input through the current combo router.

'''
if 'RangedAimRevision' in folder.parts:
    intro = '''# Bow aiming and object throwing

Pickup stays separate: F / gamepad X / PICK UP. Q / D-pad down / AIM toggles aim for the bow or held object. T / D-pad right / the shared release button shoots an arrow or throws the held object. The release button stays in the same place and changes its label and icon to THROW. Q again or Escape cancels object aim while retaining the object.

The bow uses the alternate Bow B draw and matching release clips. Object aiming uses an upper-body ready pose from ThrowObject, allowing walking while aiming. Source frame counts describe the whole clip; object aiming holds its halfway pose and throwing resumes from that pose, so its actual release sequence is shorter than the full source clip. Video: 1280 × 720, 30 FPS, moving arc camera.

Verified: normal/fire arrows, aim walking, separate pickup, held-object aiming and walking, cancel retaining the object, a damaging object throw, and the shared HUD release button's position/label/icon.

'''
text = intro + '| ' + ' | '.join(headers) + ' |\n' + '|---|---|---|---:|---:|---:|---|\n'
text += '\n'.join('| ' + ' | '.join(row) + ' |' for row in output)
text += '\n\nGamepad defaults: light = RB; heavy = RT; guard = LB; weapon toggle = D-pad up; aim bow/held object = D-pad down; shoot/throw = D-pad right; direction = left stick; dodge = B; jump = A; pickup = X. Saved player rebinding can override the mapped combat controls.\n\n' + verification.splitlines()[0] + '\n'
(folder / 'attack-table.md').write_text(text, encoding='utf-8')
with (folder / 'attack-table.csv').open('w', newline='', encoding='utf-8-sig') as f:
    writer = csv.writer(f)
    writer.writerow(headers)
    writer.writerows(output)
(folder / 'chapters.txt').write_text('\n'.join(f'{row[-1]} {row[0]}' for row in output), encoding='utf-8')

# Validate the completed MP4 container against the per-frame gameplay log.
video = (folder / 'all-attacks-hitboxes.mp4').read_bytes()
def boxes(start, end):
    while start + 8 <= end:
        size, kind = struct.unpack_from('>I4s', video, start)
        header = 8
        if size == 1:
            size = struct.unpack_from('>Q', video, start + 8)[0]
            header = 16
        if size == 0:
            size = end - start
        if size < header or start + size > end:
            raise ValueError('Incomplete MP4 box')
        yield kind, start + header, start + size
        start += size

metadata = {'gameplayFrames': recorded_frames, 'actions': len(rows), 'videoBytes': len(video)}
def inspect(start, end):
    for kind, body, stop in boxes(start, end):
        if kind in (b'moov', b'trak', b'mdia', b'minf', b'stbl'):
            inspect(body, stop)
        elif kind == b'mvhd':
            if video[body] == 0:
                scale, duration = struct.unpack_from('>II', video, body + 12)
            else:
                scale, duration = struct.unpack_from('>IQ', video, body + 20)
            metadata['videoSeconds'] = duration / scale
        elif kind == b'stsz':
            metadata['videoFrames'] = struct.unpack_from('>I', video, body + 8)[0]
        elif kind == b'tkhd':
            width, height = struct.unpack_from('>II', video, stop - 8)
            metadata['width'], metadata['height'] = width // 65536, height // 65536
inspect(0, len(video))
assert metadata['videoFrames'] == recorded_frames, metadata
assert abs(metadata['videoSeconds'] - recorded_frames / 30) < .1, metadata
assert len(rows) == len(spans), (len(rows), len(spans))
(folder / 'video-validation.json').write_text(json.dumps(metadata, indent=2), encoding='utf-8')

files = sorted(folder.glob('strike-*.png'))
if not files:
    files = sorted(f for f in folder.glob('sample-*.png') if re.fullmatch(r'sample-\d+', f.stem))
cols, width, height = 4, 480, 294
sheet = Image.new('RGB', (cols * width, ((len(files) + cols - 1) // cols) * height), '#15191d')
draw = ImageDraw.Draw(sheet)
for i, path in enumerate(files):
    image = Image.open(path).convert('RGB')
    image.thumbnail((width, 270))
    x, y = (i % cols) * width, (i // cols) * height
    sheet.paste(image, (x, y))
    entry = int(re.search(r'(?:strike|sample)-(\d+)', path.name)[1])
    draw.text((x + 6, y + 274), f'{entry + 1:02d} {rows[entry][0]}', fill='white')
sheet.save(folder / 'review-contact-sheet.jpg', quality=90)
print(verification.splitlines()[0])
print(f'Wrote {len(output)} table rows, chapters, and {len(files)} previews to {folder}')
