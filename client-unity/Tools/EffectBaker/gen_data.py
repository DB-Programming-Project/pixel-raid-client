import json, math
B='out'
T=json.load(open('tables.json'))
idx=json.load(open(f'{B}/index_skills.json')); midx=json.load(open(f'{B}/index_mon.json'))
DB={}
for l in open('dbskills.txt',encoding='utf-8'):
    i,c,n,e=l.strip().split('|'); DB[n]=(int(i),c,e)
EVO2BASE={v[2]:k for k,v in DB.items()}
lib={}
for s in idx['skills']:
    m=json.load(open(f"{B}/skills/{s['key']}.json")); lib[(s['name'],s['evo'])]=m
def f(v): 
    s=('%g'%float(v)); return s+'f' if ('.' in s or 'e' in s) else s+'f'
def bl(v): return 'true' if v else 'false'
def hit_cs(h):
    parts=[f'kind="{h["kind"]}"']
    for k,v in h.items():
        if k=='kind': continue
        if k=='at': parts.append(f'at="{v}"'); continue
        if k=='cloud': parts.append(f'cloudR={f(v["r"])}'); parts.append(f'cloudDot={f(v["dot"])}'); continue
        if k=='all': parts.append(f'all={f(v)}'); continue
        if isinstance(v,bool): parts.append(f'{k}={bl(v)}'); continue
        parts.append(f'{k}={f(v)}')
    return 'new SkillHit{'+','.join(parts)+'}'
def move_lock(m):
    last=0
    for i,p in enumerate(m['pose']):
        if abs(p[0])>3 or abs(p[1])>3: last=i/m['fps']
    return last+0.04 if last else 0
lines=[]
for evo,specs in ((False,T['SPECS']),(True,T['EVO'])):
    for sp in specs:
        m=lib[(sp['name'],evo)]
        base = sp['name'] if not evo else EVO2BASE[sp['name']]
        sid,cls,_=DB[base]
        hits=m['hits']; apply=sp.get('applyAt', hits[0] if hits else 0.3)
        last=hits[-1] if hits else apply
        lock=max(sp.get('lock', last+0.08), 0 if sp.get('leap') else move_lock(m))
        H=sp['hit'] if isinstance(sp['hit'],list) else [sp['hit']]
        inv=f'new float[]{{{f(sp["invuln"][0])},{f(sp["invuln"][1])}}}' if sp.get('invuln') else 'null'
        leaps='null'
        if sp.get('leaps'): leaps='new float[][]{'+','.join(f'new float[]{{{f(a)},{f(b)}}}' for a,b in sp['leaps'])+'}'
        tag=m['tag'] if not evo else '진화 · '+lib[(base,False)]['tag']
        lines.append(f'      Add(new SkillDef{{ id={sid}, name="{sp["name"]}", baseName="{base}", cls="{cls}", tag="{tag}", evo={bl(evo)}, mp={f(sp["mp"])}, cd={f(sp["cd"])}, range={f(sp["range"])}, lockT={f(round(lock,3))}, applyAt={f(apply)}, dur={f(m["dur"])}, hits=new float[]{{{",".join(f(x) for x in hits)}}}, invuln={inv}, leap={f(sp.get("leap",0))}, leaps={leaps}, fxKey="{m["key"]}", desc="{sp["desc"]}", hit=new SkillHit[]{{{", ".join(hit_cs(h) for h in H)}}} }});')
# ultimates + 남은 라이브러리 스킬은 이펙트만 (fx 키 목록)
fxlist=[]
for s in idx['skills']:
    base = s['name'] if not s['evo'] else EVO2BASE[s['name']]
    tg = s["tag"] if s["tag"] else ("진화 · " + (lib[(base,False)]["tag"] or ""))
    fxlist.append(f'      {{ "{s["key"]}", new FxInfo{{ key="{s["key"]}", name="{s["name"]}", skillId={DB[base][0]}, evolved={bl(s["evo"])}, cls="{s["cls"]}", tag="{tg}" }} }},')
cs=f'''// 자동 생성 파일 (gen_data.py) — 손으로 고치지 말고 생성기를 고치세요.
// 출처: 팀원 skillTable.ts (판정 임시값) + 스킬 라이브러리(SKILL FORGE V16) 원본 타격 시점·길이 + DB skills 테이블 ID
using System.Collections.Generic;

namespace TLR.Data
{{
  public class SkillHit
  {{
    public string kind, at;
    public float r, dmg, heal, stun, dot, lifesteal, pull, along, half, len, width, angOff, push, count, spread, jump, absorb, t, mp, dmgMul, dr, reflect, share, all, cloudR, cloudDot;
    public bool detonate, pierce, mark;
  }}

  public class SkillDef
  {{
    public int id;            // DB skills.id (진화형도 원래 스킬 id + isEvolved)
    public string name, baseName, cls, tag, desc, fxKey;
    public bool evo;
    public float mp, cd, range, lockT, applyAt, dur, leap;
    public float[] hits;      // 라이브러리 타격 시점 (초)
    public float[] invuln;    // 무적 구간
    public float[][] leaps;
    public SkillHit[] hit;
    public SkillHit HitAt(int i) {{ return hit[System.Math.Min(i, hit.Length - 1)]; }}
  }}

  public class FxInfo {{ public string key, name, cls, tag; public int skillId; public bool evolved; }}

  public static class SkillData
  {{
    public static readonly Dictionary<string, SkillDef> ByName = new Dictionary<string, SkillDef>();
    public static readonly List<SkillDef> All = new List<SkillDef>();
    static void Add(SkillDef d) {{ ByName[d.name] = d; All.Add(d); }}

    // 스킬 라이브러리 80종 이펙트 (궁극기 포함). 키 = Resources/Fx/Skills/<key>
    public static readonly Dictionary<string, FxInfo> Fx = new Dictionary<string, FxInfo>
    {{
{chr(10).join(fxlist)}
    }};

    static SkillData()
    {{
{chr(10).join(lines)}
    }}

    public static SkillDef Find(int skillId, bool evolved)
    {{
      foreach (var d in All) if (d.id == skillId && d.evo == evolved) return d;
      return null;
    }}
    public static SkillDef EvolutionOf(string name)
    {{
      foreach (var d in All) if (d.evo && d.baseName == name) return d;
      return null;
    }}
    public static List<SkillDef> ClassPool(string cls)
    {{
      var l = new List<SkillDef>();
      foreach (var d in All) if (d.cls == cls && !d.evo) l.Add(d);
      return l;
    }}
    // 분노 축적 / 분노 폭발: 시전 즉시 자기 공격 버프
    public static float SelfBuffMul(string name, out float t)
    {{
      if (name == "분노 축적") {{ t = 6f; return 1.4f; }}
      if (name == "분노 폭발") {{ t = 8f; return 1.5f; }}
      t = 0; return 0;
    }}
  }}
}}
'''
open('../../Assets/_Project/Scripts/Data/SkillData.cs','w',encoding='utf-8').write(cs)

