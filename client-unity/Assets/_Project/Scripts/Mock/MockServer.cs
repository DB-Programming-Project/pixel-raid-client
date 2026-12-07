// 목 서버: 서버팀 B가 할 판정(로비·이동·원투·몬스터 AI·피해·보상·증강)을 클라이언트 안에서 흉내 낸다.
// 팀원 MockServer.ts 를 C#으로 옮김. 실서버가 생기면 사용하지 않는다(INetworkClient 만 교체).
// 내부 좌표는 원본과 같은 화면 px (1280x720, Y 아래가 +). 밖으로 내보낼 때만 타일 좌표(Y 위가 +)로 바꾼다.
//
// [Unity 버전 변경점 — 원본 이펙트 그대로 쓰기 위해]
// · 스킬 이펙트는 라이브러리 원래 구도(시전자 → 172px 앞 표적)로 구운 프레임이라, 스킬 조준은 좌/우 + 기울기 ±0.35rad,
//   조준점은 항상 172px 앞. 판정도 같은 지점에서 하므로 "그려지는 이펙트 = 판정".
// · 몬스터 기술·기본 공격도 4방향 × 고정 거리로 구웠으므로, 몬스터는 그 지점에 대상이 오도록 자리를 잡고 공격한다.
using System;
using System.Collections.Generic;
using System.Linq;
using TLR.Data;
using TLR.Net;

namespace TLR.Mock
{
  public class MockServer
  {
    // ───── 상수 (팀원 원본 값) ─────
    public const float ArenaX0 = 110, ArenaY0 = 205, ArenaX1 = 1170, ArenaY1 = 610, WorldH = 720, PxPerTile = 32;
    const float TICK = 1f / 20f;
    const float HeroR = 16, HeroReach = 30, HeroSpeed = 175, HeroHp = 100, HeroMp = 40;
    const float PunchHit1 = 0.2f, PunchHit2 = 0.55f, PunchEnd = 0.9f, PunchCd = 0.95f, PunchDmg = 6;
    const float ClsHit = 0.2f, ClsEnd = 0.48f, ClsCd = 0.7f, MeleeArc = 1.0f;
    // 클라이언트 사거리 표시용: 기본공격 최대 사거리(px, 발 기준)와 근접 부채꼴 반각. 몬스터 몸 반지름만큼은 더 닿음
    public static bool BasicRange(int? classId, out float reach, out float arc)
    {
      ClassStat cls; arc = MeleeArc;
      if (classId.HasValue && CLASS.TryGetValue(ClassData.Code(classId.Value), out cls))
      { reach = cls.ranged ? cls.reach : cls.reach + HeroR + 12; return cls.ranged; }
      reach = HeroReach + HeroR + 12; return false;
    }
    public const float SkillAimDist = 172f;   // 라이브러리 TX-PX = 86px × 2배
    public const float SkillAimTilt = 0.35f;  // 근접 직업(검사·탱커)만. 원거리(마법사·궁수)는 마우스 방향 그대로 (서버 raid.js input:cast 와 같음)
    public static bool FreeAim(string classId) { return classId == "mage" || classId == "archer"; }
    public static bool FreeAim(int? classId) { return classId == 2 || classId == 4; }
    const int ClassStages = 4;
    public const float AwakenCharge = 0.85f, AwakenSwapAt = 0.85f + 2.75f, AwakenTotal = 0.85f + 4.8f;
    const float ChestX = 640, ChestY = 420, ChestReach = 60, ChestBotWait = 7;
    const float LootReach = 50, LootBotWait = 6, LootBotPick = 1.6f, LootAfterPick = 2.5f;
    static readonly string[] ClassIds = { "swordsman", "mage", "tank", "archer" };
    static readonly string[] Slots = { "Q", "E", "C" }; // 증강으로 채우는 순서. R은 궁극기 칸 (다음 작업)

    class ClassStat { public float hp, mp, speed, reach, dmg; public bool ranged; public ClassStat(float h, float m, float s, float r, float d, bool rg) { hp = h; mp = m; speed = s; reach = r; dmg = d; ranged = rg; } }
    static readonly Dictionary<string, ClassStat> CLASS = new Dictionary<string, ClassStat>
    {
      { "swordsman", new ClassStat(140, 50, 185, 34, 16, false) },
      { "tank", new ClassStat(200, 50, 165, 30, 11, false) },
      { "mage", new ClassStat(95, 110, 170, 300, 14, true) },
      { "archer", new ClassStat(110, 70, 185, 340, 12, true) },
    };

    class Stage { public string label, name; public int mon, hp; public bool boss, practice; }
    static readonly List<Stage> STAGES = BuildStages();
    static List<Stage> BuildStages()
    {
      var l = new List<Stage>();
      foreach (var m in MonsterData.Monsters) l.Add(new Stage { label = "1-" + m.n, name = m.name, mon = m.n, hp = m.hp, boss = m.n == 10 });
      l.Add(new Stage { label = "연습장", name = "연습장 (2단계 준비 중)", practice = true });
      return l;
    }

    // ───── 시뮬레이션 상태 ─────
    class Cast { public SkillDef def; public string slot; public float t, ax, ay, ang; public int done; public List<string> chain = new List<string>(); }
    class St { public float dr, drT, mul = 1, mulT, shield, shieldT, reflect, reflectT, linkShare, linkT; public string linkTo; }
    class SlotState { public string name; public float cd; }
    class Combo { public float t, angle, ax, ay; public bool hasAim; public int hits; public string cls; }

    class P
    {
      public string id, name, classId, dir = "right", wantChest; public int slot, level = 1; public float x, y, hp, maxHp, mp, maxMp, atkCd, augAt, wander;
      public bool alive = true, moving, bot, ready;
      public float? tx, ty; public string targetId;
      public Combo combo; public Cast cast; public St st = new St();
      public float mdx, mdy; // WASD
      public float comboProt; // 합동 필살기 보호 남은 시간
      public ItemDto weapon; public List<ItemDto> inventory = new List<ItemDto>();
      public Dictionary<string, SlotState> skills = new Dictionary<string, SlotState>();
      public List<string> augOpts; public string offerId;
    }
    class Dot { public float dps, t; public string src; }
    class Act { public int sk, d; public bool basic; public float t, ux, uy, tx, ty, dur, fs = 1; public int done; public List<MonHit> hits; public HashSet<string> ringHit = new HashSet<string>(); }
    class M
    {
      public string id, name, dir = "left", phase = "idle", tauntBy; public int species; public bool mini, main, alive = true;
      public float x, y, hp, maxHp, r, dmg, atkCd, timer, windTotal = 1, stunT, tauntT; public float[] skillCds;
      public Act act; public TeleDto tele; public List<Dot> dots = new List<Dot>();
      public string lockId; public float lockT, waitT; public int lockD = -1; // 목표·방향 고정 (왔다갔다 방지)
    }
    class Reward { public string kind, rewardId, openerId, recipientId, classId, rarity, takenBy; public float x, y; public bool opened; public ItemDto item; }

    readonly Action<string, object> emit;
    readonly Random rng = new Random();
    readonly string myId;
    List<P> players = new List<P>();
    List<M> monsters = new List<M>();
    int tick, stageIdx, gen, seq, itemSeq, eventSeq;
    string runState = "LOBBY", runId, roomCode, attemptId;
    Reward reward; float rewardT, openT = -1, allOpenT = -1, acc;
    // ───── 합동 필살기 (서버 combat.js 와 같은 규칙) ─────
    // 조건: 4명 모두 서로 다른 직업 + 탱커 생존 + 게이지 100 + 전투 중. 게이지 = 플레이어가 준 피해 × 0.045 (최대 100, 스테이지가 바뀌어도 유지)
    // 시간표: 0~2.4초 절대방어·마력 결속 → 2.4초 광선(첫 번째 적 조준) → 3.3초 피해(1-10 보스 최대체력 18%, 그 밖 400) → 4.6초 끝. 발동 직후 5.2초 동안 파티 무적
    public const float ComboBeam = 2.4f, ComboHit = 3.3f, ComboEnd = 4.6f, ComboProtect = 5.2f;
    class ComboRun { public string id, ownerId, phase = "guard"; public P player; public float t, cx, cy, tx, ty; public bool hasTarget, hit; }
    float comboGauge; ComboRun combo; int comboSeq;
    string pendingRecipient, pendingClass;
    float lobbyT; int botsJoined;
    readonly bool fast; readonly int startStage;

    public MockServer(Action<string, object> emit, string nickname, bool fast = false, int startStage = 1)
    {
      this.emit = emit; this.fast = fast; this.startStage = Math.Max(1, Math.Min(11, startStage)) - 1;
      runId = (1000 + rng.Next(9000)).ToString(); roomCode = "R" + rng.Next(10000, 99999);
      myId = "2001";
      players.Add(NewPlayer(0, string.IsNullOrEmpty(nickname) ? "모험가" : nickname, false));
    }
    public string MyId => myId;

    P NewPlayer(int slot, string name, bool bot)
    {
      var p = new P { id = (2001 + slot).ToString(), slot = slot, name = name, bot = bot, hp = HeroHp, maxHp = HeroHp, mp = HeroMp, maxMp = HeroMp, wander = (float)(rng.NextDouble() * Math.PI * 2) };
      Spawn(p); return p;
    }
    static void Spawn(P p) { p.x = 250; p.y = 260 + p.slot * 80; }

    // ───── 좌표 변환 (내부 px ↔ 외부 타일) ─────
    public static float TX(float px) => px / PxPerTile;
    public static float TY(float py) => (WorldH - py) / PxPerTile;
    public static float PX(float tx) => tx * PxPerTile;
    public static float PY(float ty) => WorldH - ty * PxPerTile;
    static string Dir(int d) => d == 0 ? "down" : d == 1 ? "up" : d == 2 ? "left" : "right";

    float Rnd() => (float)rng.NextDouble();
    static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
    static float Dist(P a, M b) => Dist(a.x, a.y, b.x, b.y);
    static float AngDiff(float a, float b) { float d = (a - b) % (float)(Math.PI * 2); if (d > Math.PI) d -= (float)(Math.PI * 2); if (d < -Math.PI) d += (float)(Math.PI * 2); return d; }
    static string DirOf(float dx, float dy, string prev) { if (Math.Abs(dx) < 0.01f && Math.Abs(dy) < 0.01f) return prev; return Math.Abs(dx) >= Math.Abs(dy) ? (dx > 0 ? "right" : "left") : (dy > 0 ? "down" : "up"); }
    static void ClampArena(ref float x, ref float y) { x = Math.Max(ArenaX0, Math.Min(ArenaX1, x)); y = Math.Max(ArenaY0, Math.Min(ArenaY1, y)); }
    void Emit(string type, object o) { emit(type, o); }
    // 장착 무기의 DB 능력치 (서버와 같음): hp 최대체력+, spd 이동속도 %, crit 치명타 % (×1.8), vamp 흡혈 %, cdr 쿨타임 감소 %
    static ItemDef W(P p) => p.weapon != null ? ItemData.Get(p.weapon.itemId) : null;
    static float Cdr(P p, float cd) { var w = W(p); return w != null && w.cdr > 0 ? Math.Max(0.1f, cd * (1 - w.cdr / 100f)) : cd; }

