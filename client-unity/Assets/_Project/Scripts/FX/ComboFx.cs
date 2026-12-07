// 합동 필살기 — 절대방어 × 결속의 대섬광 (원본: THE_LAST_RAID 모션 프리뷰 "합동 필살기 V4", 12.6초)
// 원본의 방벽·마력 결속·핵·광선·종결 폭발 그림을 그대로 옮기고, 시간만 서버 시간표(4.6초)에 맞춰 줄였다.
//   원본 01 집결·02 절대방어(0~2.5)  → 0~0.45초 방벽 전개
//   원본 03 콤보 입력(2.5~5.8)       → 없음 (서버가 키 입력 없이 바로 진행)
//   원본 04 마력 결속(5.8~7.35)      → 0.5~2.4초 (컷인 문구는 0.6초에 HUD 배너)
//   원본 05 대섬광(7.35~9.85)        → 2.4~3.7초 광선 (3.3초에 피해)
//   원본 06 종결 폭발(9.85~12.1)     → 3.3~4.6초
// 좌표는 원본과 같은 화면 px (Y 아래 +). 탱커 발 위치를 원본 탱커 자리(315,249)에 맞춰 상대 위치로 옮기고, 적이 왼쪽이면 좌우를 뒤집는다.
using System.Collections.Generic;
using UnityEngine;

namespace TLR.FX
{
  public class ComboHero { public Vector2 pos; public int classId; public bool alive; }

  public static class ComboFx
  {
    const float TAU = Mathf.PI * 2, PXL = 2;
    static readonly Color Gold = Px.Hex("#ffe3a2");
    // 원본 V4 색 (직업 id: 1 검사 2 마법사 3 탱커 4 궁수)
    static readonly string[] ClassCol = { "#ffffff", "#ff6c75", "#d18aff", "#7edbff", "#aef568" };
    public static Color ColorOf(int cls) { return Px.Hex(ClassCol[Mathf.Clamp(cls, 0, 4)]); }

    static float Clamp(float v, float a = 0, float b = 1) { return Mathf.Max(a, Mathf.Min(b, v)); }
    static float Ease(float t) { t = Clamp(t); return t * t * (3 - 2 * t); }
    static float Frac(float t) { return t - Mathf.Floor(t); }
    static float Seeded(float n) { return Frac(Mathf.Sin(n * 127.1f + 311.7f) * 43758.5453f); }

    // ── 시간표 (서버 combat.js comboTiming 과 같음) ──
    public const float Beam = 2.4f, Hit = 3.3f, End = 4.6f, CutIn = 0.6f;

    public static float Ward(float e) { return e < 0.45f ? Ease(e / 0.45f) : e < Hit ? 1 : Clamp(1 - (e - Hit) / 0.8f); }
    public static float Charge(float e) { return e < 0.5f ? 0 : e < 3.4f ? Ease((e - 0.5f) / 0.9f) : Clamp(1 - (e - 3.4f) / 0.3f); }
    public static float Shake(float e) { if (e >= Hit && e < Hit + 0.7f) return 3 * (1 - (e - Hit) / 0.7f); return e >= Beam && e < Hit ? 1.25f : 0; }

