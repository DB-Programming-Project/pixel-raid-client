// 실서버(pixel-raid-server, feat/unity-ab-server-integration) 연결. 목 서버와 같은 INetworkClient 라서 게임 코드는 그대로 쓴다.
// 서버 이벤트 이름·필드는 서버 것을 그대로 받고, 여기서 클라이언트 내부 형식(Protocol.cs)으로만 바꾼다.
//
// 좌표: 서버 = 1280×720 px, y 아래로 + (목 서버 내부와 같음) → 클라이언트 = 타일(32px), 원점 왼쪽 아래, y 위로 +
// 이동: input:move {dx, dy}  (WASD, 키가 바뀔 때만)
// 공격: input:attack {aimX, aimY} / 스킬: input:cast {slot Q·E·C, aimX, aimY}
// 몬스터: game:snapshot.enemies[] (act·tele 포함) + monster:action
// 보상: chest:spawn → chest:open → (직업) loot:result / (무기) loot:dropped → loot:pickup → loot:result
// 진행: 서버가 자동으로 다음 stage:start (포탈 없음), 1-10 뒤는 mode=PRACTICE
using System;
using System.Collections.Generic;
using TLR.Data;
using UnityEngine;

namespace TLR.Net
{
  public class RoomInfo { public string roomId, roomCode, title, host; public int members, maxMembers; }

  public class OnlineClient : INetworkClient
  {
    public string PlayerId { get; private set; }
    public string Nickname { get; private set; }
    public string Mode => "online";
    public string ServerUrl { get; private set; }
    public string Token { get; private set; }
    public bool Connected => sock.Connected;
    public string LastError => sock.LastError;
    public event Action<string, object> OnEvent;
    public event Action<string> OnDisconnected;

    readonly SocketIO sock = new SocketIO();
    string roomId, hostId, attemptId, phase, mode = "CAMPAIGN";
    int stage = 1, seq;
    readonly Dictionary<string, string> nicks = new Dictionary<string, string>();
    readonly List<string> seatOrder = new List<string>();
    Action pendingJoin;
    RunStateEv lastRoom; // 입장 직후 화면 전환 전에 온 방 정보를 다시 보내 주기 위해 보관

    // 최근 상태
    int sentDx, sentDy; bool moveSent;
    object chestPos, groundDrop, lastSelf;
    List<object> lastSkills;
    readonly Dictionary<string, Vector2> lastPos = new Dictionary<string, Vector2>();
    readonly Dictionary<string, string> lastFacing = new Dictionary<string, string>();
    readonly Dictionary<string, int> maxCd = new Dictionary<string, int>();
    // 평타 투사체 연출: 서버는 모션 시작(fx:attack)과 피해(fx:hit)만 줌 → 둘을 이어 화살·마법탄 그리기용 hit=1 이벤트를 만듦
    readonly Dictionary<string, KeyValuePair<float, float>> pendingShot = new Dictionary<string, KeyValuePair<float, float>>(); // 공격자 → (시각, 각도)
    float clock;
    float lastSnapAt; bool inRun, runEnded; // 스냅샷이 끊기면(연습장에서 누가 나가면 서버가 알림 없이 방을 닫음) 레이드 종료로 처리
    // 상자·무기 자동 걷기: 서버는 가까이 있어야만 열기/줍기를 받아줌 → 오프라인처럼 클릭하면 그 자리까지 걸어간 뒤 보냄
    Vector2? walkGoal; float walkReach, walkUntil; Action walkDone;
    // 각성 연출: 서버는 상자를 열자마자 직업을 바꿈 → 오프라인처럼 연출 중간(3.6초)까지는 무직 모습 유지
    readonly Dictionary<string, float> classHold = new Dictionary<string, float>();
    const float AwakenSwapAt = 0.85f + 2.75f;

    public OnlineClient(string serverUrl, string token)
    {
      ServerUrl = serverUrl.Trim().TrimEnd('/'); Token = token.Trim();
      var claims = Rest.DecodeJwt(Token);
      PlayerId = Json.S(claims, "userId") ?? Json.S(claims, "sub") ?? "?";
      Nickname = Json.S(claims, "nickname") ?? "플레이어";
      sock.OnConnected += () => { var j = pendingJoin; pendingJoin = null; j?.Invoke(); };
      sock.OnDisconnected += why => { OnDisconnected?.Invoke(why); };
      sock.OnEvent += Receive;
      sock.Connect(ServerUrl, Token);
    }

    // ───────── 방 (REST + 소켓) ─────────
    public static void ListRooms(string serverUrl, string token, Action<List<RoomInfo>, string> done)
    {
      Rest.Get(serverUrl.TrimEnd('/') + "/api/rooms", token, (ok, json, err) =>
      {
        if (!ok) { done(null, err); return; }
        var list = new List<RoomInfo>();
        var rooms = Json.GetA(Json.Get(json, "data"), "rooms");
        if (rooms != null) foreach (var r in rooms)
            list.Add(new RoomInfo { roomId = Json.S(r, "roomId"), roomCode = Json.S(r, "roomCode"), title = Json.S(r, "title", "방"), host = Json.S(r, "hostNickname", ""), members = Json.I(r, "members"), maxMembers = Json.I(r, "maxMembers", 4) });
        done(list, null);
      });
    }