    // ═════════ 루프 ═════════
    public void Update(float dt)
    {
      acc += Math.Min(dt, 0.25f);
      while (acc >= TICK) { acc -= TICK; Step(TICK); }
    }

    void Step(float dt)
    {
      tick++;
      if (runState == "LOBBY") { StepLobby(dt); return; }
      foreach (var p in players) TickPlayer(p, dt);
      if (runState == "COMBAT")
      {
        foreach (var m in monsters) TickMonster(m, dt);
        StepCombo(dt);
        foreach (var p in players) if (p.bot) BotThink(p);
        foreach (var p in players) StepPlayer(p, dt);
        foreach (var m in monsters.ToList())
        {
          if (m.stunT > 0) { if (m.act != null) CancelAct(m); continue; }
          StepSpecies(m, dt);
        }
        Separate();
        CheckEnd();
      }
      else combo = null;
      if (runState == "REWARD")
      {
        StepReward(dt);
        foreach (var p in players) StepPlayer(p, dt);
        Separate();
      }
      Emit(Ev.Snapshot, BuildSnapshot());
    }

    // ═════════ 로비 (G01) ═════════
    static readonly string[] BotNames = { "라온", "도담", "하람", "가온", "누리", "다솜" };
    void StepLobby(float dt)
    {
      lobbyT += dt;
      // 가짜 유저가 차례로 들어와 준비를 누른다 (실서버에선 실제 플레이어)
      if (players.Count < 4 && lobbyT > 0.6f + botsJoined * 0.9f)
      {
        var b = NewPlayer(players.Count, BotNames[(botsJoined + rng.Next(3)) % BotNames.Length] + " (AI)", true);
        players.Add(b); botsJoined++;
        Emit(Ev.Chat, new ChatEv { playerId = b.id, nickname = b.name, message = "안녕하세요!" });
        PushRunState();
      }
      foreach (var p in players) if (p.bot && !p.ready && lobbyT > 1.2f + p.slot * 0.9f) { p.ready = true; PushRunState(); }
    }
    void PushRunState()
    {
      var e = new RunStateEv { runId = runId, roomCode = roomCode, status = runState, hostId = myId, version = (++seq).ToString() };
      foreach (var p in players) e.players.Add(new LobbySeat { id = p.id, seatNo = p.slot, nickname = p.name, ready = p.ready, isBot = p.bot });
      Emit(Ev.RunState, e);
    }
    public void Begin() { PushRunState(); }

    // ═════════ 명령 수신 ═════════
    public void Receive(string playerId, string type, object data)
    {
      var p = players.FirstOrDefault(q => q.id == playerId);
      switch (type)
      {
        case Ev.Ready:
          if (runState == "LOBBY" && p != null) { p.ready = ((ReadyCmd)data).ready; PushRunState(); }
          return;
        case Ev.StartRun:
          if (runState != "LOBBY") return;
          if (playerId != myId) { Error(p, "NOT_HOST", "방장만 시작할 수 있습니다."); return; }
          if (players.Count < 4 || players.Any(q => !q.ready)) { Error(p, "NOT_READY", "4명이 모두 준비해야 시작할 수 있습니다."); return; }
          runState = "READY"; PushRunState(); NewRun(); return;
        case Ev.DebugSkip: DebugSkip(((DebugSkipCmd)data).clearOnly); return;
        case Ev.Retry:
          if (playerId != myId) { Error(p, "NOT_HOST", "방장만 다시 도전할 수 있습니다."); return; }
          if (runState == "FAILED") StartStage(stageIdx); else if (runState == "COMPLETED") NewRun();
          return;
        case Ev.Chat:
          var text = (((ChatCmd)data).message ?? "").Trim(); if (text.Length > 80) text = text.Substring(0, 80);
          if (text.Length > 0) Emit(Ev.Chat, new ChatEv { playerId = playerId, nickname = p != null ? p.name : "?", message = text });
          return;
      }
      if (p == null) return;
      switch (type)
      {
        case Ev.RewardOpen:
          {
            var r = reward; if (!p.alive || runState != "REWARD" || r == null) return;
            if (r.kind == "CLASS" && !r.opened) p.wantChest = "class";
            else if (r.kind == "ITEM" && !r.opened) p.wantChest = "loot";
            else return;
            p.tx = p.ty = null; p.targetId = null; return;
          }
        case Ev.LootPickup:
          {
            var r = reward; if (!p.alive || runState != "REWARD" || r == null || r.kind != "ITEM" || r.item == null || r.takenBy != null) return;
            if (r.item.classId != ClassData.Id(p.classId)) { Error(p, "CLASS_MISMATCH", ClassData.Name(r.item.classId) + " 무기라 주울 수 없습니다"); return; }
            p.wantChest = "pick"; p.tx = p.ty = null; p.targetId = null; return;
          }
        case Ev.Equip: Equip(p, ((EquipCmd)data).inventoryId); return;
        case Ev.ComboStart: StartCombo(p); return;
        case Ev.DebugCombo: comboGauge = 100; return;
        case Ev.MoveDir:
          {
            var d = (MoveDirCmd)data; float x = d.x, y = -d.y; // Y-위 → Y-아래
            float len = (float)Math.Sqrt(x * x + y * y);
            if (len > 1e-3f) { p.mdx = x / Math.Max(1, len); p.mdy = y / Math.Max(1, len); p.wantChest = null; p.tx = p.ty = null; }
            else { p.mdx = 0; p.mdy = 0; }
            return;
          }
        case Ev.CastSkill:
          {
            var d = (CastSkillCmd)data;
            var why = TryCast(p, d.slot, PX(d.targetX), PY(d.targetY));
            if (why != null) Emit(Ev.Error, new ErrorEv { code = "SKILL_DENIED", message = why, playerId = p.id, slot = d.slot, seq = d.seq });
            return;
          }
        case Ev.AugmentSelect:
          {
            var d = (AugmentSelectCmd)data;
            if (p.augOpts == null || d.offerId != p.offerId) return;
            int i; if (!int.TryParse(d.optionId, out i) || i < 1 || i > p.augOpts.Count) return;
            PickAugment(p, p.augOpts[i - 1]); return;
          }
        case Ev.DebugAugment: OfferAugment(p); return;
        case Ev.BasicAttack:
          if (!p.alive || runState != "COMBAT") return;
          { var bc = (BasicAttackCmd)data; StartAttack(p, -bc.angle); if (p.combo != null && p.combo.t == 0 && bc.hasTarget) { p.combo.hasAim = true; p.combo.ax = PX(bc.targetX); p.combo.ay = PY(bc.targetY); } } // Y-위 각도 → Y-아래 각도
          return;
      }
    }
    void Error(P p, string code, string msg) { Emit(Ev.Error, new ErrorEv { code = code, message = msg, playerId = p != null ? p.id : null }); }

    // ═════════ 런 / 단계 ═════════
    void NewRun()
    {
      comboGauge = 0; combo = null;
      foreach (var p in players)
      {
        p.classId = null; p.level = 1; p.maxHp = HeroHp; p.hp = HeroHp; p.maxMp = HeroMp; p.mp = HeroMp; p.alive = true;
        p.weapon = null; p.inventory.Clear(); p.skills.Clear(); p.augOpts = null; p.st = new St();
      }
      if (startStage >= ClassStages)
      {
        var order = ClassIds.OrderBy(_ => rng.Next()).ToList();
        for (int i = 0; i < players.Count; i++)
        {
          var p = players[i]; var c = CLASS[order[i]];
          p.classId = order[i]; p.maxHp = p.hp = c.hp; p.maxMp = p.mp = c.mp;
          if (STAGES[startStage].practice)
          {
            p.level = 2; var pool = SkillData.ClassPool(p.classId).OrderBy(_ => rng.Next()).ToList();
            for (int j = 0; j < Slots.Length; j++) p.skills[Slots[j]] = new SlotState { name = pool[j].name };
          }
        }
      }
      StartStage(startStage);
    }

    void StartStage(int idx)
    {
      stageIdx = idx; gen++; reward = null; pendingRecipient = null; pendingClass = null; openT = -1; combo = null;
      attemptId = (3000 + gen).ToString();
      foreach (var p in players)
      {
        Spawn(p); p.dir = "right"; p.moving = false; p.alive = true; p.hp = p.maxHp; p.mp = p.maxMp; p.tx = p.ty = null; p.targetId = null;
        p.combo = null; p.atkCd = 0; p.wantChest = null; p.cast = null; p.st = new St();
      }
      monsters = new List<M>();
      var st = STAGES[idx];
      if (st.mon > 0) monsters.Add(SpawnSpecies(st.mon, 920, 410, true, false, 0, 1));
      if (st.practice) PracticeRespawn();
      SetRunState("COMBAT");
      Emit(Ev.Advance, new StageEv { attemptId = attemptId, stageId = idx + 1, label = st.label });
    }

    void SetRunState(string s)
    {
      if (runState == s) return;
      runState = s; PushRunState();
    }

    // ═════════ 플레이어 ═════════
    void StartAttack(P p, float angle)
    {
      if (p.combo != null || p.atkCd > 0 || (p.cast != null && p.cast.t < p.cast.def.lockT)) return;
      p.dir = DirOf((float)Math.Cos(angle), (float)Math.Sin(angle), p.dir);
      p.combo = new Combo { t = 0, hits = 0, angle = angle, cls = p.classId };
      p.atkCd = p.classId != null ? ClsCd : PunchCd;
      p.wantChest = null; p.tx = p.ty = null;
      Emit(Ev.Attack, new AttackEv { attackerId = p.id, hit = 0, angle = -angle });
    }

