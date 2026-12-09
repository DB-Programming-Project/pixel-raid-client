// 서버 상태를 화면에 그리는 캐릭터·몬스터 뷰 (팀원 views.ts 이식). 판정은 하지 않고 표시만 한다.
using TLR.Data;
using TLR.FX;
using TLR.Net;
using UnityEngine;

namespace TLR.Game
{
  public static class Sheets
  {
    // 무직 용사 V6: 96x88, 발 (44,77), 행 = 아래·위·왼쪽·오른쪽 / 대기 6@6fps · 걷기 12@14fps · 원투 18@20fps
    public static Sprite Novice(string mode, string dir, int f) { return Res.Slice("Art/Heroes/novice_" + mode, f * 96, Row(dir) * 88, 96, 88, 44, 77); }
    // 직업 용사: 120x92, 발 (57,80) / side 12 · up 4 · down 4 · attack 8 · idle 1
    public static Sprite Hero(string cls, string sheet, int f) { return Res.Slice("Art/Heroes/" + cls + "_" + sheet, f * 120, 0, 120, 92, 57, 80); }
    // 1단계 몬스터 V11: 걷기 104 (16×4, 발 52,96) / 공격 128 (5×4, 발 64,108)
    public static Sprite MonWalk(int n, int d, int f) { return Res.Slice("Art/Monsters/m" + n + "_walk", f * 104, d * 104, 104, 104, 52, 96); }
    public static Sprite MonAtk(int n, int d, int f) { return Res.Slice("Art/Monsters/m" + n + "_attack", f * 128, d * 128, 128, 128, 64, 108); }
    public static int Row(string dir) { return dir == "down" ? 0 : dir == "up" ? 1 : dir == "left" ? 2 : 3; }

