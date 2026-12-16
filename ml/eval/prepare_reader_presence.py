"""Prepare frozen v2 camera crops for A4020-E reader-presence training and regression.

Reads data/live/2026-11-15-ar and data/annotations/session3, and writes data/reader-v3/samples.pkl
plus review contact sheets.
"""
import sys, json, hashlib, pickle
from pathlib import Path
import numpy as np
import cv2
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT))
from ml.perception_service.readers.classical import ClassicalReader
from ml.perception_service.patches import rectify, pin_patches

out = ROOT / 'data/reader-v3'
out.mkdir(parents=True, exist_ok=True)
live = ROOT / 'data/live/2026-11-15-ar'
reader = ClassicalReader()
reader.reader_presence = None  # Reproduce v2 readings while preparing a new candidate.
cases = []
for p in sorted(live.glob('*_A4020E_*.json')):
    s = json.loads(p.read_text(encoding='utf-8'))
    if not '2026-11-15T20:14:11' <= s['saved'] <= '2026-11-15T20:22:03':
        continue
    fid = s['request']['frame_id']
    if not (338 <= fid <= 599) or not all(i['found'] for i in s['response']['items']):
        continue
    cases.append((str(fid), live / s['image_file'], s, None))
for p in sorted((ROOT / 'data/annotations/session3').glob('*.json')):
    s = json.loads(p.read_text(encoding='utf-8'))
    cases.append((p.stem, ROOT / 'data' / s['image'], s, [t['colour'] for t in s['terminals']]))
samples = []
for name, path, meta, truth in cases:
    rgb = np.asarray(Image.open(path).convert('RGB'))
    scale = min(1., 1920 / max(rgb.shape[:2]))
    if scale < 1:
        rgb = cv2.resize(rgb, None, fx=scale, fy=scale, interpolation=cv2.INTER_AREA)
    items = reader._read_module('A4020E', ['+', '-', 'A', 'B'], rgb)
    loc = reader._last[2]
    if not all(i.found for i in items):
        print(name, 'not read', flush=True)
        continue
    view = rectify(reader.templates['A4020E'], loc, rgb)
    dx, dy = loc.shifts['A4020E']
    aligned = cv2.warpAffine(view, np.float32([[1,0,-dx],[0,1,-dy]]), (1200,1600))
    sample = dict(name=name, path=str(path.relative_to(ROOT)), sha256=hashlib.sha256(path.read_bytes()).hexdigest(), truth=truth,
                  baseline=[i.colour for i in items], confidence=[i.confidence for i in items], index=loc.reference_indices['A4020E'],
                  positions=[(i.x, i.y) for i in items], housing=aligned[395:535,467:709], view=aligned[385:680,460:720],
                  windows=reader._patches[2]['A4020E'], big=pin_patches(reader.templates['A4020E'],loc,rgb,view=view,margin=6)['A4020E'])
    samples.append(sample)
    print(name, sample['baseline'], flush=True)
with (out/'samples.pkl').open('wb') as f:
    pickle.dump(samples, f)
live_samples=[s for s in samples if s['name'].isdigit()]
for page in range((len(live_samples)+23)//24):
    sheet=Image.new('RGB',(1200,1440),'white');draw=ImageDraw.Draw(sheet)
    for n,s in enumerate(live_samples[page*24:page*24+24]):
        x=n%6*200;y=n//6*360
        sheet.paste(Image.fromarray(s['view']).resize((200,227)),(x,y+25))
        draw.text((x+2,y+4),s['name'],fill='black')
    sheet.save(out/f'contact-{page}.jpg')
print('SAVED',len(samples),flush=True)
