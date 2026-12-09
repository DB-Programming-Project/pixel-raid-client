// 보상 연출 (팀원 AwakeningFx.ts · LootFx.ts 이식)
// · ChestFx: 직업 상자 + 직업 각성 V2 (무지개 테두리 → 공명 → 개봉 → 빛 궤적 → 픽셀 디졸브 변신 → CLASS ACQUIRED, 5.65초)
// · LootFx : 1-5~1-9 무기 상자 (픽셀 상승 → 폭발 → 무기 등장 → 주운 사람에게 빨려감)
// 판정·결과는 서버가 정하고 여기서는 reward_claimed / reward_opened 시각부터 재생만 한다. 좌표 계산은 원본과 같은 화면 px(Y 아래).
using System;
using System.Collections.Generic;
using TLR.Data;
using TLR.UI;
using UnityEngine;

namespace TLR.FX
{
  public static class FxMath
  {
    public static float Clamp(float v) { return Mathf.Clamp01(v); }
    public static float Ease(float v) { v = Mathf.Clamp01(v); return v * v * (3 - 2 * v); }
    public static float Rnd(float n) { double v = Math.Sin(n * 127.1 + 311.7) * 43758.5453123; return (float)(v - Math.Floor(v)); }
    public static float PxX(float worldX) { return worldX * Px.PPU; }
    public static float PxY(float worldY) { return Px.MapH - worldY * Px.PPU; }
  }

  public class ChestFx : MonoBehaviour
  {
    const float CHARGE = 0.85f, TOTAL = 5.65f; const int CW = 80, CH = 80, COX = 39, COY = 74, FRAMES = 16;
    static readonly Color[] PAL = { Px.Hex("#f4fbff"), Px.Hex("#c9f5ff"), Px.Hex("#7edbf9"), Px.Hex("#378dca") };
    static readonly Color[] RAINBOW = { Px.Hex("#ff6887"), Px.Hex("#ffad70"), Px.Hex("#ffe28b"), Px.Hex("#a4e68e"), Px.Hex("#69ddd8"), Px.Hex("#83b8ff"), Px.Hex("#c5a0ff"), Px.Hex("#f59ed8") };
    static List<Vector4>[] contours; // (x, y, d, ang)
    static float[] thresh;

    public float x, y; // 화면 px
    SpriteRenderer sprite, shadow, dissolveSr; PixelBatch back, front; Texture2D dissolveTex; Color32[] dissolveBuf;
    float clock; bool claimed; float elapsed; string recipientId; string classCode;
    public Func<string, Vector2?> heroPos;   // 플레이어 id → 화면 px 발 위치
    public Action<string, bool> hideHero;     // 변신 중 캐릭터 숨기기
    WorldUI ui; string hiddenId;