    // back: 영웅 뒤 (바닥 원 뒤쪽 반·영웅 발밑 오라), front: 영웅 앞 (방벽·문양·결속·핵·광선·폭발)
    public static void Draw(PixelBatch back, PixelBatch front, float e, float clock, Vector2 tank, Vector2 target, bool hasTarget, List<ComboHero> heroes)
    {
      if (e < 0 || e > End + 0.2f) return;
      float dir = target.x >= tank.x ? 1 : -1;
      // 원본 기준 위치 (탱커 315,249) → 상대 좌표
      System.Func<float, float, Vector2> R = (ox, oy) => new Vector2(tank.x + dir * (ox - 315), tank.y + (oy - 249));
      Vector2 baseC = R(226, 263), shieldC = R(350, 211);
      // 결속 핵: 원본은 방패 바로 앞(365,205)이지만 실제 전투에선 보스가 탱커에 붙어 있어 광선이 너무 짧아짐 → 탱커 머리 위로 올림
      var core = new Vector2(tank.x + dir * 20, tank.y - 100);
      float ward = Ward(e), charge = Charge(e);

      // 바닥 방벽 원 — 뒤쪽 반은 영웅 뒤에
      if (ward > 0)
      {
        EllipseLine(back, baseC.x, baseC.y, 143 * ward, 32 * ward, Px.Hex("#3674ba"), 5, .7f * ward, Mathf.PI, TAU);
        EllipseLine(back, baseC.x, baseC.y, 143 * ward, 32 * ward, Px.Hex("#76caff"), 2, .9f * ward, Mathf.PI, TAU);
        EllipseLine(back, baseC.x, baseC.y, 135 * ward, 26 * ward, Px.Hex("#b9f2ff"), 1, .75f * ward, Mathf.PI, TAU);
      }
      // 영웅 발밑 마력 오라
      if (charge > 0)
        foreach (var h in heroes)
        {
          if (!h.alive) continue; var col = ColorOf(h.classId);
          Glow(back, h.pos.x, h.pos.y - 28, 44, col, charge * .28f);
          EllipseLine(back, h.pos.x, h.pos.y, 25 + charge * 7, 8, col, 1.3f, .8f * charge);
          EllipseLine(back, h.pos.x, h.pos.y, 20, 5, Color.white, 1, .45f * charge);
        }

      if (ward > 0) Shield(front, R, dir, shieldC, baseC, ward, clock, charge);
      if (e < Beam + 0.1f && ward > .8f) // 결속 전: 문양만 은은하게
        foreach (var h in heroes) if (h.alive) Sigil(front, h.classId, h.pos.x, h.pos.y - 86, clock, .7f * (1 - charge));
      if (charge > 0) { Streams(front, heroes, core, clock, charge); ChargeCore(front, core, clock, charge); }
      if (hasTarget && e >= Beam) BeamFx(front, core, target, e, clock);
      if (hasTarget && e >= Hit) FinalBoom(front, target, (e - Hit) * 1.8f);
    }