    public void CreateRoom(string title, Action<string> done)
    {
      var body = string.IsNullOrEmpty(title) ? Json.Obj() : Json.Obj("title", title);
      Rest.Post(ServerUrl + "/api/rooms", Token, body, (ok, json, err) =>
      {
        if (!ok) { done(err); return; }
        string id = Json.S(Json.Get(json, "data"), "roomId");
        if (id == null) { done("방 번호를 받지 못했습니다."); return; }
        JoinRoom(id, done);
      });
    }

    // 방 코드: 서버가 주는 4글자 코드(roomCode)를 그대로 씀. 예전 서버라 코드가 없으면 방 ID(r_ + UUID)의 앞 6글자로 대신함
    public static string ShortCode(string roomId)
    {
      if (string.IsNullOrEmpty(roomId)) return "";
      string s = roomId.StartsWith("r_") ? roomId.Substring(2) : roomId;
      s = s.Replace("-", "").ToUpperInvariant();
      return s.Length > 6 ? s.Substring(0, 6) : s;
    }

    public void JoinByCode(string code, Action<string> done)
    {
      code = (code ?? "").Trim();
      if (code.Length == 0) { done("방 코드를 입력하세요."); return; }
      if (code.StartsWith("r_") && code.Length > 10) { JoinRoom(code, done); return; } // 전체 ID도 그대로 받음
      string want = code.Replace("-", "").ToUpperInvariant();
      if (want.Length == 4) { JoinWith(Json.Obj("roomCode", want), done); return; } // 서버 공식 코드
      ListRooms(ServerUrl, Token, (list, err) =>
      {
        if (err != null) { done(err); return; }
        foreach (var r in list) if (ShortCode(r.roomCode ?? r.roomId) == want) { JoinRoom(r.roomId, done); return; }
        done("코드 " + want + " 인 방이 없습니다. (시작했거나 가득 찬 방은 들어갈 수 없어요)");
      });
    }

    public void JoinRoom(string id, Action<string> done) { JoinWith(Json.Obj("roomId", id), done); }

    void JoinWith(Dictionary<string, object> body, Action<string> done)
    {
      Action go = () => sock.Emit("room:join", body, res =>
      {
        if (!Json.B(res, "ok")) { done(Rest.ErrorMessage(res) ?? "입장하지 못했습니다."); return; }
        var data = Json.Get(res, "data");
        roomId = Json.S(data, "roomId") ?? Json.S(body, "roomId");
        if (data != null) { attemptId = Json.S(data, "attemptId", attemptId); seq = Math.Max(seq, Json.I(data, "nextSeq", 0)); }
        done(null);
      });
      if (sock.Connected) go(); else pendingJoin = go;
    }

    // ───────── 보내기 (클라이언트 명령 → 서버 이벤트) ─────────
    public void Send(string type, object payload)
    {
      switch (type)
      {
        case Ev.Ready: sock.Emit("lobby:ready", Json.Obj("ready", ((ReadyCmd)payload).ready), Ack()); break;
        case Ev.StartRun: sock.Emit("game:start", Json.Obj(), Ack()); break;
        case Ev.Retry: sock.Emit("stage:retry", Json.Obj("attemptId", attemptId), Ack()); break;
        case Ev.Chat: sock.Emit("chat", Json.Obj("message", ((ChatCmd)payload).message), Ack()); break;
        case Ev.MoveDir:
          {
            var c = (MoveDirCmd)payload;
            int dx = c.x > 0.3f ? 1 : c.x < -0.3f ? -1 : 0;
            int dy = c.y > 0.3f ? -1 : c.y < -0.3f ? 1 : 0; // 클라이언트 y-위 → 서버 y-아래
            if (walkGoal != null) { if (dx == 0 && dy == 0) break; walkGoal = null; walkDone = null; } // 직접 움직이면 자동 걷기 취소
            if (moveSent && dx == sentDx && dy == sentDy) break;
            if (SendInput("input:move", Json.Obj("dx", dx, "dy", dy))) { sentDx = dx; sentDy = dy; moveSent = true; }
            break;
          }
        case Ev.BasicAttack:
          {
            var c = (BasicAttackCmd)payload;
            SendInput("input:attack", Json.Obj("aimX", AimX(c.targetX), "aimY", AimY(c.targetY)));
            break;
          }
        case Ev.CastSkill:
          {
            var c = (CastSkillCmd)payload;
            if (c.slot != "Q" && c.slot != "E" && c.slot != "C") break; // R(궁극기)은 아직 서버에 없음
            SendInput("input:cast", Json.Obj("slot", c.slot, "aimX", AimX(c.targetX), "aimY", AimY(c.targetY)));
            break;
          }
        case Ev.RewardOpen:
          {
            if (chestPos == null) break;
            Action open = () => sock.Emit("chest:open", Json.Obj("attemptId", attemptId), res =>
            {
              if (!Json.B(res, "ok")) { Error(res); return; }
              if (Json.S(Json.Get(res, "data"), "status") == "SKIPPED") Notice("이 무기를 쓸 직업이 파티에 없어 건너뜁니다.");
            });
            if (groundDrop != null) { open(); break; } // 이미 열림: 서버가 현재 상태만 돌려줌
            WalkThen(new Vector2(Json.F(chestPos, "x"), Json.F(chestPos, "y")), stage <= 4 ? 140 : 60, open);
            break;
          }
        case Ev.LootPickup:
          {
            if (groundDrop == null) break;
            string wcls = Json.S(Json.GetO(groundDrop, "weapon"), "classId");
            string mine = Json.S(lastSelf, "classId");
            if (wcls != null && wcls != mine) { Fire(Ev.Error, new ErrorEv { code = "CLASS_MISMATCH", message = ClassData.Name(ClassData.Id(wcls)) + " 무기라 주울 수 없습니다", playerId = PlayerId }); break; }
            var drop = groundDrop;
            WalkThen(new Vector2(Json.F(drop, "x"), Json.F(drop, "y")), 50, () =>
              sock.Emit("loot:pickup", Json.Obj("attemptId", attemptId, "rewardId", Json.Get(drop, "rewardId")), Ack()));
            break;
          }
        case Ev.Equip:
          {
            string inv = ((EquipCmd)payload).inventoryId;
            sock.Emit("loot:equip", Json.Obj("inventoryId", inv), res =>
            {
              if (!Json.B(res, "ok")) { Error(res); return; }
              var item = FindInventory(inv); if (item != null) Fire(Ev.Equipped, new EquippedEv { playerId = PlayerId, item = item });
            });
            break;
          }
        case Ev.AugmentSelect: PickCard((AugmentSelectCmd)payload); break;
        case Ev.ComboStart: SendInput("combo_start", Json.Obj()); break; // 결과는 combo_started 또는 error(GAUGE·INVALID_STATE)
        // 디버그 명령(N, Shift+N, L)은 서버에 없음
      }
    }

