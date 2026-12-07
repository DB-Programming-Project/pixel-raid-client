// 자동 생성 파일 (gen_data.py) — 손으로 고치지 말고 생성기를 고치세요.
// 출처: 팀원 skillTable.ts (판정 임시값) + 스킬 라이브러리(SKILL FORGE V16) 원본 타격 시점·길이 + DB skills 테이블 ID
using System.Collections.Generic;

namespace TLR.Data
{
  public class SkillHit
  {
    public string kind, at;
    public float r, dmg, heal, stun, dot, lifesteal, pull, along, half, len, width, angOff, push, count, spread, jump, absorb, t, mp, dmgMul, dr, reflect, share, all, cloudR, cloudDot;
    public bool detonate, pierce, mark;
  }

  public class SkillDef
  {
    public int id;            // DB skills.id (진화형도 원래 스킬 id + isEvolved)
    public string name, baseName, cls, tag, desc, fxKey;
    public bool evo;
    public float mp, cd, range, lockT, applyAt, dur, leap;
    public float[] hits;      // 라이브러리 타격 시점 (초)
    public float[] invuln;    // 무적 구간
    public float[][] leaps;
    public SkillHit[] hit;
    public SkillHit HitAt(int i) { return hit[System.Math.Min(i, hit.Length - 1)]; }
  }

  public class FxInfo { public string key, name, cls, tag; public int skillId; public bool evolved; }

  public static class SkillData
  {
    public static readonly Dictionary<string, SkillDef> ByName = new Dictionary<string, SkillDef>();
    public static readonly List<SkillDef> All = new List<SkillDef>();
    static void Add(SkillDef d) { ByName[d.name] = d; All.Add(d); }