    void StepPlayer(P p, float dt)
    {
      p.atkCd = Math.Max(0, p.atkCd - dt); p.moving = false;
      if (!p.alive) return;
      if (p.cast != null) { StepCast(p, dt); if (p.cast != null && p.cast.t < p.cast.def.lockT) return; }
      var cls = p.classId != null ? CLASS[p.classId] : null;
      float speed = cls != null ? cls.speed : HeroSpeed;
      var wpn = W(p); if (wpn != null && wpn.spd > 0) speed *= 1 + wpn.spd / 100f;
      if (p.combo != null)
      {
        var c = p.combo; c.t += dt;
        if (c.cls != null) { if (c.hits == 0 && c.t >= ClsHit) PunchHit(p, 1); if (c.t >= ClsEnd) p.combo = null; }
        else { if (c.hits == 0 && c.t >= PunchHit1) PunchHit(p, 1); if (c.hits == 1 && c.t >= PunchHit2) PunchHit(p, 2); if (c.t >= PunchEnd) p.combo = null; }
        return;
      }
      if (p.mdx != 0 || p.mdy != 0)
      {
        if (pendingRecipient == p.id) return; // 각성 중엔 제자리
        p.x += p.mdx * speed * dt; p.y += p.mdy * speed * dt; ClampArena(ref p.x, ref p.y);
        p.dir = DirOf(p.mdx, p.mdy, p.dir); p.moving = true; return;
      }
      if (p.wantChest != null && reward != null)
      {
        var r = reward; var want = p.wantChest; bool has = false;
        if (r.kind == "CLASS") has = !r.opened;
        else if (want == "loot") has = !r.opened;
        else if (want == "pick") has = r.item != null && r.takenBy == null;
        float reach = r.kind == "CLASS" ? ChestReach : LootReach;
        if (!has) p.wantChest = null;
        else if (Dist(p.x, p.y, r.x, r.y) > reach) MoveToward(p, r.x, r.y + 12, speed * dt);
        else
        {
          p.wantChest = null;
          if (r.kind == "CLASS") OpenChest(p); else if (want == "loot") OpenLoot(p); else PickLoot(p);
        }
        return;
      }
      if (p.targetId != null)
      {
        var m = monsters.FirstOrDefault(q => q.id == p.targetId);
        if (m == null || !m.alive) { p.targetId = null; return; }
        float d = Dist(p, m);
        float reach = cls != null ? (cls.ranged ? cls.reach : cls.reach + m.r + HeroR) : HeroReach + m.r + HeroR;
        if (d > reach) MoveToward(p, m.x, m.y, speed * dt);
        else if (p.atkCd <= 0) { StartAttack(p, (float)Math.Atan2(m.y - p.y, m.x - p.x)); p.targetId = null; }
        return;
      }
      if (p.tx.HasValue && p.ty.HasValue) { if (MoveToward(p, p.tx.Value, p.ty.Value, speed * dt)) p.tx = p.ty = null; }
    }

    // 조준 판정: 근접은 앞쪽 부채꼴 안 모두, 원거리는 조준선에 처음 닿는 1마리
    void PunchHit(P p, int hit)
    {
      var c = p.combo; c.hits = hit;
      var cls = c.cls != null ? CLASS[c.cls] : null;
      float wb = p.weapon != null ? (float)Math.Round(p.weapon.atk * 0.45f) : 0; // DB 무기 공격력 → 평타 보정 (임시 배율)
      float dmg = (cls != null ? cls.dmg + wb : PunchDmg) + (p.level - 1) * 2;
      float ux = (float)Math.Cos(c.angle), uy = (float)Math.Sin(c.angle);
      var alive = monsters.Where(m => m.alive).ToList();
      var hits = new List<M>();
      if (cls != null && cls.ranged)
      {
        M best = null; float bestT = float.MaxValue;
        // 조준선은 내 몸통(발 위 32px)에서 나감 → 몬스터도 발~머리 몸통 전체를 과녁으로 봄
        float ox = p.x, oy = p.y - 32;
        // 1) 마우스로 몬스터 몸을 직접 찍었으면 그 몬스터 (화면 지연·이동 중 사격에도 안정적)
        if (c.hasAim)
        {
          foreach (var m in alive)
          {
            float bodyH = (m.mini ? MonsterData.MiniScale : 1) * 72;
            float cy = Math.Max(m.y - bodyH, Math.Min(m.y, c.ay));
            float dAim = Dist(c.ax, c.ay, m.x, cy), dMe = Dist(ox, oy, m.x, m.y - bodyH / 2);
            if (dAim <= m.r + 26 && dMe <= cls.reach + m.r && dMe < bestT) { best = m; bestT = dMe; }
          }
        }
        // 2) 아니면 조준선에 처음 닿는 몬스터
        if (best == null)
        foreach (var m in alive)
        {
          float bodyH = (m.mini ? MonsterData.MiniScale : 1) * 72;
          float bestOff = float.MaxValue, tAt = 0;
          for (int k = 0; k <= 4; k++)
          {
            float bx = m.x, by = m.y - bodyH * k / 4f;
            float t = (bx - ox) * ux + (by - oy) * uy, off = Math.Abs((bx - ox) * uy - (by - oy) * ux);
            if (t > 0 && off < bestOff) { bestOff = off; tAt = t; }
          }
          if (bestOff <= m.r + 16 && tAt <= cls.reach + m.r && tAt < bestT) { best = m; bestT = tAt; }
        }
        if (best != null) hits.Add(best);
      }
      else
      {
        float b = cls != null ? cls.reach : HeroReach;
        foreach (var m in alive) if (Dist(p, m) <= b + m.r + HeroR + 12 && Math.Abs(AngDiff((float)Math.Atan2(m.y - p.y, m.x - p.x), c.angle)) <= MeleeArc) hits.Add(m);
      }
      Emit(Ev.Attack, new AttackEv { attackerId = p.id, targetId = hits.Count > 0 ? hits[0].id : null, hit = hit, angle = -c.angle });
      foreach (var m in hits) HurtMonster(m, (float)Math.Round(dmg * p.st.mul), p, hit);
    }

    bool MoveToward(P o, float tx, float ty, float step)
    {
      float dx = tx - o.x, dy = ty - o.y, d = (float)Math.Sqrt(dx * dx + dy * dy);
      if (d < 1) return true;
      float s = Math.Min(d, step); o.x += dx / d * s; o.y += dy / d * s; o.dir = DirOf(dx, dy, o.dir); o.moving = true;
      return d <= step;
    }
    bool MoveToward(M o, float tx, float ty, float step)
    {
      float dx = tx - o.x, dy = ty - o.y, d = (float)Math.Sqrt(dx * dx + dy * dy);
      if (d < 1) return true;
      float s = Math.Min(d, step); o.x += dx / d * s; o.y += dy / d * s; o.dir = DirOf(dx, dy, o.dir);
      ClampArena(ref o.x, ref o.y);
      return d <= step;
    }

    void Separate()
    {
      var bodies = new List<object>();
      foreach (var p in players) if (p.alive) bodies.Add(p);
      foreach (var m in monsters) if (m.alive) bodies.Add(m);
      for (int i = 0; i < bodies.Count; i++)
        for (int j = i + 1; j < bodies.Count; j++)
        {
          float ax, ay, ar, bx, by, br; Get(bodies[i], out ax, out ay, out ar); Get(bodies[j], out bx, out by, out br);
          float d = Dist(ax, ay, bx, by), min = ar + br;
          if (d > 0 && d < min)
          {
            float push = (min - d) / 2, ux = (bx - ax) / d, uy = (by - ay) / d;
            Set(bodies[i], ax - ux * push, ay - uy * push); Set(bodies[j], bx + ux * push, by + uy * push);
          }
        }
    }
    static void Get(object o, out float x, out float y, out float r) { var p = o as P; if (p != null) { x = p.x; y = p.y; r = HeroR; return; } var m = (M)o; x = m.x; y = m.y; r = m.r; }
    static void Set(object o, float x, float y) { ClampArena(ref x, ref y); var p = o as P; if (p != null) { p.x = x; p.y = y; return; } var m = (M)o; m.x = x; m.y = y; }

    // ═════════ 승패 · 보상 ═════════
    float practiceWait;
    void CheckEnd()
    {
      var st = STAGES[stageIdx];
      if (monsters.Any(m => m.main && !m.alive)) foreach (var m in monsters) if (m.alive) { m.alive = false; m.hp = 0; m.tele = null; }
      if (st.practice && monsters.All(m => !m.alive)) { practiceWait += TICK; if (practiceWait >= 1.5f) { practiceWait = 0; PracticeRespawn(); } return; } // 사망 연출이 끝난 뒤 다시 소환
      if (monsters.All(m => !m.alive))
      {
        foreach (var p in players)
        {
          if (!p.alive) { p.alive = true; p.hp = (float)Math.Ceiling(p.maxHp * 0.5f); }
          p.combo = null; p.targetId = null; p.tx = p.ty = null;
        }
        rewardT = 0; openT = -1; allOpenT = -1;
        if (st.boss)
        {
          foreach (var p in players) { p.level += 1; p.maxHp = (float)Math.Round(p.maxHp * 1.12f); p.maxMp = (float)Math.Round(p.maxMp * 1.1f); p.hp = p.maxHp; p.mp = p.maxMp; p.alive = true; }
          var lv = new LevelUpEv { level = players[0].level }; foreach (var p in players) lv.playerIds.Add(p.id);
          Emit(Ev.LevelUp, lv);
          foreach (var p in players) OfferAugment(p);
          reward = null;
        }
        else if (stageIdx < ClassStages) reward = players.Any(p => p.classId == null) ? new Reward { kind = "CLASS", rewardId = (4000 + stageIdx + 1).ToString(), x = ChestX, y = ChestY } : null;
        else reward = new Reward { kind = "ITEM", rewardId = (4000 + stageIdx + 1).ToString(), x = ChestX, y = ChestY, rarity = RollRarity() };
        SetRunState("REWARD");
        Emit(Ev.StageCleared, new StageEv { attemptId = attemptId, stageId = stageIdx + 1, label = st.label });
      }
      else if (players.All(p => !p.alive))
      {
        SetRunState("FAILED");
        Emit(Ev.StageFailed, new StageEv { attemptId = attemptId, stageId = stageIdx + 1, label = st.label });
      }
    }

    // 직업 상자: 연 사람과 받는 사람은 다를 수 있다 (G06·G07)
    void OpenChest(P opener)
    {
      var r = reward; if (r == null || r.kind != "CLASS" || r.opened) return;
      var free = players.Where(p => p.classId == null).ToList();
      var taken = new HashSet<string>(players.Where(p => p.classId != null).Select(p => p.classId));
      var left = ClassIds.Where(c => !taken.Contains(c)).ToList();
      if (free.Count == 0 || left.Count == 0) return;
      var who = free[rng.Next(free.Count)]; var cls = left[rng.Next(left.Count)];
      r.opened = true; r.openerId = opener.id; r.recipientId = who.id; r.classId = cls;
      openT = 0; pendingRecipient = who.id; pendingClass = cls;
      who.tx = who.ty = null; who.wantChest = null; who.dir = "right";
      Emit(Ev.RewardClaimed, new RewardClaimedEv { rewardId = r.rewardId, kind = "CLASS", openerId = opener.id, recipientId = who.id, classId = ClassData.Id(cls), version = (++seq).ToString() });
    }