    // ── 절대방어 방벽 (원본 shield) ──
    static readonly List<Vector2> dome = new List<Vector2>(), shell = new List<Vector2>(), tmp = new List<Vector2>();
    static void Shield(PixelBatch g, System.Func<float, float, Vector2> R, float dir, Vector2 sc, Vector2 baseC, float strength, float clock, float charged)
    {
      float a = Clamp(strength), rx = 27 * a, ry = 72 * a;
      var edge = charged > .65f ? Px.Hex("#ffe2a3") : Px.Hex("#92d8ff");
      // 돔 곡선: 원본 3차 베지어 (82,260)→(89,105)→(304,91)→(방패 끝)
      Vector2 p0 = R(82, 260), p1 = R(89, 105), p2 = R(304, 91), p3 = new Vector2(sc.x + dir * rx, sc.y);
      dome.Clear();
      for (int i = 0; i <= 72; i++) { float k = i / 72f, z = 1 - k; dome.Add(z * z * z * p0 + 3 * z * z * k * p1 + 3 * z * k * k * p2 + k * k * k * p3); }
      // 반투명 껍질 (돔 + 바닥 앞쪽)
      shell.Clear(); shell.Add(baseC + new Vector2(0, -60)); shell.AddRange(dome);
      shell.Add(new Vector2(sc.x + dir * (rx - 10), R(0, 260).y)); shell.Add(R(309, 277)); shell.Add(R(222, 288)); shell.Add(R(125, 280)); shell.Add(dome[0]);
      g.Poly(shell, Px.Hex("#609cff"), .10f * a);
      // 바닥 원 앞쪽 반
      EllipseLine(g, baseC.x, baseC.y, 143 * a, 32 * a, Px.Hex("#3674ba"), 5, .7f * a, 0, Mathf.PI);
      EllipseLine(g, baseC.x, baseC.y, 143 * a, 32 * a, Px.Hex("#76caff"), 2, .9f * a, 0, Mathf.PI);
      EllipseLine(g, baseC.x, baseC.y, 135 * a, 26 * a, Px.Hex("#b9f2ff"), 1, .75f * a, 0, Mathf.PI);
      // 돔 선 (4겹)
      PathLine(g, dome, Px.Hex("#264b96"), 8, .75f * a); PathLine(g, dome, Px.Hex("#5289e8"), 5, .92f * a); PathLine(g, dome, Px.Hex("#acebff"), 2, a);
      tmp.Clear(); foreach (var p in dome) tmp.Add(p + new Vector2(4 * dir, 6)); PathLine(g, tmp, Px.Hex("#6cafff"), 1, .7f * a);
      // 방패 (세로 타원 + 문장)
      g.Disc(sc.x, sc.y, rx, Px.Hex("#3d74ca"), .14f * a, ry / Mathf.Max(1, rx));
      EllipseLine(g, sc.x, sc.y, rx + 4, ry + 4, Px.Hex("#294e9e"), 6, .8f * a);
      EllipseLine(g, sc.x, sc.y, rx, ry, edge, 3, a);
      EllipseLine(g, sc.x, sc.y, rx - 4, ry - 6, Px.Hex("#e8faff"), 1, .95f * a);
      EllipseLine(g, sc.x, sc.y, rx - 9, ry - 13, Px.Hex("#5da8ec"), 1, .75f * a);
      for (int i = 0; i < 18; i++)
      {
        float th = i * TAU / 18 + clock * .16f, x = sc.x + Mathf.Cos(th) * (rx - 3), y = sc.y + Mathf.Sin(th) * (ry - 4);
        g.Line(x - 2 * dir, y - 3, x + 2 * dir, y, edge, 1, .8f * a); g.Line(x + 2 * dir, y, x - 2 * dir, y + 3, edge, 1, .8f * a);
      }
      var emb = new[] { new Vector2(0, -30), new Vector2(13, -19), new Vector2(12, 12), new Vector2(0, 29), new Vector2(-12, 12), new Vector2(-13, -19), new Vector2(0, -30) };
      tmp.Clear(); foreach (var v in emb) tmp.Add(new Vector2(sc.x + v.x * a, sc.y + v.y * a)); PathLine(g, tmp, Px.Hex("#d9f4ff"), 2, .95f * a);
      g.Line(sc.x, sc.y - 14 * a, sc.x, sc.y + 14 * a, edge, 2, .95f * a); g.Line(sc.x - 6 * a, sc.y - 5 * a, sc.x + 6 * a, sc.y - 5 * a, edge, 2, .95f * a);
      // 돔을 따라 흐르는 불빛
      for (int i = 0; i < 14; i++) { float k = Frac(clock * .45f + i / 14f); var p = dome[Mathf.Min(72, Mathf.FloorToInt(k * 72))]; Spark(g, p.x, p.y, i % 4 == 0 ? 3 : 1, Px.Hex("#e4faff"), a * (.5f + .5f * Mathf.Sin(k * Mathf.PI))); }
    }

    // ── 직업 문양 (원본 sigil) ──
    static void Sigil(PixelBatch g, int cls, float x, float y, float clock, float a)
    {
      if (a <= 0.01f) return; var col = ColorOf(cls);
      Glow(g, x, y, 17, col, .35f * a); EllipseLine(g, x, y, 13, 13, col, 1.5f, a); EllipseLine(g, x, y, 10, 10, Px.Hex("#fff8e2"), 1, .7f * a);
      for (int i = 0; i < 4; i++) { float k = clock * .6f + i * TAU / 4; Spark(g, x + Mathf.Cos(k) * 13, y + Mathf.Sin(k) * 13, 2, col, a); }
      switch (cls)
      {
        case 3: Path(g, col, 1.5f, a, x, y, 0, -6, 5, -3, 4, 3, 0, 7, -4, 3, -5, -3, 0, -6); break;              // 탱커: 방패
        case 1: g.Line(x - 5, y + 5, x + 6, y - 6, col, 2, a); g.Line(x - 5, y - 5, x + 5, y + 5, col, 1.2f, a); break; // 검사: 교차검
        case 4: EllipseLine(g, x - 2, y, 5, 7, col, 1.2f, a, -Mathf.PI / 2, Mathf.PI / 2); Path(g, col, 1, a, x, y, -2, -7, -2, 7, 7, 0); break; // 궁수: 활
        default: Path(g, col, 1.3f, a, x, y, 0, -7, 7, 0, 0, 7, -7, 0, 0, -7); break;                      // 마법사: 마름모
      }
    }