    // 스킬 라이브러리 80종 이펙트 (궁극기 포함). 키 = Resources/Fx/Skills/<key>
    public static readonly Dictionary<string, FxInfo> Fx = new Dictionary<string, FxInfo>
    {
      { "base_00", new FxInfo{ key="base_00", name="파이어볼", skillId=201, evolved=false, cls="mage", tag="딜" } },
      { "base_01", new FxInfo{ key="base_01", name="체인 라이트닝", skillId=202, evolved=false, cls="mage", tag="딜" } },
      { "base_02", new FxInfo{ key="base_02", name="다크 오브", skillId=203, evolved=false, cls="mage", tag="딜" } },
      { "base_03", new FxInfo{ key="base_03", name="아이스 스피어", skillId=204, evolved=false, cls="mage", tag="딜" } },
      { "base_04", new FxInfo{ key="base_04", name="힐링 서클", skillId=205, evolved=false, cls="mage", tag="힐·버프" } },
      { "base_05", new FxInfo{ key="base_05", name="아케인 실드", skillId=206, evolved=false, cls="mage", tag="힐·버프" } },
      { "base_06", new FxInfo{ key="base_06", name="마나 버스트", skillId=207, evolved=false, cls="mage", tag="힐·버프" } },
      { "base_07", new FxInfo{ key="base_07", name="정화의 빛", skillId=208, evolved=false, cls="mage", tag="힐·버프" } },
      { "base_08", new FxInfo{ key="base_08", name="원소 대폭주", skillId=209, evolved=false, cls="mage", tag="궁극기" } },
      { "base_09", new FxInfo{ key="base_09", name="대천사 강림", skillId=210, evolved=false, cls="mage", tag="궁극기" } },
      { "base_10", new FxInfo{ key="base_10", name="도발", skillId=301, evolved=false, cls="tank", tag="방어" } },
      { "base_11", new FxInfo{ key="base_11", name="방패 들기", skillId=302, evolved=false, cls="tank", tag="방어" } },
      { "base_12", new FxInfo{ key="base_12", name="수호 연결", skillId=303, evolved=false, cls="tank", tag="방어" } },
      { "base_13", new FxInfo{ key="base_13", name="방패 돌진", skillId=304, evolved=false, cls="tank", tag="방어" } },
      { "base_14", new FxInfo{ key="base_14", name="도끼 휘두르기", skillId=305, evolved=false, cls="tank", tag="광전사" } },
      { "base_15", new FxInfo{ key="base_15", name="피의 갈증", skillId=306, evolved=false, cls="tank", tag="광전사" } },
      { "base_16", new FxInfo{ key="base_16", name="분노 축적", skillId=307, evolved=false, cls="tank", tag="광전사" } },
      { "base_17", new FxInfo{ key="base_17", name="대지 강타", skillId=308, evolved=false, cls="tank", tag="광전사" } },
      { "base_18", new FxInfo{ key="base_18", name="절대 방어", skillId=309, evolved=false, cls="tank", tag="궁극기" } },
      { "base_19", new FxInfo{ key="base_19", name="버서커 모드", skillId=310, evolved=false, cls="tank", tag="궁극기 · ✓ 기존 유지" } },
      { "base_20", new FxInfo{ key="base_20", name="돌진 베기", skillId=101, evolved=false, cls="swordsman", tag="연속베기" } },
      { "base_21", new FxInfo{ key="base_21", name="회전베기", skillId=102, evolved=false, cls="swordsman", tag="연속베기" } },
      { "base_22", new FxInfo{ key="base_22", name="출혈 일격", skillId=103, evolved=false, cls="swordsman", tag="연속베기" } },
      { "base_23", new FxInfo{ key="base_23", name="연속 찌르기", skillId=104, evolved=false, cls="swordsman", tag="연속베기" } },
      { "base_24", new FxInfo{ key="base_24", name="패링", skillId=105, evolved=false, cls="swordsman", tag="카운터" } },
      { "base_25", new FxInfo{ key="base_25", name="반격의 자세", skillId=106, evolved=false, cls="swordsman", tag="카운터" } },
      { "base_26", new FxInfo{ key="base_26", name="검기", skillId=107, evolved=false, cls="swordsman", tag="카운터" } },
      { "base_27", new FxInfo{ key="base_27", name="일섬", skillId=108, evolved=false, cls="swordsman", tag="카운터" } },
      { "base_28", new FxInfo{ key="base_28", name="그림자 분신", skillId=109, evolved=false, cls="swordsman", tag="궁극기 · ✓ 기존 유지" } },
      { "base_29", new FxInfo{ key="base_29", name="천 개의 검", skillId=110, evolved=false, cls="swordsman", tag="궁극기" } },
      { "base_30", new FxInfo{ key="base_30", name="관통 사격", skillId=401, evolved=false, cls="archer", tag="저격" } },
      { "base_31", new FxInfo{ key="base_31", name="매의 눈", skillId=402, evolved=false, cls="archer", tag="저격" } },
      { "base_32", new FxInfo{ key="base_32", name="집중 사격", skillId=403, evolved=false, cls="archer", tag="저격" } },
      { "base_33", new FxInfo{ key="base_33", name="후방 도약", skillId=404, evolved=false, cls="archer", tag="저격" } },
      { "base_34", new FxInfo{ key="base_34", name="덫 설치", skillId=405, evolved=false, cls="archer", tag="사냥꾼" } },
      { "base_35", new FxInfo{ key="base_35", name="독화살", skillId=406, evolved=false, cls="archer", tag="사냥꾼" } },
      { "base_36", new FxInfo{ key="base_36", name="다발 사격", skillId=407, evolved=false, cls="archer", tag="사냥꾼" } },
      { "base_37", new FxInfo{ key="base_37", name="폭탄 화살", skillId=408, evolved=false, cls="archer", tag="사냥꾼" } },
      { "base_38", new FxInfo{ key="base_38", name="저격 모드", skillId=409, evolved=false, cls="archer", tag="궁극기" } },
      { "base_39", new FxInfo{ key="base_39", name="천공의 매", skillId=410, evolved=false, cls="archer", tag="궁극기" } },
      { "evo_00", new FxInfo{ key="evo_00", name="메테오", skillId=201, evolved=true, cls="mage", tag="진화 · 딜" } },
      { "evo_01", new FxInfo{ key="evo_01", name="뇌신의 심판", skillId=202, evolved=true, cls="mage", tag="진화 · 딜" } },
      { "evo_02", new FxInfo{ key="evo_02", name="블랙홀", skillId=203, evolved=true, cls="mage", tag="진화 · 딜" } },
      { "evo_03", new FxInfo{ key="evo_03", name="빙하 감옥", skillId=204, evolved=true, cls="mage", tag="진화 · 딜" } },
      { "evo_04", new FxInfo{ key="evo_04", name="생명의 성역", skillId=205, evolved=true, cls="mage", tag="진화 · 힐·버프" } },
      { "evo_05", new FxInfo{ key="evo_05", name="수호의 결계", skillId=206, evolved=true, cls="mage", tag="진화 · 힐·버프" } },
      { "evo_06", new FxInfo{ key="evo_06", name="마나 각성", skillId=207, evolved=true, cls="mage", tag="진화 · 힐·버프" } },
      { "evo_07", new FxInfo{ key="evo_07", name="신성 폭발", skillId=208, evolved=true, cls="mage", tag="진화 · 힐·버프" } },
      { "evo_08", new FxInfo{ key="evo_08", name="아카식 레코드", skillId=209, evolved=true, cls="mage", tag="진화 · 궁극기" } },
      { "evo_09", new FxInfo{ key="evo_09", name="부활의 빛", skillId=210, evolved=true, cls="mage", tag="진화 · 궁극기" } },
      { "evo_10", new FxInfo{ key="evo_10", name="절대 도발", skillId=301, evolved=true, cls="tank", tag="진화 · 방어" } },
      { "evo_11", new FxInfo{ key="evo_11", name="반사 방패", skillId=302, evolved=true, cls="tank", tag="진화 · 방어" } },
      { "evo_12", new FxInfo{ key="evo_12", name="희생의 사슬", skillId=303, evolved=true, cls="tank", tag="진화 · 방어" } },
      { "evo_13", new FxInfo{ key="evo_13", name="철벽 돌격", skillId=304, evolved=true, cls="tank", tag="진화 · 방어" } },
      { "evo_14", new FxInfo{ key="evo_14", name="대회전 참격", skillId=305, evolved=true, cls="tank", tag="진화 · 광전사" } },
      { "evo_15", new FxInfo{ key="evo_15", name="피의 군주", skillId=306, evolved=true, cls="tank", tag="진화 · 광전사" } },
      { "evo_16", new FxInfo{ key="evo_16", name="분노 폭발", skillId=307, evolved=true, cls="tank", tag="진화 · 광전사" } },
      { "evo_17", new FxInfo{ key="evo_17", name="지진", skillId=308, evolved=true, cls="tank", tag="진화 · 광전사" } },
      { "evo_18", new FxInfo{ key="evo_18", name="신의 방벽", skillId=309, evolved=true, cls="tank", tag="진화 · 궁극기" } },
      { "evo_19", new FxInfo{ key="evo_19", name="분노의 화신", skillId=310, evolved=true, cls="tank", tag="진화 · 궁극기 · ✓ 기존 유지" } },
      { "evo_20", new FxInfo{ key="evo_20", name="섬광일섬", skillId=101, evolved=true, cls="swordsman", tag="진화 · 연속베기" } },
      { "evo_21", new FxInfo{ key="evo_21", name="칼날 폭풍", skillId=102, evolved=true, cls="swordsman", tag="진화 · 연속베기" } },
      { "evo_22", new FxInfo{ key="evo_22", name="피의 축제", skillId=103, evolved=true, cls="swordsman", tag="진화 · 연속베기" } },
      { "evo_23", new FxInfo{ key="evo_23", name="백열섬", skillId=104, evolved=true, cls="swordsman", tag="진화 · 연속베기" } },
      { "evo_24", new FxInfo{ key="evo_24", name="완벽한 반격", skillId=105, evolved=true, cls="swordsman", tag="진화 · 카운터" } },
      { "evo_25", new FxInfo{ key="evo_25", name="명경지수", skillId=106, evolved=true, cls="swordsman", tag="진화 · 카운터" } },
      { "evo_26", new FxInfo{ key="evo_26", name="천검", skillId=107, evolved=true, cls="swordsman", tag="진화 · 카운터" } },
      { "evo_27", new FxInfo{ key="evo_27", name="무명", skillId=108, evolved=true, cls="swordsman", tag="진화 · 카운터" } },
      { "evo_28", new FxInfo{ key="evo_28", name="그림자 군단", skillId=109, evolved=true, cls="swordsman", tag="진화 · 궁극기 · ✓ 기존 유지" } },
      { "evo_29", new FxInfo{ key="evo_29", name="검신 강림", skillId=110, evolved=true, cls="swordsman", tag="진화 · 궁극기" } },
      { "evo_30", new FxInfo{ key="evo_30", name="레일 애로우", skillId=401, evolved=true, cls="archer", tag="진화 · 저격" } },
      { "evo_31", new FxInfo{ key="evo_31", name="사냥꾼의 표식", skillId=402, evolved=true, cls="archer", tag="진화 · 저격" } },
      { "evo_32", new FxInfo{ key="evo_32", name="명경 사격", skillId=403, evolved=true, cls="archer", tag="진화 · 저격" } },
      { "evo_33", new FxInfo{ key="evo_33", name="바람걸음", skillId=404, evolved=true, cls="archer", tag="진화 · 저격" } },
      { "evo_34", new FxInfo{ key="evo_34", name="폭발 덫", skillId=405, evolved=true, cls="archer", tag="진화 · 사냥꾼" } },
      { "evo_35", new FxInfo{ key="evo_35", name="역병 화살", skillId=406, evolved=true, cls="archer", tag="진화 · 사냥꾼" } },
      { "evo_36", new FxInfo{ key="evo_36", name="화살비", skillId=407, evolved=true, cls="archer", tag="진화 · 사냥꾼" } },
      { "evo_37", new FxInfo{ key="evo_37", name="집속탄", skillId=408, evolved=true, cls="archer", tag="진화 · 사냥꾼" } },
      { "evo_38", new FxInfo{ key="evo_38", name="헤드샷", skillId=409, evolved=true, cls="archer", tag="진화 · 궁극기" } },
      { "evo_39", new FxInfo{ key="evo_39", name="폭풍의 왕", skillId=410, evolved=true, cls="archer", tag="진화 · 궁극기" } },
    };