    bool SendInput(string ev, Dictionary<string, object> data)
    {
      if (attemptId == null || !sock.Connected) return false;
      data["attemptId"] = attemptId; data["seq"] = ++seq;
      sock.Emit(ev, data);
      return true;
    }

    static int AimX(float tx) { return Mathf.Clamp(Mathf.RoundToInt(tx * Px.PPU), 0, (int)Px.MapW); }
    static int AimY(float ty) { return Mathf.Clamp(Mathf.RoundToInt(Px.MapH - ty * Px.PPU), 0, (int)Px.MapH); }

    void PickCard(AugmentSelectCmd c)
    {
      int index; if (!int.TryParse(c.optionId, out index)) return;
      var cards = Json.GetA(lastSelf, "cards"); if (cards == null || index < 0 || index >= cards.Count) return;
      var data = Json.Obj("attemptId", attemptId, "index", index);
      // 새 스킬은 빈 칸(Q→E→C)에, 진화는 원래 칸에 서버가 넣음 → 칸을 지정하지 않음 (서버는 빈 칸이 있을 때만 새 스킬 카드를 줌)
      sock.Emit("card:pick", data, Ack());
    }

    string EmptySlot()
    {
      foreach (var s in new[] { "Q", "E", "C" }) if (!SlotUsed(s)) return s;
      return null;
    }

    bool SlotUsed(string slot)
    {
      if (lastSkills == null) return false;
      foreach (var s in lastSkills) if (Json.S(s, "slot") == slot) return true;
      return false;
    }

    Action<object> Ack() { return res => { if (!Json.B(res, "ok")) Error(res); }; }
    void Error(object res) { Fire(Ev.Error, new ErrorEv { code = Json.S(Json.GetO(res, "error"), "code"), message = Rest.ErrorMessage(res) ?? "요청이 거절되었습니다.", playerId = PlayerId }); }
    void Fire(string type, object o) { OnEvent?.Invoke(type, o); }
    void Notice(string msg) { Fire(Ev.Chat, new ChatEv { playerId = null, nickname = "", message = msg }); }

    // goal: 서버 px. 사거리보다 조금 안쪽(지연 여유)까지 걸어간 뒤 action 실행
    void WalkThen(Vector2 goal, float reach, Action action)
    {
      walkGoal = goal; walkReach = reach * 0.75f; walkDone = action; walkUntil = clock + 8f;
      StepWalk();
    }

    void StepWalk()
    {
      if (walkGoal == null) return;
      if (lastSelf == null || Json.I(lastSelf, "hp") <= 0 || phase != "loot" || clock > walkUntil) { StopWalk(false); return; }
      var me = new Vector2(Json.F(lastSelf, "x"), Json.F(lastSelf, "y"));
      var to = walkGoal.Value - me;
      if (to.magnitude <= walkReach) { StopWalk(true); return; }
      int dx = Mathf.Abs(to.x) > 8 ? (int)Mathf.Sign(to.x) : 0, dy = Mathf.Abs(to.y) > 8 ? (int)Mathf.Sign(to.y) : 0;
      if (moveSent && dx == sentDx && dy == sentDy) return;
      if (SendInput("input:move", Json.Obj("dx", dx, "dy", dy))) { sentDx = dx; sentDy = dy; moveSent = true; }
    }

