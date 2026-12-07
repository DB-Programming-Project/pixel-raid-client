// 실서버(pixel-raid-server, Socket.IO) 연결. 목 서버와 같은 INetworkClient 라서 게임 코드는 그대로 쓴다.
// 서버 이벤트 이름·필드는 서버 것을 그대로 쓰고, 여기서 클라이언트 내부 형식(Protocol.cs)으로 바꾼다.
// 서버 경기장을 px로 받고 Unity 렌더러 경계에서 타일 좌표로 변환한다.
using System;
using System.Collections.Generic;
using TLR.Data;
using UnityEngine;

namespace TLR.Net
{
  public class RoomInfo { public string roomId, title, host; public int members, maxMembers; }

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
    string roomId, hostId, attemptId, phase;
    int stage = 1, seq;
    readonly Dictionary<string, string> nicks = new Dictionary<string, string>();
    readonly List<string> seatOrder = new List<string>();
    Action pendingJoin;

    // 최근 서버 상태 (서버 좌표 그대로)
    float myX = 800, myY = 690; bool haveMe;
    Vector2 moveDir;
    Dictionary<string, object> chestPos; object lastReward;
    TeleDto bossTele; float bossTeleUntil, bossTeleWarn, bossTeleStart;
    readonly Dictionary<string, int> maxCd = new Dictionary<string, int>();
    float clock, reconnectUntil, nextReconnect;
    bool disposed;