    public static ChestFx Create(Transform parent, float worldX, float worldY, WorldUI ui)
    {
      var go = new GameObject("ClassChest"); go.transform.SetParent(parent, false);
      var c = go.AddComponent<ChestFx>(); c.ui = ui; c.x = FxMath.PxX(worldX); c.y = FxMath.PxY(worldY);
      int order = Px.Order(worldY);
      var sh = new GameObject("shadow"); sh.transform.SetParent(go.transform, false); c.shadow = sh.AddComponent<SpriteRenderer>(); c.shadow.sprite = Game.Sheets.Shadow;
      sh.transform.position = new Vector3(worldX, worldY, 0); sh.transform.localScale = new Vector3(1.5f, 1, 1); c.shadow.sortingOrder = order - 3;
      var sp = new GameObject("chest"); sp.transform.SetParent(go.transform, false); c.sprite = sp.AddComponent<SpriteRenderer>(); c.sprite.sortingOrder = order;
      c.back = PixelBatch.Create("chestBack", go.transform, order - 1);
      c.front = PixelBatch.Create("chestFront", go.transform, 29500);
      var ds = new GameObject("dissolve"); ds.transform.SetParent(go.transform, false); c.dissolveSr = ds.AddComponent<SpriteRenderer>(); c.dissolveSr.enabled = false;
      c.dissolveTex = new Texture2D(120, 92, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
      c.dissolveBuf = new Color32[120 * 92];
      c.dissolveSr.sprite = Sprite.Create(c.dissolveTex, new Rect(0, 0, 120, 92), new Vector2(57f / 120f, 1f - 80f / 92f), Px.PPU);
      BuildCaches();
      return c;
    }

    static void BuildCaches()
    {
      if (contours != null) return;
      var tex = Res.Tex("Art/UI/class_chest");
      Color32[] px = null;
      try { px = tex.GetPixels32(); } catch (Exception) { Debug.LogWarning("[TLR] class_chest 텍스처 Read/Write 가 꺼져 있어 무지개 테두리를 생략합니다 (PixelArtImporter 가 자동으로 켭니다)."); }
      contours = new List<Vector4>[FRAMES];
      int W = tex.width, H = tex.height;
      for (int f = 0; f < FRAMES; f++)
      {
        var pts = new List<Vector4>(); contours[f] = pts; if (px == null) continue;
        Func<int, int, bool> solid = (xx, yy) => xx >= 0 && yy >= 0 && xx < CW && yy < CH && px[(H - 1 - yy) * W + f * CW + xx].a > 170;
        for (int yy = 0; yy < CH; yy++)
          for (int xx = 0; xx < CW; xx++)
          {
            if (solid(xx, yy)) continue; int d = 99;
            for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) if (solid(xx + dx, yy + dy)) d = Math.Min(d, Math.Abs(dx) + Math.Abs(dy));
            if (d <= 2) pts.Add(new Vector4(xx, yy, d, Mathf.Atan2(yy - 47, xx - 39) / (2 * Mathf.PI) + 0.5f));
          }
      }
      thresh = new float[120 * 92];
      for (int yy = 0; yy < 92; yy++) for (int xx = 0; xx < 120; xx++)
          thresh[yy * 120 + xx] = Mathf.Clamp01((80f - yy) / 70f * 0.72f + FxMath.Rnd(Mathf.Floor(xx / 2f) + Mathf.Floor(yy / 2f) * 71) * 0.28f);
    }

    public bool Opened { get { return claimed; } }
    public bool HitTest(float px, float py) { return !claimed && Mathf.Abs(px - x) < 36 && py > y - 74 && py < y + 10; }

    // 서버 reward_claimed 수신 → 연출 시작
    public void Begin(string recipient, int classId, float skip = 0)
    {
      if (claimed) return; claimed = true; recipientId = recipient; classCode = ClassData.Code(classId); elapsed = skip;
    }