    void StopWalk(bool arrived)
    {
      var done = walkDone; walkGoal = null; walkDone = null;
      if (moveSent && (sentDx != 0 || sentDy != 0) && SendInput("input:move", Json.Obj("dx", 0, "dy", 0))) { sentDx = 0; sentDy = 0; }
      if (arrived) done?.Invoke();
    }

    public void Tick(float dt)
    {
      clock += dt;
      sock.Tick();
      StepWalk();
      if (inRun && !runEnded && clock - lastSnapAt > 6f) EndRun("closed", "방이 닫혀 레이드가 끝났습니다.");
      if (pendingShot.Count == 0) return;
      List<string> late = null;
      foreach (var kv in pendingShot) if (clock - kv.Value.Key > 0.3f) (late ??= new List<string>()).Add(kv.Key);
      if (late != null) foreach (var id in late) { var v = pendingShot[id]; pendingShot.Remove(id); Fire(Ev.Attack, new AttackEv { attackerId = id, hit = 1, angle = v.Value }); }
    }

    void EndRun(string result, string message)
    {
      if (runEnded) return; runEnded = true; walkGoal = null;
      Fire(Ev.RunEnded, new RunEndEv { result = result, message = message });
    }

    public void Dispose()
    {
      if (roomId != null && sock.Connected) sock.Emit("room:leave", Json.Obj());
      sock.Dispose();
    }

    // ───────── 받기 (서버 이벤트 → 클라이언트 이벤트) ─────────
    void Receive(string ev, object d)
    {
      switch (ev)
      {
        case "room:state": RoomState(d); break;
        case "game:snapshot": Snapshot(d); break;
        case "stage:start":
          {
            attemptId = Json.S(d, "attemptId", attemptId); stage = Json.I(d, "stage", stage); mode = Json.S(d, "mode", "CAMPAIGN");
            chestPos = null; groundDrop = null; moveSent = false; walkGoal = null; walkDone = null; classHold.Clear();
            Fire(Ev.Advance, new StageEv { attemptId = attemptId, stageId = stage, label = mode == "PRACTICE" ? "연습장" : Label(stage) });
            break;
          }
        case "boss:dead": if (mode != "PRACTICE") Fire(Ev.StageCleared, new StageEv { attemptId = attemptId, stageId = stage, label = Label(stage) }); break;
        case "stage:failed": Fire(Ev.StageFailed, new StageEv { attemptId = attemptId, stageId = stage, label = Label(stage) }); break;
        case "chest:spawn": chestPos = d; break;
        case "loot:dropped":
          {
            groundDrop = d;
            var item = ToItem(Json.Get(d, "weapon"), null);
            if (item != null) Fire(Ev.RewardOpened, new RewardOpenedEv { rewardId = attemptId, openerId = Json.S(d, "openedBy"), item = item });
            break;
          }
        case "loot:result": LootResult(d); break;
        case "player:levelup": LevelUp(d); break;
        case "skill:changed": SkillsChanged(Json.GetA(d, "skills")); break;
        case "combo_started": Fire(Ev.ComboStarted, new ComboEv { comboId = Json.S(d, "comboId"), ownerId = Json.S(d, "ownerId"), durationMs = Json.I(d, "durationMs", 4600) }); break;
        case "combo_resolved": Fire(Ev.ComboResolved, new ComboEv { comboId = Json.S(d, "comboId"), success = Json.B(d, "success") }); break;
        case "monster:action":
          {
            var act = ToAct(Json.Get(d, "act")); if (act == null) break;
            Fire(Ev.MonsterAction, new MonsterActionEv { enemyId = Json.S(d, "enemyId"), act = act });
            break;
          }
        case "fx:attack":
          // 서버 각도는 y-아래 기준 → y-위로 뒤집음
          {
            string who = Json.S(d, "attackerId"); float ang = -Json.F(d, "angle");
            Fire(Ev.Attack, new AttackEv { attackerId = who, hit = 0, angle = ang });
            if (who != null) pendingShot[who] = new KeyValuePair<float, float>(clock, ang);
            break;
          }
        case "fx:hit":
          {
            string target = Json.S(d, "target"); int amount = Json.I(d, "amount");
            if (Json.B(d, "heal")) Fire(Ev.Heal, new HealEv { sourceId = Json.S(d, "sourceId"), targetId = target, kind = "hp", amount = amount });
            else
            {
              string src = Json.S(d, "sourceId");
              KeyValuePair<float, float> shot;
              if (src != null && pendingShot.TryGetValue(src, out shot)) { pendingShot.Remove(src); Fire(Ev.Attack, new AttackEv { attackerId = src, targetId = target, hit = 1, angle = shot.Value }); }
              Fire(Ev.Damage, new DamageEv { targetId = target, sourceId = src, amount = amount, hpAfter = Json.I(d, "hpAfter", -1), hit = 1, crit = Json.B(d, "crit") });
            }
            break;
          }
        case "fx:cast":
          {
            var p = ToClient(Json.F(d, "x"), Json.F(d, "y"));
            Fire(Ev.SkillCast, new SkillCastEv
            {
              playerId = Json.S(d, "userId"), slot = Json.S(d, "slot"), skillId = Json.I(d, "skillDefId", Json.I(d, "skillId")), isEvolved = Json.B(d, "isEvolved"),
              x = p.x, y = p.y, aim = -Json.F(d, "aim"), flip = Json.B(d, "flip"),
            });
            break;
          }
        case "chat":
          Fire(Ev.Chat, new ChatEv { playerId = Json.S(d, "userId"), nickname = Json.S(d, "nick", "?"), message = Json.S(d, "message", "") });
          break;
        case "error":
          {
            string code = Json.S(d, "code"), from = Json.S(d, "event", "");
            if (from.StartsWith("input:") && (code == "STALE_INPUT" || code == "INVALID_STATE")) break; // 스테이지 넘어가는 순간 생기는 정상 거절
            Fire(Ev.Error, new ErrorEv { code = code, message = Json.S(d, "message", "오류"), playerId = PlayerId });
            break;
          }
        case "game:over":
          {
            string r = Json.S(d, "result");
            EndRun(r, r == "quit" ? "팀원이 나가서 레이드가 끝났습니다." : "레이드가 끝났습니다. (최고 " + Label(Json.I(d, "maxStage", stage)) + ")");
            break;
          }
        // fx:projectile / fx:explosion / boss:summon / player:dash 등은 클라이언트가 구운 이펙트·스냅샷으로 대신 그림
      }
    }

