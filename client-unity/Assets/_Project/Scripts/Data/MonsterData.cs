// 자동 생성 파일 (gen_data.py)
// 출처: 팀원 monsterTable.ts (체력·피해·범위 임시값) + 몬스터 랩 V11 원본 기술 목록·길이
using System.Collections.Generic;

namespace TLR.Data
{
  public class MonHit { public float p, r, dmg, ox, push, len, width, ring, count; public string kind, at; }
  public class MonSkillDef { public int sk; public float cd, range, hpBelow; public MonHit[] hits; }
  public class MonDef
  {
    public int n, hp; public string name, kind;
    public float speed, r, keepAway, reach, basicDmg, basicR, basicCd, dr;
    public bool ranged;
    public MonSkillDef[] skills;
  }
  public class MonSkillInfo { public int mon; public string name, desc, kind; public float dur; }

  public static class MonsterData
  {
    public static readonly MonDef[] Monsters = new MonDef[]
    {
      new MonDef{ n=1, name="해골 검사", kind="slash", hp=500, speed=76f, r=18f, ranged=false, keepAway=0f, reach=52f, basicDmg=6f, basicR=24f, basicCd=1.1f, dr=0f, skills=new MonSkillDef[]{new MonSkillDef{sk=0, cd=8f, range=70f, hpBelow=0f, hits=new MonHit[]{new MonHit{p=0.47f,kind="circle",at="target",r=34f,dmg=9f}, new MonHit{p=0.6f,kind="circle",at="target",r=34f,dmg=9f}}}} },
      new MonDef{ n=2, name="해골 방패병", kind="shield", hp=700, speed=62f, r=20f, ranged=false, keepAway=0f, reach=56f, basicDmg=7f, basicR=26f, basicCd=1.2f, dr=0.2f, skills=new MonSkillDef[]{new MonSkillDef{sk=1, cd=9f, range=80f, hpBelow=0f, hits=new MonHit[]{new MonHit{p=0.46f,kind="circle",at="target",r=32f,dmg=7f,push=30f}, new MonHit{p=0.55f,kind="circle",at="target",r=40f,dmg=7f,push=30f}, new MonHit{p=0.64f,kind="circle",at="target",r=48f,dmg=7f,push=30f}}}} },
      new MonDef{ n=3, name="해골 궁수", kind="arrow", hp=700, speed=70f, r=18f, ranged=true, keepAway=150f, reach=300f, basicDmg=8f, basicR=22f, basicCd=1.3f, dr=0f, skills=new MonSkillDef[]{new MonSkillDef{sk=2, cd=8f, range=320f, hpBelow=0f, hits=new MonHit[]{new MonHit{p=0.53f,kind="circle",at="target",r=28f,dmg=9f}, new MonHit{p=0.625f,kind="circle",at="target",r=28f,dmg=9f}, new MonHit{p=0.72f,kind="circle",at="target",r=28f,dmg=9f}}}} },
      new MonDef{ n=4, name="해골 마법사", kind="magic", hp=850, speed=64f, r=18f, ranged=true, keepAway=150f, reach=280f, basicDmg=9f, basicR=24f, basicCd=1.4f, dr=0f, skills=new MonSkillDef[]{new MonSkillDef{sk=3, cd=9f, range=300f, hpBelow=0f, hits=new MonHit[]{new MonHit{p=0.62f,kind="circle",at="target",r=30f,dmg=10f}, new MonHit{p=0.705f,kind="circle",at="target",r=30f,dmg=10f}, new MonHit{p=0.79f,kind="circle",at="target",r=30f,dmg=10f}}}} },
      new MonDef{ n=5, name="해골 돌격병", kind="spear", hp=1500, speed=78f, r=19f, ranged=false, keepAway=0f, reach=82f, basicDmg=14f, basicR=30f, basicCd=1f, dr=0f, skills=new MonSkillDef[]{new MonSkillDef{sk=4, cd=7f, range=150f, hpBelow=0f, hits=new MonHit[]{new MonHit{p=0.55f,kind="line",len=150f,width=40f,dmg=20f}, new MonHit{p=0.645f,kind="line",len=150f,width=40f,dmg=16f}}}} },
      new MonDef{ n=6, name="해골 폭탄병", kind="bomb", hp=1400, speed=70f, r=20f, ranged=true, keepAway=120f, reach=200f, basicDmg=13f, basicR=34f, basicCd=1.4f, dr=0f, skills=new MonSkillDef[]{new MonSkillDef{sk=5, cd=99f, range=170f, hpBelow=0.35f, hits=new MonHit[]{new MonHit{p=0.69f,kind="circle",at="target",r=56f,dmg=40f}, new MonHit{p=0.78f,kind="circle",at="target",r=44f,dmg=24f,ox=-22f}, new MonHit{p=0.78f,kind="circle",at="target",r=44f,dmg=24f,ox=22f}, new MonHit{p=0.8f,kind="selfdestruct"}}}} },
      new MonDef{ n=7, name="해골 사제", kind="ritual", hp=1600, speed=60f, r=19f, ranged=true, keepAway=160f, reach=260f, basicDmg=12f, basicR=28f, basicCd=1.4f, dr=0f, skills=new MonSkillDef[]{new MonSkillDef{sk=6, cd=16f, range=999f, hpBelow=0f, hits=new MonHit[]{new MonHit{p=0.4f,kind="summon",count=5f}}}} },
      new MonDef{ n=8, name="해골 기사", kind="heavy", hp=2400, speed=62f, r=22f, ranged=false, keepAway=0f, reach=64f, basicDmg=18f, basicR=34f, basicCd=1.2f, dr=0.2f, skills=new MonSkillDef[]{new MonSkillDef{sk=7, cd=7f, range=100f, hpBelow=0f, hits=new MonHit[]{new MonHit{p=0.47f,kind="line",len=84f,width=44f,dmg=30f}}}} },
      new MonDef{ n=9, name="해골 암살자", kind="assassin", hp=2000, speed=108f, r=18f, ranged=false, keepAway=0f, reach=74f, basicDmg=14f, basicR=30f, basicCd=0.8f, dr=0f, skills=new MonSkillDef[]{new MonSkillDef{sk=8, cd=6f, range=110f, hpBelow=0f, hits=new MonHit[]{new MonHit{p=0.53f,kind="circle",at="target",r=42f,dmg=15f}, new MonHit{p=0.625f,kind="circle",at="target",r=42f,dmg=15f}, new MonHit{p=0.72f,kind="circle",at="target",r=42f,dmg=15f}}}} },
      new MonDef{ n=10, name="해골 군주", kind="lord", hp=4500, speed=64f, r=24f, ranged=true, keepAway=120f, reach=300f, basicDmg=18f, basicR=30f, basicCd=1.3f, dr=0f, skills=new MonSkillDef[]{new MonSkillDef{sk=9, cd=9f, range=340f, hpBelow=0f, hits=new MonHit[]{new MonHit{p=0.62f,kind="line",len=-1,width=36f,dmg=42f}}},new MonSkillDef{sk=10, cd=8f, range=200f, hpBelow=0f, hits=new MonHit[]{new MonHit{p=0.55f,kind="circle",at="target",r=22f,dmg=26f}, new MonHit{p=0.635f,kind="circle",at="target",r=22f,dmg=26f,ox=-19f}, new MonHit{p=0.635f,kind="circle",at="target",r=22f,dmg=26f,ox=19f}, new MonHit{p=0.72f,kind="circle",at="target",r=22f,dmg=26f,ox=-38f}, new MonHit{p=0.72f,kind="circle",at="target",r=22f,dmg=26f,ox=38f}}},new MonSkillDef{sk=11, cd=11f, range=160f, hpBelow=0f, hits=new MonHit[]{new MonHit{p=0.27f,kind="ring",ring=0f,dmg=18f}, new MonHit{p=0.43f,kind="ring",ring=1f,dmg=18f}, new MonHit{p=0.59f,kind="ring",ring=2f,dmg=18f}}}} },
    };
    // MON_SKILLS (원본): [몬스터 번호, 기술명, 설명, 종류, 길이]
    public static readonly MonSkillInfo[] Skills = new MonSkillInfo[]
    {
      new MonSkillInfo{ mon=0, name="혈흔 삼연참", desc="시간차를 둔 세 갈래 칼날이 붉은 참격을 뒤따른다.", kind="slash", dur=1.72f },
      new MonSkillInfo{ mon=1, name="망자의 철벽진", desc="세 방패가 겹쳐 전진한 뒤 연속 충격파가 퍼진다.", kind="shield", dur=1.92f },
      new MonSkillInfo{ mon=2, name="처형의 삼시", desc="세 화살이 서로 다른 궤도로 표적에 모인다.", kind="arrow", dur=1.92f },
      new MonSkillInfo{ mon=3, name="삼혼 추적장", desc="보주 주위를 도는 세 원혼이 차례로 표적에 떨어진다.", kind="magic", dur=2.15f },
      new MonSkillInfo{ mon=4, name="쌍아 관통", desc="창병의 돌진을 따라 두 번째 창날이 표적을 꿰뚫는다.", kind="spear", dur=1.9f },
      new MonSkillInfo{ mon=5, name="연쇄 화약장", desc="중앙 폭발에 이어 좌우 화약이 잇따라 터진다.", kind="bomb", dur=2.55f },
      new MonSkillInfo{ mon=6, name="오망 혼령제", desc="다섯 해골 인장이 사제에게 연결되고 부하가 일어난다.", kind="ritual", dur=3.55f },
      new MonSkillInfo{ mon=7, name="단층 파쇄", desc="대검이 닿은 자리부터 다섯 바위 송곳이 솟는다.", kind="heavy", dur=2.18f },
      new MonSkillInfo{ mon=8, name="그림자 도륙", desc="세 방향의 짧은 칼날이 교차 참격에 합류한다.", kind="assassin", dur=1.86f },
      new MonSkillInfo{ mon=9, name="왕관포 · 영혼 수확", desc="왕관 주위의 혼을 모아 금빛 심지의 마력포를 발사한다.", kind="lord", dur=2.45f },
      new MonSkillInfo{ mon=9, name="왕의 형장 · 낙검", desc="바닥에 찍힌 다섯 인장 위로 중앙부터 처형검이 낙하한다.", kind="slam", dur=2.38f },
      new MonSkillInfo{ mon=9, name="적월 · 삼중 혈륜", desc="날이 돋은 피의 고리가 세 차례 다른 반경으로 퍼진다.", kind="wave", dur=2.82f },
    };
    // 굽기(bake)에 쓴 고정 목표 거리 (px). 서버 판정도 같은 지점을 쓴다 → 이펙트 = 판정
    public static readonly Dictionary<string, float> Canon = new Dictionary<string, float> { {"arrow", 200f}, {"magic", 190f}, {"lord", 230f}, {"wave", 0f}, {"ritual", 0f}, {"bomb", 98f}, {"spear", 78f}, {"slash", 48f}, {"shield", 52f}, {"heavy", 60f}, {"assassin", 70f}, {"slam", 150f} };
    public const float MiniScale = 0.61f, MiniHp = 80, MiniDmg = 6, MiniSpeed = 70;
    public const float RingStart = 0.27f, RingStep = 0.16f, RingLen = 0.38f, RingR0 = 12, RingR1 = 77, RingSy = 0.49f, RingBand = 12;
    public const float BasicDur = 1f, BasicHit = 0.58f;
    public static int FirstSkillOf(int species) { for (int i = 0; i < Skills.Length; i++) if (Skills[i].mon == species - 1) return i; return 0; }
  }
}