    string RollRarity()
    {
      float total = 0; foreach (var w in ItemData.Weights) total += w.Value;
      float x = Rnd() * total;
      foreach (var w in ItemData.Weights) { if (x < w.Value) return w.Key; x -= w.Value; }
      return "COMMON";
    }

    void OpenLoot(P p)
    {
      var r = reward; if (r == null || r.opened) return;
      var classes = ClassIds.Where(k => players.Any(q => q.classId == k)).ToList();
      int cid = ClassData.Id(classes.Count > 0 ? classes[rng.Next(classes.Count)] : "swordsman");
      var pool = ItemData.All.Where(i => i.classId == cid && i.rarity == r.rarity).ToList();
      var def = pool[rng.Next(pool.Count)];
      r.item = new ItemDto { inventoryId = (5000 + (++itemSeq)).ToString(), itemId = def.id, classId = def.classId, name = def.name, rarity = def.rarity, atk = def.atk };
      r.opened = true; r.openerId = p.id; openT = 0;
      Emit(Ev.RewardOpened, new RewardOpenedEv { rewardId = r.rewardId, openerId = p.id, item = r.item });
    }

    void PickLoot(P p)
    {
      var r = reward; if (r == null || r.item == null || r.takenBy != null || r.item.classId != ClassData.Id(p.classId)) return;
      r.takenBy = p.id; p.inventory.Add(r.item); allOpenT = 0;
      Emit(Ev.RewardClaimed, new RewardClaimedEv { rewardId = r.rewardId, kind = "ITEM", openerId = r.openerId, recipientId = p.id, itemId = r.item.itemId, item = r.item, version = (++seq).ToString() });
      if (p.bot && (p.weapon == null || r.item.atk > p.weapon.atk)) Equip(p, r.item.inventoryId);
    }

    void Equip(P p, string inventoryId)
    {
      int i = p.inventory.FindIndex(q => q.inventoryId == inventoryId); if (i < 0) return;
      var item = p.inventory[i]; if (item.classId != ClassData.Id(p.classId)) return;
      p.inventory.RemoveAt(i); if (p.weapon != null) p.inventory.Add(p.weapon); p.weapon = item;
      // 최대 체력 = (직업 체력 + 무기 체력) × 1.12^(레벨-1)  (서버 loot:equip 과 같은 식)
      var def = ItemData.Get(item.itemId); ClassStat cs;
      if (p.classId != null && CLASS.TryGetValue(p.classId, out cs))
      { p.maxHp = (float)Math.Round((cs.hp + (def != null ? def.hp : 0)) * Math.Pow(1.12, p.level - 1)); p.hp = Math.Min(p.hp, p.maxHp); }
      Emit(Ev.Equipped, new EquippedEv { playerId = p.id, item = item });
    }

    void StepReward(float dt)
    {
      rewardT += dt; var r = reward;
      if (r == null)
      {
        foreach (var p in players) if (p.bot && p.augOpts != null && rewardT > p.augAt) PickAugment(p, p.augOpts[rng.Next(p.augOpts.Count)]);
        bool waiting = players.Any(p => p.augOpts != null);
        if (!waiting && rewardT > (STAGES[stageIdx].boss ? 4.5f : 2f)) NextStage();
        return;
      }
      if (r.kind == "ITEM")
      {
        if (!r.opened)
        {
          if (rewardT > LootBotWait && !players.Any(p => p.wantChest != null))
          {
            var bot = players.Where(p => p.bot && p.alive).OrderBy(p => Dist(p.x, p.y, r.x, r.y)).FirstOrDefault();
            if (bot != null) bot.wantChest = "loot";
          }
          return;
        }
        openT += dt;
        if (r.takenBy == null)
        {
          var owner = players.FirstOrDefault(p => ClassData.Id(p.classId) == r.item.classId);
          if (owner == null) NextStage();
          else if (owner.bot && owner.wantChest == null && openT > LootBotPick) owner.wantChest = "pick";
          return;
        }
        allOpenT += dt; if (allOpenT >= LootAfterPick) NextStage();
        return;
      }
      if (!r.opened)
      {
        if (rewardT > ChestBotWait && !players.Any(p => p.wantChest != null))
        {
          var bot = players.Where(p => p.bot && p.alive).OrderBy(p => Dist(p.x, p.y, r.x, r.y)).FirstOrDefault();
          if (bot != null) bot.wantChest = "class";
        }
        return;
      }
      openT += dt;
      if (pendingRecipient != null && openT >= AwakenSwapAt)
      {
        // 연출 중 캐릭터가 사라진 순간에 실제 직업 적용 (Lv.1 유지)
        var p = players.First(q => q.id == pendingRecipient); var c = CLASS[pendingClass];
        p.classId = pendingClass; p.level = 1; p.maxHp = p.hp = c.hp; p.maxMp = p.mp = c.mp;
        pendingRecipient = null; pendingClass = null;
      }
      if (openT >= AwakenTotal + 0.6f) NextStage();
    }

    void NextStage()
    {
      if (stageIdx + 1 < STAGES.Count) StartStage(stageIdx + 1);
      else { reward = null; SetRunState("COMPLETED"); }
    }

    void DebugSkip(bool clearOnly)
    {
      if (runState == "COMPLETED" || runState == "LOBBY") return;
      if (runState == "FAILED") { NextStage(); return; }
      if (runState == "COMBAT")
      {
        foreach (var m in monsters) { m.hp = 0; m.alive = false; m.phase = "idle"; m.tele = null; }
        CheckEnd();
        if (clearOnly || STAGES[stageIdx].boss) return;
      }
      if (runState != "REWARD") return;
      foreach (var p in players) if (p.augOpts != null) PickAugment(p, p.augOpts[rng.Next(p.augOpts.Count)]);
      var r = reward;
      if (r != null && r.kind == "CLASS")
      {
        if (!r.opened) OpenChest(players[0]);
        if (pendingRecipient != null) { var p = players.First(q => q.id == pendingRecipient); var c = CLASS[pendingClass]; p.classId = pendingClass; p.level = 1; p.maxHp = p.hp = c.hp; p.maxMp = p.mp = c.mp; pendingRecipient = null; pendingClass = null; }
      }
      else if (r != null && r.kind == "ITEM")
      {
        if (!r.opened) OpenLoot(players[0]);
        var owner = r.item != null ? players.FirstOrDefault(q => ClassData.Id(q.classId) == r.item.classId) : null;
        if (owner != null && r.takenBy == null) { var it = r.item; PickLoot(owner); if (owner.weapon == null || it.atk > owner.weapon.atk) Equip(owner, it.inventoryId); }
      }
      NextStage();
    }

    // ═════════ 스킬 (G10) ═════════
    bool Invulnerable(P p) { var c = p.cast; return c != null && c.def.invuln != null && c.t >= c.def.invuln[0] && c.t <= c.def.invuln[1]; }

    string TryCast(P p, string slot, float x, float y)
    {
      SlotState sl; p.skills.TryGetValue(slot, out sl);
      if (sl == null) return slot == "R" ? "궁극기 칸 (다음 증강에서)" : "빈 칸 (보스를 잡고 증강으로 획득)";
      if (runState != "COMBAT") return "전투 중에만 사용";
      if (!p.alive) return "쓰러짐";
      if (p.cast != null && p.cast.t < p.cast.def.lockT) return "다른 스킬 시전 중";
      if (sl.cd > 0) return "쿨타임 " + sl.cd.ToString("0.0") + "초";
      var d = SkillData.ByName[sl.name];
      if (p.mp < d.mp) return "마나 부족 (" + d.mp + " 필요)";
      if (float.IsNaN(x) || float.IsNaN(y)) return "조준 오류";
      // 조준: 좌/우 + 기울기(근접 ±0.35rad, 원거리는 제한 없음 → 마우스 방향), 조준점은 라이브러리 구도대로 172px 앞
      float sx = x >= p.x ? 1 : -1;
      if (Math.Abs(x - p.x) < 1 && Math.Abs(y - p.y) < 1) sx = p.dir == "left" ? -1 : 1;
      float tilt = (float)Math.Atan2(y - p.y, Math.Max(1, Math.Abs(x - p.x)));
      if (!FreeAim(p.classId)) tilt = Math.Max(-SkillAimTilt, Math.Min(SkillAimTilt, tilt));
      float ang = (float)Math.Atan2(Math.Sin(tilt), sx * Math.Cos(tilt));
      float ax = p.x + (float)Math.Cos(ang) * SkillAimDist, ay = p.y + (float)Math.Sin(ang) * SkillAimDist;
      p.mp -= d.mp; sl.cd = Cdr(p, d.cd); p.combo = null; p.targetId = null; p.tx = p.ty = null; p.wantChest = null;
      p.dir = sx > 0 ? "right" : "left";
      p.cast = new Cast { def = d, slot = slot, t = 0, ax = ax, ay = ay, ang = ang };
      float bt; float bm = SkillData.SelfBuffMul(d.name, out bt);
      if (bm > 0) { p.st.mul = bm; p.st.mulT = bt; }
      Emit(Ev.SkillCast, new SkillCastEv { playerId = p.id, slot = slot, skillId = d.id, isEvolved = d.evo, x = TX(p.x), y = TY(p.y), flip = sx < 0, aim = -tilt });
      return null;
    }

    void StepCast(P p, float dt)
    {
      var c = p.cast; c.t += dt; var d = c.def;
      if (d.leap > 0)
      {
        var wins = d.leaps ?? new float[][] { new float[] { 0.1f, 0.55f } };
        float per = d.leap / wins.Length;
        foreach (var w in wins)
          if (c.t > w[0] && c.t <= w[1]) { p.x -= (float)Math.Cos(c.ang) * (per / (w[1] - w[0])) * dt; p.y -= (float)Math.Sin(c.ang) * (per / (w[1] - w[0])) * dt; ClampArena(ref p.x, ref p.y); }
      }
      var h0 = d.HitAt(0);
      bool repeat = d.hits.Length > 0 && (h0.kind == "cone" || h0.kind == "line" || h0.kind == "fan" || h0.kind == "chain" || h0.kind == "nearest" || h0.kind == "shatter" || h0.kind == "marked" || (h0.kind == "circle" && h0.dmg > 0));
      float[] times = repeat ? d.hits : new float[] { d.applyAt };
      while (c.done < times.Length && c.t >= times[c.done]) { ApplyHit(p, c, c.done); c.done++; }
      if (c.t >= Math.Max(d.lockT, times[times.Length - 1] + 0.01f)) p.cast = null;
    }

