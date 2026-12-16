"""Train only the A4020-E ReaderPresence model; the shared controller/colour model is never replaced.

Reads data/reader-v3/samples.pkl, session1 patches, and A4020E_block_references.json, and writes
data/reader-v3/candidate.joblib (promoted manually to ml/models/reader_presence.joblib after validation).
"""
import sys,json,pickle,csv,hashlib
from pathlib import Path
import numpy as np,cv2,joblib
from sklearn.ensemble import ExtraTreesClassifier
ROOT=Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT))
from ml.perception_service.pin_reader import ReaderPresence,PinReader,SLACK,presence_features,compare,augmented,srgb_to_lab
from ml.perception_service.locate import Template
from ml.perception_service.patches import reference_patches,window
out=ROOT/'data/reader-v3'
samples=pickle.load((out/'samples.pkl').open('rb'));tpl=Template.load('A4020E');legacy=PinReader()
# Reconstruct RGB housing references from the original calibration, without changing localization assets.
meta=json.loads((ROOT/'ml/perception_service/templates/A4020E_block_references.json').read_text(encoding='utf-8'))
cache={r['file']:r for r in json.loads((ROOT/'data/reader-localization-fix/baseline-cache.json').read_text(encoding='utf-8'))}
housings=[tpl.rgb[395:535,467:709]]
for suffix in ['room_front','flash_front','room_tilt','flash_tilt']:
    source=next(r for r in meta['sources'] if r['reference']=='A4020E_block_'+suffix+'.png')
    ann=json.loads((ROOT/source['annotation']).read_text(encoding='utf-8'))
    rgb=cv2.cvtColor(cv2.imread(str(ROOT/'data'/ann['image'])),cv2.COLOR_BGR2RGB)
    scale=1920/max(rgb.shape[:2]);rgb=cv2.resize(rgb,None,fx=scale,fy=scale,interpolation=cv2.INTER_AREA)
    H=np.array(cache[Path(source['annotation']).stem]['H'])
    v=cv2.warpPerspective(rgb,np.linalg.inv(H),(1200,1600));dx,dy=source['translation']
    v=cv2.warpAffine(v,np.float32([[1,0,-dx],[0,1,-dy]]),(1200,1600))
    housings.append(v[395:535,467:709])
bank=[dict(name='original-'+str(i),appearance=srgb_to_lab(cv2.resize(h,(32,20))),windows=reference_patches(tpl,SLACK,i)['A4020E']) for i,h in enumerate(housings)]
sources={'338','351','412'}
training={'340','346','354','362','378','400','416','460','464','478','489','511','522','550','560','597'}
for s in samples:
    if s['name'] in sources:
        bank.append(dict(name='live-'+s['name'],appearance=srgb_to_lab(cv2.resize(s['housing'],(32,20))),windows=[window(w,3) for w in s['big']]))
P=[];y=[];rows=[]
def add(big,ref,colour,margin):
    copies=[window(big,margin),*augmented(big,margin,(margin+10,margin+10))]
    for w in copies:
        P.append(ReaderPresence.features(w,ref));y.append(int(colour>=0))
for r in csv.DictReader((ROOT/'data/patches/session1/labels.csv').open(encoding='utf-8')):
    if r['module']!='A4020E' or r['located']!='True':continue
    big=cv2.cvtColor(cv2.imread(str(ROOT/'data/patches/session1'/r['file'])),cv2.COLOR_BGR2RGB)
    ref=reference_patches(tpl,SLACK,int(r.get('reference_index') or 0))['A4020E'][int(r['pin'])-1]
    add(big,ref,int(r['colour']),int(r['margin']))
for s in samples:
    name=s['name'];live=name.isdigit()
    if live:s['truth']=[-1]*4 if int(name)<460 else ([0,1,2,3] if int(name)<548 else [0,1,3,2])
    role='reference' if name in sources else 'train' if name in training or not live else 'validation'
    ref=ReaderPresence.select(s['housing'],bank);s['appearance']=ref['name'];s['role']=role
    rows.append({k:s[k] for k in ['name','path','sha256','truth','positions','role','appearance']})
    if role=='train':
        for big,r,c in zip(s['big'],ref['windows'],s['truth']):add(big,r,c,6)
print('Training',len(P),'augmented reader windows',flush=True)
model=ExtraTreesClassifier(n_estimators=400,class_weight='balanced',random_state=0,n_jobs=4).fit(np.array(P),np.array(y))
model.n_jobs=1
bundle=dict(model=model,references=bank,box=[467,395,709,535],info={'scope':'A4020E presence only','base_commit':'30f25fa4baf9f9e1d74059271b75691767f1d131','sources':sorted(sources),'train_live':sorted(training),'features':'housing-anchored','augmentation':'6 shifted/rotated copies; training only'})
joblib.dump(bundle,out/'candidate.joblib',compress=3)
report=[]
for s in samples:
    ref=ReaderPresence.select(s['housing'],bank)
    feats=np.array([ReaderPresence.features(w,r) for w,r in zip(s['windows'],ref['windows'])])
    pw=model.predict_proba(feats)[:,1]
    oldrefs=reference_patches(tpl,SLACK,s['index'])['A4020E']
    after=legacy.read(s['windows'],oldrefs,aligned=True,anchored=True,presence=pw)
    report.append(dict(name=s['name'],role=s['role'],truth=s['truth'],before=s['baseline'],after=[c for c,p in after],p_wire=pw.tolist(),reference=ref['name']))
for group,selected in [('validation',[r for r in report if r['role']=='validation']),('old24',[r for r in report if not r['name'].isdigit()])]:
    before=sum(c==t for r in selected for c,t in zip(r['before'],r['truth']));after=sum(c==t for r in selected for c,t in zip(r['after'],r['truth']))
    false=sum(c>=0 and t==-1 for r in selected for c,t in zip(r['after'],r['truth']));miss=sum(c==-1 and t>=0 for r in selected for c,t in zip(r['after'],r['truth']))
    print(group,'slots',len(selected)*4,'right',before,'->',after,'false',false,'miss',miss,flush=True)
for r in report:
    if r['after']!=r['truth']:print('ERROR',r,flush=True)
(out/'manifest.json').write_text(json.dumps(rows,indent=2),encoding='utf-8')
(out/'candidate-results.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
