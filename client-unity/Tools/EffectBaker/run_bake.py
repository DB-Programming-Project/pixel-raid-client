import os
import asyncio, base64, json, os, sys, subprocess, time
from playwright.async_api import async_playwright

OUT = 'out'
FPS = int(os.environ.get('FPS', '30'))
DFPS = int(os.environ.get('DFPS', '20'))
ONLY = os.environ.get('ONLY')  # 'skills' | 'mon' | None

def save(dataurl, path):
    with open(path, 'wb') as f: f.write(base64.b64decode(dataurl.split(',', 1)[1]))

async def main():
    os.makedirs(OUT + '/skills', exist_ok=True); os.makedirs(OUT + '/monsters', exist_ok=True)
    srv = subprocess.Popen([sys.executable, '-m', 'http.server', '8765'], cwd=os.path.dirname(os.path.abspath(__file__)), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    time.sleep(1)
    try:
        async with async_playwright() as p:
            b = await p.chromium.launch(executable_path='/usr/bin/google-chrome')
            pg = await b.new_page()
            errs = []
            pg.on('pageerror', lambda e: errs.append(str(e)))
            pg.on('console', lambda m: errs.append(m.text) if m.type == 'error' else None)
            await pg.goto('http://localhost:8765/bake.html')
            await pg.wait_for_function('window.ready === true', timeout=20000)
            index = {'fps': FPS, 'skills': [], 'monsterSkills': [], 'monsterBasic': [], 'death': []}
            if ONLY in (None, 'skills'):
                lst = await pg.evaluate('skillList()')
                for k, s in enumerate(lst):
                    r = await pg.evaluate(f'bakeSkill({s["i"]}, {str(s["evo"]).lower()}, {FPS})')
                    key = f'{"evo" if s["evo"] else "base"}_{s["i"]:02d}'
                    meta = {kk: r[kk] for kk in ('name', 'cls', 'tag', 'evo', 'from', 'dur', 'hits', 'fps', 'frames', 'scene', 'pose', 'dark')}
                    meta['key'] = key
                    for layer in ('back', 'top'):
                        L = r[layer]
                        if L:
                            save(L['png'], f'{OUT}/skills/{key}_{layer}.png')
                            meta[layer] = {kk: L[kk] for kk in ('x', 'y', 'w', 'h', 'cols', 'rows', 'empty')}
                        else:
                            meta[layer] = None
                    json.dump(meta, open(f'{OUT}/skills/{key}.json', 'w'), ensure_ascii=False, separators=(',', ':'))
                    index['skills'].append({'key': key, 'name': r['name'], 'cls': r['cls'], 'evo': r['evo'], 'tag': r['tag']})
                    print('skill', k, key, r['name'], r['frames'], flush=True)
            if ONLY in (None, 'mon', 'death', 'basic7'):
                mons = await pg.evaluate('monInit()')
                index['monsterSkillList'] = mons
                for sk, m in (enumerate(mons) if ONLY not in ('death','basic7') else []):
                    for d in range(4):
                        r = await pg.evaluate(f'bakeMon({sk}, {d}, false, {FPS})')
                        key = f'mskill_{sk:02d}_d{d}'
                        save(r['fx']['png'], f'{OUT}/monsters/{key}.png') if r['fx'] else None
                        meta = {kk: r[kk] for kk in ('sk', 'kind', 'd', 'basic', 'dur', 'fps', 'frames', 'origin', 'target', 'pose')}
                        meta['key'] = key
                        meta['fx'] = {kk: r['fx'][kk] for kk in ('x', 'y', 'w', 'h', 'cols', 'rows', 'empty')} if r['fx'] else None
                        json.dump(meta, open(f'{OUT}/monsters/{key}.json', 'w'), separators=(',', ':'))
                    print('monskill', sk, m['name'], flush=True)
                # 기본 공격: 몬스터마다 대표 기술(첫 기술)을 basic 으로
                for n in (range(10) if ONLY != 'death' else []) if ONLY != 'basic7' else [6]:
                    sk = next(i for i, m in enumerate(mons) if m['mon'] == n)
                    for d in range(4):
                        r = await pg.evaluate(f'bakeMon({sk}, {d}, true, {FPS})')
                        key = f'mbasic_{n + 1:02d}_d{d}'
                        if r['fx']: save(r['fx']['png'], f'{OUT}/monsters/{key}.png')
                        meta = {kk: r[kk] for kk in ('sk', 'kind', 'd', 'basic', 'dur', 'fps', 'frames', 'origin', 'target', 'pose')}
                        meta['key'] = key
                        meta['fx'] = {kk: r['fx'][kk] for kk in ('x', 'y', 'w', 'h', 'cols', 'rows', 'empty')} if r['fx'] else None
                        json.dump(meta, open(f'{OUT}/monsters/{key}.json', 'w'), separators=(',', ':'))
                    print('basic', n + 1, flush=True)
                for n in (range(10) if ONLY != 'basic7' else []):
                    for d in range(4):
                        r = await pg.evaluate(f'bakeDeath({n}, {d}, {DFPS})')
                        key = f'mdeath_{n + 1:02d}_d{d}'
                        if r['fx']: save(r['fx']['png'], f'{OUT}/monsters/{key}.png')
                        meta = {kk: r[kk] for kk in ('species', 'd', 'dur', 'fps', 'frames', 'origin')}
                        meta['key'] = key
                        meta['fx'] = {kk: r['fx'][kk] for kk in ('x', 'y', 'w', 'h', 'cols', 'rows', 'empty')} if r['fx'] else None
                        json.dump(meta, open(f'{OUT}/monsters/{key}.json', 'w'), separators=(',', ':'))
                    print('death', n + 1, flush=True)
                index['monCanon'] = await pg.evaluate('(()=>{const o={};for(const k of ["arrow","magic","lord","wave","ritual","bomb","spear","slash","shield","heavy","assassin","slam"]){o[k]=monTarget(k,3).D}return o})()')
            json.dump(index, open(f'{OUT}/index_{ONLY or "all"}.json', 'w'), ensure_ascii=False, separators=(',', ':'))
            print('ERRORS:', errs[:10])
            await b.close()
    finally:
        srv.terminate()

asyncio.run(main())