    static Sprite shadow;
    public static Sprite Shadow
    {
      get
      {
        if (shadow != null) return shadow;
        int w = 36, h = 10; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var c = new Color32[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
          { float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f); c[y * w + x] = dx * dx + dy * dy <= 1 ? new Color32(20, 21, 31, 215) : new Color32(0, 0, 0, 0); }
        t.SetPixels32(c); t.Apply();
        shadow = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Px.PPU); return shadow;
      }
    }
  }

  public class HeroView : MonoBehaviour
  {
    public SpriteRenderer body, shade; SpriteRenderer hpBg, hpFg;
    public string id, cls, dir = "right", face = "right"; public bool isMe, hidden;
    float clock, punchT = -1, atkT = -1, hurtT, deadAngle;
    bool dead;
    static readonly float[] AtkMs = { 50, 50, 50, 50, 65, 65, 75, 75 };

    public static HeroView Create(Transform parent, PlayerDto s, bool isMe)
    {
      var go = new GameObject("Hero_" + s.nickname); go.transform.SetParent(parent, false);
      var v = go.AddComponent<HeroView>(); v.id = s.id; v.isMe = isMe;
      var sh = new GameObject("shadow"); sh.transform.SetParent(go.transform, false); v.shade = sh.AddComponent<SpriteRenderer>(); v.shade.sprite = Sheets.Shadow;
      var b = new GameObject("body"); b.transform.SetParent(go.transform, false); v.body = b.AddComponent<SpriteRenderer>();
      v.hpBg = Bar(go.transform, new Color(0.04f, 0.04f, 0.055f, 0.9f)); v.hpFg = Bar(go.transform, Px.Hex("#58d26a"));
      return v;
    }
    static SpriteRenderer Bar(Transform p, Color c)
    {
      var g = new GameObject("bar"); g.transform.SetParent(p, false); var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = Res.White; sr.color = c; return sr;
    }

    public Vector3 Head { get { return transform.position + new Vector3(0, 76f / Px.PPU, 0); } }

    // 서버 attack hit 0 (모션 시작). angle: Y 위 기준
    public void StartAttack(float angle)
    {
      float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
      if (cls != null) { face = c >= 0 ? "right" : "left"; dir = face; atkT = 0; }
      else { dir = Mathf.Abs(c) >= Mathf.Abs(s) ? (c > 0 ? "right" : "left") : (s > 0 ? "up" : "down"); punchT = 0; }
    }
    public void Hurt() { hurtT = 0.09f; }

    public void Tick(PlayerDto s, float dt, bool hasPose, SkillPose pose, PixelBatch fx)
    {
      transform.position = new Vector3(s.x, s.y, 0);
      int order = Px.Order(s.y);
      shade.sortingOrder = order - 2; body.sortingOrder = order; hpBg.sortingOrder = order + 1; hpFg.sortingOrder = order + 2;
      clock += dt; hurtT = Mathf.Max(0, hurtT - dt);
      string c = s.classId.HasValue ? ClassData.Code(s.classId.Value) : null;
      if (c != cls) { cls = c; punchT = atkT = -1; }
      if (punchT < 0 && atkT < 0) dir = s.direction;
      if (dir == "left" || dir == "right") face = dir;
      body.enabled = !hidden; shade.enabled = !hidden;
      body.color = hurtT > 0 ? new Color(1f, 0.45f, 0.38f) : Color.white;

      if (!s.alive)
      {
        if (!dead) { dead = true; punchT = atkT = -1; deadAngle = 0; }
        deadAngle = Mathf.MoveTowards(deadAngle, face == "left" ? -90 : 90, dt * 300);
        body.transform.localRotation = Quaternion.Euler(0, 0, -deadAngle);
        body.color = new Color(1, 1, 1, 0.45f);
        body.sprite = cls != null ? Sheets.Hero(cls, "idle", 0) : Sheets.Novice("idle", dir, 0);
        body.flipX = cls != null && face == "left";
        hpBg.enabled = hpFg.enabled = false; return;
      }
      if (dead) { dead = false; body.transform.localRotation = Quaternion.identity; }
      body.transform.localPosition = Vector3.zero; body.transform.localScale = Vector3.one;
      if (cls != null) TickClass(s, dt, hasPose, pose); else TickNovice(s, dt, fx);

      bool showHp = !hidden; hpBg.enabled = hpFg.enabled = showHp;
      float w = 34f / Px.PPU, hh = 5f / Px.PPU, top = 72f / Px.PPU;
      hpBg.transform.localPosition = new Vector3(0, top, 0); hpBg.transform.localScale = new Vector3(w, hh, 1);
      float r = Mathf.Clamp01(s.maxHp > 0 ? (float)s.hp / s.maxHp : 0), fw = (32f / Px.PPU) * r;
      hpFg.transform.localPosition = new Vector3(-16f / Px.PPU + fw / 2, top, 0); hpFg.transform.localScale = new Vector3(fw, 3f / Px.PPU, 1);
    }

    void TickNovice(PlayerDto s, float dt, PixelBatch fx)
    {
      body.flipX = false;
      if (punchT >= 0)
      {
        punchT += dt; int i = Mathf.Min(17, Mathf.FloorToInt(punchT * 20));
        body.sprite = Sheets.Novice("punch", dir, i);
        PunchFx(i, fx);
        if (punchT >= 0.9f) punchT = -1;
      }
      else if (s.moving) body.sprite = Sheets.Novice("walk", dir, Mathf.FloorToInt(clock * 14) % 12);
      else body.sprite = Sheets.Novice("idle", dir, Mathf.FloorToInt(clock * 6) % 6);
    }

    void TickClass(PlayerDto s, float dt, bool hasPose, SkillPose P)
    {
      if (hasPose)
      {
        // 라이브러리 좌표 1px = 화면 2px. 왼쪽 조준이면 전부 거울
        float sign = P.flip ? -1 : 1;
        bool faceLeft = (P.face == 0 ? 1 : P.face) * sign < 0;
        bool atk = P.pose == "atk" || P.pose == "atk0";
        body.sprite = atk ? Sheets.Hero(cls, "attack", Mathf.FloorToInt(P.motionTime * 17) % 8) : Sheets.Hero(cls, "idle", 0);
        body.flipX = faceLeft; face = faceLeft ? "left" : "right";
        if (!P.leap) body.transform.localPosition = new Vector3(P.dx * 2 * sign / Px.PPU, -P.dy * 2 / Px.PPU, 0);
        float sc = P.scale <= 0 ? 1 : P.scale; body.transform.localScale = new Vector3(sc, sc, 1);
        if (!string.IsNullOrEmpty(P.tint)) { var tc = Px.Hex(P.tint); body.color = Color.Lerp(Color.white, tc, 0.45f); }
        atkT = -1; return;
      }
      bool flip = face == "left";
      if (atkT >= 0)
      {
        atkT += dt; float ms = atkT * 1000; int i = 0;
        while (i < 7 && ms >= AtkMs[i]) ms -= AtkMs[i++];
        body.sprite = Sheets.Hero(cls, "attack", i); body.flipX = flip;
        if (atkT >= 0.48f) atkT = -1;
      }
      else if (s.moving)
      {
        if (dir == "up" || dir == "down") { body.sprite = Sheets.Hero(cls, dir, Mathf.FloorToInt(clock * 7) % 4); body.flipX = false; }
        else { body.sprite = Sheets.Hero(cls, "side", Mathf.FloorToInt(clock * 14) % 12); body.flipX = flip; }
      }
      else if (dir == "up" || dir == "down") { body.sprite = Sheets.Hero(cls, dir, 0); body.flipX = false; }
      else
      {
        body.sprite = Sheets.Hero(cls, "idle", 0); body.flipX = flip;
        if (Mathf.Sin(clock * 3) > 0.6f) body.transform.localPosition = new Vector3(0, 1f / Px.PPU, 0);
      }
    }

    // 주먹 타격 픽셀 입자 (모션 라이브러리 규칙: 잽 4~6프레임, 스트레이트 11~14프레임)
    static readonly Color[] PunchCol = { Px.Hex("#fff0d1"), Px.Hex("#d7ba80"), Px.Hex("#9b8d7d") };
    void PunchFx(int i, PixelBatch fx)
    {
      int age = i >= 4 && i <= 6 ? i - 4 : i >= 11 && i <= 14 ? i - 11 : -1;
      if (age < 0 || fx == null) return;
      float dx = dir == "left" ? -1 : dir == "right" ? 1 : 0, dy = dir == "up" ? -1 : dir == "down" ? 1 : 0;
      bool heavy = i >= 11;
      float px = transform.position.x * Px.PPU, py = Px.MapH - transform.position.y * Px.PPU;
      float cx = px + dx * (31 + age * 2), cy = py - 42 + dy * (15 + age * 2);
      for (int j = 0; j < (heavy ? 13 : 7); j++)
      {
        float a = j * 2.4f, r = 4 + age * (heavy ? 5 : 3);
        fx.Rect(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, heavy && j % 4 == 0 ? 3 : 2, 2, PunchCol[j % 3]);
      }
    }
  }

  public class MonsterView : MonoBehaviour
  {
    public SpriteRenderer body, shade; SpriteRenderer hpBg, hpFg;
    public string id; public int species; public bool mini, boss, gone;
    float clock, hurtT, spawnT;
    ActDto act; float actT; MonFxMeta actMeta;
    public System.Action<MonsterView, EnemyDto> onDeath;
    EnemyDto last;

    public static MonsterView Create(Transform parent, EnemyDto s)
    {
      var go = new GameObject("Mon_" + s.name); go.transform.SetParent(parent, false);
      var v = go.AddComponent<MonsterView>(); v.id = s.id; v.species = s.monsterId; v.mini = s.mini; v.boss = s.boss; v.clock = Random.value;
      var sh = new GameObject("shadow"); sh.transform.SetParent(go.transform, false); v.shade = sh.AddComponent<SpriteRenderer>(); v.shade.sprite = Sheets.Shadow;
      var b = new GameObject("body"); b.transform.SetParent(go.transform, false); v.body = b.AddComponent<SpriteRenderer>();
      v.hpBg = Bar(go.transform, new Color(0.04f, 0.04f, 0.055f, 0.9f)); v.hpFg = Bar(go.transform, Px.Hex("#d8483c"));
      float sc = v.mini ? MonsterData.MiniScale : 1; b.transform.localScale = new Vector3(sc, sc, 1); sh.transform.localScale = new Vector3(sc * 0.95f, sc, 1);
      return v;
    }
    static SpriteRenderer Bar(Transform p, Color c) { var g = new GameObject("bar"); g.transform.SetParent(p, false); var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = Res.White; sr.color = c; return sr; }

    public float Scale { get { return mini ? MonsterData.MiniScale : 1; } }
    public Vector3 Head { get { return transform.position + new Vector3(0, (mini ? 52 : 86) / Px.PPU, 0); } }
    public void Hurt() { hurtT = 0.07f; }

    // 서버 monster_action 수신 → 이 순간부터 공격·기술 자세 (원본 poseOf 를 구운 값)
    public void StartAct(ActDto a, MonFxMeta meta) { act = a; actT = a.t; actMeta = meta; }
    public bool BombAct { get { return act != null && !act.basic && MonsterData.Skills[act.sk].kind == "bomb"; } }

    public void Tick(EnemyDto s, float dt)
    {
      last = s;
      transform.position = new Vector3(s.x, s.y, 0);
      int order = Px.Order(s.y);
      shade.sortingOrder = order - 2; body.sortingOrder = order; hpBg.sortingOrder = order + 1; hpFg.sortingOrder = order + 2;
      clock += dt; hurtT = Mathf.Max(0, hurtT - dt); spawnT += dt;
      if (!s.alive)
      {
        if (!gone) { gone = true; body.enabled = shade.enabled = hpBg.enabled = hpFg.enabled = false; if (onDeath != null) onDeath(this, s); }
        return;
      }
      // 등장: 바닥에서 솟아오름
      float k = Mathf.Clamp01(spawnT / 0.3f);
      var bc = hurtT > 0 ? new Color(1f, 0.72f, 0.72f) : (s.stunned ? new Color(1f, 1f, 0.7f) : Color.white); bc.a = k; body.color = bc;
      float sc = Scale;
      if (act == null && s.act != null) { act = s.act; actT = s.act.t; actMeta = FxCache.Mon(MonsterFxPlayer.ActKey(act.sk, act.basic, species, act.d)); } // 늦게 들어온 경우
      if (act != null) actT += dt;
      float dur = act != null ? (act.basic ? MonsterData.BasicDur : MonsterData.Skills[act.sk].dur) : 0;
      if (act != null && actT < dur && actMeta != null && actMeta.pmode != null)
      {
        int f = Mathf.Min(actMeta.frames - 1, Mathf.FloorToInt(actT * actMeta.fps));
        string mode = actMeta.pmode[f]; int frame = actMeta.pframe[f]; float adv = actMeta.padv[f];
        // 앞으로 나가는 거리 (원본: 가로 adv, 세로 adv×0.68)
        body.transform.localPosition = new Vector3(act.ux * adv * sc / Px.PPU, act.uy * adv * 0.68f * sc / Px.PPU, 0);
        if (mode == "dead") body.enabled = false;
        else if (mode == "walk") { body.enabled = true; body.sprite = Sheets.MonWalk(species, act.d, frame); }
        else { body.enabled = true; body.sprite = Sheets.MonAtk(species, act.d, frame); }
      }
      else
      {
        if (act != null && actT >= dur) act = null;
        body.enabled = true;
        bool walking = s.phase == "chase";
        int f = walking ? Mathf.FloorToInt(clock * 24) % 16 : 0;
        body.sprite = Sheets.MonWalk(species, Sheets.Row(s.direction), f);
        body.transform.localPosition = new Vector3(0, (1 - k) * -10f / Px.PPU, 0);
      }
      bool showHp = !s.boss; hpBg.enabled = hpFg.enabled = showHp;
      if (showHp)
      {
        float w = Mathf.Round(40 * sc) + 2, top = 86 * sc;
        hpBg.transform.localPosition = new Vector3(0, top / Px.PPU, 0); hpBg.transform.localScale = new Vector3((w + 2) / Px.PPU, 6f / Px.PPU, 1);
        float r = s.maxHp > 0 ? Mathf.Clamp01((float)s.hp / s.maxHp) : 0, fw = w * r;
        hpFg.transform.localPosition = new Vector3((-w / 2 + fw / 2) / Px.PPU, top / Px.PPU, 0); hpFg.transform.localScale = new Vector3(fw / Px.PPU, 4f / Px.PPU, 1);
      }
    }
  }
}