    void Update()
    {
      float dt = Time.deltaTime; clock += dt;
      if (claimed) elapsed = Mathf.Min(TOTAL + 1, elapsed + dt);
      float t = claimed ? Mathf.Max(0, elapsed - CHARGE) : 0; bool charge = claimed && elapsed < CHARGE; float pre = charge ? elapsed / CHARGE : 0;
      back.Clear(); front.Clear();
      float cycle = claimed ? 1 : Mathf.Max(0, Mathf.Sin(clock * 2.6f));
      float sx = charge ? Mathf.Round(Mathf.Sin(elapsed * 67) * (1 + 3 * pre)) : !claimed ? Mathf.Round(Mathf.Sin(clock * 33) * cycle * 1.5f) : Mathf.Round(Mathf.Sin(t * 55) * Mathf.Max(0, 1 - t / 0.22f) * 2);
      float sy = charge ? Mathf.Round(Mathf.Cos(elapsed * 49) * pre) : 0;
      int frame = claimed && !charge ? Mathf.Min(15, Mathf.FloorToInt(FxMath.Ease(t / 0.72f) * 15)) : 0;
      sprite.sprite = Res.Slice("Art/UI/class_chest", frame * CW, 0, CW, CH, COX, COY);
      sprite.transform.position = PixelBatch.W(x + sx, y + sy);
      float left = x - COX + sx, top = y - COY + sy;
      float intensity = claimed ? 1 - FxMath.Clamp((t - 0.8f) / 0.9f) : 0.85f;
      if (intensity > 0 && (!claimed || charge || t > 0))
        foreach (var p in contours[frame])
        {
          int idx = (int)Mathf.Repeat(Mathf.Floor(p.w * RAINBOW.Length + clock * 5.5f), RAINBOW.Length);
          if (p.z == 2 && (!charge || FxMath.Rnd(p.x + p.y * 83) > 0.48f + pre * 0.3f)) continue;
          back.Rect(left + p.x, top + p.y, 1, 1, RAINBOW[idx], intensity * (p.z == 1 ? 1 : 0.38f));
        }
      if (!claimed || charge)
        for (int j = 0; j < (charge ? 42 : 15); j++)
        {
          float age = (clock * (charge ? 1.9f : 0.8f) + FxMath.Rnd(j + 800)) % 1; int k = j % 9 == 0 ? 2 : 1;
          front.Rect(x + (FxMath.Rnd(j + 81) - 0.5f) * (38 + age * 31) + sx, y - 12 - 60 * age, k, k, RAINBOW[(j + Mathf.FloorToInt(clock * 5)) % 8], (1 - age) * (0.55f + (charge ? pre * 0.45f : 0)));
        }
      if (!claimed)
      {
        ui.Tag("chest_hint", PixelBatch.W(x, y - 92), "클릭해서 열기", new Color(0.96f, 0.9f, 1f, 0.6f + 0.4f * Mathf.Sin(clock * 4)), 13);
        ui.Tag("chest_label", PixelBatch.W(x, y + 30), "직업 상자", Px.Hex("#d4c1ff"), 13);
        back.Commit(); front.Commit(); return;
      }
      if (charge) ui.Tag("chest_hint", PixelBatch.W(x, y - 92), "공명 중…", Color.white, 13);
      if (t >= 0.32f && t < 1.48f)
        for (int j = 0; j < 100; j++)
        {
          float age = t - 0.32f - FxMath.Rnd(j + 999) * 0.28f; if (age < 0 || age > 0.88f) continue;
          float th = FxMath.Rnd(j + 505) * Mathf.PI * 2, vel = 25 + FxMath.Rnd(j + 552) * 67; int k = j % 11 == 0 ? 3 : j % 4 == 0 ? 2 : 1;
          front.Rect(x + Mathf.Cos(th) * vel * age, y - 29 - Mathf.Abs(Mathf.Sin(th)) * vel * age + 45 * age * age, k, k, RAINBOW[j % 8], 1 - FxMath.Clamp((age - 0.48f) / 0.4f));
        }
      float a0 = t - 0.44f;
      if (!charge && a0 >= 0 && a0 <= 1.7f)
        for (int j = 0; j < 70; j++)
        {
          float age = a0 - FxMath.Rnd(j + 8) * 0.55f; if (age < 0 || age > 1.05f) continue; int k = j % 8 == 0 ? 2 : 1;
          front.Rect(x + (FxMath.Rnd(j + 19) - 0.5f) * (13 + age * 58), y - 27 - (28 + FxMath.Rnd(j + 37) * 75) * age + 40 * age * age, k, k, PAL[j % 4]);
        }
      var hp = heroPos != null ? heroPos(recipientId) : null;
      if (hp.HasValue)
      {
        float hx = hp.Value.x, hy = hp.Value.y;
        Func<float, Vector2> path = (u) =>
        {
          u = FxMath.Clamp(u); float s = Mathf.Sin(Mathf.PI * u);
          return new Vector2(x + (hx - x) * u + Mathf.Sin(u * Mathf.PI * 4) * 8 * s, y - 26 + (hy - 38 - (y - 26)) * u - 95 * s + Mathf.Sin(u * Mathf.PI * 6) * 8 * s);
        };
        if (!charge && t >= 0.95f && t <= 2.12f)
        {
          float u = FxMath.Clamp((t - 0.95f) / 1.05f);
          for (int j = 0; j < 50; j++)
          {
            float q = u - j * 0.007f; if (q < 0) continue; var pp = path(q); int w = 1 + (j < 8 ? 1 : 0);
            front.Rect(pp.x, pp.y, w, w, PAL[Math.Min(3, j / 14)]);
            if (j % 3 == 0) { float spread = 2 + j * 0.11f; front.Rect(pp.x + (FxMath.Rnd(j + 2) - 0.5f) * spread, pp.y + (FxMath.Rnd(j + 8) - 0.5f) * spread, 1, 1, PAL[1 + (j % 3)]); }
          }
          var hd = path(u);
          front.Rect(hd.x - 2, hd.y - 1, 5, 3, Px.Hex("#b7f0ff")); front.Rect(hd.x - 1, hd.y - 2, 3, 5, Px.Hex("#f9fdff")); front.Rect(hd.x, hd.y, 1, 1, Color.white);
        }
        // 변신: 무직 사라짐(2.23~2.78) → 직업 나타남(2.72~3.56)
        bool inSwap = !charge && t >= 2.23f && t < 3.56f;
        if (inSwap)
        {
          if (hiddenId != recipientId) { hiddenId = recipientId; if (hideHero != null) hideHero(recipientId, true); }
          if (t < 2.78f) Dissolve(hx, hy, null, FxMath.Ease((t - 2.23f) / 0.55f), false);
          else Dissolve(hx, hy, classCode, FxMath.Ease((t - 2.72f) / 0.84f), true);
        }
        else { dissolveSr.enabled = false; if (hiddenId != null) { if (hideHero != null) hideHero(hiddenId, false); hiddenId = null; } }
        float a = t - 2;
        if (!charge && a >= 0 && a <= 2.4f)
        {
          var col = Px.Hex(ClassData.Colors[ClassData.Id(classCode)]);
          for (int j = 0; j < 185; j++)
          {
            float age = a - FxMath.Rnd(j + 190) * 1.18f; if (age < 0 || age > 0.86f) continue;
            float ang = FxMath.Rnd(j + 330) * Mathf.PI * 2 + age * 4, radius = (8 + FxMath.Rnd(j + 480) * 14) * (1 + age * 0.35f);
            float px = hx + Mathf.Sin(ang) * radius, py = hy - 3 - (26 + FxMath.Rnd(j + 520) * 87) * age / 0.86f; int w = j % 9 == 0 ? 3 : j % 3 == 0 ? 2 : 1;
            front.Rect(px, py, w, w, j % 6 == 0 ? col : PAL[j % 4]);
            if (j % 12 == 0) front.Rect(px, py + 3, 1, 3, PAL[2]);
          }
          float a2 = a - 0.95f;
          if (a2 >= 0 && a2 < 0.95f)
            for (int j = 0; j < 100; j++)
            {
              float th = FxMath.Rnd(j + 720) * Mathf.PI * 2, rr = (12 + FxMath.Rnd(j + 870) * 49) * a2; int w = j % 9 == 0 ? 3 : 1;
              front.Rect(hx + Mathf.Cos(th) * rr, hy - 35 + Mathf.Sin(th) * rr * 0.85f + 18 * a2 * a2, w, w, j % 3 == 0 ? col : PAL[j % 3]);
            }
          if (a < 1.4f) for (int k = 0; k < 32; k++) { float th = k * Mathf.PI / 16, radius = 13 + 7 * FxMath.Ease(a); front.Rect(hx + Mathf.Cos(th) * radius, hy + Mathf.Sin(th) * radius * 0.23f, 1, 1, k % 2 == 1 ? PAL[2] : PAL[1]); }
        }
        if (!charge && t > 3.45f)
        {
          float fade = 1 - FxMath.Clamp((elapsed - TOTAL + 0.4f) / 0.4f);
          if (fade > 0)
          {
            ui.Tag("acq1", PixelBatch.W(hx, hy - 112), "CLASS ACQUIRED", new Color(0.92f, 0.97f, 1f, fade), 12);
            var cc = Px.Hex(ClassData.Colors[ClassData.Id(classCode)]); cc.a = fade;
            ui.Tag("acq2", PixelBatch.W(hx, hy - 94), ClassData.Names[ClassData.Id(classCode)], cc, 18);
          }
        }
      }
      back.Commit(); front.Commit();
    }