    void RoomState(object d)
    {
      hostId = Json.S(d, "hostUserId");
      roomId = Json.S(d, "roomId") ?? roomId;
      string status = Json.S(d, "status");
      var ev = new RunStateEv { runId = Json.S(d, "roomId"), roomCode = Json.S(d, "roomCode") ?? Json.S(d, "roomId"), hostId = hostId, status = status == "playing" ? "COMBAT" : "LOBBY" };
      var members = Json.GetA(d, "members");
      seatOrder.Clear();
      if (members != null)
        for (int i = 0; i < members.Count; i++)
        {
          var m = members[i]; string id = Json.S(m, "userId"); string nick = Json.S(m, "nickname", "?");
          nicks[id] = nick; seatOrder.Add(id);
          ev.players.Add(new LobbySeat { id = id, seatNo = i, nickname = nick, ready = Json.B(m, "ready"), isBot = false });
        }
      lastRoom = ev;
      Fire(Ev.RunState, ev);
    }

    // 대기실 화면이 이벤트를 받기 시작한 뒤 호출: 마지막 방 정보를 한 번 더 보냄
    public void ReplayRoom() { if (lastRoom != null) Fire(Ev.RunState, lastRoom); }

    void Snapshot(object d)
    {
      attemptId = Json.S(d, "attemptId", attemptId); stage = Json.I(d, "stage", stage); phase = Json.S(d, "phase"); mode = Json.S(d, "mode", mode);
      lastSnapAt = clock; inRun = true;
      bool practice = mode == "PRACTICE";
      var s = new SnapshotDto { runId = roomId, attemptId = attemptId, tick = Json.I(d, "tick"), serverTime = (long)(Json.D(d, "t") * 1000) };
      s.status = phase == "combat" || phase == "practice-rest" ? "COMBAT" : phase == "failed" ? "FAILED" : phase == "ending" ? "COMPLETED" : "REWARD";
      int tier = (stage - 1) / 10 + 1, no = (stage - 1) % 10 + 1;
      s.stage = new StageDto { stageId = stage, tier = tier, stageNo = no, label = practice ? "연습장" : Label(stage), title = practice ? "연습장" : MonsterName(no), practice = practice };

      // 플레이어
      var players = Json.GetA(d, "players");
      if (players != null)
        foreach (var p in players)
        {
          string id = Json.S(p, "id");
          var pos = ToClient(Json.F(p, "x"), Json.F(p, "y"));
          int hp = Json.I(p, "hp"), cid = ClassData.Id(Json.S(p, "classId") ?? "");
          string anim = Json.S(p, "anim");
          var dto = new PlayerDto
          {
            id = id, nickname = nicks.ContainsKey(id) ? nicks[id] : "플레이어", seatNo = Math.Max(0, seatOrder.IndexOf(id)),
            level = Json.I(p, "lv", 1), hp = hp, maxHp = Json.I(p, "maxHp", 100), x = pos.x, y = pos.y,
            moving = anim == "walk", alive = hp > 0, direction = Facing(id, pos, Json.I(p, "face", 1)),
          };
          float hold;
          if (classHold.TryGetValue(id, out hold) && clock < hold) cid = 0; // 각성 연출 중엔 아직 무직 모습
          dto.classId = cid > 0 ? (int?)cid : null;
          if (id == PlayerId)
          {
            lastSelf = p;
            dto.mp = Json.F(p, "mp"); dto.maxMp = Json.I(p, "maxMp", 0);
            dto.weapon = ToItem(Json.Get(p, "weapon"), null);
            var skills = Json.GetA(p, "skills");
            if (lastSkills == null && skills != null) lastSkills = skills;
            dto.skills = Skills(skills, Json.GetO(p, "cd"));
          }
          s.players.Add(dto);
        }

      // 몬스터 (본체 + 부하, 연습장 4마리)
      var enemies = Json.GetA(d, "enemies");
      if (enemies != null)
        foreach (var e in enemies)
        {
          var pos = ToClient(Json.F(e, "x"), Json.F(e, "y"));
          int mid = Json.I(e, "monsterId", no);
          if (mid < 1 || mid > MonsterData.Monsters.Length) mid = Mathf.Clamp(no, 1, MonsterData.Monsters.Length); // 그림이 있는 1~10만
          var dto = new EnemyDto
          {
            id = Json.S(e, "id"), monsterId = mid, name = Json.S(e, "name", MonsterName(mid)), hp = Json.I(e, "hp"), maxHp = Json.I(e, "maxHp", 1),
            x = pos.x, y = pos.y, alive = Json.B(e, "alive"), mini = Json.B(e, "mini"), boss = Json.B(e, "boss"), stunned = Json.B(e, "stunned"),
            direction = Json.S(e, "direction", "down"), phase = Json.S(e, "phase"),
            act = ToAct(Json.Get(e, "act")), tele = ToTele(Json.GetO(e, "tele")),
          };
          if (dto.tele != null && !Json.Has(Json.Get(e, "tele"), "progress")) dto.tele.progress = TeleProgress(dto.act);
          dto.direction = EnemyFacing(dto.id, pos, dto.direction, dto.act == null && dto.phase == "chase");
          s.enemies.Add(dto);
        }

      // 합동 필살기: coop { gauge, effect { comboId, ownerId, elapsed, phase, cx, cy, tx, ty } }
      var classes = new HashSet<string>();
      if (players != null) foreach (var p in players) { var c = Json.S(p, "classId"); if (!string.IsNullOrEmpty(c) && c != "unassigned") classes.Add(c); }
      s.comboUnlocked = players != null && players.Count == 4 && classes.Count == 4;
      var coop = Json.GetO(d, "coop");
      s.comboGauge = Json.F(coop, "gauge");
      var fx = Json.GetO(coop, "effect");
      if (fx != null)
      {
        var c0 = ToClient(Json.F(fx, "cx"), Json.F(fx, "cy"));
        var t0 = ToClient(Json.F(fx, "tx"), Json.F(fx, "ty"));
        s.combo = new ComboDto { comboId = Json.S(fx, "comboId"), ownerId = Json.S(fx, "ownerId"), phase = Json.S(fx, "phase", "guard"), elapsed = Json.F(fx, "elapsed"),
          cx = c0.x, cy = c0.y, tx = t0.x, ty = t0.y, hasTarget = Json.Has(fx, "tx") && Json.Get(fx, "tx") != null };
      }

      // 상자: 열기 전에는 스냅샷으로 모습만, 열린 뒤 연출은 loot:result / loot:dropped 이벤트가 맡음
      if (chestPos != null && phase == "loot" && !practice && stage % 10 != 0)
      {
        var cp = ToClient(Json.F(chestPos, "x"), Json.F(chestPos, "y"));
        string rarity = Json.S(Json.GetO(groundDrop, "weapon"), "rarity", "COMMON");
        s.reward = new RewardDto { rewardId = attemptId, kind = stage <= 4 ? "CLASS" : "ITEM", x = cp.x, y = cp.y, opened = false, rarity = rarity };
      }

      if (lastSelf != null)
      {
        s.self = new SelfDto { playerId = PlayerId };
        var inv = Json.GetA(lastSelf, "inventory");
        // 서버는 장착한 무기도 가방 목록에 남겨 둠 → 장착 중인 것은 빼고 보여 줌 (오프라인과 같게)
        string equipped = Json.S(Json.GetO(lastSelf, "weapon"), "inventoryId");
        var pending = Json.GetA(lastSelf, "cards");
        if (pending != null && pending.Count > 0) s.self.augment = BuildOffer(pending); // 없으면 HUD 가 카드 창을 바로 닫아 버림
        if (inv != null) foreach (var w in inv) { string iid = Json.S(w, "inventoryId"); if (iid != null && iid == equipped) continue; var it = ToItem(w, iid); if (it != null) s.self.inventory.Add(it); }
      }
      Fire(Ev.Snapshot, s);
    }