    M NearestEnemy(float x, float y, float r, List<string> skip = null)
    {
      return monsters.Where(m => m.alive && (skip == null || !skip.Contains(m.id)) && Dist(m.x, m.y, x, y) <= r + m.r).OrderBy(m => Dist(m.x, m.y, x, y)).FirstOrDefault();
    }
    List<M> LineTargets(float px, float py, float ang, float len, float width)
    {
      float ux = (float)Math.Cos(ang), uy = (float)Math.Sin(ang);
      return monsters.Where(m => m.alive).Select(m => new { m, along = (m.x - px) * ux + (m.y - py) * uy, off = Math.Abs((m.x - px) * uy - (m.y - py) * ux) })
        .Where(o => o.along > -10 && o.along <= len + o.m.r && o.off <= width / 2 + o.m.r).OrderBy(o => o.along).Select(o => o.m).ToList();
    }

    void DmgTo(P p, M m, float dmg, SkillHit h)
    {
      float amount = (float)Math.Round(dmg * p.st.mul + (p.level - 1) * 2);
      if (h != null && h.detonate && m.dots.Count > 0) { amount += (float)Math.Round(m.dots.Sum(x => x.dps * x.t) * 1.5f); m.dots.Clear(); }
      HurtMonster(m, amount, p, 1);
      if (h == null) return;
      if (h.stun > 0) { m.stunT = Math.Max(m.stunT, h.stun); if (m.alive && m.phase == "windup") { m.tele = null; m.phase = "recover"; m.timer = 0.2f; } }
      if (h.dot > 0) m.dots.Add(new Dot { dps = h.dot, t = 4.5f, src = p.id });
      if (h.lifesteal > 0) HealPlayer(p, (float)Math.Round(amount * h.lifesteal), p.id);
    }

    void ApplyHit(P p, Cast c, int idx)
    {
      var h = c.def.HitAt(idx);
      var allies = players.Where(z => z.alive).ToList();
      switch (h.kind)
      {
        case "circle":
          {
            float cx = h.at == "aim" ? c.ax : p.x, cy = h.at == "aim" ? c.ay : p.y;
            if (h.along != 0) { cx += (float)Math.Cos(c.ang) * h.along; cy += (float)Math.Sin(c.ang) * h.along; }
            if (h.pull > 0)
              foreach (var m in monsters.Where(q => q.alive && !q.main && Dist(q.x, q.y, cx, cy) <= h.r + h.pull + q.r).ToList())
              { float d = Math.Max(1, Dist(m.x, m.y, cx, cy)); float k = Math.Max(0, Math.Min(h.pull, d - 10)) / d; m.x -= (m.x - cx) * k; m.y -= (m.y - cy) * k; }
            if (h.dmg > 0) foreach (var m in monsters.Where(q => q.alive && Dist(q.x, q.y, cx, cy) <= h.r + q.r).ToList()) DmgTo(p, m, h.dmg, h);
            if (h.heal > 0) foreach (var q in allies.Where(z => Dist(z.x, z.y, cx, cy) <= h.r + HeroR)) HealPlayer(q, h.heal, p.id);
            break;
          }
        case "cone":
          foreach (var m in monsters.Where(q => q.alive && Dist(p, q) <= h.r + q.r && Math.Abs(AngDiff((float)Math.Atan2(q.y - p.y, q.x - p.x), c.ang)) <= h.half).ToList()) DmgTo(p, m, h.dmg, h);
          break;
        case "line":
          {
            float ang = c.ang + h.angOff;
            var ts = LineTargets(p.x, p.y, ang, h.len, h.width);
            var hit = h.pierce ? ts : ts.Take(1).ToList();
            foreach (var m in hit)
            {
              DmgTo(p, m, h.dmg, h);
              if (h.push > 0 && !m.main) { m.x += (float)Math.Cos(ang) * h.push; m.y += (float)Math.Sin(ang) * h.push; ClampArena(ref m.x, ref m.y); }
            }
            if (h.mark && hit.Count > 0) c.chain = new List<string> { hit[0].id };
            if (h.cloudR > 0 && hit.Count > 0) foreach (var m in monsters.Where(q => q.alive && Dist(q.x, q.y, hit[0].x, hit[0].y) <= h.cloudR + q.r)) m.dots.Add(new Dot { dps = h.cloudDot, t = 5, src = p.id });
            break;
          }
        case "shatter":
          foreach (var m in monsters.Where(q => q.alive && q.stunT > 0 && Dist(p, q) <= h.r).ToList()) DmgTo(p, m, h.dmg, null);
          break;
        case "marked":
          {
            var t = c.chain.Count > 0 ? monsters.FirstOrDefault(z => z.id == c.chain[0]) : null;
            if (t != null) foreach (var m in monsters.Where(q => q.alive && Dist(q.x, q.y, t.x, t.y) <= h.r + q.r).ToList()) DmgTo(p, m, h.dmg, null);
            break;
          }
        case "shieldAll":
          foreach (var q in allies.Where(z => Dist(p.x, p.y, z.x, z.y) <= h.r)) { q.st.shield = h.absorb; q.st.shieldT = h.t; Emit(Ev.Heal, new HealEv { targetId = q.id, sourceId = p.id, amount = (int)h.absorb, kind = "shield" }); }
          break;
        case "fan":
          for (int k = 0; k < (int)h.count; k++)
          {
            var m = LineTargets(p.x, p.y, c.ang + (k - (h.count - 1) / 2f) * h.spread, h.len, h.width).FirstOrDefault();
            if (m != null) { DmgTo(p, m, h.dmg, null); if (c.def.name == "빙하 감옥") m.stunT = Math.Max(m.stunT, 1.3f); }
          }
          break;
        case "chain":
          {
            var last = c.chain.Count > 0 ? monsters.FirstOrDefault(z => z.id == c.chain[c.chain.Count - 1]) : null;
            M m = idx == 0 || last == null ? NearestEnemy(c.ax, c.ay, h.r) : (NearestEnemy(last.x, last.y, h.jump, c.chain) ?? (last.alive ? last : null));
            if (m != null) { c.chain.Add(m.id); DmgTo(p, m, h.dmg, null); }
            break;
          }
        case "nearest":
          {
            var m = NearestEnemy(c.ax, c.ay, h.r) ?? NearestEnemy(p.x, p.y, h.r);
            if (m != null) DmgTo(p, m, h.dmg, null);
            break;
          }
        case "shield":
          {
            var q = allies.OrderBy(z => Dist(z.x, z.y, c.ax, c.ay)).FirstOrDefault();
            if (q != null) { q.st.shield = h.absorb; q.st.shieldT = h.t; Emit(Ev.Heal, new HealEv { targetId = q.id, sourceId = p.id, amount = (int)h.absorb, kind = "shield" }); }
            break;
          }
        case "party":
          foreach (var q in allies.Where(z => Dist(p.x, p.y, z.x, z.y) <= h.r))
          {
            float before = q.mp; q.mp = Math.Min(q.maxMp, q.mp + h.mp);
            q.st.mul = Math.Max(q.st.mulT > 0 ? q.st.mul : 1, h.dmgMul); q.st.mulT = h.t;
            if (q.mp > before) Emit(Ev.Heal, new HealEv { targetId = q.id, sourceId = p.id, amount = (int)Math.Round(q.mp - before), kind = "mp" });
          }
          break;
        case "self":
          if (h.dr > 0) { p.st.dr = h.dr; p.st.drT = h.t; }
          if (h.dmgMul > 0) { p.st.mul = h.dmgMul; p.st.mulT = h.t; }
          if (h.reflect > 0) { p.st.reflect = h.reflect; p.st.reflectT = h.t; }
          break;
        case "taunt":
          foreach (var m in monsters.Where(q => q.alive && Dist(p, q) <= h.r))
          {
            m.tauntBy = p.id; m.tauntT = h.t;
            if (h.pull > 0 && !m.main) { float d = Math.Max(1, Dist(p, m)); float k = Math.Min(h.pull, d - 50) / d; if (k > 0) { m.x -= (m.x - p.x) * k; m.y -= (m.y - p.y) * k; } }
          }
          p.st.dr = h.dr; p.st.drT = h.t;
          break;
        case "link":
          {
            var qs = h.all > 0 ? allies.Where(z => z.id != p.id && Dist(p.x, p.y, z.x, z.y) <= h.all).ToList()
                               : allies.Where(z => z.id != p.id).OrderBy(z => Dist(z.x, z.y, c.ax, c.ay)).Take(1).ToList();
            foreach (var q in qs) { q.st.linkTo = p.id; q.st.linkShare = h.share; q.st.linkT = h.t; }
            break;
          }
      }
    }

    // ═════════ 합동 필살기 ═════════
    bool ComboParty() { return players.Count == 4 && players.Where(q => q.classId != null).Select(q => q.classId).Distinct().Count() == 4; }

    void StartCombo(P p)
    {
      if (p == null) return;
      if (runState != "COMBAT" || !p.alive || combo != null || !ComboParty()) { Error(p, "INVALID_STATE", "네 직업을 모두 얻고 탱커가 살아 있는 전투 중에 발동할 수 있습니다."); return; }
      var tank = players.FirstOrDefault(q => q.classId == "tank" && q.alive);
      if (tank == null) { Error(p, "INVALID_STATE", "네 직업을 모두 얻고 탱커가 살아 있는 전투 중에 발동할 수 있습니다."); return; }
      if (comboGauge < 100) { Error(p, "GAUGE", "합동 게이지가 부족합니다."); return; }
      comboGauge = 0;
      combo = new ComboRun { id = "c" + (++comboSeq), ownerId = tank.id, player = p, cx = tank.x, cy = tank.y };
      foreach (var q in players) if (q.alive) q.comboProt = ComboProtect;
      Emit(Ev.ComboStarted, new ComboEv { comboId = combo.id, ownerId = tank.id, durationMs = (int)(ComboEnd * 1000) });
    }