    void Dissolve(float hx, float hy, string cls, float p, bool appear)
    {
      for (int i = 0; i < dissolveBuf.Length; i++) dissolveBuf[i] = new Color32(0, 0, 0, 0);
      Texture2D src; int sx, sy, sw, sh, ox, oy;
      if (cls != null) { src = Res.Tex("Art/Heroes/" + cls + "_idle"); sx = 0; sy = 0; sw = 120; sh = 92; ox = 0; oy = 0; }
      else { src = Res.Tex("Art/Heroes/novice_idle"); sx = 0; sy = 3 * 88; sw = 96; sh = 88; ox = 13; oy = 3; } // 무직 96x88 → (44,77)을 (57,80)에 맞춤
      Color32[] s = null;
      try { s = src.GetPixels32(); } catch (Exception) { }
      if (s != null)
      {
        int W = src.width, H = src.height;
        for (int yy = 0; yy < sh; yy++)
          for (int xx = 0; xx < sw; xx++)
          {
            int dx = xx + ox, dy = yy + oy; if (dx >= 120 || dy >= 92) continue;
            float th = thresh[dy * 120 + dx];
            if (appear ? th > p : th <= p) continue;
            var c = s[(H - 1 - (sy + yy)) * W + sx + xx];
            dissolveBuf[(91 - dy) * 120 + dx] = c;
          }
      }
      dissolveTex.SetPixels32(dissolveBuf); dissolveTex.Apply(false);
      dissolveSr.enabled = true; dissolveSr.transform.position = PixelBatch.W(hx, hy);
      dissolveSr.sortingOrder = Px.Order((Px.MapH - hy) / Px.PPU);
    }