    // 서버는 걸을 때도 공격할 방향(대상 쪽)을 줘서, 대상을 지나쳐 반대편으로 돌아갈 때 뒷걸음질(문워크)처럼 보임
    // → 오프라인과 같이: 걷는 중이면 실제 이동 방향을 보고, 공격·대기 중이면 서버 방향을 그대로 씀
    string EnemyFacing(string id, Vector2 pos, string serverDir, bool walking)
    {
      string key = "e:" + id; Vector2 prev; string was;
      string dir = serverDir;
      if (walking && lastPos.TryGetValue(key, out prev))
      {
        var dv = pos - prev;
        if (dv.sqrMagnitude > 0.0004f) dir = Mathf.Abs(dv.x) >= Mathf.Abs(dv.y) ? (dv.x > 0 ? "right" : "left") : (dv.y > 0 ? "up" : "down");
        else if (lastFacing.TryGetValue(key, out was)) dir = was;
      }
      lastPos[key] = pos; lastFacing[key] = dir;
      return dir;
    }

    // 서버는 좌우(face)만 줌 → 위아래는 이동 방향으로 추정
    string Facing(string id, Vector2 pos, int face)
    {
      string dir = face < 0 ? "left" : "right";
      Vector2 prev; string was;
      if (lastPos.TryGetValue(id, out prev))
      {
        var dv = pos - prev;
        if (dv.sqrMagnitude > 0.0004f) dir = Mathf.Abs(dv.y) > Mathf.Abs(dv.x) * 1.2f ? (dv.y > 0 ? "up" : "down") : (dv.x < 0 ? "left" : "right");
        else if (lastFacing.TryGetValue(id, out was)) dir = was;
      }
      lastPos[id] = pos; lastFacing[id] = dir;
      return dir;
    }