    void StepCombo(float dt)
    {
      if (combo == null) return;
      combo.t += dt;
      if (combo.t >= ComboEnd) { combo = null; return; }
      if (combo.phase == "guard" && combo.t >= ComboBeam)
      {
        var target = monsters.FirstOrDefault(m => m.alive);
        if (target != null) { combo.phase = "fire"; combo.tx = target.x; combo.ty = target.y; combo.hasTarget = true; }
      }
      if (combo.phase == "fire" && !combo.hit && combo.t >= ComboHit)
      {
        combo.hit = true;
        bool bossStage = STAGES[stageIdx].boss;
        foreach (var m in monsters.Where(q => q.alive).ToList())
          HurtMonster(m, m.main && bossStage ? m.maxHp * 0.18f : 400, combo.player, 1, true);
        Emit(Ev.ComboResolved, new ComboEv { comboId = combo.id, ownerId = combo.ownerId, success = true });
      }
    }

    // 무적 → 수호 연결 → 반사 → 피해 감소 → 보호막
    void HurtPlayer(P p, float dmg, string src)
    {
      if (!p.alive || Invulnerable(p) || p.comboProt > 0) return;
      if (p.st.linkT > 0 && p.st.linkTo != null)
      {
        var tank = players.FirstOrDefault(q => q.id == p.st.linkTo && q.alive);
        if (tank != null && tank != p) { float share = (float)Math.Round(dmg * p.st.linkShare); dmg -= share; HurtPlayer(tank, share, src); }
      }
      if (p.st.reflectT > 0 && p.st.reflect > 0) { var m = monsters.FirstOrDefault(q => q.id == src && q.alive); if (m != null) HurtMonster(m, (float)Math.Round(dmg * p.st.reflect), p, 1); }
      if (p.st.drT > 0) dmg = (float)Math.Round(dmg * (1 - p.st.dr));
      if (p.st.shieldT > 0 && p.st.shield > 0) { float a = Math.Min(p.st.shield, dmg); p.st.shield -= a; dmg -= a; }
      if (dmg <= 0) return;
      p.hp = Math.Max(0, p.hp - dmg);
      Emit(Ev.Damage, new DamageEv { targetId = p.id, sourceId = src, amount = (int)dmg, hpAfter = (int)Math.Ceiling(p.hp), hit = 1 });
      if (p.hp <= 0) { p.alive = false; p.combo = null; p.cast = null; p.tx = p.ty = null; }
    }

    void HealPlayer(P p, float amount, string src)
    {
      if (!p.alive || amount <= 0) return;
      float before = p.hp; p.hp = Math.Min(p.maxHp, p.hp + amount);
      if (Math.Round(p.hp - before) >= 1) Emit(Ev.Heal, new HealEv { targetId = p.id, sourceId = src, amount = (int)Math.Round(p.hp - before), kind = "hp" });
    }

    void HurtMonster(M m, float dmg, P p, int hit, bool comboHit = false)
    {
      if (!m.alive || dmg <= 0) return;
      var def = m.species > 0 ? MonsterData.Monsters[m.species - 1] : null;
      var w = p != null ? W(p) : null;
      bool crit = w != null && w.crit > 0 && Rnd() < w.crit / 100f;
      if (crit) dmg = (float)Math.Round(dmg * 1.8f);
      if (def != null && def.dr > 0 && !m.mini) dmg = Math.Max(1, (float)Math.Round(dmg * (1 - def.dr)));
      dmg = Math.Min(dmg, (float)Math.Ceiling(m.hp));
      m.hp = Math.Max(0, m.hp - dmg);
      if (p != null && !comboHit && dmg > 0 && ComboParty()) comboGauge = Math.Min(100, comboGauge + dmg * 0.045f);
      Emit(Ev.Damage, new DamageEv { targetId = m.id, sourceId = p != null ? p.id : null, amount = (int)dmg, hpAfter = (int)Math.Ceiling(m.hp), hit = hit, crit = crit });
      if (w != null && w.vamp > 0 && p.alive) HealPlayer(p, dmg * w.vamp / 100f, p.id);
      if (m.hp <= 0) { m.alive = false; m.tele = null; m.dots.Clear(); }
    }

    void TickPlayer(P p, float dt)
    {
      var st = p.st;
      st.drT = Math.Max(0, st.drT - dt); st.mulT = Math.Max(0, st.mulT - dt); if (st.mulT <= 0) st.mul = 1;
      st.shieldT = Math.Max(0, st.shieldT - dt); if (st.shieldT <= 0) st.shield = 0;
      st.linkT = Math.Max(0, st.linkT - dt); st.reflectT = Math.Max(0, st.reflectT - dt);
      p.comboProt = Math.Max(0, p.comboProt - dt);
      foreach (var sl in p.skills.Values) sl.cd = Math.Max(0, sl.cd - dt);
      if (p.alive) p.mp = Math.Min(p.maxMp, p.mp + (p.classId == "mage" ? 5 : 3) * dt);
      if (runState != "COMBAT") p.cast = null;
    }

    void TickMonster(M m, float dt)
    {
      if (!m.alive) return;
      m.stunT = Math.Max(0, m.stunT - dt); m.tauntT = Math.Max(0, m.tauntT - dt);
      foreach (var d in m.dots.ToList())
      {
        float before = (float)Math.Floor(d.t * 2); d.t -= dt;
        if (Math.Floor(d.t * 2) < before && d.t > 0) { var src = players.FirstOrDefault(q => q.id == d.src); if (src != null) HurtMonster(m, Math.Max(1, (float)Math.Round(d.dps / 2)), src, 1); }
      }
      m.dots.RemoveAll(d => d.t <= 0);
    }

    P TargetFor(M m)
    {
      if (m.tauntT > 0) { var t = players.FirstOrDefault(p => p.id == m.tauntBy && p.alive); if (t != null) return t; }
      if (m.lockId != null && m.lockT > 0) { var keep = players.FirstOrDefault(p => p.id == m.lockId && p.alive); if (keep != null) return keep; }
      var pick = players.Where(p => p.alive).OrderBy(p => Dist(p, m)).FirstOrDefault();
      m.lockD = -1;
      m.lockId = pick?.id; m.lockT = 3f;
      return pick;
    }

    // ═════════ 증강 (G09·G10) ═════════
    void OfferAugment(P p)
    {
      if (p.classId == null) return;
      var owned = p.skills.Values.Select(s => s.name).ToList();
      var fresh = Slots.Any(k => !p.skills.ContainsKey(k)) ? SkillData.ClassPool(p.classId).Where(d => !owned.Contains(d.name)).ToList() : new List<SkillDef>();
      var evos = owned.Select(n => SkillData.EvolutionOf(n)).Where(d => d != null).ToList();
      var pool = fresh.Concat(evos).OrderBy(_ => rng.Next()).ToList();
      if (pool.Count == 0) return;
      var pick = pool.Take(3).ToList();
      if (evos.Count > 0 && !pick.Any(d => d.evo)) pick[pick.Count - 1] = evos[rng.Next(evos.Count)];
      p.augOpts = pick.Select(d => d.name).ToList();
      p.offerId = (6000 + (++seq)).ToString();
      p.augAt = rewardT + 1.5f + Rnd() * 1.5f;
      Emit(Ev.AugmentReady, new AugmentReadyEv { playerId = p.id, offer = OfferDto(p) });
    }
    AugmentOfferDto OfferDto(P p)
    {
      var o = new AugmentOfferDto { offerId = p.offerId };
      for (int i = 0; i < p.augOpts.Count; i++)
      {
        var d = SkillData.ByName[p.augOpts[i]];
        string slot = d.evo ? Slots.FirstOrDefault(k => p.skills.ContainsKey(k) && p.skills[k].name == d.baseName) : Slots.FirstOrDefault(k => !p.skills.ContainsKey(k));
        o.options.Add(new AugmentOptionDto { optionId = (i + 1).ToString(), skillId = d.id, isEvolved = d.evo, name = d.name, slot = slot });
      }
      return o;
    }
    void PickAugment(P p, string name)
    {
      if (p.augOpts == null || !p.augOpts.Contains(name)) return;
      var d = SkillData.ByName[name];
      string slot = d.evo ? Slots.FirstOrDefault(k => p.skills.ContainsKey(k) && p.skills[k].name == d.baseName) : Slots.FirstOrDefault(k => !p.skills.ContainsKey(k));
      if (slot == null) return;
      p.skills[slot] = new SlotState { name = name }; p.augOpts = null;
      Emit(Ev.SkillChanged, new SkillChangedEv { playerId = p.id, slot = slot, skillId = d.id, isEvolved = d.evo });
    }

    void PracticeRespawn()
    {
      gen++;
      var pool = new[] { 1, 2, 3, 4, 5, 8, 9 }.OrderBy(_ => rng.Next()).Take(4).ToList();
      monsters = new List<M>();
      for (int i = 0; i < pool.Count; i++) monsters.Add(SpawnSpecies(pool[i], 820 + (i % 2) * 160, 280 + (i / 2) * 180, false, false, 400, 0.4f));
    }

    // ═════════ 1단계 몬스터 (MONSTER LAB V11) ═════════
    M SpawnSpecies(int n, float x, float y, bool main, bool mini, float hpOverride, float dmgMul)
    {
      var def = MonsterData.Monsters[n - 1];
      float hp = fast ? (main ? 20 : 5) : hpOverride > 0 ? hpOverride : mini ? MonsterData.MiniHp : def.hp;
      ClampArena(ref x, ref y);
      var m = new M
      {
        id = "g" + gen + (mini ? "a" : "m") + (++itemSeq), name = mini ? def.name + " (부하)" : def.name, x = x, y = y, hp = hp, maxHp = hp,
        atkCd = 1.2f + Rnd() * 0.6f, r = mini ? (float)Math.Round(def.r * MonsterData.MiniScale) : def.r,
        dmg = mini ? MonsterData.MiniDmg : (float)Math.Round(def.basicDmg * dmgMul), species = n, mini = mini, main = main,
      };
      m.skillCds = new float[def.skills.Length];
      for (int i = 0; i < def.skills.Length; i++) m.skillCds[i] = 3 + i * 2.5f + Rnd() * 2;
      return m;
    }

    void CancelAct(M m) { m.act = null; m.tele = null; m.phase = "recover"; m.timer = 0.3f; }

    // 기술 종류별 고정 목표 거리 (굽기와 같음)
    static float CanonDist(string kind) { float v; return MonsterData.Canon.TryGetValue(kind, out v) ? v : 48; }
    static readonly float[][] VEC = { new float[] { 0, 1 }, new float[] { 0, -1 }, new float[] { -1, 0 }, new float[] { 1, 0 } };

    // 대상이 그 기술의 목표 지점에 오도록 서야 할 자리
    // 사제 기본 공격(ritual)은 마력탄처럼 원거리 (굽기와 같음)
    // 공격 자리 허용 오차: 원거리는 넉넉히(거리의 30%), 근접은 22px
    static float SpotTol(string kind, bool basic, float sc) => Math.Max(22, CanonDist(DistKind(kind, basic)) * sc * 0.3f);
    static string DistKind(string kind, bool basic) => basic && kind == "ritual" ? "magic" : kind;
    static bool SelfCentered(string kind, bool basic) => !basic && (kind == "wave" || kind == "ritual");

