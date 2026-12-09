// 전투 장면 (팀원 BattleScene.ts 이식): 입력 → 서버 명령, 서버 이벤트 → 화면. 판정은 하지 않는다.
// 조작 (팀 결정): WASD 이동 · 좌클릭 마우스 방향 평타(누르고 있으면 연속) · Q/E/C 스킬(R 궁극기 칸) · 좌클릭으로 상자 열기/무기 줍기
using System.Collections.Generic;
using TLR.Data;
using TLR.FX;
using TLR.Net;
using TLR.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TLR.Game
{
  public class RaidScene : MonoBehaviour
  {
    INetworkClient net; Camera cam; Hud hud; WorldUI ui; string myId;
    readonly List<KeyValuePair<float, SnapshotDto>> buffer = new List<KeyValuePair<float, SnapshotDto>>();
    public SnapshotDto Latest { get; private set; }
    readonly Dictionary<string, HeroView> heroes = new Dictionary<string, HeroView>();
    readonly Dictionary<string, MonsterView> monsters = new Dictionary<string, MonsterView>();
    SkillFxPlayer skillFx; MonsterFxPlayer monFx; PixelBatch tele, over, comboBack; ChestFx chest; LootFx loot;
    string comboSeen; float comboStart; bool comboCut; ComboDto comboLast; readonly List<ComboHero> comboHeroes = new List<ComboHero>();
    Transform world;
    Vector2 lastMove; float atkSentAt; bool atkHeld; int seq;
    const float InterpDelay = 0.1f;
    struct Shot { public Vector2 a, b; public float t; public string kind; }
    readonly List<Shot> shots = new List<Shot>();
    struct Pillar { public string id; public float t; public Color col; }
    readonly List<Pillar> pillars = new List<Pillar>();
    Texture2D curNormal, curHover, curAttack; string curMode;

    public bool InputBlocked { get; set; }

    public static RaidScene Create(INetworkClient net, Camera cam, Hud hud, WorldUI ui)
    {
      var go = new GameObject("RaidScene");
      var r = go.AddComponent<RaidScene>(); r.net = net; r.cam = cam; r.hud = hud; r.ui = ui; r.myId = net.PlayerId;
      r.world = new GameObject("World").transform; r.world.SetParent(go.transform, false);
      r.BuildFloor();
      r.skillFx = new GameObject("SkillFx").AddComponent<SkillFxPlayer>(); r.skillFx.transform.SetParent(go.transform, false);
      r.monFx = new GameObject("MonsterFx").AddComponent<MonsterFxPlayer>(); r.monFx.transform.SetParent(go.transform, false);
      r.tele = PixelBatch.Create("Telegraphs", go.transform, -1500);
      r.over = PixelBatch.Create("Overlay", go.transform, 29000);
      r.comboBack = PixelBatch.Create("ComboBack", go.transform, -1400); // 합동 필살기: 영웅 뒤쪽 (바닥 원·오라)
      net.OnEvent += r.OnEvent;
      r.curNormal = Resources.Load<Texture2D>("Art/UI/cursor_normal"); r.curHover = Resources.Load<Texture2D>("Art/UI/cursor_interact"); r.curAttack = Resources.Load<Texture2D>("Art/UI/cursor_combat");
      return r;
    }

    void OnDestroy() { if (net != null) net.OnEvent -= OnEvent; Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto); }

    // ───────── 바닥 (임시 픽셀 아트, 원본 연출 배경과 비슷한 색) ─────────
    void BuildFloor()
    {
      int W = 1280, H = 720; var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
      var c = new Color32[W * H]; var rnd = new System.Random(7);
      for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) c[(H - 1 - y) * W + x] = new Color32(23, 19, 31, 255);
      System.Action<int, int, int, int, Color32> fill = (x0, y0, w, h, col) => { for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) if (x >= 0 && y >= 0 && x < W && y < H) c[(H - 1 - y) * W + x] = col; };
      for (int y = 0; y < 186; y += 16) for (int x = -((y / 16) % 2) * 16; x < W; x += 32) { int s = 34 + rnd.Next(10); fill(x + 1, y + 1, 30, 14, new Color32((byte)s, (byte)(s - 6), (byte)(s + 10), 255)); fill(x + 1, y + 1, 30, 2, new Color32((byte)(s + 10), (byte)(s + 4), (byte)(s + 20), 255)); }
      fill(0, 186, W, 8, new Color32(13, 10, 18, 255)); fill(0, 180, W, 6, new Color32(42, 34, 52, 255));
      for (int y = 194; y < H; y += 24) for (int x = ((y / 24) % 2) * 12 - 12; x < W; x += 24)
        {
          int s = 40 + rnd.Next(12), hue = rnd.NextDouble() < 0.08 ? 8 : 0;
          fill(x + 1, y + 1, 22, 22, new Color32((byte)(s + hue), (byte)(s - 4), (byte)(s + 8), 255));
          fill(x + 1, y + 1, 22, 2, new Color32((byte)(s + 10), (byte)(s + 6), (byte)(s + 18), 255));
          fill(x + 1, y + 21, 22, 2, new Color32((byte)(s - 10), (byte)(s - 14), (byte)(s - 4), 255));
          if (rnd.NextDouble() < 0.12) { int cx = x + 4 + rnd.Next(14), cy = y + 4 + rnd.Next(14); for (int i = 0; i < 6; i++) { fill(cx, cy, 1, 1, new Color32(16, 13, 21, 255)); cx += rnd.Next(3) - 1; cy += rnd.Next(3) - 1; } }
        }
      // 비네트
      for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
          float dx = (x - W / 2f) / (W * 0.62f), dy = (y - H * 0.6f) / (H * 0.8f), v = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) - 0.45f) * 0.9f;
          int i = (H - 1 - y) * W + x; var k = c[i]; c[i] = new Color32((byte)(k.r * (1 - v)), (byte)(k.g * (1 - v)), (byte)(k.b * (1 - v)), 255);
        }
      t.SetPixels32(c); t.Apply(false);
      var go = new GameObject("Floor"); go.transform.SetParent(transform, false);
      var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = Sprite.Create(t, new Rect(0, 0, W, H), Vector2.zero, Px.PPU); sr.sortingOrder = -5000;
    }

    static Vector2 ToPx(float wx, float wy) { return new Vector2(wx * Px.PPU, Px.MapH - wy * Px.PPU); }
    Vector3 MouseWorld()
    {
      var m = Mouse.current; if (m == null) return Vector3.zero;
      var v = cam.ScreenToWorldPoint(new Vector3(m.position.ReadValue().x, m.position.ReadValue().y, -cam.transform.position.z)); v.z = 0; return v;
    }
    PlayerDto Me { get { if (Latest == null) return null; foreach (var p in Latest.players) if (p.id == myId) return p; return null; } }
    public HeroView HeroOf(string id) { HeroView h; return heroes.TryGetValue(id, out h) ? h : null; }
    string NameOf(string id) { if (Latest != null) foreach (var p in Latest.players) if (p.id == id) return p.nickname + (id == myId ? " (나)" : ""); return "?"; }

    // ───────── 서버 이벤트 ─────────
    void OnEvent(string type, object o)
    {
      switch (type)
      {
        case Ev.Snapshot:
          {
            var s = (SnapshotDto)o; buffer.Add(new KeyValuePair<float, SnapshotDto>(Time.time, s)); Latest = s;
            while (buffer.Count > 8) buffer.RemoveAt(0);
            break;
          }
        case Ev.Advance:
          {
            var e = (StageEv)o;
            if (chest != null) { Destroy(chest.gameObject); chest = null; }
            if (loot != null) { Destroy(loot.gameObject); loot = null; }
            skillFx.Clear(); monFx.Clear(); shots.Clear();
            foreach (var m in monsters.Values) Destroy(m.gameObject); monsters.Clear();
            buffer.Clear();
            Res.PurgeFx(new[] { "Fx/Skills/" });
            hud.Toast(e.label + " 시작", Color.white);
            if (e.label == "연습장") hud.Banner("1단계 정복!", "2단계(슬라임)는 준비 중 · 연습장에서 스킬을 써 보세요", 4f);
            break;
          }
        case Ev.Attack:
          {
            var e = (AttackEv)o; var h = HeroOf(e.attackerId); if (h == null) break;
            if (e.hit == 0) h.StartAttack(e.angle);
            else if (h.cls != null)
            {
              var a = ToPx(h.transform.position.x, h.transform.position.y) + new Vector2(0, -32);
              MonsterView tgt = null; if (e.targetId != null) monsters.TryGetValue(e.targetId, out tgt);
              Vector2 b = tgt != null ? ToPx(tgt.transform.position.x, tgt.transform.position.y) + new Vector2(0, -34) : a + new Vector2(Mathf.Cos(e.angle), -Mathf.Sin(e.angle)) * (h.cls == "mage" || h.cls == "archer" ? 300 : 50);
              shots.Add(new Shot { a = a, b = b, t = 0, kind = h.cls });
            }
            break;
          }
        case Ev.Damage:
          {
            var e = (DamageEv)o; MonsterView m; HeroView h;
            if (monsters.TryGetValue(e.targetId, out m)) { m.Hurt(); if (e.sourceId != e.targetId) ui.Pop(m.Head, e.amount + (e.crit ? "!" : ""), e.crit ? UiKit.Gold : e.sourceId == myId ? Color.white : new Color(0.85f, 0.82f, 0.9f), (e.sourceId == myId ? 15 : 12) + (e.crit ? 3 : 0)); }
            else if (heroes.TryGetValue(e.targetId, out h)) { h.Hurt(); ui.Pop(h.Head, "-" + e.amount, e.targetId == myId ? Px.Hex("#ff5a6a") : Px.Hex("#ff9aa6"), e.targetId == myId ? 15 : 12); if (e.targetId == myId) hud.Shake(3); }
            break;
          }
        case Ev.Heal:
          {
            var e = (HealEv)o; var h = HeroOf(e.targetId); if (h == null) break;
            var c = e.kind == "mp" ? Px.Hex("#7fb6ff") : e.kind == "shield" ? Px.Hex("#9fe8ff") : Px.Hex("#8fe36a");
            ui.Pop(h.Head, (e.kind == "shield" ? "보호막 " : "+") + e.amount, c, 12);
            break;
          }
        case Ev.SkillCast:
          {
            var e = (SkillCastEv)o; var def = SkillData.Find(e.skillId, e.isEvolved); if (def == null) break;
            skillFx.Play(def.fxKey, e.playerId, new Vector2(e.x, e.y), e.flip, e.aim, def.leap > 0);
            var h = HeroOf(e.playerId); if (h != null) ui.Pop(h.Head + new Vector3(0, 0.3f, 0), def.name, Px.Hex(ClassData.Colors[ClassData.Id(def.cls)]), 12, 1.1f);
            break;
          }
        case Ev.MonsterAction:
          {
            var e = (MonsterActionEv)o; MonsterView v; if (!monsters.TryGetValue(e.enemyId, out v)) break;
            string key = MonsterFxPlayer.ActKey(e.act.sk, e.act.basic, v.species, e.act.d);
            var meta = monFx.Meta(key); v.StartAct(e.act, meta);
            monFx.Play(key, new Vector2(v.transform.position.x, v.transform.position.y), v.Scale * (e.act.fs > 0 ? e.act.fs : 1), 29100); // fs: 가까운 대상에게 쏠 때 이펙트를 줄여 착탄 지점을 맞춤
            if (!e.act.basic) ui.Pop(v.Head + new Vector3(0, 0.5f, 0), MonsterData.Skills[e.act.sk].name, v.boss ? Px.Hex("#ff9ad0") : Px.Hex("#ffb0b8"), 12, 1.3f);
            break;
          }
        case Ev.StageCleared: hud.Banner("STAGE CLEAR", "", 1.6f); break;
        case Ev.StageFailed: break;
        case Ev.RewardClaimed:
          {
            var e = (RewardClaimedEv)o;
            if (e.kind == "CLASS")
            {
              EnsureChest(); if (chest != null) chest.Begin(e.recipientId, e.classId ?? 1);
              string who = NameOf(e.recipientId), opener = NameOf(e.openerId); int cid = e.classId ?? 1;
              StartCoroutine(Later(4.3f, () => hud.Toast(who + " → " + ClassData.Names[cid], Px.Hex(ClassData.Colors[cid]), opener + "가 상자를 열었다")));
            }
            else
            {
              var h = HeroOf(e.recipientId);
              if (loot != null && h != null) loot.Taken(ToPx(h.transform.position.x, h.transform.position.y), NameOf(e.recipientId));
              if (e.item != null) hud.Toast(NameOf(e.recipientId) + " 님이 " + e.item.name + " 획득", Px.Hex(ItemData.RarityColor[e.item.rarity]));
              if (e.recipientId == myId && e.item != null) hud.ShowRewardCard(e.item);
            }
            break;
          }
        case Ev.RewardOpened:
          {
            var e = (RewardOpenedEv)o; EnsureLoot();
            var me = Me; bool mine = me != null && me.classId.HasValue && me.classId.Value == e.item.classId;
            if (loot != null) loot.Open(e.item, mine);
            break;
          }
        case Ev.LevelUp:
          {
            var e = (LevelUpEv)o;
            foreach (var id in e.playerIds) { pillars.Add(new Pillar { id = id, t = 0, col = Px.Hex("#ffe36b") }); var h = HeroOf(id); if (h != null) ui.Pop(h.Head + new Vector3(0, 0.4f, 0), "LEVEL UP!", Px.Hex("#ffe36b"), 15, 1.5f, true); }
            break;
          }
        case Ev.AugmentReady: { var e = (AugmentReadyEv)o; if (e.playerId == myId) hud.ShowAugment(e.offer); break; }
        case Ev.SkillChanged:
          {
            var e = (SkillChangedEv)o; var d = SkillData.Find(e.skillId, e.isEvolved); if (d == null) break;
            if (e.playerId == myId) hud.Toast((e.isEvolved ? "진화: " : "새 스킬: ") + "[" + e.slot + "] " + d.name, UiKit.Gold);
            else hud.Chat("", NameOf(e.playerId) + " 님이 [" + d.name + "] 을(를) 골랐습니다.", true);
            break;
          }
        case Ev.Equipped: { var e = (EquippedEv)o; var h = HeroOf(e.playerId); if (h != null) ui.Pop(h.Head + new Vector3(0, 0.4f, 0), "장착: " + e.item.name, Px.Hex(ItemData.RarityColor[e.item.rarity]), 12); break; }
        case Ev.Error:
          {
            var e = (ErrorEv)o; if (e.playerId != null && e.playerId != myId) break;
            var h = HeroOf(myId); if (h != null) ui.Pop(h.Head + new Vector3(0, 0.4f, 0), e.message, Px.Hex("#ff9b8f"), 12, 0.9f);
            if (!string.IsNullOrEmpty(e.slot)) hud.FlashSlot(e.slot);
            break;
          }
        case Ev.Chat: { var e = (ChatEv)o; hud.Chat(e.nickname, e.message, string.IsNullOrEmpty(e.playerId)); break; } // playerId 없음 = 시스템 안내
        case Ev.RunEnded: hud.ShowRunEnd(((RunEndEv)o).message); break;
        case Ev.ComboStarted: hud.Toast("절대방어 전개! 결속의 대섬광 발동", UiKit.Gold, NameOf(((ComboEv)o).ownerId) + " 의 방벽 뒤로"); break;
        case Ev.ComboResolved: if (((ComboEv)o).success) hud.Toast("결속의 대섬광 성공!", UiKit.Gold); break;
        case Ev.BossSummon: { var e = (BossEv)o; hud.Toast(e.name + " · 부하 소환!", Px.Hex("#ffb0b8")); break; }
      }
    }

    System.Collections.IEnumerator Later(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }

    void EnsureChest()
    {
      if (chest != null || Latest == null || Latest.reward == null || Latest.reward.kind != "CLASS") return;
      chest = ChestFx.Create(world, Latest.reward.x, Latest.reward.y, ui);
      chest.heroPos = id => { var h = HeroOf(id); if (h == null) return null; return ToPx(h.transform.position.x, h.transform.position.y); };
      chest.hideHero = (id, hide) => { var h = HeroOf(id); if (h != null) h.hidden = hide; };
    }
    void EnsureLoot()
    {
      if (loot != null || Latest == null || Latest.reward == null || Latest.reward.kind != "ITEM") return;
      loot = LootFx.Create(world, Latest.reward.rewardId, Latest.reward.rarity, Latest.reward.x, Latest.reward.y, ui);
    }

    // ───────── 매 프레임 ─────────
    void Update()
    {
      float dt = Time.deltaTime;
      var view = Interpolated();
      over.Clear();
      if (view != null)
      {
        foreach (var p in view.players)
        {
          HeroView h; if (!heroes.TryGetValue(p.id, out h)) { h = HeroView.Create(world, p, p.id == myId); heroes[p.id] = h; }
          SkillPose pose; bool hasPose = skillFx.PoseFor(p.id, out pose);
          h.Tick(p, dt, hasPose, pose, over);
          if (!h.hidden && p.alive) ui.Tag("name_" + p.id, h.Head + new Vector3(0, 0.12f, 0), p.nickname + (p.id == myId ? " (나)" : ""), p.id == myId ? Px.Hex("#bfffb0") : Px.Hex("#e6e1ea"), 12);
        }
        var seen = new HashSet<string>();
        foreach (var m in view.enemies)
        {
          seen.Add(m.id);
          MonsterView v; if (!monsters.TryGetValue(m.id, out v)) { v = MonsterView.Create(world, m); v.onDeath = OnMonsterDeath; monsters[m.id] = v; }
          v.Tick(m, dt);
        }
        // 스냅샷에서 사라진 몬스터(연습장 재소환·스테이지 전환) 정리
        List<string> gone = null;
        foreach (var kv in monsters) if (!seen.Contains(kv.Key)) (gone ??= new List<string>()).Add(kv.Key);
        if (gone != null) foreach (var id in gone) { var v = monsters[id]; if (v != null) Destroy(v.gameObject); monsters.Remove(id); }
      }
      if (Latest != null)
      {
        var r = Latest.reward;
        if (r != null && r.kind == "CLASS") { EnsureChest(); if (chest != null && r.opened && !chest.Opened) chest.Begin(r.recipientId, r.classId ?? 1, 99); }
        else if (chest != null) { Destroy(chest.gameObject); chest = null; }
        if (r != null && r.kind == "ITEM") { EnsureLoot(); if (loot != null && r.opened && r.item != null && !loot.Opened) { var me = Me; loot.Open(r.item, me != null && me.classId == r.item.classId, 10); } }
        else if (loot != null) { Destroy(loot.gameObject); loot = null; }
        DrawTelegraphs(); DrawStatus(view); DrawShots(dt); DrawPillars(dt);
        if (!InputBlocked) HandleInput(); else StopInputs();
        DrawAim();
      }
      DrawCombo(view);
      over.Commit();
    }

    void OnMonsterDeath(MonsterView v, EnemyDto s)
    {
      if (v.BombAct) return; // 자폭은 연출 안에서 이미 터짐
      monFx.Play("mdeath_" + v.species.ToString("00") + "_d" + Sheets.Row(s.direction), new Vector2(s.x, s.y), v.Scale, Px.Order(s.y));
      if (s.boss) hud.Shake(8);
    }

    // 받은 스냅샷 두 개 사이를 보간 (약 100ms 지연)
    SnapshotDto Interpolated()
    {
      if (buffer.Count == 0) return null;
      float at = Time.time - InterpDelay;
      var a = buffer[0]; var b = buffer[buffer.Count - 1];
      for (int i = 0; i < buffer.Count - 1; i++) if (buffer[i].Key <= at && buffer[i + 1].Key >= at) { a = buffer[i]; b = buffer[i + 1]; break; }
      if (at >= b.Key) return b.Value; if (at <= a.Key) return a.Value;
      float k = (at - a.Key) / Mathf.Max(0.001f, b.Key - a.Key);
      var res = new SnapshotDto { status = b.Value.status, stage = b.Value.stage, reward = b.Value.reward, self = b.Value.self, players = new List<PlayerDto>(), enemies = new List<EnemyDto>() };
      foreach (var pb in b.Value.players)
      {
        var pa = a.Value.players.Find(q => q.id == pb.id);
        if (pa == null) { res.players.Add(pb); continue; }
        var n = pb.Copy(); n.x = Mathf.Lerp(pa.x, pb.x, k); n.y = Mathf.Lerp(pa.y, pb.y, k); res.players.Add(n);
      }
      foreach (var mb in b.Value.enemies)
      {
        var ma = a.Value.enemies.Find(q => q.id == mb.id);
        if (ma == null) { res.enemies.Add(mb); continue; }
        var n = mb.Copy(); n.x = Mathf.Lerp(ma.x, mb.x, k); n.y = Mathf.Lerp(ma.y, mb.y, k); res.enemies.Add(n);
      }
      return res;
    }

    // ───────── 입력 ─────────
    void StopInputs()
    {
      if (lastMove != Vector2.zero) { lastMove = Vector2.zero; net.Send(Ev.MoveDir, new MoveDirCmd { attemptId = Latest.attemptId, seq = ++seq, x = 0, y = 0 }); }
      atkHeld = false;
    }

    void HandleInput()
    {
      var kb = Keyboard.current; var mouse = Mouse.current; if (kb == null || mouse == null) return;
      // WASD (한글 입력 상태에서도 물리 키 기준으로 동작)
      var mv = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
      if (mv.sqrMagnitude > 1) mv.Normalize();
      if (mv != lastMove) { lastMove = mv; net.Send(Ev.MoveDir, new MoveDirCmd { attemptId = Latest.attemptId, seq = ++seq, x = mv.x, y = mv.y }); }

      var mw = MouseWorld(); var mp = ToPx(mw.x, mw.y);
      bool overUi = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
      // 커서: 기본 / 상호작용(상자·무기) / 전투(적 위)
      string mode = "normal";
      if (!overUi) { if ((chest != null && chest.HitTest(mp.x, mp.y)) || (loot != null && (loot.HitChest(mp.x, mp.y) || loot.HitItem(mp.x, mp.y)))) mode = "hover"; else if (MonsterAt(mp) != null) mode = "attack"; }
      if (mode != curMode) { curMode = mode; var tex = mode == "hover" ? curHover : mode == "attack" ? curAttack : curNormal; if (tex != null) Cursor.SetCursor(tex, new Vector2(3, 3), CursorMode.Auto); }

      if (mouse.leftButton.wasPressedThisFrame && !overUi)
      {
        if (chest != null && chest.HitTest(mp.x, mp.y)) { net.Send(Ev.RewardOpen, new RewardCmd { rewardId = Latest.reward != null ? Latest.reward.rewardId : null }); return; }
        if (loot != null && loot.HitItem(mp.x, mp.y)) { net.Send(Ev.LootPickup, new RewardCmd { rewardId = loot.rewardId }); return; }
        if (loot != null && loot.HitChest(mp.x, mp.y)) { net.Send(Ev.RewardOpen, new RewardCmd { rewardId = loot.rewardId }); return; }
        atkHeld = true; SendAttack(mw);
      }
      if (!mouse.leftButton.isPressed) atkHeld = false;
      if (atkHeld && Time.time - atkSentAt > 0.1f) SendAttack(mw);

      if (kb.qKey.wasPressedThisFrame) Cast("Q", mw);
      if (kb.eKey.wasPressedThisFrame) Cast("E", mw);
      if (kb.cKey.wasPressedThisFrame) Cast("C", mw);
      if (kb.rKey.wasPressedThisFrame) Cast("R", mw);
      if (kb.gKey.wasPressedThisFrame) net.Send(Ev.ComboStart, new object());
      if (net.Mode == "mock")
      {
        if (kb.nKey.wasPressedThisFrame) net.Send(Ev.DebugSkip, new DebugSkipCmd { clearOnly = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed });
        if (kb.lKey.wasPressedThisFrame) net.Send(Ev.DebugAugment, new object());
        if (kb.f8Key.wasPressedThisFrame) net.Send(Ev.DebugCombo, new object()); // 합동 게이지 100
      }
    }

    // 내 몸통 → 마우스 방향 (Y 위 기준 라디안)
    float AimAngle(Vector3 mw)
    {
      var h = HeroOf(myId); if (h == null) return 0;
      var from = h.transform.position + new Vector3(0, 32f / Px.PPU, 0);
      return Mathf.Atan2(mw.y - from.y, mw.x - from.x);
    }
    void SendAttack(Vector3 mw)
    {
      if (Latest == null || Latest.status != "COMBAT") return;
      atkSentAt = Time.time;
      net.Send(Ev.BasicAttack, new BasicAttackCmd { attemptId = Latest.attemptId, seq = ++seq, angle = AimAngle(mw), hasTarget = true, targetX = mw.x, targetY = mw.y });
    }
    void Cast(string slot, Vector3 mw) { net.Send(Ev.CastSkill, new CastSkillCmd { attemptId = Latest.attemptId, seq = ++seq, slot = slot, targetX = mw.x, targetY = mw.y }); }

    // ───────── 합동 필살기 (FX/ComboFx: 원본 V4 연출을 서버 4.6초 시간표로) ─────────
    void DrawCombo(SnapshotDto view)
    {
      comboBack.Clear();
      var c = Latest != null ? Latest.combo : null;
      // 보스가 쓰러지면 서버가 합동 필살기를 바로 지움 → 남은 광선·폭발은 클라이언트가 끝까지 재생
      if (c == null && comboLast != null && Time.time - comboStart < ComboFx.End) c = comboLast;
      if (c == null || view == null) { comboSeen = null; comboLast = null; comboBack.Commit(); return; }
      comboLast = c;
      if (c.comboId != comboSeen) { comboSeen = c.comboId; comboStart = Time.time - c.elapsed; comboCut = false; }
      float e = Time.time - comboStart;
      if (Latest != null && c == Latest.combo && Mathf.Abs(e - c.elapsed) > 0.5f) { comboStart = Time.time - c.elapsed; e = c.elapsed; } // 늦게 들어왔거나 끊겼으면 서버 시간에 맞춤
      comboHeroes.Clear(); Vector2 tank = ToPx(c.cx, c.cy);
      foreach (var p in view.players)
      {
        var h = HeroOf(p.id); if (h == null || p.classId == null) continue;
        var pos = ToPx(h.transform.position.x, h.transform.position.y);
        comboHeroes.Add(new ComboHero { pos = pos, classId = p.classId.Value, alive = p.alive });
        if (p.id == c.ownerId) tank = pos;
      }
      Vector2 target; bool has = c.hasTarget;
      if (has) target = ToPx(c.tx, c.ty);
      else
      {
        target = tank + new Vector2(200, 0); float best = float.MaxValue;
        foreach (var m in view.enemies) { if (!m.alive) continue; var mp = ToPx(m.x, m.y); float d = (mp - tank).sqrMagnitude; if (d < best) { best = d; target = mp; } }
      }
      ComboFx.Draw(comboBack, over, e, Time.time, tank, target, has, comboHeroes);
      float sh = ComboFx.Shake(e); if (sh > 0) hud.Shake(sh);
      if (!comboCut && e >= ComboFx.CutIn) { comboCut = true; if (e < ComboFx.Beam) hud.Banner("결 속 의   대 섬 광", "합동 필살기 · 네 직업의 마력 결속", 1.5f); }
      comboBack.Commit();
    }

    MonsterView MonsterAt(Vector2 p)
    {
      MonsterView best = null; float bestD = float.MaxValue;
      foreach (var v in monsters.Values)
      {
        if (v.gone) continue; var q = ToPx(v.transform.position.x, v.transform.position.y);
        float dx = p.x - q.x, dy = p.y - (q.y - 34);
        if (Mathf.Abs(dx) < 28 && Mathf.Abs(dy) < 44) { float d = dx * dx + dy * dy; if (d < bestD) { bestD = d; best = v; } }
      }
      return best;
    }

    // ───────── 코드로 그리는 표시 ─────────
    static readonly Color RED = Px.Hex("#ff4b3a");
    void DrawTelegraphs()
    {
      tele.Clear();
      foreach (var m in Latest.enemies)
      {
        if (!m.alive || m.tele == null) continue; var t = m.tele;
        var c = ToPx(t.x, t.y);
        switch (t.shape)
        {
          case "cone":
            {
              var mp = ToPx(m.x, m.y); float ang = -t.angle, R = t.range * Px.PPU;
              tele.Sector(mp.x, mp.y - 6, R, ang - t.half, ang + t.half, RED, 0.16f); tele.ArcLine(mp.x, mp.y - 6, R, ang - t.half, ang + t.half, RED, 2, 0.8f);
              tele.Sector(mp.x, mp.y - 6, R * t.progress, ang - t.half, ang + t.half, RED, 0.35f); break;
            }
          case "circle": Circle(c.x, c.y, t.r * Px.PPU, t.progress); break;
          case "circles": foreach (var q in t.pts) { var qp = ToPx(q.x, q.y); Circle(qp.x, qp.y, q.r * Px.PPU, t.progress); } break;
          case "lines":
            foreach (var a0 in t.angles)
            {
              float a = -a0, ux = Mathf.Cos(a), uy = Mathf.Sin(a), hw = t.width * Px.PPU / 2, nx = -uy * hw, ny = ux * hw, L = t.len * Px.PPU;
              System.Func<float, Vector2[]> quad = len => new[] { new Vector2(c.x + nx, c.y + ny), new Vector2(c.x + nx + ux * len, c.y + ny + uy * len), new Vector2(c.x - nx + ux * len, c.y - ny + uy * len), new Vector2(c.x - nx, c.y - ny) };
              tele.Poly(quad(L), RED, 0.14f); var e = quad(L);
              for (int i = 0; i < 4; i++) tele.Line(e[i].x, e[i].y, e[(i + 1) % 4].x, e[(i + 1) % 4].y, RED, 2, 0.8f);
              tele.Poly(quad(L * t.progress), RED, 0.34f);
            }
            break;
          case "cast":
            {
              var mp = ToPx(m.x, m.y); var pur = Px.Hex("#b46cff");
              tele.Ring(mp.x, mp.y, 60, 20, pur, 2, 0.85f); tele.Disc(mp.x, mp.y, 60 * t.progress, pur, 0.25f, 1f / 3f); break;
            }
        }
      }
      tele.Commit();
    }
    void Circle(float x, float y, float r, float prog) { tele.Disc(x, y, r, RED, 0.14f); tele.Ring(x, y, r, r, RED, 2, 0.85f); tele.Disc(x, y, r * prog, RED, 0.32f); }

    // 상태: 기절(별) · 출혈/중독(물방울) · 도발(!) · 보호막 · 피해 감소 · 공격 버프 · 수호 연결
    void DrawStatus(SnapshotDto view)
    {
      if (view == null) return; float t = Time.time;
      foreach (var m in view.enemies)
      {
        MonsterView v; if (!m.alive || !monsters.TryGetValue(m.id, out v)) continue;
        var hp = ToPx(v.Head.x, v.Head.y); float hx = hp.x, hy = hp.y + 6;
        if (m.stunned) for (int i = 0; i < 3; i++) { float a = t * 5 + i * Mathf.PI * 2 / 3; over.Rect(hx + Mathf.Cos(a) * 12 - 1, hy + Mathf.Sin(a) * 4 - 1, 3, 3, Px.Hex("#ffe066")); }
        if (m.dot) for (int i = 0; i < 2; i++) { float k = (t * 1.5f + i * 0.5f) % 1; var bp = ToPx(m.x, m.y); over.Rect(hx - 8 + i * 16, bp.y - 50 + k * 30, 2, 3, i == 1 ? Px.Hex("#8fe36a") : Px.Hex("#d8203a"), 1 - k); }
        if (!string.IsNullOrEmpty(m.taunted)) { over.Rect(hx - 1, hy - 18, 3, 9, RED); over.Rect(hx - 1, hy - 6, 3, 3, RED); }
      }
      foreach (var p in view.players)
      {
        HeroView h; if (!p.alive || !heroes.TryGetValue(p.id, out h) || h.hidden) continue;
        var bp = ToPx(p.x, p.y); var st = p.status; if (st == null) continue;
        if (st.shield > 0) over.Ring(bp.x, bp.y - 30, 24, 34, Px.Hex("#9fe8ff"), 2, 0.6f + 0.2f * Mathf.Sin(t * 8));
        if (st.dr) over.Ring(bp.x, bp.y, 20, 7, Px.Hex("#7fb6ff"), 2, 0.85f);
        if (st.invuln) over.Ring(bp.x, bp.y - 30, 22, 32, Color.white, 1, 0.7f);
        if (st.buff) for (int i = 0; i < 6; i++) { float k = (t * 1.3f + i / 6f) % 1; over.Rect(bp.x + Mathf.Sin(i * 2.1f + t) * 14, bp.y - 10 - k * 50, 2, 2, Px.Hex("#ffad42"), 1 - k); }
        if (!string.IsNullOrEmpty(st.link)) { var tk = view.players.Find(q => q.id == st.link); if (tk != null) { var tp = ToPx(tk.x, tk.y); over.Line(bp.x, bp.y - 30, tp.x, tp.y - 30, Px.Hex("#ffd36b"), 1, 0.5f); } }
      }
    }

    void DrawShots(float dt)
    {
      for (int i = shots.Count - 1; i >= 0; i--)
      {
        var s = shots[i]; s.t += dt; shots[i] = s;
        float dur = s.kind == "mage" || s.kind == "archer" ? 0.16f : 0.18f;
        if (s.t >= dur) { shots.RemoveAt(i); continue; }
        float k = s.t / dur;
        if (s.kind == "archer") { var p = Vector2.Lerp(s.a, s.b, k); var d = (s.b - s.a).normalized; over.Line(p.x - d.x * 14, p.y - d.y * 14, p.x, p.y, Px.Hex("#d8c49a"), 2); over.Rect(p.x - 1, p.y - 1, 3, 3, Color.white); }
        else if (s.kind == "mage") { var p = Vector2.Lerp(s.a, s.b, k); over.Disc(p.x, p.y, 6, Px.Hex("#d18aff")); over.Disc(p.x, p.y, 3, Color.white); }
        else
        {
          float ang = Mathf.Atan2(s.b.y - s.a.y, s.b.x - s.a.x), r = 34; var c = s.kind == "tank" ? Px.Hex("#9fd8ff") : Px.Hex("#ffb0b8");
          for (int j = 0; j < 14; j++) { float a = ang - 1.1f + 2.2f * Mathf.Min(1, k * 1.6f) * j / 13f; over.Rect(s.a.x + Mathf.Cos(a) * r, s.a.y + 8 + Mathf.Sin(a) * r * 0.7f, 3, 3, j > 10 ? Color.white : c, 1 - k); }
        }
      }
    }

    void DrawPillars(float dt)
    {
      for (int i = pillars.Count - 1; i >= 0; i--)
      {
        var p = pillars[i]; p.t += dt; pillars[i] = p; if (p.t > 1.4f) { pillars.RemoveAt(i); continue; }
        var h = HeroOf(p.id); if (h == null) continue; var bp = ToPx(h.transform.position.x, h.transform.position.y); float k = p.t / 1.4f;
        float w = 22 * (k < 0.2f ? FxMath.Ease(k / 0.2f) : 1 - FxMath.Ease((k - 0.6f) / 0.4f));
        if (w > 0) { over.Rect(bp.x - w, 0, w * 2, bp.y, p.col, 0.45f); over.Rect(bp.x - w / 4, 0, w / 2, bp.y, Color.white, 0.75f); }
        for (int j = 0; j < 10; j++) over.Rect(bp.x + Mathf.Sin(j * 7.1f + k * 6) * 24, bp.y - ((k * 220 + j * 31) % 200), 2, 3, j % 2 == 1 ? Color.white : p.col, 1 - k);
      }
    }

    // 조준 표시: 평타 방향 도트 화살표 + (스킬이 있으면) 스킬 조준점(172px 앞, ±0.35rad)
    void DrawAim()
    {
      var me = Me; var h = HeroOf(myId); if (me == null || h == null || !me.alive || InputBlocked) return;
      var mw = MouseWorld(); float a = -AimAngle(mw); var bp = ToPx(h.transform.position.x, h.transform.position.y); float cx = bp.x, cy = bp.y - 4;
      var g = Px.Hex("#9dffa8");
      // 기본공격 최대 사거리
      float reach, arc; bool ranged = Mock.MockServer.BasicRange(me.classId, out reach, out arc);
      float fx = bp.x, fy = ranged ? bp.y - 32 : bp.y; // 판정 기준: 원거리 = 몸통(발 위 32px), 근접 = 발
      if (ranged)
      {
        over.Ring(fx, fy, reach, reach, g, 1, 0.16f);
        for (float r = 28; r < reach; r += 14) over.Rect(fx + Mathf.Cos(a) * r - 1, fy + Mathf.Sin(a) * r - 1, 3, 3, g, 0.18f + 0.4f * (1 - r / reach));
        float ex = fx + Mathf.Cos(a) * reach, ey = fy + Mathf.Sin(a) * reach;
        over.Ring(ex, ey, 6, 6, g, 2, 0.6f);
      }
      else
      {
        over.ArcLine(fx, fy, reach, a - arc, a + arc, g, 2, 0.45f);
        over.Line(fx + Mathf.Cos(a - arc) * 18, fy + Mathf.Sin(a - arc) * 18, fx + Mathf.Cos(a - arc) * reach, fy + Mathf.Sin(a - arc) * reach, g, 1, 0.3f);
        over.Line(fx + Mathf.Cos(a + arc) * 18, fy + Mathf.Sin(a + arc) * 18, fx + Mathf.Cos(a + arc) * reach, fy + Mathf.Sin(a + arc) * reach, g, 1, 0.3f);
      }
      if (me.skills != null && me.skills.Count > 0 && Latest.status == "COMBAT")
      {
        var mp = ToPx(mw.x, mw.y); float sx = mp.x >= bp.x ? 1 : -1;
        float tilt = Mathf.Atan2(mp.y - bp.y, Mathf.Max(1, Mathf.Abs(mp.x - bp.x)));
        if (!Mock.MockServer.FreeAim(me.classId)) tilt = Mathf.Clamp(tilt, -Mock.MockServer.SkillAimTilt, Mock.MockServer.SkillAimTilt); // 원거리는 마우스 방향 그대로
        float ang = Mathf.Atan2(Mathf.Sin(tilt), sx * Mathf.Cos(tilt));
        float ax = bp.x + Mathf.Cos(ang) * Mock.MockServer.SkillAimDist, ay = bp.y + Mathf.Sin(ang) * Mock.MockServer.SkillAimDist;
        var y = Px.Hex("#ffe3a2");
        over.Ring(ax, ay, 14, 6, y, 2, 0.55f);
        over.Rect(ax - 6, ay - 1, 4, 2, y, 0.7f); over.Rect(ax + 3, ay - 1, 4, 2, y, 0.7f);
      }
    }
  }
}