    List<SkillSlotDto> Skills(List<object> skills, Dictionary<string, object> cd)
    {
      var list = new List<SkillSlotDto>();
      if (skills == null) return list;
      foreach (var k in skills)
      {
        string slot = Json.S(k, "slot"); if (slot == null) continue;
        int id = Json.I(k, "skillId"); bool evo = Json.B(k, "isEvolved");
        var def = SkillData.Find(id, evo) ?? SkillData.Find(id, false);
        int remain = cd != null ? (int)(Json.D(cd, slot) * 1000) : 0;
        // 서버는 남은 시간만 줌 → 이번 쿨에서 본 가장 큰 값을 전체 쿨로 씀
        int mx; maxCd.TryGetValue(slot, out mx);
        if (remain == 0) mx = 0; else if (remain > mx) mx = remain;
        maxCd[slot] = mx;
        list.Add(new SkillSlotDto { slot = slot, skillId = id, isEvolved = evo, name = def != null ? def.name : "스킬 " + id, remainingMs = remain, cooldownMs = Math.Max(1, mx), mpCost = def != null ? (int)def.mp : 0 });
      }
      return list;
    }

    void SkillsChanged(List<object> skills)
    {
      if (skills == null) return;
      var before = lastSkills; lastSkills = skills;
      foreach (var k in skills)
      {
        int id = Json.I(k, "skillId"); string slot = Json.S(k, "slot"); bool evo = Json.B(k, "isEvolved"); int lv = Json.I(k, "skillLevel", 1);
        object old = null;
        if (before != null) foreach (var b in before) if (Json.I(b, "skillId") == id) { old = b; break; }
        bool changed = old == null || Json.S(old, "slot") != slot || Json.B(old, "isEvolved") != evo || Json.I(old, "skillLevel", 1) != lv;
        if (changed && slot != null) Fire(Ev.SkillChanged, new SkillChangedEv { playerId = PlayerId, slot = slot, skillId = id, isEvolved = evo });
      }
    }

    void LootResult(object d)
    {
      string kind = Json.S(d, "kind"); string rid = Json.S(d, "recipientId"), opener = Json.S(d, "openedBy");
      if (kind == "CLASS")
      {
        int cid = ClassData.Id(Json.S(d, "classId") ?? "");
        if (rid != null) classHold[rid] = clock + AwakenSwapAt;
        var ev = new RewardClaimedEv { rewardId = attemptId, kind = "CLASS", openerId = opener, recipientId = rid };
        ev.classId = cid > 0 ? (int?)cid : null;
        Fire(Ev.RewardClaimed, ev);
      }
      else if (kind == "ITEM")
      {
        var item = ToItem(Json.Get(d, "weapon"), Json.S(d, "inventoryId"));
        if (item == null || rid == null) return;
        if (groundDrop == null) Fire(Ev.RewardOpened, new RewardOpenedEv { rewardId = attemptId, openerId = opener, item = item }); // 바닥 단계 없이 바로 지급된 경우
        Fire(Ev.RewardClaimed, new RewardClaimedEv { rewardId = attemptId, kind = "ITEM", openerId = opener, recipientId = rid, itemId = item.itemId, item = item });
      }
    }

    void LevelUp(object d)
    {
      var lv = new LevelUpEv { level = Json.I(d, "level") }; lv.playerIds.Add(PlayerId);
      Fire(Ev.LevelUp, lv);
      var cards = Json.GetA(d, "cards"); if (cards == null) return;
      if (lastSelf is Dictionary<string, object>) ((Dictionary<string, object>)lastSelf)["cards"] = cards;
      else lastSelf = Json.Obj("cards", cards);
      Fire(Ev.AugmentReady, new AugmentReadyEv { playerId = PlayerId, offer = BuildOffer(cards) });
    }

