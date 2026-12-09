// 서버 ↔ 클라이언트 메시지 형식.
// 서버 기능 정의서 V1.1 07장 규약을 따름: camelCase, BIGINT ID·version·eventSeq = string, 마스터 ID(classId·itemId·skillId·monsterId) = 숫자,
// 좌표 = 맵 로컬 타일 좌표(원점 왼쪽 아래, +Y 위, 1 = 1타일 = 32px), 시간 = ms, 무직 classId = null.
// ★ 표시는 WASD 조작·스테이지당 1마리 결정으로 생긴 [변경 제안] — 서버팀(B)과 합의 필요.
using System;
using System.Collections.Generic;

namespace TLR.Net
{
  public static class Ev
  {
    // C → S
    public const string Ready = "ready", StartRun = "start_run", Retry = "retry", Chat = "chat";
    public const string MoveDir = "move_dir";           // ★ 정의서 move{x,y}(목적지) → WASD 방향
    public const string BasicAttack = "basic_attack";   // ★ targetId → 조준 각도 angle
    public const string CastSkill = "cast_skill";       // slot(Q/E/C/R), targetX, targetY
    public const string RewardOpen = "reward_open";     // REST POST /runs/{runId}/rewards/{rewardId}/open 과 같은 의미 (걸어가서 열기)
    public const string LootPickup = "loot_pickup";     // ★ 상자에서 나온 무기 줍기
    public const string Equip = "equip";               // REST POST /runs/{runId}/inventory/{inventoryId}/equip
    public const string AugmentSelect = "augment_select"; // REST POST /runs/{runId}/augments/{offerId}/select
    public const string ComboStart = "combo_start";     // 합동 필살기 (G) — 서버 combo_start
    public const string DebugSkip = "debug_skip", DebugAugment = "debug_augment", DebugCombo = "debug_combo"; // 목 서버 전용

    // S → C
    public const string RunState = "run_state", Snapshot = "snapshot", Damage = "damage", Heal = "heal", Attack = "attack";
    public const string SkillCast = "skill_cast", MonsterAction = "monster_action", StageCleared = "stage_cleared", StageFailed = "stage_failed";
    public const string Advance = "advance", RewardClaimed = "reward_claimed", RewardOpened = "reward_opened", LevelUp = "level_up";
    public const string AugmentReady = "augment_ready", SkillChanged = "skill_changed", Equipped = "equipped", Error = "error";
    public const string BossEnrage = "boss_enrage", BossSummon = "boss_summon";
    public const string ComboStarted = "combo_started", ComboResolved = "combo_resolved";
    public const string RunEnded = "run_ended"; // 서버 game:over (한 명이라도 나가면 레이드 종료) 또는 방이 닫힘
  }

  // ───────── 공통 상태 ─────────
  [Serializable] public class LobbySeat { public string id; public int seatNo; public string nickname; public bool ready; public bool isBot; }

  [Serializable]
  public class RunStateEv
  {
    public string runId, roomCode, status, hostId, version; // status: LOBBY READY COMBAT REWARD FAILED COMPLETED
    public List<LobbySeat> players = new List<LobbySeat>();
  }

  [Serializable] public class StageDto { public int stageId, tier, stageNo; public string label, title; public bool practice; }

  [Serializable]
  public class ItemDto
  {
    public string inventoryId; // 인스턴스 ID (BIGINT → string)
    public int itemId;         // DB items.id
    public int classId;
    public string name, rarity;
    public int atk;
  }

  [Serializable] public class SkillSlotDto { public string slot; public int skillId; public bool isEvolved; public string name; public int remainingMs, cooldownMs, mpCost; }
  [Serializable] public class StatusDto { public int shield; public bool dr, invuln, buff; public string link; }

  [Serializable]
  public class PlayerDto
  {
    public string id, nickname, direction; // direction: up/down/left/right
    public int seatNo, level, hp, maxHp, maxMp;
    [NonSerialized] public int? classId;                   // null = 무직
    public float x, y, mp;
    public bool moving, alive, isBot;
    public ItemDto weapon;
    public List<SkillSlotDto> skills = new List<SkillSlotDto>();
    public StatusDto status = new StatusDto();
    public PlayerDto Copy() { return (PlayerDto)MemberwiseClone(); }
  }

  [Serializable] public class ActDto { public int sk; public bool basic; public float t; public int d; public float ux, uy, tx, ty; public float fs = 1; } // ux,uy: Y-위 기준 단위벡터
  [Serializable] public class CircleDto { public float x, y, r; }

  // 전조(맞는 범위) — 그려지는 영역 = 판정 영역
  [Serializable]
  public class TeleDto
  {
    public string shape; // cone / circle / circles / lines / cast
    public float x, y, r, angle, range, half, len, width, progress;
    public List<float> angles = new List<float>();
    public List<CircleDto> pts = new List<CircleDto>();
  }

  [Serializable]
  public class EnemyDto
  {
    public string id, name, direction, phase, taunted;
    public int monsterId, hp, maxHp; // monsterId = DB monsters.id (1단계 = 1~10)
    public float x, y;
    public bool alive, mini, boss, stunned, dot;
    public ActDto act;
    public TeleDto tele;
    public EnemyDto Copy() { return (EnemyDto)MemberwiseClone(); }
  }