    // ── 네 직업 마력 결속 줄기 (원본 streams) ──
    static readonly List<Vector2> pts = new List<Vector2>();
    static void Streams(PixelBatch g, List<ComboHero> heroes, Vector2 core, float clock, float power)
    {
      foreach (var h in heroes)
      {
        if (!h.alive) continue; var col = ColorOf(h.classId); float sx = h.pos.x + 13 * Mathf.Sign(core.x - h.pos.x + 0.01f), sy = h.pos.y - 37;
        pts.Clear();
        for (int j = 0; j <= 36; j++) { float k = j / 36f; pts.Add(new Vector2(Mathf.Lerp(sx, core.x, k), Mathf.Lerp(sy, core.y, k) + Mathf.Sin(k * Mathf.PI) * (-38 + Mathf.Sin(clock * 5 + k * 8) * 9))); }
        PathLine(g, pts, col, 7 * power, .16f); PathLine(g, pts, col, 2.4f * power, .85f); PathLine(g, pts, Px.Hex("#fff9e9"), 1, .8f * power);
        for (int j = 0; j < 9; j++) { float k = Frac(clock * 1.25f + j / 9f); var p = pts[Mathf.Min(36, Mathf.FloorToInt(k * 36))]; Spark(g, p.x, p.y, 1.5f, col, power); }
        Sigil(g, h.classId, h.pos.x, h.pos.y - 86, clock, power);
      }
    }

    // ── 결속 핵 (원본 chargeCore) ──
    static void ChargeCore(PixelBatch g, Vector2 c, float clock, float power)
    {
      float r = 5 + power * 18;
      Glow(g, c.x, c.y, 65 * power, Px.Hex("#ffe1a0"), .7f);
      for (int i = 0; i < 3; i++) EllipseLine(g, c.x, c.y, r + i * 7, r * (.6f + i * .14f), i == 1 ? Px.Hex("#fff8d2") : Px.Hex("#efb06b"), 1.5f, power, clock * (i + 1), clock * (i + 1) + Mathf.PI * 1.7f);
      g.Disc(c.x, c.y, r * .65f, Px.Hex("#fff9dc"), power);
      for (int i = 0; i < 18; i++) { float a = clock * 2 + i * TAU / 18, rad = 22 + Frac(clock * .8f + i * .137f) * 32; Spark(g, c.x + Mathf.Cos(a) * rad, c.y + Mathf.Sin(a) * rad * .7f, 2, Px.Hex("#fff5d3"), power); }
    }