    public OnlineClient(string serverUrl, string token)
    {
      ServerUrl = serverUrl.Trim().TrimEnd('/'); Token = token.Trim();
      var claims = Rest.DecodeJwt(Token);
      PlayerId = Json.S(claims, "userId") ?? Json.S(claims, "sub") ?? "?";
      Nickname = Json.S(claims, "nickname") ?? "플레이어";
      sock.OnConnected += () => {
        if (reconnectUntil > 0 && roomId != null) {
          sock.Emit("room:join", Json.Obj("roomId", roomId), res => {
            if (!Json.B(res, "ok")) {
              reconnectUntil = 0;
              OnDisconnected?.Invoke(Rest.ErrorMessage(res) ?? "재접속에 실패했습니다.");
              return;
            }
            var data = Json.Get(res, "data");
            attemptId = Json.S(data, "attemptId", attemptId);
            seq = Math.Max(seq, Json.I(data, "nextSeq", 0));
            reconnectUntil = 0;
            Notice("레이드에 다시 연결되었습니다.");
          });
          return;
        }
        var join = pendingJoin; pendingJoin = null; join?.Invoke();
      };
      sock.OnDisconnected += why => {
        if (disposed) return;
        if (roomId == null || attemptId == null) { OnDisconnected?.Invoke(why); return; }
        if (reconnectUntil == 0) {
          reconnectUntil = clock + 29;
          haveMe = false;
          Notice("레이드에 다시 연결하는 중입니다.");
        }
        nextReconnect = clock + 1;
      };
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
            list.Add(new RoomInfo { roomId = Json.S(r, "roomId"), title = Json.S(r, "title", "방"), host = Json.S(r, "hostNickname", ""), members = Json.I(r, "members"), maxMembers = Json.I(r, "maxMembers", 4) });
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

    public void JoinRoom(string id, Action<string> done)
    {
      Action go = () => sock.Emit("room:join", Json.Obj("roomId", id), res =>
      {
        if (!Json.B(res, "ok")) { done(Rest.ErrorMessage(res) ?? "입장하지 못했습니다."); return; }
        roomId = id;
        var data = Json.Get(res, "data");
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
        case Ev.Ready: sock.Emit("lobby:ready", Json.Obj("ready", ((ReadyCmd)payload).ready), Ack("lobby:ready")); break;
        case Ev.StartRun: sock.Emit("game:start", Json.Obj(), Ack("game:start")); break;
        case Ev.Retry: sock.Emit("stage:retry", Json.Obj("attemptId", attemptId), Ack("stage:retry")); break;
        case Ev.Chat: sock.Emit("chat", Json.Obj("message", ((ChatCmd)payload).message), Ack("chat")); break;
        case Ev.MoveDir:
          {
            var c = (MoveDirCmd)payload; var d = new Vector2(c.x, c.y);
            if (d != moveDir) { moveDir = d; SendMove(); }
            break;
          }
        case Ev.BasicAttack:
          {
            var c = (BasicAttackCmd)payload; var a = ToServer(c.targetX, c.targetY);
            SendInput("input:attack", Json.Obj("aimX", (int)a.x, "aimY", (int)a.y));
            break;
          }
        case Ev.CastSkill:
          {
            var c = (CastSkillCmd)payload; var a = ToServer(c.targetX, c.targetY);
            SendInput("input:cast", Json.Obj("slot", ServerSlot(c.slot), "aimX", (int)a.x, "aimY", (int)a.y));
            break;
          }
        case Ev.RewardOpen: sock.Emit("chest:open", Json.Obj("attemptId", attemptId), Ack("chest:open")); break;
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
        case Ev.LootPickup:
          sock.Emit("loot:pickup", Json.Obj("attemptId", attemptId, "rewardId", ((RewardCmd)payload).rewardId), Ack("loot:pickup")); break;
      }
    }

    void SendInput(string ev, Dictionary<string, object> data)
    {
      if (!Connected || reconnectUntil > 0 || attemptId == null) return;
      data["attemptId"] = attemptId; data["seq"] = ++seq;
      sock.Emit(ev, data);
    }

    // Unity의 Y-위 방향을 서버의 Y-아래 방향으로 한 번 변환한다.
    void SendMove()
    {
      if (!haveMe) return;
      SendInput("input:move", Json.Obj("dx", Math.Sign(moveDir.x), "dy", -Math.Sign(moveDir.y)));
    }

    void PickCard(AugmentSelectCmd c)
    {
      int index; if (!int.TryParse(c.optionId, out index)) return;
      var cards = Json.A(Json.Get(lastSelf, "cards")); if (cards == null || index < 0 || index >= cards.Count) return;
      var card = cards[index];
      var data = Json.Obj("attemptId", attemptId, "index", index);
      if (Json.S(card, "kind") == "LEARN")
      {
        var slots = Json.GetA(card, "slots"); string pick = null;
        if (slots != null)
        {
          foreach (var s in slots) if (!SlotUsed(s as string)) { pick = s as string; break; }
          if (pick == null && slots.Count > 0) pick = slots[0] as string;
        }
        data["slot"] = pick;
      }
      sock.Emit("card:pick", data, Ack("card:pick"));
    }

    bool SlotUsed(string slot)
    {
      var skills = Json.GetA(lastSelf, "skills"); if (skills == null) return false;
      foreach (var s in skills) if (Json.S(s, "slot") == slot) return true;
      return false;
    }

    Action<object> Ack(string ev) { return res => { if (!Json.B(res, "ok")) Error(res); }; }
    void Error(object res) { Fire(Ev.Error, new ErrorEv { code = Json.S(Json.GetO(res, "error"), "code"), message = Rest.ErrorMessage(res) ?? "요청이 거절되었습니다.", playerId = PlayerId }); }
    void Fire(string type, object o) { OnEvent?.Invoke(type, o); }
    void Notice(string msg) { Fire(Ev.Chat, new ChatEv { playerId = null, nickname = "", message = msg }); }

    public void Tick(float dt)
    {
      clock += dt;
      sock.Tick();
      if (reconnectUntil > 0 && clock >= reconnectUntil) {
        reconnectUntil = 0;
        OnDisconnected?.Invoke("재접속 시간이 지났습니다.");
      } else if (reconnectUntil > 0 && nextReconnect > 0 && clock >= nextReconnect) {
        nextReconnect = 0;
        sock.Connect(ServerUrl, Token);
      }
    }

    public void Dispose()
    {
      disposed = true;
      if (roomId != null && sock.Connected) sock.Emit("room:leave", Json.Obj());
      sock.Dispose();
    }

    // ───────── 받기 (서버 이벤트 → 클라이언트 이벤트) ─────────
    object lastSelf;

    void Receive(string ev, object d)
    {
      switch (ev)
      {
        case "room:state": RoomState(d); break;
        case "game:snapshot": Snapshot(d); break;
        case "stage:start":
          {
            attemptId = Json.S(d, "attemptId", attemptId); stage = Json.I(d, "stage", stage);
            chestPos = null; lastReward = null; bossTele = null;
            Fire(Ev.Advance, new StageEv { attemptId = attemptId, stageId = stage, label = Label(stage) });
            break;
          }
        case "boss:dead": Fire(Ev.StageCleared, new StageEv { attemptId = attemptId, stageId = stage, label = Label(stage) }); bossTele = null; break;
        case "stage:failed": Fire(Ev.StageFailed, new StageEv { attemptId = attemptId, stageId = stage, label = Label(stage) }); break;
        case "chest:spawn": chestPos = Json.O(d); break;
        case "loot:result": LootResult(d); break;
        case "loot:dropped":
          chestPos = null;
          Fire(Ev.RewardOpened, new RewardOpenedEv { rewardId = Json.S(d, "rewardId"), item = ToItem(Json.Get(d, "weapon"), null) }); break;
        case "monster:action":
          Fire(Ev.MonsterAction, new MonsterActionEv { enemyId = Json.S(d, "enemyId"), act = ToAct(Json.Get(d, "act")) }); break;
        case "portal:open":
          {
            if (hostId == PlayerId) { Notice("다음 스테이지로 이동합니다."); sock.Emit("portal:enter", Json.Obj("attemptId", attemptId), Ack("portal:enter")); }
            else Notice("방장이 다음 스테이지로 이동합니다.");
            break;
          }
        case "player:levelup": LevelUp(d); break;
        case "fx:hit":
          {
            string target = Json.S(d, "target"); int amount = Json.I(d, "amount");
            if (Json.B(d, "heal")) Fire(Ev.Heal, new HealEv { targetId = target, kind = "hp", amount = amount });
            else Fire(Ev.Damage, new DamageEv { targetId = target == "boss" ? BossId : target, sourceId = Json.S(d, "sourceId", target == "boss" ? PlayerId : BossId), amount = amount, hpAfter = Json.I(d, "hpAfter", -1), hit = 1 });
            break;
          }
        case "fx:cast":
          {
            int skillId = Json.I(d, "skillDefId"); string uid = Json.S(d, "userId");
            float x = Json.F(d, "x"), y = Json.F(d, "y"), ax = Json.F(d, "aimX"), ay = Json.F(d, "aimY");
            bool flip = ax < x; float ang = Mathf.Atan2(-(ay - y), Mathf.Abs(ax - x) < 1 ? 1 : Mathf.Abs(ax - x));
            var p = ToClient(x, y);
            Fire(Ev.SkillCast, new SkillCastEv { playerId = uid, slot = ClientSlot(Json.S(d, "slot")), skillId = skillId, isEvolved = Json.B(d, "evolved"), x = p.x, y = p.y, aim = -Json.F(d, "aim", -Mathf.Clamp(ang, -0.35f, 0.35f)), flip = Json.B(d, "flip", flip) });
            break;
          }
        case "boss:attack":
          {
            float warn = Json.F(d, "warn"), act = Json.F(d, "act"), range = Json.F(d, "range"), ang = Json.F(d, "angle");
            var p = ToClient(Json.F(d, "x"), Json.F(d, "y"));
            string kind = Json.S(d, "kind");
            bossTele = kind == "fire"
              ? new TeleDto { shape = "cone", x = p.x, y = p.y, angle = -ang, range = range * RScale / 32f, half = Mathf.PI / 6 }
              : new TeleDto { shape = "circle", x = p.x, y = p.y, r = range * RScale / 32f };
            bossTeleStart = clock; bossTeleWarn = Mathf.Max(0.1f, warn); bossTeleUntil = clock + warn + act;
            break;
          }
        case "chat":
          {
            string uid = Json.S(d, "userId");
            Fire(Ev.Chat, new ChatEv { playerId = uid, nickname = Json.S(d, "nick", "?"), message = Json.S(d, "message", "") });
            break;
          }
        case "error": Fire(Ev.Error, new ErrorEv { code = Json.S(d, "code"), message = Json.S(d, "message", "오류"), playerId = PlayerId }); break;
        case "game:over":
          {
            string r = Json.S(d, "result"); Notice(r == "quit" ? "누군가 나가서 레이드가 끝났습니다." : "레이드 종료 (" + r + ")");
            break;
          }
      }
    }

    void RoomState(object d)
    {
      hostId = Json.S(d, "hostUserId");
      string status = Json.S(d, "status");
      var ev = new RunStateEv { runId = Json.S(d, "roomId"), roomCode = Json.S(d, "roomId"), hostId = hostId, status = status == "playing" ? "COMBAT" : "LOBBY" };
      var members = Json.GetA(d, "members");
      seatOrder.Clear();
      if (members != null)
        for (int i = 0; i < members.Count; i++)
        {
          var m = members[i]; string id = Json.S(m, "userId"); string nick = Json.S(m, "nickname", "?");
          nicks[id] = nick; seatOrder.Add(id);
          ev.players.Add(new LobbySeat { id = id, seatNo = i, nickname = nick, ready = Json.B(m, "ready"), isBot = false });
        }
      Fire(Ev.RunState, ev);
    }

    void Snapshot(object d)
    {
      attemptId = Json.S(d, "attemptId", attemptId); stage = Json.I(d, "stage", stage); phase = Json.S(d, "phase");
      var s = new SnapshotDto { runId = roomId, attemptId = attemptId, tick = Json.I(d, "tick"), serverTime = (long)(Json.D(d, "t") * 1000) };
      s.status = phase == "combat" ? "COMBAT" : phase == "failed" ? "FAILED" : phase == "ending" ? "COMPLETED" : "REWARD";
      int tier = (stage - 1) / 10 + 1, no = (stage - 1) % 10 + 1;
      s.stage = new StageDto { stageId = stage, tier = tier, stageNo = no, label = Label(stage), title = MonsterName(stage) };

      var players = Json.GetA(d, "players");
      if (players != null)
        foreach (var p in players)
        {
          string id = Json.S(p, "id"); float sx = Json.F(p, "x"), sy = Json.F(p, "y");
          var pos = ToClient(sx, sy);
          int hp = Json.I(p, "hp"), cid = ClassData.Id(Json.S(p, "classId") ?? "");
          bool hasMp = Json.Get(p, "mp") != null;
          var dto = new PlayerDto
          {
            id = id, nickname = nicks.ContainsKey(id) ? nicks[id] : "플레이어", seatNo = Math.Max(0, seatOrder.IndexOf(id)),
            level = Json.I(p, "lv", 1), hp = hp, maxHp = Json.I(p, "maxHp", 100), mp = hasMp ? Json.F(p, "mp") : 0, maxMp = hasMp ? Json.I(p, "maxMp", 100) : 0,
            x = pos.x, y = pos.y, moving = Json.S(p, "anim") == "walk", alive = hp > 0, direction = Json.I(p, "face", 1) < 0 ? "left" : "right",
          };
          dto.classId = cid > 0 ? (int?)cid : null;
          if (id == PlayerId)
          {
            myX = sx; myY = sy; haveMe = true; lastSelf = p;
            dto.weapon = ToItem(Json.Get(p, "weapon"), null);
            dto.skills = Skills(p);
          }
          s.players.Add(dto);
        }

      var enemies = Json.GetA(d, "enemies");
      if (enemies != null)
        foreach (var enemy in enemies)
        {
          var pos = ToClient(Json.F(enemy, "x"), Json.F(enemy, "y"));
          string monsterPhase = Json.S(enemy, "phase");
          s.enemies.Add(new EnemyDto {
            id = Json.S(enemy, "id"), monsterId = Json.I(enemy, "monsterId"), name = Json.S(enemy, "name", MonsterName(stage)),
            hp = Json.I(enemy, "hp"), maxHp = Json.I(enemy, "maxHp"), x = pos.x, y = pos.y,
            alive = Json.B(enemy, "alive"), mini = Json.B(enemy, "mini"), boss = Json.B(enemy, "boss"),
            direction = Json.S(enemy, "direction", "down"), phase = monsterPhase == "warn" ? "windup" : monsterPhase,
            stunned = Json.B(enemy, "stunned"), act = ToAct(Json.Get(enemy, "act")), tele = ToTele(Json.Get(enemy, "tele")),
          });
        }
      var b = Json.GetO(d, "boss");
      if (enemies == null && b != null)
      {
        var pos = ToClient(Json.F(b, "x"), Json.F(b, "y"));
        int hp = Json.I(b, "hp"); string st = Json.S(b, "state");
        var e = new EnemyDto
        {
          id = BossId, monsterId = no, name = MonsterName(stage), hp = hp, maxHp = Json.I(b, "maxHp", 1), x = pos.x, y = pos.y,
          alive = hp > 0 && st != "dead", boss = Json.B(b, "isBoss"), direction = Dir8(Json.I(b, "dir")), phase = st == "warn" ? "windup" : st,
          stunned = Json.F(b, "stun") > 0,
        };
        if (bossTele != null && clock < bossTeleUntil && e.alive) { bossTele.progress = Mathf.Clamp01((clock - bossTeleStart) / bossTeleWarn); e.tele = bossTele; }
        s.enemies.Add(e);
      }

      // 상자: 열기 전 모습만 스냅샷으로, 열린 뒤 연출은 loot:result 이벤트가 맡음
      if (chestPos != null && (phase == "loot" || phase == "portal") && stage % 10 != 0)
      {
        var cp = ToClient(Json.F(chestPos, "x"), Json.F(chestPos, "y"));
        s.reward = new RewardDto { rewardId = attemptId, kind = stage <= 4 ? "CLASS" : "ITEM", x = cp.x, y = cp.y, opened = false, rarity = "COMMON" };
      }

      if (lastSelf != null)
      {
        s.self = new SelfDto { playerId = PlayerId };
        var inv = Json.GetA(lastSelf, "inventory");
        if (inv != null) foreach (var w in inv) { var it = ToItem(w, Json.S(w, "inventoryId")); if (it != null) s.self.inventory.Add(it); }
      }
      Fire(Ev.Snapshot, s);
    }

    static ActDto ToAct(object raw)
    {
      if (raw == null) return null;
      var target = ToClient(Json.F(raw, "tx"), Json.F(raw, "ty"));
      return new ActDto { sk = Json.I(raw, "sk"), basic = Json.B(raw, "basic"), t = Json.F(raw, "t"),
        d = Json.I(raw, "d"), ux = Json.F(raw, "ux"), uy = -Json.F(raw, "uy"), tx = target.x, ty = target.y,
        fs = Json.F(raw, "fs", 1) };
    }

    static TeleDto ToTele(object raw)
    {
      if (raw == null) return null;
      var origin = ToClient(Json.F(raw, "x"), Json.F(raw, "y"));
      var tele = new TeleDto { shape = Json.S(raw, "shape"), x = origin.x, y = origin.y,
        r = Json.F(raw, "r") / Px.PPU, len = Json.F(raw, "len") / Px.PPU,
        width = Json.F(raw, "width") / Px.PPU, progress = Json.F(raw, "progress") };
      var points = Json.GetA(raw, "pts");
      if (points != null) foreach (var p in points)
      {
        var pos = ToClient(Json.F(p, "x"), Json.F(p, "y"));
        tele.pts.Add(new CircleDto { x = pos.x, y = pos.y, r = Json.F(p, "r") / Px.PPU });
      }
      var angles = Json.GetA(raw, "angles");
      if (angles != null) foreach (var angle in angles) tele.angles.Add(-(float)Convert.ToDouble(angle));
      return tele;
    }

    List<SkillSlotDto> Skills(object p)
    {
      var list = new List<SkillSlotDto>();
      var skills = Json.GetA(p, "skills"); var cd = Json.GetO(p, "cd");
      if (skills == null) return list;
      foreach (var k in skills)
      {
        string slot = Json.S(k, "slot"); if (slot == null) continue;
        int id = Json.I(k, "skillId"); var def = SkillData.Find(id, Json.B(k, "isEvolved"));
        int remain = cd != null ? (int)(Json.D(cd, slot) * 1000) : 0;
        // 서버는 남은 시간만 줌 → 본 적 있는 가장 큰 값을 전체 쿨로 씀 (쿨이 끝나면 다음 시전 때 다시 잼)
        int mx; maxCd.TryGetValue(slot, out mx);
        if (remain == 0) mx = 0; else if (remain > mx) mx = remain;
        maxCd[slot] = mx;
        list.Add(new SkillSlotDto { slot = ClientSlot(slot), skillId = id, isEvolved = Json.B(k, "isEvolved"), name = def != null ? def.name : "스킬 " + id, remainingMs = remain, cooldownMs = Math.Max(1, mx), mpCost = def != null ? (int)def.mp : 0 });
      }
      return list;
    }

    void LootResult(object d)
    {
      lastReward = d;
      string kind = Json.S(d, "kind"); string rid = Json.S(d, "recipientId"), opener = Json.S(d, "openedBy");
      if (kind == "CLASS")
      {
        int cid = ClassData.Id(Json.S(d, "classId") ?? "");
        var ev = new RewardClaimedEv { rewardId = attemptId, kind = "CLASS", openerId = opener, recipientId = rid };
        ev.classId = cid > 0 ? (int?)cid : null;
        Fire(Ev.RewardClaimed, ev);
      }
      else if (kind == "ITEM")
      {
        var item = ToItem(Json.Get(d, "weapon"), Json.S(d, "inventoryId"));
        if (item == null) return;
        if (Json.S(d, "rewardId") == null) Fire(Ev.RewardOpened, new RewardOpenedEv { rewardId = attemptId, openerId = opener, item = item });
        Fire(Ev.RewardClaimed, new RewardClaimedEv { rewardId = Json.S(d, "rewardId", attemptId), kind = "ITEM", openerId = opener, recipientId = rid, itemId = item.itemId, item = item });
      }
    }

    void LevelUp(object d)
    {
      var lv = new LevelUpEv { level = Json.I(d, "level") }; lv.playerIds.Add(PlayerId);
      Fire(Ev.LevelUp, lv);
      var cards = Json.GetA(d, "cards"); if (cards == null) return;
      if (lastSelf is Dictionary<string, object>) ((Dictionary<string, object>)lastSelf)["cards"] = cards;
      else lastSelf = Json.Obj("cards", cards);
      var offer = new AugmentOfferDto { offerId = attemptId };
      for (int i = 0; i < cards.Count; i++)
      {
        var c = cards[i]; var slots = Json.GetA(c, "slots");
        bool learn = Json.S(c, "kind") == "LEARN";
        string name = Json.S(c, "name", "스킬") + (learn ? "" : " Lv." + Json.I(c, "skillLevel"));
        offer.options.Add(new AugmentOptionDto { optionId = i.ToString(), skillId = Json.I(c, "skillId"), isEvolved = Json.B(c, "isEvolved"), name = name, slot = slots != null && slots.Count > 0 ? ClientSlot(slots[0] as string) : "Q" });
      }
      Fire(Ev.AugmentReady, new AugmentReadyEv { playerId = PlayerId, offer = offer });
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
        inventoryId = inventoryId ?? Json.S(w, "inventoryId"), itemId = Json.I(w, "weaponDefId"), classId = ClassData.Id(Json.S(w, "classId") ?? ""),
        name = Json.S(w, "name", "무기"), rarity = Json.S(w, "rarity", "COMMON"), atk = Json.I(w, "atk"),
      };
    }

    // ───────── 변환 ─────────
    const string BossId = "boss";
    const float SX0 = 110, SX1 = 1170, SY0 = 205, SY1 = 610;                         // 서버 이동 범위
    const float CX0 = Mock.MockServer.ArenaX0, CX1 = Mock.MockServer.ArenaX1, CY0 = Mock.MockServer.ArenaY0, CY1 = Mock.MockServer.ArenaY1;
    const float RScale = 1f;

    // 서버 px → 클라이언트 타일 좌표(원점 왼쪽 아래, +Y 위)
    static Vector2 ToClient(float sx, float sy)
    {
      float cx = CX0 + (sx - SX0) * (CX1 - CX0) / (SX1 - SX0);
      float cy = CY0 + (sy - SY0) * (CY1 - CY0) / (SY1 - SY0);
      return new Vector2(cx / Px.PPU, (Px.MapH - cy) / Px.PPU);
    }

    // 클라이언트 타일 좌표 → 서버 px
    static Vector2 ToServer(float tx, float ty)
    {
      float cx = tx * Px.PPU, cy = Px.MapH - ty * Px.PPU;
      float sx = SX0 + (cx - CX0) * (SX1 - SX0) / (CX1 - CX0);
      float sy = SY0 + (cy - CY0) * (SY1 - SY0) / (CY1 - CY0);
      return new Vector2(Mathf.Clamp(Mathf.Round(sx), 0, 1280), Mathf.Clamp(Mathf.Round(sy), 0, 720));
    }

    static string ServerSlot(string c) { return c; }
    static string ClientSlot(string s) { return s; }
    static string Label(int st) { return ((st - 1) / 10 + 1) + "-" + ((st - 1) % 10 + 1); }
    static string MonsterName(int st)
    {
      int no = (st - 1) % 10 + 1;
      foreach (var m in MonsterData.Monsters) if (m.n == no) return m.name;
      return "몬스터";
    }
    // 서버 dir: 0=오른쪽부터 시계방향 8방향(y 아래가 +)
    static string Dir8(int d) { d = ((d % 8) + 8) % 8; return d == 2 ? "down" : d == 6 ? "up" : (d >= 3 && d <= 5) ? "left" : "right"; }
  }
}