    void OnDestroy()
    {
      if (hiddenId != null && hideHero != null) hideHero(hiddenId, false);
      if (dissolveTex != null) Destroy(dissolveTex);
    }
  }

  public class LootFx : MonoBehaviour
  {
    const int CW = 44, CH = 40, COX = 22, COY = 37;
    static readonly Dictionary<string, Color[]> PAL = new Dictionary<string, Color[]>
    {
      { "COMMON", new[] { Px.Hex("#ffffff"), Px.Hex("#d9d9e0"), Px.Hex("#9a9aa8") } },
      { "RARE", new[] { Px.Hex("#e4f1ff"), Px.Hex("#96c8ff"), Px.Hex("#4f8ce0") } },
      { "EPIC", new[] { Px.Hex("#f3e6ff"), Px.Hex("#c79bff"), Px.Hex("#8a56d0") } },
      { "LEGENDARY", new[] { Px.Hex("#fff6cf"), Px.Hex("#ffd36b"), Px.Hex("#d99a2b") } },
    };

    public string rewardId, rarity; public float x, y; public bool mine;
    SpriteRenderer sprite, icon, shadow; PixelBatch g; WorldUI ui;
    float clock, openT = -1; Net.ItemDto item; Vector2? takenTo; float takenT; string takenName;
    public Vector2 IconPx { get; private set; }