    // ── 결속의 대섬광 광선 (원본 beam) ──
    static void BeamFx(PixelBatch g, Vector2 b, Vector2 target, float e, float clock)
    {
      float k = Ease((e - Beam) / .2f), fade = Clamp((Beam + 1.3f - e) / .3f), power = k * fade; if (power <= 0) return;
      var end = new Vector2(target.x + 7 * Mathf.Sign(target.x - b.x), target.y - 11);
      var full = end - b; float len = full.magnitude; if (len < 2) return;
      var d = full / len; var n = new Vector2(-d.y, d.x); float span = len * k; int step = Mathf.FloorToInt(e * 24);
      var ex = b + d * span;
      // 들쭉날쭉한 픽셀 기둥 5겹 (보라 → 흰색 중심)
      string[] cols = { "#7132a6", "#e06b5b", "#ffbc55", "#ffe6a0", "#fffef2" }; float[] mult = { 1.25f, 1, .78f, .53f, .27f }, al = { .82f, .96f, 1, 1, 1 };
      for (int band = 0; band < 5; band++)
      {
        var col = Px.Hex(cols[band]); Vector2 pa = Vector2.zero, pb = Vector2.zero; bool first = true;
        for (float s = 0; s <= span; s += 2)
        {
          float u = s / len, wob = Mathf.Sin(u * 11 - step * .7f) * 3 * Mathf.Sin(u * Mathf.PI);
          float shape = Mathf.Pow(Mathf.Sin(Mathf.PI * Clamp(u, .045f, .97f)), .4f), w = (12 + 27 * shape + 8 * Seeded(Mathf.Floor(s / 4) + step * 19)) * mult[band] * power;
          var c = b + d * s + n * wob; Vector2 qa = c + n * (w / 2), qb = c - n * (w / 2);
          if (!first) { tmp.Clear(); tmp.Add(pa); tmp.Add(qa); tmp.Add(qb); tmp.Add(pb); g.Poly(tmp, col, al[band] * power); }
          pa = qa; pb = qb; first = false;
        }
      }
      // 네 직업 색 나선
      for (int i = 0; i < 4; i++)
      {
        var col = ColorOf(i + 1); pts.Clear();
        for (int j = 0; j <= 48; j++) { float u = j / 48f; pts.Add(b + d * (span * u) + n * (Mathf.Sin(u * TAU * 2 - e * 15 + i * TAU / 4) * Mathf.Sin(u * Mathf.PI) * 32 * power)); }
        PathLine(g, pts, col, 3, power);
        for (int j = 0; j < 5; j++) { var pt = pts[Mathf.Min(48, Mathf.FloorToInt(Frac(e * 2.1f + j * .2f + i * .1f) * 48))]; Spark(g, pt.x, pt.y, 2, col, power); }
      }
      // 옆으로 튀는 줄무늬
      string[] sc = { "#fff3c4", "#ffad59", "#b58bff" };
      for (int i = 0; i < 35; i++)
      {
        float u = Frac(e * 2.8f + i * .073f), sg = i % 2 == 1 ? 1 : -1; var p = b + d * (span * u) + n * (sg * (22 + Seeded(i + 11) * 29) * power);
        float l = 8 + Seeded(i + 67) * 25; var col = Px.Hex(sc[i % 3]);
        g.Line(p.x - d.x * l + n.x * sg * 4, p.y - d.y * l + n.y * sg * 4, p.x - d.x * 4, p.y - d.y * 4, col, i % 3 == 0 ? 3 : 1, power * .9f);
      }
      for (int i = 0; i < 3; i++) { float u = Frac(e * 2 + i / 3f); var p = b + d * (span * u); EllipseLine(g, p.x, p.y, 5 + u * 8, 22 + u * 25, Px.Hex("#fff6ca"), 2, power * .7f); }
      g.Disc(b.x, b.y, 11 * power, Px.Hex("#fffdec"), power, 16f / 11f);
      Burst(g, ex.x, ex.y, Frac(e * 3) * .34f, 35, new[] { "#ffffff", "#ffe297", "#f2aaff", "#94dcff" }, 125);
    }

    // ── 종결 폭발 (원본 finalBoom, q = 원본 시간 0~2.4) ──
    static void FinalBoom(PixelBatch g, Vector2 t, float q)
    {
      if (q < 0 || q > 2.4f) return;
      float r = 12 + Ease(q / .38f) * 100, x = t.x, y = t.y - 9;
      if (q < .92f)
      {
        float f = Clamp(1 - q / .92f); int step = Mathf.FloorToInt(q * 20);
        string[] bc = { "#913ac1", "#ec7255", "#ffd278", "#fffbed" }; float[] scl = { 1, .77f, .49f, .24f };
        for (int band = 0; band < 4; band++)
        {
          tmp.Clear(); tmp.Add(new Vector2(x, y));
          for (int i = 0; i <= 32; i++) { float z = (i % 32) * TAU / 32, rad = r * scl[band] * (.65f + .38f * Seeded((i % 32) * 5 + step + band * 17)); tmp.Add(new Vector2(x + Mathf.Cos(z) * rad, y + Mathf.Sin(z) * rad * .82f)); }
          g.Poly(tmp, Px.Hex(bc[band]), f);
        }
        for (int i = 0; i < 18; i++) { float z = i * TAU / 18 + .1f, l = r * (.5f + Seeded(i + 91) * .8f); Ray(g, x, y, z, l, 1.6f, Px.Hex(i % 3 == 0 ? "#e5aeff" : "#ffe2a0"), f); }
      }
      string[] rc = { "#ffe6a3", "#dc9fff", "#9adfff" };
      for (int i = 0; i < 3; i++)
      {
        if (q < i * .11f) continue; float u = Clamp((q - i * .11f) / 1.2f);
        EllipseLine(g, x, y, 12 + u * 130, 8 + u * 84, Px.Hex(rc[i]), 3 * (1 - u) + 1, 1 - u);
        EllipseLine(g, x, y, 9 + u * 124, 5 + u * 78, Px.Hex("#fff9db"), 1, (1 - u) * .7f);
      }
      Burst(g, x, y, q, 135, new[] { "#fffdf0", "#ffd186", "#ee975d", "#f09cff", "#99ddff" }, 173);
      if (q < .09f) g.Rect(0, 0, Px.MapW, Px.MapH, Px.Hex("#fff3d2"), .24f * (1 - q / .09f));
    }