    void AttackSpot(M m, P t, string kind, bool basic, float sc, out float sx, out float sy, out int d)
    {
      float dx = t.x - m.x, dy = t.y - m.y;
      d = Math.Abs(dx) >= Math.Abs(dy) * 1.47f ? (dx > 0 ? 3 : 2) : (dy > 0 ? 0 : 1);
      if (m.lockD >= 0) d = m.lockD;
      float D = CanonDist(DistKind(kind, basic)) * sc;
      if (SelfCentered(kind, basic)) { sx = m.x; sy = m.y; return; }
      sx = t.x - VEC[d][0] * D; sy = t.y - VEC[d][1] * D * 0.68f;
      // 벽 밖이면 반대편에서 공격
      if (sx < ArenaX0 || sx > ArenaX1 || sy < ArenaY0 || sy > ArenaY1)
      {
        d = d == 0 ? 1 : d == 1 ? 0 : d == 2 ? 3 : 2;
        sx = t.x - VEC[d][0] * D; sy = t.y - VEC[d][1] * D * 0.68f;
        if (sx < ArenaX0 || sx > ArenaX1 || sy < ArenaY0 || sy > ArenaY1)
        {
          // 모서리: 가로/세로 축을 바꿔 본다
          d = d >= 2 ? (t.y > (ArenaY0 + ArenaY1) / 2 ? 0 : 1) : (t.x > (ArenaX0 + ArenaX1) / 2 ? 3 : 2);
          sx = t.x - VEC[d][0] * D; sy = t.y - VEC[d][1] * D * 0.68f;
        }
        sx = Math.Max(ArenaX0, Math.Min(ArenaX1, sx)); sy = Math.Max(ArenaY0, Math.Min(ArenaY1, sy));
      }
      m.lockD = d;
    }

    void StepSpecies(M m, float dt)
    {
      if (!m.alive) return;
      var def = MonsterData.Monsters[m.species - 1];
      m.atkCd = Math.Max(0, m.atkCd - dt); m.lockT -= dt;
      for (int i = 0; i < m.skillCds.Length; i++) m.skillCds[i] = Math.Max(0, m.skillCds[i] - dt);
      var a = m.act;
      if (a != null)
      {
        a.t += dt; float pr = a.t / a.dur;
        if (m.tele != null) { var next = a.done < a.hits.Count ? a.hits[a.done] : null; m.tele.progress = next != null ? Math.Min(1, pr / Math.Max(0.05f, next.p)) : 1; }
        while (a.done < a.hits.Count && pr >= a.hits[a.done].p)
        {
          var h = a.hits[a.done]; if (h.kind != "ring") MonHitApply(m, a, h); a.done++;
          m.tele = TeleFor(m, a, a.hits.Skip(a.done).ToList());
          if (!m.alive) return;
        }
        foreach (var h in a.hits)
          if (h.kind == "ring")
          {
            float u = (pr - MonsterData.RingStart - MonsterData.RingStep * h.ring) / MonsterData.RingLen;
            if (u <= 0 || u >= 1) continue;
            float rr = MonsterData.RingR0 + MonsterData.RingR1 * u;
            foreach (var pl in players)
            {
              string key = h.ring + ":" + pl.id;
              if (!pl.alive || a.ringHit.Contains(key)) continue;
              float e = (float)Math.Sqrt((pl.x - m.x) * (pl.x - m.x) + ((pl.y - m.y) / MonsterData.RingSy) * ((pl.y - m.y) / MonsterData.RingSy));
              if (Math.Abs(e - rr) <= MonsterData.RingBand + HeroR * 0.5f) { a.ringHit.Add(key); HurtPlayer(pl, h.dmg, m.id); }
            }
          }
        if (a.t >= a.dur) { m.act = null; m.tele = null; m.phase = "recover"; m.timer = 0.3f; }
        return;
      }
      if (m.phase == "recover") { m.timer -= dt; if (m.timer > 0) return; m.phase = "chase"; }
      var target = TargetFor(m);
      if (target == null) { m.phase = "idle"; return; }
      float sc = m.mini ? MonsterData.MiniScale : 1;
      float speed = m.mini ? MonsterData.MiniSpeed : def.speed;
      bool practice = STAGES[stageIdx].practice;
      // 기술: 쿨타임이 끝났고 그 기술의 자리에 서 있으면
      if (!m.mini && !(practice && (def.n == 6 || def.n == 7)))
      {
        for (int i = 0; i < def.skills.Length; i++)
        {
          var sk = def.skills[i]; if (m.skillCds[i] > 0) continue;
          if (sk.hpBelow > 0 && m.hp > m.maxHp * sk.hpBelow) continue;
          bool summon = sk.hits.Any(h => h.kind == "summon");
          if (summon && monsters.Count(q => q.alive && q.mini) >= 3) continue;
          string kind = MonsterData.Skills[sk.sk].kind;
          float sx, sy; int d; AttackSpot(m, target, kind, false, sc, out sx, out sy, out d);
          bool self = SelfCentered(kind, false);
          float near = self ? Dist(target, m) : Dist(m.x, m.y, sx, sy);
          if (self ? near > Math.Max(160, sk.range) && !summon : near > 26) continue; // 기술은 여러 판정이 정해진 거리에 그려져 있어서 자리를 정확히 잡았을 때만 씀
          m.skillCds[i] = sk.cd * (def.n == 10 && m.hp < m.maxHp / 2 ? 0.7f : 1);
          StartAct(m, d, sk.sk, false, sk.hits.ToList());
          return;
        }
      }
      // 기본 공격: 대표 기술 연출, 목표 지점은 굽기와 같은 고정 거리
      int bsk = MonsterData.FirstSkillOf(def.n);
      string bkind = MonsterData.Skills[bsk].kind;
      float bx, by; int bd; AttackSpot(m, target, bkind, true, sc, out bx, out by, out bd);
      float toSpot = Dist(m.x, m.y, bx, by);
      // 원거리는 자리에 못 맞춰도 오래 기다렸고 사정권이면 지금 자리에서 쏨 (계속 움직이는 대상 대응)
      bool far = CanonDist(DistKind(bkind, true)) >= 120;
      if (m.atkCd <= 0) m.waitT += dt;
      float fd = Dist(target, m), fD = CanonDist(DistKind(bkind, true)) * sc;
      bool force = far && m.waitT > 1.6f && fd >= fD * 0.65f && fd <= fD + 120; // 너무 가까우면 안 쏘고 물러나서 자리 잡음 (구운 이펙트는 정해진 거리에 떨어짐)
      if (force) { float fdx = target.x - m.x, fdy = target.y - m.y; bd = Math.Abs(fdx) >= Math.Abs(fdy) * 1.47f ? (fdx > 0 ? 3 : 2) : (fdy > 0 ? 0 : 1); }
      // 가까이 붙은 대상: 이펙트를 거리에 맞게 줄여(최소 0.4배) 착탄 지점을 대상에 맞춤. 아주 가까우면 판정만 대상 위치
      if (far && !force && m.atkCd <= 0 && m.waitT > 0.8f && fd < fD * 0.65f)
      {
        float cdx = target.x - m.x, cdy = target.y - m.y; int cd = Math.Abs(cdx) >= Math.Abs(cdy) * 1.47f ? (cdx > 0 ? 3 : 2) : (cdy > 0 ? 0 : 1);
        float along = cd >= 2 ? Math.Abs(cdx) : Math.Abs(cdy) / 0.68f;
        if (along >= fD * 0.35f) // 이보다 가까우면 0.4배로도 착탄이 대상 뒤로 감 → 물러나서 거리 벌림
        {
          m.atkCd = def.basicCd + MonsterData.BasicDur;
          float cr = m.mini ? def.basicR * 0.8f : def.basicR;
          StartAct(m, cd, bsk, true, new List<MonHit> { new MonHit { p = MonsterData.BasicHit, kind = "circle", at = "target", r = cr, dmg = m.dmg } }, Math.Max(0.4f, Math.Min(1f, along / fD)));
          return;
        }
      }
      if ((toSpot <= SpotTol(bkind, true, sc) || force) && m.atkCd <= 0)
      {
        m.atkCd = def.basicCd + MonsterData.BasicDur;
        float r = m.mini ? def.basicR * 0.8f : def.basicR;
        StartAct(m, bd, bsk, true, new List<MonHit> { new MonHit { p = MonsterData.BasicHit, kind = "circle", at = "target", r = r, dmg = m.dmg } });
        return;
      }
      if (toSpot > 6) { m.phase = "chase"; MoveToward(m, bx, by, speed * dt); }
      else { m.phase = "idle"; m.dir = Dir(bd); }
    }

    void StartAct(M m, int d, int sk, bool basic, List<MonHit> hits, float fs = 1)
    {
      var info = MonsterData.Skills[sk]; string k = info.kind;
      float dur = basic ? MonsterData.BasicDur : info.dur;
      float ux = VEC[d][0], uy = VEC[d][1];
      m.dir = Dir(d);
      float sc = m.mini ? MonsterData.MiniScale : 1, D = CanonDist(DistKind(k, basic)) * sc * fs;
      float tx = m.x + ux * D, ty = m.y + uy * D * 0.68f;
      if (SelfCentered(k, basic)) { tx = m.x; ty = m.y; }
      var act = new Act { fs = fs, sk = sk, basic = basic, d = d, ux = ux, uy = uy, tx = tx, ty = ty, dur = dur, hits = hits.OrderBy(h => h.p).ToList() };
      m.act = act; m.phase = "windup"; m.lockD = -1; m.waitT = 0;
      m.tele = TeleFor(m, act, act.hits);
      Emit(Ev.MonsterAction, new MonsterActionEv { enemyId = m.id, act = ToActDto(act) });
    }

    static ActDto ToActDto(Act a) => new ActDto { fs = a.fs, sk = a.sk, basic = a.basic, t = a.t, d = a.d, ux = a.ux, uy = -a.uy, tx = TX(a.tx), ty = TY(a.ty) };