    public static LootFx Create(Transform parent, string rewardId, string rarity, float worldX, float worldY, WorldUI ui)
    {
      var go = new GameObject("LootChest"); go.transform.SetParent(parent, false);
      var c = go.AddComponent<LootFx>(); c.ui = ui; c.rewardId = rewardId; c.rarity = rarity ?? "COMMON"; c.x = FxMath.PxX(worldX); c.y = FxMath.PxY(worldY); c.clock = UnityEngine.Random.value * 3;
      int order = Px.Order(worldY);
      var sh = new GameObject("shadow"); sh.transform.SetParent(go.transform, false); c.shadow = sh.AddComponent<SpriteRenderer>(); c.shadow.sprite = Game.Sheets.Shadow; c.shadow.sortingOrder = order - 2;
      sh.transform.position = new Vector3(worldX, worldY, 0); sh.transform.localScale = new Vector3(1.1f, 0.9f, 1);
      var sp = new GameObject("chest"); sp.transform.SetParent(go.transform, false); c.sprite = sp.AddComponent<SpriteRenderer>(); c.sprite.sortingOrder = order;
      var ic = new GameObject("icon"); ic.transform.SetParent(go.transform, false); c.icon = ic.AddComponent<SpriteRenderer>(); c.icon.sortingOrder = 29600; c.icon.enabled = false; ic.transform.localScale = new Vector3(2, 2, 1);
      c.g = PixelBatch.Create("lootFx", go.transform, 29550);
      return c;
    }

    public bool Opened { get { return item != null; } }
    public bool CanPick { get { return item != null && !takenTo.HasValue && openT > 1.1f; } }
    public int ItemClass { get { return item != null ? item.classId : 0; } }
    public bool HitChest(float px, float py) { return item == null && Mathf.Abs(px - x) < 26 && py > y - 40 && py < y + 8; }
    public bool HitItem(float px, float py) { return CanPick && Mathf.Abs(px - IconPx.x) < 26 && Mathf.Abs(py - IconPx.y) < 26; }

    public void Open(Net.ItemDto it, bool isMine, float skip = 0) { if (item != null) return; item = it; mine = isMine; openT = skip; }
    public void Taken(Vector2 heroPx, string name) { if (takenTo.HasValue) return; takenTo = heroPx; takenT = 0; takenName = name; }