    // ───────── 픽셀 도구 (원본 dot/line/ellipse/glow/spark/burst/ray) ─────────
    static void Dot(PixelBatch g, float x, float y, Color col, float a, float size = 1)
    { if (a <= 0) return; g.Rect(Mathf.Round(x / PXL) * PXL, Mathf.Round(y / PXL) * PXL, PXL * size, PXL * size, col, a); }
    static void Spark(PixelBatch g, float x, float y, float s, Color col, float a)
    {
      Dot(g, x, y, col, a);
      if (s > 1) { Dot(g, x - PXL, y, col, a); Dot(g, x + PXL, y, col, a); Dot(g, x, y - PXL, col, a); Dot(g, x, y + PXL, col, a); }
      if (s > 2.6f) { Dot(g, x - 2 * PXL, y, col, a * .7f); Dot(g, x + 2 * PXL, y, col, a * .7f); Dot(g, x, y - 2 * PXL, col, a * .7f); Dot(g, x, y + 2 * PXL, col, a * .7f); }
    }
    static void Glow(PixelBatch g, float x, float y, float r, Color col, float a)
    { if (r < 1 || a <= 0) return; for (int k = 4; k >= 1; k--) g.Disc(x, y, r * k / 4, col, a * (k == 1 ? .12f : .028f)); }
    public static void EllipseLine(PixelBatch g, float x, float y, float rx, float ry, Color col, float w, float a, float from = 0, float to = TAU)
    {
      if (rx <= 0 || ry <= 0 || a <= 0) return;
      int n = Mathf.Max(12, Mathf.CeilToInt((to - from) * Mathf.Max(rx, ry) / 2));
      for (int i = 0; i <= n; i++) { float z = Mathf.Lerp(from, to, i / (float)n); g.Rect(x + Mathf.Cos(z) * rx - w / 2, y + Mathf.Sin(z) * ry - w / 2, w, w, col, a); }
    }
    static void PathLine(PixelBatch g, List<Vector2> p, Color col, float w, float a)
    { if (a <= 0 || w <= 0) return; for (int i = 1; i < p.Count; i++) g.Line(p[i - 1].x, p[i - 1].y, p[i].x, p[i].y, col, Mathf.Max(1, w), a); }
    static void Path(PixelBatch g, Color col, float w, float a, float x, float y, params float[] xy)
    { for (int i = 2; i + 1 < xy.Length; i += 2) g.Line(x + xy[i - 2], y + xy[i - 1], x + xy[i], y + xy[i + 1], col, w, a); }
    static void Ray(PixelBatch g, float x, float y, float a, float l, float w, Color col, float alpha)
    {
      tmp.Clear(); tmp.Add(new Vector2(x, y));
      tmp.Add(new Vector2(x + Mathf.Cos(a - .045f * w) * l, y + Mathf.Sin(a - .045f * w) * l));
      tmp.Add(new Vector2(x + Mathf.Cos(a) * l * 1.08f, y + Mathf.Sin(a) * l * 1.08f));
      tmp.Add(new Vector2(x + Mathf.Cos(a + .045f * w) * l, y + Mathf.Sin(a + .045f * w) * l));
      g.Poly(tmp, col, alpha);
    }
    static void Burst(PixelBatch g, float x, float y, float q, int n, string[] colors, float power)
    {
      if (q < 0 || q > 1.65f) return;
      for (int i = 0; i < n; i++)
      {
        float a = Seeded(i + 3) * TAU, v = power * (.35f + Seeded(i + 137) * .8f), u = q * (.65f + Seeded(i + 98) * .6f);
        float px = x + Mathf.Cos(a) * v * u, py = y + Mathf.Sin(a) * v * u * .7f + 20 * u * u, fade = Clamp(1 - u / 1.5f);
        var col = Px.Hex(colors[i % colors.Length]);
        if (i % 4 == 0) g.Line(px - Mathf.Cos(a) * 10, py - Mathf.Sin(a) * 7, px, py, col, 1 + Seeded(i + 4) * 2, fade);
        else Spark(g, px, py, 1 + Seeded(i + 4) * 3, col, fade);
      }
    }
  }
}
