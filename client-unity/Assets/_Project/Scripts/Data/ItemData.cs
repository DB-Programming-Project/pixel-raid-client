// DB items 테이블 (무기 28종, 직업당 7) + loot_weights tier1. 클라이언트는 서버가 준 itemId 로 표시만 한다.
using System.Collections.Generic;

namespace TLR.Data
{
  public class ItemDef
  {
    public int id, classId, atk, hp, spd, crit, vamp, cdr;
    public string name, rarity; // COMMON / RARE / EPIC / LEGENDARY
    public string AssetKey => "weapon." + ClassData.Code(classId) + "." + (id % 100).ToString("00");
  }

  public static class ClassData
  {
    // classes 테이블: 1 검사 / 2 마법사 / 3 탱커 / 4 궁수 (무직 = null)
    public static readonly string[] Codes = { "", "swordsman", "mage", "tank", "archer" };
    public static readonly string[] Names = { "무직", "검사", "마법사", "탱커", "궁수" };
    public static readonly string[] Colors = { "#f2efe6", "#e68a92", "#bc95f1", "#85baf0", "#b1d18b" };
    public static string Code(int id) => id >= 1 && id <= 4 ? Codes[id] : "";
    public static int Id(string code) { for (int i = 1; i <= 4; i++) if (Codes[i] == code) return i; return 0; }
    public static string Name(int? id) => id.HasValue && id.Value >= 1 && id.Value <= 4 ? Names[id.Value] : Names[0];
  }

  public static class ItemData
  {
    public static readonly ItemDef[] All =
    {
      new ItemDef{ id=101, classId=1, name="강철 검", rarity="COMMON", atk=10 },
      new ItemDef{ id=102, classId=1, name="기사의 장검", rarity="COMMON", atk=12, hp=10 },
      new ItemDef{ id=103, classId=1, name="바람의 검", rarity="RARE", atk=16, spd=10 },
      new ItemDef{ id=104, classId=1, name="피의 검", rarity="RARE", atk=14, vamp=5 },
      new ItemDef{ id=105, classId=1, name="용살검", rarity="EPIC", atk=28, crit=10 },
      new ItemDef{ id=106, classId=1, name="폭풍 쌍검", rarity="EPIC", atk=24, spd=12 },
      new ItemDef{ id=107, classId=1, name="여명의 성검", rarity="LEGENDARY", atk=45, crit=15, vamp=5 },
      new ItemDef{ id=201, classId=2, name="견습생의 지팡이", rarity="COMMON", atk=8 },
      new ItemDef{ id=202, classId=2, name="떡갈나무 지팡이", rarity="COMMON", atk=10, hp=10 },
      new ItemDef{ id=203, classId=2, name="불꽃 지팡이", rarity="RARE", atk=15, crit=5 },
      new ItemDef{ id=204, classId=2, name="서리 마법봉", rarity="RARE", atk=12, cdr=8 },
      new ItemDef{ id=205, classId=2, name="대마도사의 지팡이", rarity="EPIC", atk=25, cdr=10 },
      new ItemDef{ id=206, classId=2, name="별빛 홀", rarity="EPIC", atk=22, crit=12 },
      new ItemDef{ id=207, classId=2, name="세계수 지팡이", rarity="LEGENDARY", atk=40, cdr=15, hp=30 },
      new ItemDef{ id=301, classId=3, name="철 방패", rarity="COMMON", atk=6, hp=20 },
      new ItemDef{ id=302, classId=3, name="떡갈나무 도끼", rarity="COMMON", atk=10, hp=10 },
      new ItemDef{ id=303, classId=3, name="가시 방패", rarity="RARE", atk=12, hp=30 },
      new ItemDef{ id=304, classId=3, name="전쟁 도끼", rarity="RARE", atk=18, hp=15 },
      new ItemDef{ id=305, classId=3, name="용비늘 방패", rarity="EPIC", atk=18, hp=60 },
      new ItemDef{ id=306, classId=3, name="파괴자의 도끼", rarity="EPIC", atk=30, hp=30 },
      new ItemDef{ id=307, classId=3, name="수호신의 방패", rarity="LEGENDARY", atk=25, hp=100, cdr=10 },
      new ItemDef{ id=401, classId=4, name="사냥꾼의 활", rarity="COMMON", atk=9 },
      new ItemDef{ id=402, classId=4, name="단궁", rarity="COMMON", atk=8, spd=6 },
      new ItemDef{ id=403, classId=4, name="엘프 장궁", rarity="RARE", atk=16, crit=8 },
      new ItemDef{ id=404, classId=4, name="독사의 활", rarity="RARE", atk=14, cdr=8 },
      new ItemDef{ id=405, classId=4, name="폭풍의 활", rarity="EPIC", atk=26, spd=10 },
      new ItemDef{ id=406, classId=4, name="매사냥꾼의 활", rarity="EPIC", atk=22, crit=14 },
      new ItemDef{ id=407, classId=4, name="천공의 활", rarity="LEGENDARY", atk=42, crit=15, spd=10 },
    };

    // loot_weights tier 1 (55/30/12/3)
    public static readonly KeyValuePair<string, float>[] Weights =
    {
      new KeyValuePair<string, float>("COMMON", 55), new KeyValuePair<string, float>("RARE", 30),
      new KeyValuePair<string, float>("EPIC", 12), new KeyValuePair<string, float>("LEGENDARY", 3),
    };

    public static readonly string[] Rarities = { "COMMON", "RARE", "EPIC", "LEGENDARY" };
    public static readonly Dictionary<string, string> RarityName = new Dictionary<string, string> { { "COMMON", "일반" }, { "RARE", "희귀" }, { "EPIC", "영웅" }, { "LEGENDARY", "전설" } };
    public static readonly Dictionary<string, string> RarityColor = new Dictionary<string, string> { { "COMMON", "#c9cbd8" }, { "RARE", "#5fb6ff" }, { "EPIC", "#c27bff" }, { "LEGENDARY", "#ffb347" } };
    public static int RarityIndex(string r) { for (int i = 0; i < Rarities.Length; i++) if (Rarities[i] == r) return i; return 0; }

    public static ItemDef Get(int id) { foreach (var i in All) if (i.id == id) return i; return null; }
    // "공격 +16 · 이동 +10%" 처럼 무기 능력치 한 줄
    public static string Stats(int id, int atk)
    {
      var d = Get(id); var s = "공격 +" + (d != null ? d.atk : atk);
      if (d == null) return s;
      if (d.hp > 0) s += " · 체력 +" + d.hp;
      if (d.spd > 0) s += " · 이동 +" + d.spd + "%";
      if (d.crit > 0) s += " · 치명 " + d.crit + "%";
      if (d.vamp > 0) s += " · 흡혈 " + d.vamp + "%";
      if (d.cdr > 0) s += " · 쿨감 " + d.cdr + "%";
      return s;
    }
  }
}