  [Serializable]
  public class RewardDto
  {
    public string rewardId, kind; // CLASS / ITEM
    public float x, y;
    public bool opened;
    public string openerId, recipientId, rarity, takenBy;
    [NonSerialized] public int? classId;
    public ItemDto item;
  }

  [Serializable] public class AugmentOptionDto { public string optionId, slot; public int skillId; public bool isEvolved; public string name; }
  [Serializable] public class AugmentOfferDto { public string offerId; public List<AugmentOptionDto> options = new List<AugmentOptionDto>(); }

  [Serializable]
  public class SelfDto // 본인 전용 데이터 (인벤토리·증강 후보)
  {
    public string playerId;
    public List<ItemDto> inventory = new List<ItemDto>();
    public AugmentOfferDto augment;
  }

  [Serializable]
  public class SnapshotDto
  {
    public string type = "snapshot", runId, attemptId, eventSeq, status;
    public int tick;
    public long serverTime;
    public float comboGauge;   // 합동 필살기 게이지 0~100 (네 직업이 모두 모였을 때만 참)
    public bool comboUnlocked; // 파티 4명이 서로 다른 직업 4개를 모두 가짐
    public ComboDto combo;     // 진행 중인 합동 필살기 (없으면 null)
    public StageDto stage;
    public List<PlayerDto> players = new List<PlayerDto>();
    public List<EnemyDto> enemies = new List<EnemyDto>();
    public RewardDto reward;
    public SelfDto self;
  }

  // 합동 필살기 진행 상태. 좌표는 클라이언트 타일 좌표. phase: guard(절대방어·결속) → fire(광선). 서버 시간표: 광선 2.4초, 피해 3.3초, 끝 4.6초
  [Serializable] public class ComboDto { public string comboId, ownerId, phase; public float elapsed, cx, cy, tx, ty; public bool hasTarget; }
  [Serializable] public class RunEndEv { public string result, message; }
  [Serializable] public class ComboEv { public string comboId, ownerId; public bool success; public int durationMs; }

  // ───────── 이벤트 ─────────
  [Serializable] public class DamageEv { public string sourceId, targetId; public int amount, hpAfter, hit; public bool crit; }
  [Serializable] public class HealEv { public string sourceId, targetId, kind; public int amount; } // kind: hp / mp / shield
  [Serializable] public class AttackEv { public string attackerId, targetId; public int hit; public float angle; } // hit 0 = 모션 시작
  [Serializable] public class SkillCastEv { public string playerId, slot; public int skillId; public bool isEvolved; public float x, y, aim; public bool flip; } // aim: 조준 기울기(rad, -0.35~0.35)
  [Serializable] public class MonsterActionEv { public string enemyId; public ActDto act; }
  [Serializable] public class StageEv { public string attemptId, label; public int stageId; }
  [Serializable] public class RewardClaimedEv { public string rewardId, kind, openerId, recipientId; [NonSerialized] public int? classId; public int itemId; public ItemDto item; public string version; }
  [Serializable] public class RewardOpenedEv { public string rewardId, openerId; public ItemDto item; } // ★ 무기 상자: 열림(아직 아무 가방에도 없음)
  [Serializable] public class LevelUpEv { public int level; public List<string> playerIds = new List<string>(); }
  [Serializable] public class AugmentReadyEv { public string playerId; public AugmentOfferDto offer; }
  [Serializable] public class SkillChangedEv { public string playerId, slot; public int skillId; public bool isEvolved; }
  [Serializable] public class EquippedEv { public string playerId; public ItemDto item; }
  [Serializable] public class ErrorEv { public string code, message, playerId, slot; public int seq; }
  [Serializable] public class ChatEv { public string playerId, nickname, message; }
  [Serializable] public class BossEv { public string enemyId, name; public List<string> ids = new List<string>(); }

  // ───────── 명령 ─────────
  [Serializable] public class ReadyCmd { public bool ready; }
  [Serializable] public class MoveDirCmd { public string attemptId; public int seq; public float x, y; }
  [Serializable] public class BasicAttackCmd { public string attemptId; public int seq; public float angle; public bool hasTarget; public float targetX, targetY; } // angle: Y-위 기준 라디안, target: 마우스 위치(타일 좌표)
  [Serializable] public class CastSkillCmd { public string attemptId; public int seq; public string slot; public float targetX, targetY; }
  [Serializable] public class RewardCmd { public string rewardId; }
  [Serializable] public class EquipCmd { public string inventoryId; }
  [Serializable] public class AugmentSelectCmd { public string offerId, optionId; }
  [Serializable] public class ChatCmd { public string message; }
  [Serializable] public class DebugSkipCmd { public bool clearOnly; }

  public interface INetworkClient : IDisposable
  {
    string PlayerId { get; }
    string Mode { get; }
    event Action<string, object> OnEvent; // (이벤트 이름, DTO)
    void Send(string type, object payload);
    void Tick(float dt);                  // 메인 스레드 Update 에서 호출 (소켓 콜백은 큐에 넣었다가 여기서 처리)
  }
}