# ── 몬스터
ml=midx['monsterSkillList']; canon=midx['monCanon']
def mhit(h):
    p=[f'p={f(h["p"])}', f'kind="{h["kind"]}"']
    for k,v in h.items():
        if k in('p','kind'): continue
        if k=='at': p.append(f'at="{v}"'); continue
        if k=='len': p.append(f'len={-1 if v=="target" else f(v)}'); continue
        p.append(f'{k}={f(v)}')
    return 'new MonHit{'+','.join(p)+'}'
mons=[]
names=['해골 검사','해골 방패병','해골 궁수','해골 마법사','해골 돌격병','해골 폭탄병','해골 사제','해골 기사','해골 암살자','해골 군주']
for m in T['MONSTERS']:
    sk=','.join('new MonSkillDef{'+f'sk={s["sk"]}, cd={f(s["cd"])}, range={f(s["range"])}, hpBelow={f(s.get("hpBelow",0))}, hits=new MonHit[]{{{", ".join(mhit(h) for h in s["hits"])}}}'+'}' for s in m['skills'])
    b=m['basic']
    mons.append(f'      new MonDef{{ n={m["n"]}, name="{names[m["n"]-1]}", kind="{m["kind"]}", hp={m["hp"]}, speed={f(m["speed"])}, r={f(m["r"])}, ranged={bl(m["ranged"])}, keepAway={f(m["keepAway"])}, reach={f(b["reach"])}, basicDmg={f(b["dmg"])}, basicR={f(b["r"])}, basicCd={f(b["cd"])}, dr={f(m.get("dr",0))}, skills=new MonSkillDef[]{{{sk}}} }},')
msk='\n'.join(f'      new MonSkillInfo{{ mon={s["mon"]}, name="{s["name"]}", desc="{s["desc"]}", kind="{s["kind"]}", dur={f(s["dur"])} }},' for s in ml)
cn=', '.join(f'{{"{k}", {f(v)}}}' for k,v in canon.items())
cs2=f'''// 자동 생성 파일 (gen_data.py)
// 출처: 팀원 monsterTable.ts (체력·피해·범위 임시값) + 몬스터 랩 V11 원본 기술 목록·길이
using System.Collections.Generic;

namespace TLR.Data
{{
  public class MonHit {{ public float p, r, dmg, ox, push, len, width, ring, count; public string kind, at; }}
  public class MonSkillDef {{ public int sk; public float cd, range, hpBelow; public MonHit[] hits; }}
  public class MonDef
  {{
    public int n, hp; public string name, kind;
    public float speed, r, keepAway, reach, basicDmg, basicR, basicCd, dr;
    public bool ranged;
    public MonSkillDef[] skills;
  }}
  public class MonSkillInfo {{ public int mon; public string name, desc, kind; public float dur; }}

  public static class MonsterData
  {{
    public static readonly MonDef[] Monsters = new MonDef[]
    {{
{chr(10).join(mons)}
    }};
    // MON_SKILLS (원본): [몬스터 번호, 기술명, 설명, 종류, 길이]
    public static readonly MonSkillInfo[] Skills = new MonSkillInfo[]
    {{
{msk}
    }};
    // 굽기(bake)에 쓴 고정 목표 거리 (px). 서버 판정도 같은 지점을 쓴다 → 이펙트 = 판정
    public static readonly Dictionary<string, float> Canon = new Dictionary<string, float> {{ {cn} }};
    public const float MiniScale = 0.61f, MiniHp = 80, MiniDmg = 6, MiniSpeed = 70;
    public const float RingStart = 0.27f, RingStep = 0.16f, RingLen = 0.38f, RingR0 = 12, RingR1 = 77, RingSy = 0.49f, RingBand = 12;
    public const float BasicDur = 1f, BasicHit = 0.58f;
    public static int FirstSkillOf(int species) {{ for (int i = 0; i < Skills.Length; i++) if (Skills[i].mon == species - 1) return i; return 0; }}
  }}
}}
'''
open('../../Assets/_Project/Scripts/Data/MonsterData.cs','w',encoding='utf-8').write(cs2)
print(len(lines), len(mons))