    // 카드 3장 → 증강 선택지. 스냅샷 self.cards 로도 매번 만들어서 HUD 가 "아직 고를 카드가 있음"을 알게 함
    AugmentOfferDto BuildOffer(List<object> cards)
    {
      var offer = new AugmentOfferDto { offerId = attemptId };
      for (int i = 0; i < cards.Count; i++)
      {
        var c = cards[i]; string kind = Json.S(c, "kind"); int sid = Json.I(c, "skillId");
        string slot = kind == "LEARN" ? (EmptySlot() ?? "Q") : OwnedSlot(sid) ?? "Q";
        string name = Json.S(c, "name", "스킬") + (kind == "UPGRADE" ? " Lv." + Json.I(c, "skillLevel") : "");
        offer.options.Add(new AugmentOptionDto { optionId = i.ToString(), skillId = sid, isEvolved = kind == "EVOLVE", name = name, slot = slot });
      }
      return offer;
    }

    string OwnedSlot(int skillId)
    {
      if (lastSkills == null) return null;
      foreach (var s in lastSkills) if (Json.I(s, "skillId") == skillId) return Json.S(s, "slot");
      return null;
    }

    ItemDto FindInventory(string inv)
    {
      var list = Json.GetA(lastSelf, "inventory"); if (list == null) return null;
      foreach (var w in list) if (Json.S(w, "inventoryId") == inv) return ToItem(w, inv);
      return null;
    }

    static ItemDto ToItem(object w, string inventoryId)
    {
      if (w == null) return null;
      return new ItemDto
      {
        inventoryId = inventoryId ?? Json.S(w, "inventoryId"), itemId = Json.I(w, "weaponDefId", Json.I(w, "itemId")), classId = ClassData.Id(Json.S(w, "classId") ?? ""),
        name = Json.S(w, "name", "무기"), rarity = Json.S(w, "rarity", "COMMON"), atk = Json.I(w, "atk"),
      };
    }

    // ───────── 변환 ─────────
    // 서버 px(y-아래) → 클라이언트 타일(y-위)
    static Vector2 ToClient(float x, float y) { return new Vector2(x / Px.PPU, (Px.MapH - y) / Px.PPU); }

    static ActDto ToAct(object a)
    {
      if (a == null) return null;
      var p = ToClient(Json.F(a, "tx"), Json.F(a, "ty"));
      return new ActDto
      {
        sk = Json.I(a, "sk"), basic = Json.B(a, "basic"), t = Json.F(a, "t"), d = Json.I(a, "d"),
        ux = Json.F(a, "ux"), uy = -Json.F(a, "uy"), tx = p.x, ty = p.y, fs = Json.F(a, "fs", 1),
      };
    }

    static TeleDto ToTele(Dictionary<string, object> t)
    {
      if (t == null) return null;
      var o = new TeleDto { shape = Json.S(t, "shape", "cast"), progress = Json.F(t, "progress") };
      if (Json.Has(t, "x")) { var p = ToClient(Json.F(t, "x"), Json.F(t, "y")); o.x = p.x; o.y = p.y; }
      o.r = Json.F(t, "r") / Px.PPU; o.len = Json.F(t, "len") / Px.PPU; o.width = Json.F(t, "width") / Px.PPU;
      var angles = Json.GetA(t, "angles"); if (angles != null) foreach (var a in angles) o.angles.Add(-(float)(double)a);
      var pts = Json.GetA(t, "pts");
      if (pts != null) foreach (var c in pts) { var p = ToClient(Json.F(c, "x"), Json.F(c, "y")); o.pts.Add(new CircleDto { x = p.x, y = p.y, r = Json.F(c, "r") / Px.PPU }); }
      return o;
    }

    // 서버가 진행도를 아직 안 준 첫 프레임: 공격 경과 시간 ÷ 첫 판정 시각
    static float TeleProgress(ActDto a)
    {
      if (a == null || a.sk < 0 || a.sk >= MonsterData.Skills.Length) return 0;
      var info = MonsterData.Skills[a.sk];
      float dur = a.basic ? MonsterData.BasicDur : info.dur, firstHit = MonsterData.BasicHit;
      if (!a.basic && info.mon >= 0 && info.mon < MonsterData.Monsters.Length && MonsterData.Monsters[info.mon].skills != null)
        foreach (var sd in MonsterData.Monsters[info.mon].skills)
          if (sd.sk == a.sk && sd.hits != null && sd.hits.Length > 0) { firstHit = sd.hits[0].p; break; }
      return Mathf.Clamp01(a.t / Mathf.Max(0.05f, dur * firstHit));
    }

    static string Label(int st) { return ((st - 1) / 10 + 1) + "-" + ((st - 1) % 10 + 1); }
    static string MonsterName(int no)
    {
      foreach (var m in MonsterData.Monsters) if (m.n == no) return m.name;
      return "몬스터";
    }
  }
}