    void Update()
    {
      float dt = Time.deltaTime; clock += dt; g.Clear();
      var pal = PAL.ContainsKey(rarity) ? PAL[rarity] : PAL["COMMON"]; int row = ItemData.RarityIndex(rarity);
      var gc = Px.Hex(ItemData.RarityColor[rarity]);
      if (item == null)
      {
        int n = new[] { 2, 4, 7, 12 }[row];
        for (int j = 0; j < n; j++) { float age = (clock * 0.7f + FxMath.Rnd(j + row * 31)) % 1; g.Rect(x + (FxMath.Rnd(j + 7) - 0.5f) * 44, y - 10 - age * 34, j % 5 == 0 ? 2 : 1, j % 5 == 0 ? 2 : 1, pal[j % 3], 1 - age); }
        sprite.sprite = Res.Slice("Art/UI/loot_chest", 0, row * CH, CW, CH, COX, COY); sprite.transform.position = PixelBatch.W(x, y);
        ui.Tag("loot_hint", PixelBatch.W(x, y - 48), "좌클릭으로 열기 · 어느 직업 무기일지는 무작위", new Color(0.96f, 0.9f, 1f, 0.6f + 0.4f * Mathf.Sin(clock * 4)), 12);
        ui.Tag("loot_label", PixelBatch.W(x, y + 22), ItemData.RarityName[rarity] + " 상자", gc, 12);
        g.Commit(); return;
      }
      openT += dt; float t = openT;
      float shake = t < 0.6f ? Mathf.Round(Mathf.Sin(t * 60) * (1 + t * 3)) : 0;
      int lid = t < 0.6f ? 0 : Mathf.Min(4, 1 + Mathf.FloorToInt((t - 0.6f) / 0.06f));
      sprite.sprite = Res.Slice("Art/UI/loot_chest", lid * CW, row * CH, CW, CH, COX, COY); sprite.transform.position = PixelBatch.W(x + shake, y);
      float top = y - 52;
      if (t < 0.75f) for (int j = 0; j < 26; j++) { float age = t * 1.6f - j * 0.04f; if (age < 0 || age > 1) continue; int s = j % 4 == 0 ? 2 : 1; g.Rect(x + Mathf.Sin(j * 1.7f + age * 6) * 3, y - 22 - age * 30, s, s, pal[j % 3]); }
      float b = t - 0.6f;
      if (b >= 0 && b < 0.9f)
      {
        int count = new[] { 40, 60, 80, 110 }[row];
        for (int j = 0; j < count; j++)
        {
          float age = b - FxMath.Rnd(j + 300) * 0.15f; if (age < 0 || age > 0.75f) continue;
          float th = FxMath.Rnd(j + 11) * Mathf.PI * 2, v = 40 + FxMath.Rnd(j + 50) * 80; int s = j % 7 == 0 ? 3 : j % 3 == 0 ? 2 : 1;
          g.Rect(x + Mathf.Cos(th) * v * age, top + 18 + Mathf.Sin(th) * v * age * 0.8f + 60 * age * age, s, s, pal[j % 3], 1 - FxMath.Clamp((age - 0.45f) / 0.3f));
        }
      }
      float r = FxMath.Clamp((t - 0.7f) / 0.45f), ease = 1 - (1 - r) * (1 - r);
      float ix = x, iy = y - 22 - ease * 40 + (r >= 1 ? Mathf.Sin(clock * 2.5f) * 2 : 0), alpha = FxMath.Clamp((t - 0.7f) / 0.15f);
      if (takenTo.HasValue)
      {
        takenT += dt; float k = FxMath.Clamp(takenT / 0.35f);
        ix = ix + (takenTo.Value.x - ix) * k; iy = iy + (takenTo.Value.y - 40 - iy) * k; alpha = 1 - FxMath.Clamp((takenT - 0.3f) / 0.15f);
      }
      IconPx = new Vector2(ix, iy);
      bool show = t >= 0.7f && alpha > 0;
      icon.enabled = show;
      if (show)
      {
        icon.sprite = Res.Slice("Art/UI/weapon_icons", ItemData.RarityIndex(item.rarity) * 24, (item.classId - 1) * 24, 24, 24, 12, 12);
        icon.transform.position = PixelBatch.W(ix, iy); icon.color = new Color(1, 1, 1, alpha);
        float sc = CanPick && mine ? 2 + 0.15f * Mathf.Max(0, Mathf.Sin(clock * 6)) : 2; icon.transform.localScale = new Vector3(sc, sc, 1);
        if (!takenTo.HasValue) for (int j = 0; j < new[] { 3, 5, 8, 12 }[row]; j++) { float age = (clock * 0.9f + FxMath.Rnd(j + 90)) % 1; int s = j % 4 == 0 ? 2 : 1; g.Rect(x + (FxMath.Rnd(j + 3) - 0.5f) * 40, iy + 16 - age * 36, s, s, pal[j % 3], 1 - age); }
      }
      if (t >= 1f)
      {
        float txt = FxMath.Clamp((t - 1.0f) / 0.25f); var ic = Px.Hex(ItemData.RarityColor[item.rarity], txt);
        ui.Tag("loot_name", PixelBatch.W(x, y + 40), item.name, ic, 13);
        ui.Tag("loot_sub", PixelBatch.W(x, y + 57), ItemData.RarityName[item.rarity] + " · " + ClassData.Names[item.classId] + " 전용 · 공격 +" + item.atk, new Color(0.79f, 0.76f, 0.84f, txt), 11);
      }
      if (t >= 1.1f)
      {
        string msg = takenTo.HasValue ? takenName + " 획득" : mine ? "내 직업 무기! 무기를 좌클릭해서 줍기" : ClassData.Names[item.classId] + "만 주울 수 있음";
        var mc = takenTo.HasValue ? Px.Hex("#fff1b0") : mine ? Px.Hex("#bfffb0", 0.6f + 0.4f * Mathf.Sin(clock * 4)) : Px.Hex("#9d95aa");
        ui.Tag("loot_pick", PixelBatch.W(x, y + 76), msg, mc, 12);
      }
      g.Commit();
    }
  }
}
