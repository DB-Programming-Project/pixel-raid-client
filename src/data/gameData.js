/* THE LAST RAID · 클라이언트 표시용 + 로컬 시뮬레이터용 게임 데이터
 * 출처: THE_LAST_RAID_DB.html (classes / items / skills / loot_weights / monster_families)
 * ⚠ 몬스터 HP·ATK·패턴은 DB에서 NULL(DRAFT) → 여기 값은 "임시(P0 테스트용)" 이며 B/기획 확정 시 교체.
 */
window.TLR = window.TLR || {};

TLR.DATA = (() => {
  const WORLD = { w: 960, h: 540, minX: 40, maxX: 920, minY: 150, maxY: 510 };

  // classes 테이블 (id, code, name) + 클라이언트 표시용 색/스탯(임시)
  const CLASSES = {
    swordsman: { id: 1, name: '검사',   color: '#ff6c75', hp: 170, mp: 60,  atk: 15, range: 62,  ranged: false, atkMs: 620, speed: 165 },
    mage:      { id: 2, name: '마법사', color: '#d18aff', hp: 115, mp: 140, atk: 17, range: 300, ranged: true,  atkMs: 800, speed: 150 },
    tank:      { id: 3, name: '탱커',   color: '#7edbff', hp: 250, mp: 60,  atk: 11, range: 60,  ranged: false, atkMs: 700, speed: 145 },
    archer:    { id: 4, name: '궁수',   color: '#aef568', hp: 125, mp: 60,  atk: 13, range: 330, ranged: true,  atkMs: 560, speed: 160 },
  };
  const CLASS_BY_ID = Object.fromEntries(Object.entries(CLASSES).map(([k, v]) => [v.id, k]));
  // 무직 용사(class_id = NULL): 원투 2타
  const NOVICE = { name: '무직', color: '#f2efe6', hp: 110, mp: 0, atk: 7, range: 48, ranged: false, punchMs: 900, hitAt: [200, 550], speed: 150 };
  const LEVEL_SCALE = 0.12; // 레벨당 +12% (임시)
  const ENEMY_DMG = 1.35;   // 적 공격력 전역 배수 (밸런스 조정용, 임시)

  // items 테이블 (무기 28종)
  const ITEMS = [
    [101,1,'강철 검','COMMON',{atk:10}],[102,1,'기사의 장검','COMMON',{atk:12,hp:10}],[103,1,'바람의 검','RARE',{atk:16,spd:10}],[104,1,'피의 검','RARE',{atk:14,vamp:5}],[105,1,'용살검','EPIC',{atk:28,crit:10}],[106,1,'폭풍 쌍검','EPIC',{atk:24,spd:12}],[107,1,'여명의 성검','LEGENDARY',{atk:45,crit:15,vamp:5}],
    [201,2,'견습생의 지팡이','COMMON',{atk:8}],[202,2,'떡갈나무 지팡이','COMMON',{atk:10,hp:10}],[203,2,'불꽃 지팡이','RARE',{atk:15,crit:5}],[204,2,'서리 마법봉','RARE',{atk:12,cdr:8}],[205,2,'대마도사의 지팡이','EPIC',{atk:25,cdr:10}],[206,2,'별빛 홀','EPIC',{atk:22,crit:12}],[207,2,'세계수 지팡이','LEGENDARY',{atk:40,cdr:15,hp:30}],
    [301,3,'철 방패','COMMON',{atk:6,hp:20}],[302,3,'떡갈나무 도끼','COMMON',{atk:10,hp:10}],[303,3,'가시 방패','RARE',{atk:12,hp:30}],[304,3,'전쟁 도끼','RARE',{atk:18,hp:15}],[305,3,'용비늘 방패','EPIC',{atk:18,hp:60}],[306,3,'파괴자의 도끼','EPIC',{atk:30,hp:30}],[307,3,'수호신의 방패','LEGENDARY',{atk:25,hp:100,cdr:10}],
    [401,4,'사냥꾼의 활','COMMON',{atk:9}],[402,4,'단궁','COMMON',{atk:8,spd:6}],[403,4,'엘프 장궁','RARE',{atk:16,crit:8}],[404,4,'독사의 활','RARE',{atk:14,cdr:8}],[405,4,'폭풍의 활','EPIC',{atk:26,spd:10}],[406,4,'매사냥꾼의 활','EPIC',{atk:22,crit:14}],[407,4,'천공의 활','LEGENDARY',{atk:42,crit:15,spd:10}],
  ].map(([id, classId, name, rarity, stats]) => ({ id, classId, cls: null, name, rarity, stats }));
  ITEMS.forEach(i => (i.cls = CLASS_BY_ID[i.classId]));
  const ITEM_BY_ID = Object.fromEntries(ITEMS.map(i => [i.id, i]));
  const RARITY = {
    COMMON: { name: '일반', color: '#c9cbd8' }, RARE: { name: '희귀', color: '#5fb6ff' },
    EPIC: { name: '영웅', color: '#c27bff' }, LEGENDARY: { name: '전설', color: '#ffb347' },
  };
  // loot_weights tier 1
  const LOOT_WEIGHTS = { COMMON: 55, RARE: 30, EPIC: 12, LEGENDARY: 3 };

  /* skills 테이블 → 실제 동작은 type(공통 실행기) + 파라미터로 정의.
   * type: dash | spin | cone | projectile | fan | heal_zone | taunt | leap_back | rain | shield_party | wave
   * mult: 공격력 배수(임시)  cd: cooldown_sec (DB 값)  mp: mp_cost (DB 값)
   */
  const SKILLS = {
    203: { cls: 'mage', name: '다크 오브', cd: 7, mp: 25, type: 'projectile', desc: '느리게 날아가는 흑마법 구체' },
    304: { cls: 'tank', name: '방패 돌진', cd: 6, mp: 0, type: 'dash', desc: '돌진 후 적중하면 기절' },
    306: { cls: 'tank', name: '피의 갈증', cd: 12, mp: 0, type: 'buff', desc: '6초 동안 준 피해의 25% 회복' },
    310: { cls: 'tank', name: '버서커 모드', cd: 45, mp: 0, type: 'buff', ult: true, desc: '공격력·이동속도 증가 및 피해 감소' },
    406: { cls: 'archer', name: '독화살', cd: 4, mp: 0, type: 'projectile', desc: '적중 시 6초 동안 지속 피해' },
    101: { cls: 'swordsman', name: '돌진 베기', evo: '섬광일섬', cd: 5, mp: 0, type: 'dash', mult: 2.2, dist: 170, desc: '순식간에 돌진하며 베기 (무적)' },
    102: { cls: 'swordsman', name: '회전베기', evo: '칼날 폭풍', cd: 6, mp: 0, type: 'spin', mult: 0.9, ticks: 4, radius: 95, desc: '1초간 빙글빙글 돌며 주변 연속 베기' },
    107: { cls: 'swordsman', name: '검기', evo: '천검', cd: 3, mp: 0, type: 'wave', mult: 1.8, speed: 520, pierce: true, desc: '초승달 검기를 날려 관통' },
    108: { cls: 'swordsman', name: '일섬', evo: '무명', cd: 10, mp: 0, type: 'dash', mult: 4.2, dist: 240, desc: '기를 모았다가 번개처럼 꿰뚫는 한 방' },
    110: { cls: 'swordsman', name: '천 개의 검', evo: '검신 강림', cd: 45, mp: 0, type: 'rain', mult: 1.3, count: 14, radius: 150, dur: 2.2, ult: true, desc: '검이 쏟아지고 마지막에 거대한 검이 꽂혀요' },
    201: { cls: 'mage', name: '파이어볼', evo: '메테오', cd: 2.5, mp: 10, type: 'projectile', mult: 2.3, speed: 420, aoe: 64, fx: 'fire', desc: '불덩이를 날려 폭발 + 화상' },
    205: { cls: 'mage', name: '힐링 서클', evo: '생명의 성역', cd: 12, mp: 25, type: 'heal_zone', heal: 0.07, radius: 95, dur: 5, desc: '발밑에 5초간 회복의 원을 깔아요' },
    202: { cls: 'mage', name: '체인 라이트닝', evo: '뇌신의 심판', cd: 5, mp: 18, type: 'rain', mult: 1.6, count: 3, radius: 40, dur: 0.9, fx: 'bolt', desc: '번개가 3번 연속으로 내리꽂혀요' },
    204: { cls: 'mage', name: '아이스 스피어', evo: '빙하 감옥', cd: 3.5, mp: 12, type: 'projectile', mult: 1.9, speed: 520, pierce: true, slow: 0.5, fx: 'ice', desc: '관통하는 고드름, 맞으면 느려져요' },
    209: { cls: 'mage', name: '원소 대폭주', evo: '아카식 레코드', cd: 45, mp: 50, type: 'rain', mult: 1.2, count: 16, radius: 170, dur: 3, fx: 'elemental', ult: true, desc: '불·번개·흑마법·얼음을 퍼부어요' },
    301: { cls: 'tank', name: '도발', evo: '절대 도발', cd: 8, mp: 0, type: 'taunt', radius: 230, dr: 0.25, dur: 4, desc: '적을 도발하고 4초간 받는 피해 -25%' },
    305: { cls: 'tank', name: '도끼 휘두르기', evo: '대회전 참격', cd: 3, mp: 0, type: 'cone', mult: 2.4, radius: 105, arc: 1.9, desc: '앞쪽을 크게 휘둘러 강한 피해' },
    308: { cls: 'tank', name: '대지 강타', evo: '지진', cd: 7, mp: 0, type: 'spin', mult: 2.0, ticks: 1, radius: 120, slow: 0.5, desc: '내려찍기, 충격파 + 둔화' },
    309: { cls: 'tank', name: '절대 방어', evo: '신의 방벽', cd: 40, mp: 0, type: 'shield_party', dr: 0.85, dur: 5, ult: true, desc: '5초간 거대한 방패로 파티 피해 -85%' },
    407: { cls: 'archer', name: '다발 사격', evo: '화살비', cd: 4, mp: 0, type: 'fan', mult: 1.2, count: 5, spread: 0.6, speed: 560, desc: '부채꼴로 화살 5발' },
    404: { cls: 'archer', name: '후방 도약', evo: '바람걸음', cd: 6, mp: 0, type: 'leap_back', mult: 1.8, dist: 130, desc: '뒤로 점프하며 공중에서 화살 발사' },
    401: { cls: 'archer', name: '관통 사격', evo: '레일 애로우', cd: 3, mp: 0, type: 'projectile', mult: 2.4, speed: 760, pierce: true, fx: 'arrow', desc: '아주 빠른 강화 화살이 관통' },
    408: { cls: 'archer', name: '폭탄 화살', evo: '집속탄', cd: 6, mp: 0, type: 'projectile', mult: 2.6, speed: 520, aoe: 80, fx: 'bomb', desc: '맞은 곳이 크게 폭발' },
    410: { cls: 'archer', name: '천공의 매', evo: '폭풍의 왕', cd: 40, mp: 0, type: 'rain', mult: 1.5, count: 10, radius: 160, dur: 3, fx: 'hawk', ult: true, desc: '거대한 매가 적에게 급강하' },
  };
  // [제안] 직업 획득 시 기본 지급 스킬 (Q, W). E/R 은 1-10 증강으로 획득.
  const STARTER_SKILLS = {
    swordsman: { Q: 101, W: 102 }, mage: { Q: 201, W: 205 },
    tank: { Q: 301, W: 305 }, archer: { Q: 407, W: 404 },
  };
  const AUGMENT_POOL = {
    swordsman: { E: [107, 108], R: [110] }, mage: { E: [202, 204], R: [209] },
    tank: { E: [308], R: [309] }, archer: { E: [401, 408], R: [410] },
  };

  /* Stage 1 해골 군단 (monster lab V11 기준 10종). kind = 시트 번호.
   * ai: melee | shield | archer | caster | charger | bomber | priest | knight | assassin | lord
   */
  const MONSTERS = {
    1:  { name: '해골 검사',   ai: 'melee',    hp: 80,  atk: 9,  speed: 78,  range: 52,  atkMs: 1200, scale: 0.78 },
    2:  { name: '해골 방패병', ai: 'shield',   hp: 150, atk: 9,  speed: 58,  range: 54,  atkMs: 1400, scale: 0.8, guard: 0.5 },
    3:  { name: '해골 궁수',   ai: 'archer',   hp: 65,  atk: 9,  speed: 70,  range: 260, atkMs: 1700, scale: 0.78 },
    4:  { name: '해골 마법사', ai: 'caster',   hp: 70,  atk: 12, speed: 62,  range: 240, atkMs: 2200, scale: 0.78 },
    5:  { name: '해골 돌격병', ai: 'charger',  hp: 110, atk: 14, speed: 72,  range: 56,  atkMs: 1300, scale: 0.8 },
    6:  { name: '해골 폭탄병', ai: 'bomber',   hp: 55,  atk: 26, speed: 96,  range: 46,  atkMs: 900,  scale: 0.78 },
    7:  { name: '해골 사제',   ai: 'priest',   hp: 95,  atk: 8,  speed: 58,  range: 220, atkMs: 2400, scale: 0.8 },
    8:  { name: '해골 기사',   ai: 'knight',   hp: 230, atk: 17, speed: 60,  range: 64,  atkMs: 1600, scale: 0.86 },
    9:  { name: '해골 암살자', ai: 'assassin', hp: 85,  atk: 13, speed: 120, range: 50,  atkMs: 900,  scale: 0.78 },
    10: { name: '해골 군주',   ai: 'lord',     hp: 3800, atk: 18, speed: 55, range: 80,  atkMs: 1500, scale: 1.25, boss: true },
  };
  // 기본 스킬명 (몬스터 랩 ENEMY SKILL EFFECTS)
  const MONSTER_SKILL = {
    1: '혈흔 삼연참', 2: '망자의 철벽진', 3: '처형의 삼시', 4: '삼혼 추적장', 5: '쌍아 관통',
    6: '연쇄 화약장', 7: '오망 혼령제', 8: '단층 파쇄', 9: '그림자 도륙',
  };
  const LORD_SKILLS = ['왕관포 · 영혼 수확', '왕의 형장 · 낙검', '적월 · 삼중 혈륜'];

  // stages 테이블 tier 1 (reward_type) + 스폰 구성(임시)
  const STAGES = [
    { no: 1,  reward: 'CLASS',   main: 1,  spawn: [[1, 5]] },
    { no: 2,  reward: 'CLASS',   main: 2,  spawn: [[2, 3], [1, 2]] },
    { no: 3,  reward: 'CLASS',   main: 3,  spawn: [[3, 4], [1, 2]] },
    { no: 4,  reward: 'CLASS',   main: 4,  spawn: [[4, 3], [2, 2], [1, 1]] },
    { no: 5,  reward: 'ITEM',    main: 5,  spawn: [[5, 4], [1, 2], [3, 1]] },
    { no: 6,  reward: 'ITEM',    main: 6,  spawn: [[6, 4], [1, 3], [4, 1]] },
    { no: 7,  reward: 'ITEM',    main: 7,  spawn: [[7, 2], [1, 3], [3, 2]] },
    { no: 8,  reward: 'ITEM',    main: 8,  spawn: [[8, 3], [2, 2], [4, 1]] },
    { no: 9,  reward: 'ITEM',    main: 9,  spawn: [[9, 4], [8, 1], [7, 1]] },
    { no: 10, reward: 'AUGMENT', main: 10, spawn: [[10, 1], [2, 2]] },
  ];

  const BOT_NAMES = ['라온', '도담', '하람', '가온', '누리', '다솜'];

  return { ENEMY_DMG, WORLD, CLASSES, CLASS_BY_ID, NOVICE, LEVEL_SCALE, ITEMS, ITEM_BY_ID, RARITY, LOOT_WEIGHTS, SKILLS, STARTER_SKILLS, AUGMENT_POOL, MONSTERS, MONSTER_SKILL, LORD_SKILLS, STAGES, BOT_NAMES, FAMILY: { tier: 1, name: '해골', boss: '해골왕' } };
})();
