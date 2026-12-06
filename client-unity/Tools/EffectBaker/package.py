import json, os, shutil, glob
B='out'; U='../../Assets/_Project/Resources'
TM='../../../last-raid-client.zip-main'; MY='../../../pixel-raid-client/assets'
for d in ['Art/Heroes','Art/Monsters','Art/UI','Fx/Skills','Fx/Monsters','Fonts']: os.makedirs(f'{U}/{d}',exist_ok=True)
# ── 그림
for m in ['idle','walk','punch']: shutil.copy(f'{MY}/heroes/novice_{m}.png', f'{U}/Art/Heroes/novice_{m}.png')
for c in ['swordsman','mage','tank','archer']:
    for k in ['side','up','down','attack','idle']: shutil.copy(f'{MY}/heroes/{c}_{k}.png', f'{U}/Art/Heroes/{c}_{k}.png')
for n in range(1,11):
    shutil.copy(f'{MY}/monsters/skel_{n:02d}_walk.png', f'{U}/Art/Monsters/m{n}_walk.png')
    shutil.copy(f'{MY}/monsters/skel_{n:02d}_attack.png', f'{U}/Art/Monsters/m{n}_attack.png')
for f in ['class_chest','loot_chest','weapon_icons']: shutil.copy(f'{TM}/{f}.png', f'{U}/Art/UI/{f}.png')
for f in ['cursor_normal','cursor_interact','cursor_combat','logo']: shutil.copy(f'{MY}/ui/{f}.png', f'{U}/Art/UI/{f}.png')
# ── 스킬 이펙트
def layer(L):
    if not L: return None
    return {'x':L['x'],'y':L['y'],'w':L['w'],'h':L['h'],'cols':L['cols'],'rows':L['rows'],'empty':L['empty']}
n=0
for j in glob.glob(f'{B}/skills/*.json'):
    m=json.load(open(j)); k=m['key']
    o={'key':k,'name':m['name'],'cls':m['cls'],'tag':m['tag'] or '','evo':m['evo'],'dur':m['dur'],'hits':m['hits'],'fps':m['fps'],'frames':m['frames'],'scene':m['scene'],
       'pdx':[p[0] for p in m['pose']],'pdy':[p[1] for p in m['pose']],'ppose':[p[2] for p in m['pose']],'pface':[p[3] for p in m['pose']],'pscale':[p[4] for p in m['pose']],
       'pmt':[p[5] for p in m['pose']],'ptint':[(p[6] or p[7] or '') for p in m['pose']],'dark':m['dark'],
       'hasBack':m['back'] is not None,'hasTop':m['top'] is not None,'back':layer(m['back']) or {'x':0,'y':0,'w':1,'h':1,'cols':1,'rows':1,'empty':[]},'top':layer(m['top']) or {'x':0,'y':0,'w':1,'h':1,'cols':1,'rows':1,'empty':[]}}
    json.dump(o,open(f'{U}/Fx/Skills/{k}.json','w'),ensure_ascii=False,separators=(',',':'))
    for L in ('back','top'):
        if m[L]: shutil.copy(f'{B}/skills/{k}_{L}.png', f'{U}/Fx/Skills/{k}_{L}.bytes')
    n+=1
# ── 몬스터 이펙트
mc=0
for j in glob.glob(f'{B}/monsters/*.json'):
    m=json.load(open(j)); k=m['key']
    o={'key':k,'kind':m.get('kind',''),'sheet':m.get('sheet',''),'sk':m.get('sk',0),'d':m['d'],'fps':m['fps'],'frames':m['frames'],'basic':m.get('basic',False),'dur':m['dur'],
       'ox':m['origin']['x'],'oy':m['origin']['y'],'tgx':m.get('target',{}).get('x',0),'tgy':m.get('target',{}).get('y',0),
       'hasFx':m['fx'] is not None,'fx':layer(m['fx']) or {'x':0,'y':0,'w':1,'h':1,'cols':1,'rows':1,'empty':[]}}
    if 'pose' in m:
        o['pmode']=[p[0] for p in m['pose']]; o['pframe']=[int(p[1]) for p in m['pose']]; o['padv']=[p[2] for p in m['pose']]
    json.dump(o,open(f'{U}/Fx/Monsters/{k}.json','w'),separators=(',',':'))
    src=f'{B}/monsters/{k}.png'
    if os.path.exists(src): shutil.copy(src, f'{U}/Fx/Monsters/{k}.bytes')
    mc+=1
open(f'{U}/Fonts/여기에 Korean.ttf 를 넣으세요.txt','w',encoding='utf-8').write('WebGL 빌드에서 한글이 보이려면 한글 TTF(예: Galmuri11, Noto Sans KR, 나눔고딕)를 이 폴더에 Korean.ttf 이름으로 넣으세요.\n에디터·Windows 빌드는 없어도 맑은 고딕으로 표시됩니다.\n')
print('skills',n,'mon',mc)