    static SkillData()
    {
      Add(new SkillDef{ id=201, name="파이어볼", baseName="파이어볼", cls="mage", tag="딜", evo=false, mp=15f, cd=4f, range=320f, lockT=0.63f, applyAt=0.55f, dur=1.5f, hits=new float[]{0.55f}, invuln=null, leap=0f, leaps=null, fxKey="base_00", desc="조준점에 불덩이 폭발 (반경 55)", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=55f,dmg=45f}} });
      Add(new SkillDef{ id=202, name="체인 라이트닝", baseName="체인 라이트닝", cls="mage", tag="딜", evo=false, mp=18f, cd=5f, range=300f, lockT=0.62f, applyAt=0.18f, dur=1.6f, hits=new float[]{0.18f,0.36f,0.54f}, invuln=null, leap=0f, leaps=null, fxKey="base_01", desc="번개 3번, 맞을 때마다 옆 적으로 튐", hit=new SkillHit[]{new SkillHit{kind="chain",r=80f,jump=150f,dmg=22f}} });
      Add(new SkillDef{ id=203, name="다크 오브", baseName="다크 오브", cls="mage", tag="딜", evo=false, mp=22f, cd=7f, range=300f, lockT=1.08f, applyAt=1f, dur=1.9f, hits=new float[]{1f}, invuln=null, leap=0f, leaps=null, fxKey="base_02", desc="느린 공허 구슬, 넓은 폭발 (반경 75)", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=75f,dmg=70f}} });
      Add(new SkillDef{ id=204, name="아이스 스피어", baseName="아이스 스피어", cls="mage", tag="딜", evo=false, mp=14f, cd=4f, range=0f, lockT=0.4f, applyAt=0.32f, dur=1.4f, hits=new float[]{0.32f}, invuln=null, leap=0f, leaps=null, fxKey="base_03", desc="직선 관통 얼음창 + 0.6초 빙결", hit=new SkillHit[]{new SkillHit{kind="line",len=340f,width=30f,dmg=38f,pierce=true,stun=0.6f}} });
      Add(new SkillDef{ id=205, name="힐링 서클", baseName="힐링 서클", cls="mage", tag="힐·버프", evo=false, mp=25f, cd=9f, range=260f, lockT=0.68f, applyAt=0.6f, dur=2.2f, hits=new float[]{}, invuln=null, leap=0f, leaps=null, fxKey="base_04", desc="조준점 마법진 안 아군 체력 45 회복", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=100f,heal=45f}} });
      Add(new SkillDef{ id=206, name="아케인 실드", baseName="아케인 실드", cls="mage", tag="힐·버프", evo=false, mp=20f, cd=10f, range=260f, lockT=1.18f, applyAt=0.5f, dur=2.2f, hits=new float[]{1.1f}, invuln=null, leap=0f, leaps=null, fxKey="base_05", desc="조준점에 가까운 아군에게 보호막 50 (5초)", hit=new SkillHit[]{new SkillHit{kind="shield",absorb=50f,t=5f}} });
      Add(new SkillDef{ id=207, name="마나 버스트", baseName="마나 버스트", cls="mage", tag="힐·버프", evo=false, mp=10f, cd=14f, range=0f, lockT=0.48f, applyAt=0.4f, dur=2f, hits=new float[]{}, invuln=null, leap=0f, leaps=null, fxKey="base_06", desc="주변 아군 마나 +30, 공격력 25% 증가 (6초)", hit=new SkillHit[]{new SkillHit{kind="party",r=170f,mp=30f,dmgMul=1.25f,t=6f}} });
      Add(new SkillDef{ id=208, name="정화의 빛", baseName="정화의 빛", cls="mage", tag="힐·버프", evo=false, mp=20f, cd=8f, range=260f, lockT=0.68f, applyAt=0.6f, dur=1.8f, hits=new float[]{}, invuln=null, leap=0f, leaps=null, fxKey="base_07", desc="빛기둥: 아군 회복 30 + 적 피해 30", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=80f,heal=30f,dmg=30f}} });
      Add(new SkillDef{ id=301, name="도발", baseName="도발", cls="tank", tag="방어", evo=false, mp=10f, cd=8f, range=0f, lockT=0.38f, applyAt=0.3f, dur=1.6f, hits=new float[]{}, invuln=null, leap=0f, leaps=null, fxKey="base_10", desc="주변 적이 3초간 나만 공격 + 받는 피해 30% 감소", hit=new SkillHit[]{new SkillHit{kind="taunt",r=180f,t=3f,dr=0.3f}} });
      Add(new SkillDef{ id=302, name="방패 들기", baseName="방패 들기", cls="tank", tag="방어", evo=false, mp=12f, cd=9f, range=0f, lockT=0.3f, applyAt=0.1f, dur=2.2f, hits=new float[]{0.9f,1.4f}, invuln=null, leap=0f, leaps=null, fxKey="base_11", desc="3초간 받는 피해 65% 감소", hit=new SkillHit[]{new SkillHit{kind="self",dr=0.65f,t=3f}} });
      Add(new SkillDef{ id=303, name="수호 연결", baseName="수호 연결", cls="tank", tag="방어", evo=false, mp=15f, cd=12f, range=260f, lockT=0.38f, applyAt=0.3f, dur=2f, hits=new float[]{}, invuln=null, leap=0f, leaps=null, fxKey="base_12", desc="조준한 아군이 받는 피해 40%를 대신 받음 (6초)", hit=new SkillHit[]{new SkillHit{kind="link",share=0.4f,t=6f}} });
      Add(new SkillDef{ id=304, name="방패 돌진", baseName="방패 돌진", cls="tank", tag="방어", evo=false, mp=12f, cd=7f, range=0f, lockT=1.607f, applyAt=0.32f, dur=1.8f, hits=new float[]{0.32f}, invuln=null, leap=0f, leaps=null, fxKey="base_13", desc="앞으로 박치기: 피해 30 + 1초 기절", hit=new SkillHit[]{new SkillHit{kind="line",len=130f,width=60f,dmg=30f,pierce=true,stun=1f}} });
      Add(new SkillDef{ id=305, name="도끼 휘두르기", baseName="도끼 휘두르기", cls="tank", tag="광전사", evo=false, mp=10f, cd=4f, range=0f, lockT=0.32f, applyAt=0.24f, dur=1.3f, hits=new float[]{0.24f}, invuln=null, leap=0f, leaps=null, fxKey="base_14", desc="앞쪽 넓게 베기 (피해 42)", hit=new SkillHit[]{new SkillHit{kind="cone",r=95f,half=1.2f,dmg=42f}} });
      Add(new SkillDef{ id=306, name="피의 갈증", baseName="피의 갈증", cls="tank", tag="광전사", evo=false, mp=12f, cd=6f, range=0f, lockT=0.33f, applyAt=0.25f, dur=2.2f, hits=new float[]{0.25f}, invuln=null, leap=0f, leaps=null, fxKey="base_15", desc="베고 피해의 60%만큼 체력 흡수", hit=new SkillHit[]{new SkillHit{kind="cone",r=90f,half=0.9f,dmg=32f,lifesteal=0.6f}} });
      Add(new SkillDef{ id=307, name="분노 축적", baseName="분노 축적", cls="tank", tag="광전사", evo=false, mp=15f, cd=12f, range=0f, lockT=1.48f, applyAt=0.8f, dur=2.4f, hits=new float[]{0.8f,1.4f}, invuln=null, leap=0f, leaps=null, fxKey="base_16", desc="분노 오라 2번 + 6초간 공격력 40% 증가", hit=new SkillHit[]{new SkillHit{kind="circle",at="self",r=80f,dmg=14f}} });
      Add(new SkillDef{ id=308, name="대지 강타", baseName="대지 강타", cls="tank", tag="광전사", evo=false, mp=18f, cd=8f, range=180f, lockT=0.63f, applyAt=0.55f, dur=2f, hits=new float[]{0.55f}, invuln=null, leap=0f, leaps=null, fxKey="base_17", desc="뛰어올라 내리찍기: 피해 48 + 0.8초 기절", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=90f,dmg=48f,stun=0.8f}} });
      Add(new SkillDef{ id=101, name="돌진 베기", baseName="돌진 베기", cls="swordsman", tag="연속베기", evo=false, mp=12f, cd=5f, range=0f, lockT=1.407f, applyAt=0.3f, dur=1.6f, hits=new float[]{0.3f}, invuln=null, leap=0f, leaps=null, fxKey="base_20", desc="순간 돌진하며 직선 베기 (피해 48)", hit=new SkillHit[]{new SkillHit{kind="line",len=160f,width=44f,dmg=48f,pierce=true}} });
      Add(new SkillDef{ id=102, name="회전베기", baseName="회전베기", cls="swordsman", tag="연속베기", evo=false, mp=14f, cd=6f, range=0f, lockT=0.98f, applyAt=0.3f, dur=1.8f, hits=new float[]{0.3f,0.5f,0.7f,0.9f}, invuln=null, leap=0f, leaps=null, fxKey="base_21", desc="제자리 회전 4연타 (주변 16×4)", hit=new SkillHit[]{new SkillHit{kind="circle",at="self",r=90f,dmg=16f}} });
      Add(new SkillDef{ id=103, name="출혈 일격", baseName="출혈 일격", cls="swordsman", tag="연속베기", evo=false, mp=12f, cd=6f, range=0f, lockT=0.32f, applyAt=0.24f, dur=1.6f, hits=new float[]{0.24f}, invuln=null, leap=0f, leaps=null, fxKey="base_22", desc="베기 32 + 4초 출혈 (초당 7)", hit=new SkillHit[]{new SkillHit{kind="cone",r=95f,half=0.9f,dmg=32f,dot=7f}} });
      Add(new SkillDef{ id=104, name="연속 찌르기", baseName="연속 찌르기", cls="swordsman", tag="연속베기", evo=false, mp=12f, cd=5f, range=0f, lockT=0.68f, applyAt=0.2f, dur=1.4f, hits=new float[]{0.2f,0.3f,0.4f,0.5f,0.6f}, invuln=null, leap=0f, leaps=null, fxKey="base_23", desc="앞으로 5연속 찌르기 (11×5)", hit=new SkillHit[]{new SkillHit{kind="line",len=120f,width=36f,dmg=11f,pierce=true}} });
      Add(new SkillDef{ id=105, name="패링", baseName="패링", cls="swordsman", tag="카운터", evo=false, mp=15f, cd=9f, range=0f, lockT=1.13f, applyAt=0.8f, dur=2.2f, hits=new float[]{0.8f,1.05f}, invuln=new float[]{0f,1.05f}, leap=0f, leaps=null, fxKey="base_24", desc="1초간 무적 자세 → 반격 베기 2번 (26×2)", hit=new SkillHit[]{new SkillHit{kind="cone",r=100f,half=1f,dmg=26f}} });
      Add(new SkillDef{ id=106, name="반격의 자세", baseName="반격의 자세", cls="swordsman", tag="카운터", evo=false, mp=18f, cd=10f, range=260f, lockT=1.707f, applyAt=1f, dur=2.4f, hits=new float[]{1f,1.5f}, invuln=new float[]{0f,1.7f}, leap=0f, leaps=null, fxKey="base_25", desc="1.7초 무적 + 조준점 근처 적에게 순간이동 베기 2번", hit=new SkillHit[]{new SkillHit{kind="nearest",r=220f,dmg=38f}} });
      Add(new SkillDef{ id=107, name="검기", baseName="검기", cls="swordsman", tag="카운터", evo=false, mp=12f, cd=4f, range=0f, lockT=0.53f, applyAt=0.45f, dur=1.4f, hits=new float[]{0.45f}, invuln=null, leap=0f, leaps=null, fxKey="base_26", desc="초승달 검기 발사 (관통)", hit=new SkillHit[]{new SkillHit{kind="line",len=320f,width=44f,dmg=36f,pierce=true}} });
      Add(new SkillDef{ id=108, name="일섬", baseName="일섬", cls="swordsman", tag="카운터", evo=false, mp=20f, cd=10f, range=0f, lockT=2.207f, applyAt=1.4f, dur=2.6f, hits=new float[]{1.4f}, invuln=new float[]{0.9f,1.5f}, leap=0f, leaps=null, fxKey="base_27", desc="기를 모아 일직선 발도 (피해 95)", hit=new SkillHit[]{new SkillHit{kind="line",len=300f,width=50f,dmg=95f,pierce=true}} });
      Add(new SkillDef{ id=401, name="관통 사격", baseName="관통 사격", cls="archer", tag="저격", evo=false, mp=12f, cd=4f, range=0f, lockT=0.36f, applyAt=0.28f, dur=1.3f, hits=new float[]{0.28f}, invuln=null, leap=0f, leaps=null, fxKey="base_30", desc="화면 끝까지 관통하는 화살", hit=new SkillHit[]{new SkillHit{kind="line",len=440f,width=26f,dmg=42f,pierce=true}} });
      Add(new SkillDef{ id=402, name="매의 눈", baseName="매의 눈", cls="archer", tag="저격", evo=false, mp=15f, cd=8f, range=0f, lockT=1.48f, applyAt=0.8f, dur=2.4f, hits=new float[]{0.8f,1.1f,1.4f}, invuln=null, leap=0f, leaps=null, fxKey="base_31", desc="황금 화살 3발 (26×3, 치명)", hit=new SkillHit[]{new SkillHit{kind="line",len=400f,width=26f,dmg=26f,pierce=false}} });
      Add(new SkillDef{ id=403, name="집중 사격", baseName="집중 사격", cls="archer", tag="저격", evo=false, mp=18f, cd=9f, range=0f, lockT=2.18f, applyAt=2.1f, dur=2.6f, hits=new float[]{2.1f}, invuln=null, leap=0f, leaps=null, fxKey="base_32", desc="2초 조준 후 굵은 관통 화살 (피해 120)", hit=new SkillHit[]{new SkillHit{kind="line",len=480f,width=36f,dmg=120f,pierce=true}} });
      Add(new SkillDef{ id=404, name="후방 도약", baseName="후방 도약", cls="archer", tag="저격", evo=false, mp=12f, cd=7f, range=0f, lockT=0.7f, applyAt=0.62f, dur=1.8f, hits=new float[]{0.62f}, invuln=null, leap=110f, leaps=null, fxKey="base_33", desc="뒤로 뛰며 공중에서 사격 (회피기)", hit=new SkillHit[]{new SkillHit{kind="line",len=380f,width=26f,dmg=30f,pierce=false}} });
      Add(new SkillDef{ id=405, name="덫 설치", baseName="덫 설치", cls="archer", tag="사냥꾼", evo=false, mp=12f, cd=8f, range=240f, lockT=1.48f, applyAt=1.4f, dur=2.6f, hits=new float[]{1.4f}, invuln=null, leap=0f, leaps=null, fxKey="base_34", desc="조준점에 덫: 피해 45 + 1.5초 묶기", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=45f,dmg=45f,stun=1.5f}} });
      Add(new SkillDef{ id=406, name="독화살", baseName="독화살", cls="archer", tag="사냥꾼", evo=false, mp=12f, cd=6f, range=0f, lockT=0.48f, applyAt=0.4f, dur=2.4f, hits=new float[]{0.4f}, invuln=null, leap=0f, leaps=null, fxKey="base_35", desc="맞은 적 5초 중독 (초당 8)", hit=new SkillHit[]{new SkillHit{kind="line",len=400f,width=26f,dmg=16f,pierce=false,dot=8f}} });
      Add(new SkillDef{ id=407, name="다발 사격", baseName="다발 사격", cls="archer", tag="사냥꾼", evo=false, mp=12f, cd=5f, range=0f, lockT=0.48f, applyAt=0.4f, dur=1.4f, hits=new float[]{0.4f}, invuln=null, leap=0f, leaps=null, fxKey="base_36", desc="부채꼴 화살 5발 (18×5)", hit=new SkillHit[]{new SkillHit{kind="fan",count=5f,spread=0.18f,len=300f,width=24f,dmg=18f}} });
      Add(new SkillDef{ id=408, name="폭탄 화살", baseName="폭탄 화살", cls="archer", tag="사냥꾼", evo=false, mp=15f, cd=6f, range=320f, lockT=0.68f, applyAt=0.6f, dur=2.2f, hits=new float[]{0.6f}, invuln=null, leap=0f, leaps=null, fxKey="base_37", desc="조준점 폭발 (반경 70)", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=70f,dmg=48f}} });
      Add(new SkillDef{ id=201, name="메테오", baseName="파이어볼", cls="mage", tag="진화 · 딜", evo=true, mp=25f, cd=7f, range=340f, lockT=1.13f, applyAt=1.05f, dur=2.6f, hits=new float[]{1.05f}, invuln=null, leap=0f, leaps=null, fxKey="evo_00", desc="운석 낙하: 넓은 폭발 110 + 기절", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=95f,dmg=110f,stun=0.6f}} });
      Add(new SkillDef{ id=202, name="뇌신의 심판", baseName="체인 라이트닝", cls="mage", tag="진화 · 딜", evo=true, mp=28f, cd=7f, range=320f, lockT=1.38f, applyAt=0.5f, dur=2.4f, hits=new float[]{0.5f,0.7f,0.9f,1.1f,1.3f}, invuln=null, leap=0f, leaps=null, fxKey="evo_01", desc="조준점에 낙뢰 5연속 (범위 22×5)", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=75f,dmg=22f}} });
      Add(new SkillDef{ id=203, name="블랙홀", baseName="다크 오브", cls="mage", tag="진화 · 딜", evo=true, mp=32f, cd=10f, range=300f, lockT=2.08f, applyAt=2f, dur=2.8f, hits=new float[]{2f}, invuln=null, leap=0f, leaps=null, fxKey="evo_02", desc="주변 적을 빨아들인 뒤 대폭발 130", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=120f,dmg=130f,pull=70f,stun=0.5f}} });
      Add(new SkillDef{ id=204, name="빙하 감옥", baseName="아이스 스피어", cls="mage", tag="진화 · 딜", evo=true, mp=22f, cd=7f, range=0f, lockT=1.68f, applyAt=0.36f, dur=2.4f, hits=new float[]{0.36f,1.6f}, invuln=null, leap=0f, leaps=null, fxKey="evo_03", desc="고드름 3발로 가두고(1.3초 정지) 감옥째 깨뜨림 70", hit=new SkillHit[]{new SkillHit{kind="fan",count=3f,spread=0.12f,len=340f,width=30f,dmg=30f}, new SkillHit{kind="shatter",r=420f,dmg=70f}} });
      Add(new SkillDef{ id=205, name="생명의 성역", baseName="힐링 서클", cls="mage", tag="진화 · 힐·버프", evo=true, mp=35f, cd=12f, range=260f, lockT=0.88f, applyAt=0.8f, dur=2.8f, hits=new float[]{}, invuln=null, leap=0f, leaps=null, fxKey="evo_04", desc="넓은 성역: 안의 아군 체력 80 회복", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=150f,heal=80f}} });
      Add(new SkillDef{ id=206, name="수호의 결계", baseName="아케인 실드", cls="mage", tag="진화 · 힐·버프", evo=true, mp=30f, cd=14f, range=0f, lockT=1.63f, applyAt=0.6f, dur=2.6f, hits=new float[]{1.2f,1.55f}, invuln=null, leap=0f, leaps=null, fxKey="evo_05", desc="주변 아군 전체 보호막 60 (6초)", hit=new SkillHit[]{new SkillHit{kind="shieldAll",r=170f,absorb=60f,t=6f}} });
      Add(new SkillDef{ id=207, name="마나 각성", baseName="마나 버스트", cls="mage", tag="진화 · 힐·버프", evo=true, mp=15f, cd=18f, range=0f, lockT=0.58f, applyAt=0.5f, dur=2.6f, hits=new float[]{}, invuln=null, leap=0f, leaps=null, fxKey="evo_06", desc="주변 아군 마나 +60, 공격력 40% (8초)", hit=new SkillHit[]{new SkillHit{kind="party",r=230f,mp=60f,dmgMul=1.4f,t=8f}} });
      Add(new SkillDef{ id=208, name="신성 폭발", baseName="정화의 빛", cls="mage", tag="진화 · 힐·버프", evo=true, mp=30f, cd=10f, range=300f, lockT=0.83f, applyAt=0.75f, dur=2.4f, hits=new float[]{0.75f}, invuln=null, leap=0f, leaps=null, fxKey="evo_07", desc="거대한 빛 십자: 아군 회복 50 + 적 피해 70", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=120f,heal=50f,dmg=70f}} });
      Add(new SkillDef{ id=301, name="절대 도발", baseName="도발", cls="tank", tag="진화 · 방어", evo=true, mp=15f, cd=10f, range=0f, lockT=0.68f, applyAt=0.6f, dur=2.2f, hits=new float[]{0.6f}, invuln=null, leap=0f, leaps=null, fxKey="evo_10", desc="넓게 끌어당기며 5초 도발 + 피해 50% 감소", hit=new SkillHit[]{new SkillHit{kind="taunt",r=260f,t=5f,dr=0.5f,pull=50f}} });
      Add(new SkillDef{ id=302, name="반사 방패", baseName="방패 들기", cls="tank", tag="진화 · 방어", evo=true, mp=18f, cd=11f, range=0f, lockT=0.3f, applyAt=0.1f, dur=2.4f, hits=new float[]{0.9f,1.25f}, invuln=null, leap=0f, leaps=null, fxKey="evo_11", desc="4초간 피해 80% 감소 + 받은 피해 60% 반사", hit=new SkillHit[]{new SkillHit{kind="self",dr=0.8f,reflect=0.6f,t=4f}} });
      Add(new SkillDef{ id=303, name="희생의 사슬", baseName="수호 연결", cls="tank", tag="진화 · 방어", evo=true, mp=22f, cd=14f, range=0f, lockT=0.58f, applyAt=0.5f, dur=2.4f, hits=new float[]{}, invuln=null, leap=0f, leaps=null, fxKey="evo_12", desc="주변 아군 전원의 피해 50%를 대신 받음 (8초)", hit=new SkillHit[]{new SkillHit{kind="link",share=0.5f,t=8f,all=240f}} });
      Add(new SkillDef{ id=304, name="철벽 돌격", baseName="방패 돌진", cls="tank", tag="진화 · 방어", evo=true, mp=18f, cd=8f, range=0f, lockT=1.807f, applyAt=0.36f, dur=2f, hits=new float[]{0.36f}, invuln=null, leap=0f, leaps=null, fxKey="evo_13", desc="돌격: 피해 55 + 1.5초 기절 + 밀어내기", hit=new SkillHit[]{new SkillHit{kind="line",len=180f,width=70f,dmg=55f,pierce=true,stun=1.5f,push=60f}} });
      Add(new SkillDef{ id=305, name="대회전 참격", baseName="도끼 휘두르기", cls="tank", tag="진화 · 광전사", evo=true, mp=16f, cd=6f, range=0f, lockT=0.88f, applyAt=0.3f, dur=2f, hits=new float[]{0.3f,0.55f,0.8f}, invuln=null, leap=0f, leaps=null, fxKey="evo_14", desc="360도 회전 3연타 (주변 30×3)", hit=new SkillHit[]{new SkillHit{kind="circle",at="self",r=115f,dmg=30f}} });
      Add(new SkillDef{ id=306, name="피의 군주", baseName="피의 갈증", cls="tank", tag="진화 · 광전사", evo=true, mp=20f, cd=9f, range=220f, lockT=0.48f, applyAt=0.4f, dur=2.6f, hits=new float[]{0.4f}, invuln=null, leap=0f, leaps=null, fxKey="evo_15", desc="피 가시 60 + 준 피해만큼 크게 회복", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=85f,dmg=60f,lifesteal=1f}} });
      Add(new SkillDef{ id=307, name="분노 폭발", baseName="분노 축적", cls="tank", tag="진화 · 광전사", evo=true, mp=22f, cd=14f, range=0f, lockT=1.48f, applyAt=1.4f, dur=2.6f, hits=new float[]{1.4f}, invuln=null, leap=0f, leaps=null, fxKey="evo_16", desc="분노가 차오른 뒤 사방 폭발 90 + 8초 공격력 50%", hit=new SkillHit[]{new SkillHit{kind="circle",at="self",r=170f,dmg=90f}} });
      Add(new SkillDef{ id=308, name="지진", baseName="대지 강타", cls="tank", tag="진화 · 광전사", evo=true, mp=28f, cd=11f, range=220f, lockT=1.43f, applyAt=0.55f, dur=2.8f, hits=new float[]{0.55f,0.95f,1.35f}, invuln=null, leap=0f, leaps=null, fxKey="evo_17", desc="내려찍기 3연속, 갈수록 넓게 (35·35·45)", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=90f,dmg=35f,stun=0.5f}, new SkillHit{kind="circle",at="aim",r=125f,dmg=35f,stun=0.5f}, new SkillHit{kind="circle",at="aim",r=160f,dmg=45f,stun=0.8f}} });
      Add(new SkillDef{ id=101, name="섬광일섬", baseName="돌진 베기", cls="swordsman", tag="진화 · 연속베기", evo=true, mp=20f, cd=7f, range=0f, lockT=1.507f, applyAt=0.25f, dur=2.2f, hits=new float[]{0.25f,0.45f,0.65f}, invuln=null, leap=0f, leaps=null, fxKey="evo_20", desc="꿰뚫고 왕복 3번 (관통 40×3)", hit=new SkillHit[]{new SkillHit{kind="line",len=230f,width=50f,dmg=40f,pierce=true}} });
      Add(new SkillDef{ id=102, name="칼날 폭풍", baseName="회전베기", cls="swordsman", tag="진화 · 연속베기", evo=true, mp=22f, cd=9f, range=0f, lockT=2.207f, applyAt=0.5f, dur=2.4f, hits=new float[]{0.5f,0.75f,1f,1.25f}, invuln=null, leap=0f, leaps=null, fxKey="evo_21", desc="회오리를 두르고 4연타 (주변 26×4)", hit=new SkillHit[]{new SkillHit{kind="circle",at="self",r=125f,dmg=26f}} });
      Add(new SkillDef{ id=103, name="피의 축제", baseName="출혈 일격", cls="swordsman", tag="진화 · 연속베기", evo=true, mp=20f, cd=9f, range=0f, lockT=1.38f, applyAt=0.24f, dur=2.4f, hits=new float[]{0.24f,1.3f}, invuln=null, leap=0f, leaps=null, fxKey="evo_22", desc="출혈을 쌓고 마지막 칼에 한꺼번에 터뜨림", hit=new SkillHit[]{new SkillHit{kind="cone",r=100f,half=1f,dmg=30f,dot=12f}, new SkillHit{kind="cone",r=120f,half=1.2f,dmg=40f,detonate=true}} });
      Add(new SkillDef{ id=104, name="백열섬", baseName="연속 찌르기", cls="swordsman", tag="진화 · 연속베기", evo=true, mp=22f, cd=8f, range=0f, lockT=1.03f, applyAt=0.2f, dur=2f, hits=new float[]{0.2f,0.25f,0.3f,0.35f,0.4f,0.45f,0.5f,0.55f,0.6f,0.65f,0.7f,0.75f,0.95f}, invuln=null, leap=0f, leaps=null, fxKey="evo_23", desc="찌르기 12연타 + 마무리 (9×12 + 45)", hit=new SkillHit[]{new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=150f,width=60f,dmg=9f,pierce=true}, new SkillHit{kind="line",len=170f,width=60f,dmg=45f,pierce=true}} });
      Add(new SkillDef{ id=105, name="완벽한 반격", baseName="패링", cls="swordsman", tag="진화 · 카운터", evo=true, mp=22f, cd=12f, range=280f, lockT=1.907f, applyAt=0.8f, dur=2.8f, hits=new float[]{0.8f,1.3f,1.4f,1.5f,1.6f,1.7f}, invuln=new float[]{0f,1.75f}, leap=0f, leaps=null, fxKey="evo_24", desc="1.7초 무적 + 멈춘 시간 속 5연속 베기 (40×5)", hit=new SkillHit[]{new SkillHit{kind="cone",r=100f,half=1f,dmg=30f}, new SkillHit{kind="nearest",r=260f,dmg=40f}} });
      Add(new SkillDef{ id=106, name="명경지수", baseName="반격의 자세", cls="swordsman", tag="진화 · 카운터", evo=true, mp=25f, cd=12f, range=280f, lockT=1.707f, applyAt=1f, dur=2.6f, hits=new float[]{1f,1.5f}, invuln=new float[]{0f,2f}, leap=0f, leaps=null, fxKey="evo_25", desc="2초 무적, 물 분신 반격 2번 (70×2)", hit=new SkillHit[]{new SkillHit{kind="nearest",r=260f,dmg=70f}} });
      Add(new SkillDef{ id=107, name="천검", baseName="검기", cls="swordsman", tag="진화 · 카운터", evo=true, mp=20f, cd=6f, range=0f, lockT=0.66f, applyAt=0.5f, dur=1.8f, hits=new float[]{0.5f,0.52f,0.54f,0.56f,0.58f}, invuln=null, leap=0f, leaps=null, fxKey="evo_26", desc="부채꼴 검기 5발 (관통 30×5)", hit=new SkillHit[]{new SkillHit{kind="line",len=340f,width=40f,dmg=30f,pierce=true,angOff=-0.28f}, new SkillHit{kind="line",len=340f,width=40f,dmg=30f,pierce=true,angOff=-0.14f}, new SkillHit{kind="line",len=340f,width=40f,dmg=30f,pierce=true,angOff=0f}, new SkillHit{kind="line",len=340f,width=40f,dmg=30f,pierce=true,angOff=0.14f}, new SkillHit{kind="line",len=340f,width=40f,dmg=30f,pierce=true,angOff=0.28f}} });
      Add(new SkillDef{ id=108, name="무명", baseName="일섬", cls="swordsman", tag="진화 · 카운터", evo=true, mp=30f, cd=14f, range=0f, lockT=2.607f, applyAt=1.7f, dur=3f, hits=new float[]{1.7f}, invuln=new float[]{1f,2f}, leap=0f, leaps=null, fxKey="evo_27", desc="화면을 가로지르는 한 줄 (피해 220)", hit=new SkillHit[]{new SkillHit{kind="line",len=1300f,width=70f,dmg=220f,pierce=true}} });
      Add(new SkillDef{ id=401, name="레일 애로우", baseName="관통 사격", cls="archer", tag="진화 · 저격", evo=true, mp=20f, cd=7f, range=0f, lockT=1.107f, applyAt=0.95f, dur=2.2f, hits=new float[]{0.95f}, invuln=null, leap=0f, leaps=null, fxKey="evo_30", desc="충전 후 화면 끝까지 굵은 빛줄기 130", hit=new SkillHit[]{new SkillHit{kind="line",len=1300f,width=44f,dmg=130f,pierce=true}} });
      Add(new SkillDef{ id=402, name="사냥꾼의 표식", baseName="매의 눈", cls="archer", tag="진화 · 저격", evo=true, mp=20f, cd=10f, range=0f, lockT=1.78f, applyAt=0.9f, dur=2.6f, hits=new float[]{0.9f,1.7f}, invuln=null, leap=0f, leaps=null, fxKey="evo_31", desc="표식 화살 40 → 1초 뒤 표식 폭발 90", hit=new SkillHit[]{new SkillHit{kind="line",len=420f,width=30f,dmg=40f,pierce=false,mark=true}, new SkillHit{kind="marked",r=80f,dmg=90f}} });
      Add(new SkillDef{ id=403, name="명경 사격", baseName="집중 사격", cls="archer", tag="진화 · 저격", evo=true, mp=24f, cd=10f, range=0f, lockT=1.68f, applyAt=1f, dur=2.6f, hits=new float[]{1f,1.15f,1.3f,1.45f,1.6f}, invuln=null, leap=0f, leaps=null, fxKey="evo_32", desc="금빛 화살 5발 속사 (38×5)", hit=new SkillHit[]{new SkillHit{kind="line",len=480f,width=30f,dmg=38f,pierce=false}} });
      Add(new SkillDef{ id=404, name="바람걸음", baseName="후방 도약", cls="archer", tag="진화 · 저격", evo=true, mp=18f, cd=8f, range=0f, lockT=1.33f, applyAt=0.6f, dur=2.4f, hits=new float[]{0.6f,1.25f}, invuln=null, leap=200f, leaps=new float[][]{new float[]{0.1f,0.5f},new float[]{0.75f,1.15f}}, fxKey="evo_33", desc="뒤로 두 번 도약하며 2발씩 사격", hit=new SkillHit[]{new SkillHit{kind="fan",count=2f,spread=0.08f,len=380f,width=26f,dmg=28f}} });
      Add(new SkillDef{ id=405, name="폭발 덫", baseName="덫 설치", cls="archer", tag="진화 · 사냥꾼", evo=true, mp=20f, cd=10f, range=260f, lockT=1.78f, applyAt=1.4f, dur=2.8f, hits=new float[]{1.4f,1.55f,1.7f}, invuln=null, leap=0f, leaps=null, fxKey="evo_34", desc="덫 3개 한 줄 연쇄 폭발 (45×3)", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=60f,dmg=45f,stun=0.8f,along=-60f}, new SkillHit{kind="circle",at="aim",r=60f,dmg=45f,stun=0.8f,along=0f}, new SkillHit{kind="circle",at="aim",r=60f,dmg=45f,stun=0.8f,along=60f}} });
      Add(new SkillDef{ id=406, name="역병 화살", baseName="독화살", cls="archer", tag="진화 · 사냥꾼", evo=true, mp=18f, cd=8f, range=0f, lockT=0.48f, applyAt=0.4f, dur=2.8f, hits=new float[]{0.4f}, invuln=null, leap=0f, leaps=null, fxKey="evo_35", desc="맞은 자리에 독구름: 주변 전부 중독 (초당 14)", hit=new SkillHit[]{new SkillHit{kind="line",len=400f,width=26f,dmg=20f,pierce=false,cloudR=110f,cloudDot=14f}} });
      Add(new SkillDef{ id=407, name="화살비", baseName="다발 사격", cls="archer", tag="진화 · 사냥꾼", evo=true, mp=24f, cd=10f, range=320f, lockT=1.78f, applyAt=0.9f, dur=2.6f, hits=new float[]{0.9f,1f,1.1f,1.2f,1.3f,1.4f,1.5f,1.6f,1.7f}, invuln=null, leap=0f, leaps=null, fxKey="evo_36", desc="넓은 범위 화살비 9번 (14×9)", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=115f,dmg=14f}} });
      Add(new SkillDef{ id=408, name="집속탄", baseName="폭탄 화살", cls="archer", tag="진화 · 사냥꾼", evo=true, mp=24f, cd=9f, range=320f, lockT=1.43f, applyAt=0.6f, dur=2.6f, hits=new float[]{0.6f,0.85f,0.95f,1.05f,1.15f,1.25f,1.35f}, invuln=null, leap=0f, leaps=null, fxKey="evo_37", desc="큰 폭발 55 + 작은 폭탄 6개 연쇄 (18×6)", hit=new SkillHit[]{new SkillHit{kind="circle",at="aim",r=75f,dmg=55f}, new SkillHit{kind="circle",at="aim",r=125f,dmg=18f}} });
    }

    public static SkillDef Find(int skillId, bool evolved)
    {
      foreach (var d in All) if (d.id == skillId && d.evo == evolved) return d;
      return null;
    }
    public static SkillDef EvolutionOf(string name)
    {
      foreach (var d in All) if (d.evo && d.baseName == name) return d;
      return null;
    }
    public static List<SkillDef> ClassPool(string cls)
    {
      var l = new List<SkillDef>();
      foreach (var d in All) if (d.cls == cls && !d.evo) l.Add(d);
      return l;
    }
    // 분노 축적 / 분노 폭발: 시전 즉시 자기 공격 버프
    public static float SelfBuffMul(string name, out float t)
    {
      if (name == "분노 축적") { t = 6f; return 1.4f; }
      if (name == "분노 폭발") { t = 8f; return 1.5f; }
      t = 0; return 0;
    }
  }
}