    TeleDto TeleFor(M m, Act a, List<MonHit> rest)
    {
      if (rest.Count == 0) return null;
      var h = rest[0];
      if (h.kind == "circle")
      {
        var t = new TeleDto { shape = "circles" };
        foreach (var q in rest.Where(z => z.kind == "circle" && Math.Abs(z.p - h.p) < 0.001f))
          t.pts.Add(q.at == "self" ? new CircleDto { x = m.x, y = m.y, r = q.r } : new CircleDto { x = a.tx + q.ox, y = a.ty, r = q.r * (m.mini ? 0.8f : 1) });
        return t;
      }
      if (h.kind == "line")
      {
        float len = h.len < 0 ? Dist(a.tx, a.ty, m.x, m.y) + 20 : h.len;
        var t = new TeleDto { shape = "lines", x = m.x, y = m.y, len = len, width = h.width }; t.angles.Add((float)Math.Atan2(a.uy, a.ux));
        return t;
      }
      if (h.kind == "ring") return new TeleDto { shape = "circle", x = m.x, y = m.y, r = (MonsterData.RingR0 + MonsterData.RingR1) * 1.05f };
      return new TeleDto { shape = "cast" };
    }

    void MonHitApply(M m, Act a, MonHit h)
    {
      if (h.kind == "circle")
      {
        float cx = h.at == "self" ? m.x : a.tx + h.ox, cy = h.at == "self" ? m.y : a.ty, r = h.r * (m.mini ? 0.8f : 1);
        foreach (var p in players)
        {
          if (!p.alive || Dist(p.x, p.y, cx, cy) > r + HeroR) continue;
          HurtPlayer(p, h.dmg, m.id);
          if (h.push > 0) { p.x += a.ux * h.push; p.y += a.uy * h.push; ClampArena(ref p.x, ref p.y); }
        }
      }
      else if (h.kind == "line")
      {
        float len = h.len < 0 ? Dist(a.tx, a.ty, m.x, m.y) + 20 : h.len;
        foreach (var p in players)
        {
          if (!p.alive) continue;
          float along = (p.x - m.x) * a.ux + (p.y - m.y) * a.uy, off = Math.Abs((p.x - m.x) * a.uy - (p.y - m.y) * a.ux);
          if (along > -HeroR && along <= len + HeroR && off <= h.width / 2 + HeroR) HurtPlayer(p, h.dmg, m.id);
        }
      }
      else if (h.kind == "summon")
      {
        var spots = new float[][] { new float[] { -72, -13 }, new float[] { 72, -13 }, new float[] { -45, 24 }, new float[] { 45, 24 }, new float[] { 0, 35 } };
        var ev = new BossEv { enemyId = m.id, name = m.name };
        for (int j = 0; j < (int)h.count; j++) { var s = SpawnSpecies(1 + j, m.x + spots[j][0], m.y + spots[j][1], false, true, 0, 1); ev.ids.Add(s.id); monsters.Add(s); }
        Emit(Ev.BossSummon, ev);
      }
      else if (h.kind == "selfdestruct")
      {
        Emit(Ev.Damage, new DamageEv { targetId = m.id, sourceId = m.id, amount = (int)m.hp, hpAfter = 0, hit = 1 });
        m.hp = 0; m.alive = false; m.tele = null;
      }
    }

    // ═════════ 봇 (P2~P4) ═════════
    bool InTele(M m, TeleDto t, P p, float pad)
    {
      float r = HeroR + pad;
      if (t.shape == "circle") return Dist(t.x, t.y, p.x, p.y) <= t.r + r;
      if (t.shape == "circles") return t.pts.Any(c => Dist(c.x, c.y, p.x, p.y) <= c.r + r);
      if (t.shape == "lines")
        return t.angles.Any(an =>
        {
          float ux = (float)Math.Cos(an), uy = (float)Math.Sin(an);
          float along = (p.x - t.x) * ux + (p.y - t.y) * uy, off = Math.Abs((p.x - t.x) * uy - (p.y - t.y) * ux);
          return along >= -r && along <= t.len + r && off <= t.width / 2 + r;
        });
      return false;
    }

    void BotThink(P p)
    {
      if (!p.alive || p.combo != null) return;
      foreach (var m in monsters)
      {
        if (!m.alive || m.tele == null || m.tele.shape == "cast") continue;
        var t0 = m.tele;
        if (InTele(m, t0, p, 10) && Rnd() < 0.75f)
        {
          float away = (float)Math.Atan2(p.y - m.y, p.x - m.x) + (p.slot % 2 == 1 ? 0.9f : -0.9f), len = 90;
          if (t0.shape == "circle" || t0.shape == "circles")
          {
            var c = t0.shape == "circle" ? new CircleDto { x = t0.x, y = t0.y, r = t0.r } : t0.pts.OrderBy(q => Dist(q.x, q.y, p.x, p.y)).First();
            away = (float)Math.Atan2(p.y - c.y, p.x - c.x); len = c.r + 50 - Dist(p.x, p.y, c.x, c.y);
          }
          else if (t0.shape == "lines") { float an = t0.angles[0]; float side = (p.x - t0.x) * (float)Math.Sin(an) - (p.y - t0.y) * (float)Math.Cos(an) > 0 ? 1 : -1; away = an - side * (float)Math.PI / 2; len = 60; }
          float tx = p.x + (float)Math.Cos(away) * len, ty = p.y + (float)Math.Sin(away) * len; ClampArena(ref tx, ref ty);
          p.tx = tx; p.ty = ty; p.targetId = null; return;
        }
      }
      if (p.tx.HasValue || p.cast != null) return;
      var mm = monsters.Where(q => q.alive).OrderBy(q => Dist(p, q)).FirstOrDefault();
      // 봇 스킬: 가끔, 표적이 조준점(172px 앞) 근처에 오도록 서 있을 때
      if (mm != null && Rnd() < 0.05f)
      {
        foreach (var k in Slots)
        {
          SlotState sl; if (!p.skills.TryGetValue(k, out sl) || sl.cd > 0) continue;
          var d = SkillData.ByName[sl.name]; if (p.mp < d.mp) continue;
          float dx = Math.Abs(mm.x - p.x), dy = Math.Abs(mm.y - p.y);
          if (dy > 60 || dx > 420) continue;
          if (TryCast(p, k, mm.x, mm.y) == null) return;
        }
      }
      if (p.atkCd > 0) return;
      if (mm != null)
      {
        // 스킬이 있으면 조준점 거리(172px) 근처, 없으면 평타 사거리까지
        bool hasSkill = p.skills.Count > 0;
        if (hasSkill && Rnd() < 0.3f && Math.Abs(Dist(p, mm) - SkillAimDist) > 50)
        {
          float side = p.x < mm.x ? -1 : 1; float tx = mm.x + side * SkillAimDist, ty = mm.y; ClampArena(ref tx, ref ty);
          p.tx = tx; p.ty = ty; return;
        }
        p.targetId = mm.id;
      }
    }

    // ═════════ 스냅샷 ═════════
    SnapshotDto BuildSnapshot()
    {
      var st = STAGES[stageIdx];
      var s = new SnapshotDto
      {
        runId = runId, attemptId = attemptId, eventSeq = (++eventSeq).ToString(), tick = tick, status = runState,
        serverTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), comboGauge = ComboParty() ? (float)Math.Floor(comboGauge) : 0, comboUnlocked = ComboParty(),
        combo = combo == null ? null : new ComboDto { comboId = combo.id, ownerId = combo.ownerId, phase = combo.phase, elapsed = combo.t, cx = TX(combo.cx), cy = TY(combo.cy), tx = TX(combo.tx), ty = TY(combo.ty), hasTarget = combo.hasTarget },
        stage = new StageDto { stageId = stageIdx + 1, tier = 1, stageNo = stageIdx + 1, label = st.label, title = "해골 던전 · " + st.name, practice = st.practice },
      };
      foreach (var p in players)
      {
        var d = new PlayerDto
        {
          id = p.id, seatNo = p.slot, nickname = p.name, classId = p.classId != null ? (int?)ClassData.Id(p.classId) : null, level = p.level,
          x = TX(p.x), y = TY(p.y), direction = p.dir, moving = p.moving, hp = (int)Math.Ceiling(p.hp), maxHp = (int)p.maxHp, mp = p.mp, maxMp = (int)p.maxMp,
          alive = p.alive, isBot = p.bot, weapon = p.weapon,
          status = new StatusDto { shield = (int)Math.Ceiling(p.st.shield), dr = p.st.drT > 0, invuln = Invulnerable(p), buff = p.st.mulT > 0, link = p.st.linkT > 0 ? p.st.linkTo : null },
        };
        foreach (var k in new[] { "Q", "E", "C", "R" })
        {
          SlotState sl; if (!p.skills.TryGetValue(k, out sl)) continue;
          var def = SkillData.ByName[sl.name];
          d.skills.Add(new SkillSlotDto { slot = k, skillId = def.id, isEvolved = def.evo, name = def.name, remainingMs = (int)(sl.cd * 1000), cooldownMs = (int)(Cdr(p, def.cd) * 1000), mpCost = (int)def.mp });
        }
        s.players.Add(d);
      }
      var me = players.First(p => p.id == myId);
      s.self = new SelfDto { playerId = myId, inventory = me.inventory.ToList(), augment = me.augOpts != null ? OfferDto(me) : null };
      foreach (var m in monsters)
        s.enemies.Add(new EnemyDto
        {
          id = m.id, name = m.name, monsterId = m.species, mini = m.mini, boss = m.main, x = TX(m.x), y = TY(m.y), direction = m.dir, hp = (int)Math.Ceiling(m.hp), maxHp = (int)m.maxHp,
          alive = m.alive, phase = m.phase, act = m.act != null ? ToActDto(m.act) : null, tele = TeleOut(m.tele), stunned = m.stunT > 0, dot = m.dots.Count > 0, taunted = m.tauntT > 0 ? m.tauntBy : null,
        });
      if (reward != null)
        s.reward = new RewardDto
        {
          rewardId = reward.rewardId, kind = reward.kind, x = TX(reward.x), y = TY(reward.y), opened = reward.opened, openerId = reward.openerId, recipientId = reward.recipientId,
          classId = reward.classId != null ? (int?)ClassData.Id(reward.classId) : null, rarity = reward.rarity, item = reward.item, takenBy = reward.takenBy,
        };
      return s;
    }

    // 전조 좌표를 타일(Y 위)로
    static TeleDto TeleOut(TeleDto t)
    {
      if (t == null) return null;
      var o = new TeleDto { shape = t.shape, x = TX(t.x), y = TY(t.y), r = t.r / PxPerTile, len = t.len / PxPerTile, width = t.width / PxPerTile, progress = t.progress };
      foreach (var a in t.angles) o.angles.Add(-a);
      foreach (var c in t.pts) o.pts.Add(new CircleDto { x = TX(c.x), y = TY(c.y), r = c.r / PxPerTile });
      return o;
    }
  }
}
