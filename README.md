<<<<<<< HEAD
# pixel-raid-client · THE LAST RAID 프론트엔드 (P0)

4인 협동 픽셀 레이드 **1단계 해골 군단(1-1 ~ 1-10)** 을 실제로 플레이할 수 있는 HTML 클라이언트.
서버(A: REST/DB, B: Socket.IO 게임 서버)가 준비되기 전에는 브라우저 안의 **LocalServer + AI 동료 3명** 으로 동작합니다.

## 실행

- `index.html` 더블클릭 (Chrome/Edge 권장). 빌드·설치 불필요.
- 또는 정적 서버: `npx serve .` / `python -m http.server` 후 `http://localhost:3000`
- 테스트용 단축키: `index.html?debug=1` 로 열면 **F9** = 현재 스테이지 즉시 클리어, **F8** = 합동 게이지 100%

## 조작

| 입력 | 동작 |
|---|---|
| 우클릭 | 이동 (상자·포탈 위 우클릭 가능) |
| 좌클릭 | 적 공격(무직: 원투 2타) · 상자 열기 |
| Q W E R | 마우스 방향으로 스킬 |
| G | 합동 필살기 (4직업 완성 + 게이지 100% + 탱커 생존) |
| I / H / Enter | 인벤토리 / 도움말 / 채팅 |

## 게임 흐름 (서버 기능 정의서 05장)

`LOBBY → READY → COMBAT → REWARD → COMBAT … → COMPLETED` (전멸 시 `FAILED → retry`)

- 4명 Lv.1 무직(class_id = NULL)으로 시작, 4명 모두 준비해야 방장이 시작 (3인 시작 불가)
- 1-1 ~ 1-4: 무지갯빛 **직업 상자** → 미배정 플레이어/직업 중 중복 없는 랜덤 → 픽셀 각성 연출
- 1-5 ~ 1-9: **무기 상자** → 랜덤 플레이어에게 직업 무기 (loot_weights tier1 55/30/12/3)
- 1-10 해골 군주 처치 → 전원 **Lv.2** + 개인 **스킬 증강 3택 1**
- 2단계 이후는 DB 상 DRAFT(미발행) → 1단계 완료 결과 화면

## 폴더 구조 (github_guide 기준)

```
index.html              게임 진입점 (타이틀 → 로비 → 게임)
src/config.js           SERVER_URL (비우면 오프라인 모드만)
src/data/gameData.js    직업·무기 28종·스킬·몬스터·스테이지 (DB 정의서 값 + 임시 밸런스)
src/net/localServer.js  브라우저 내장 서버 시뮬레이터 (B 게임 서버 + A 보상 트랜잭션 역할) + AI 동료
src/net/transport.js    네트워크 어댑터: local / online(Socket.IO + REST /api/v1)
src/render/sprites.js   스프라이트 시트 규격 & 그리기
src/render/effects.js   픽셀 이펙트 (데미지 숫자, 폭발, 낙검, 번개 …)
src/render/world.js     전장 렌더 (snapshot 보간, 텔레그래프, 상자, 포탈, 합동기)
src/ui/hud.js, style.css  파티창·스킬바·보스바·모달
src/game/main.js        화면 전환, 서버 이벤트 → 연출, 입력 → 서버 명령, 렌더 루프
assets/                 랩 HTML 에서 추출한 PNG (heroes / monsters / ui)
```

## 서버 연동 계약 (B·A 와 맞출 것)

클라이언트는 **서버 권위** 구조입니다. 피해·직업 추첨·보상은 서버가 결정하고, 클라이언트는 이벤트를 받아 그리기만 합니다.

| 방향 | 이벤트 | 비고 |
|---|---|---|
| C→S | `ready` `start_run` `move{x,y}` `basic_attack{targetId}` `cast_skill{slot,targetX,targetY}` `combo_start` `advance` `retry` `chat` | 실시간 명령에 `attemptId`·`seq`, 진행 명령에 `requestId` 자동 첨부 (transport.js) |
| S→C | `snapshot` (20Hz) `run_state` `damage` `skill_cast` `stage_cleared` `stage_failed` `reward_claimed` `level_up` `augment_ready` `skill_changed` `combo_started` `combo_resolved` `chat` `error` | 정의서 07장 이름 그대로 |
| S→C (제안) | `enemy_skill{enemyId,name}` `fx{kind:'explode'\|'blink'}` | 연출 전용 — 정의서에 추가 합의 필요 |
| REST | `POST /runs/{runId}/rewards/{rewardId}/open` `…/inventory/{id}/equip` `…/augments/{offerId}/select` | 06장 08~10번 |

`snapshot` 에서 클라이언트가 읽는 필드는 `src/net/localServer.js` 의 `snapshot()` 함수가 기준 스펙입니다.
특히 `action:{type,t0,dur,skillId}` (애니메이션 동기화), `zones[]` (적 공격 예고 장판), `chests[]`, `portal` 은 B 서버에서도 같은 형태로 보내 주세요.

온라인 전환: `src/config.js` 의 `SERVER_URL` 입력 → `index.html` 의 socket.io 스크립트 주석 해제 → 타이틀에서 "온라인" 선택.

## 임시값 / 제안 사항 (팀 확정 필요)

- 몬스터 HP·ATK·패턴: DB `monsters` 가 NULL(DRAFT) → `gameData.js` 의 임시값. `ENEMY_DMG` 로 전체 난이도 조절
- 몬스터 이름: 몬스터 랩 V11 기준(해골 검사·방패병·궁수…)으로 표시 — DB 의 이름(약한 해골·해골 병사…)과 다름
- 직업 획득 시 Q·W 기본 스킬 지급, E·R 은 1-10 증강으로 획득 (DB: "QWE 일반 / R 궁극, 미획득 슬롯 비활성")
- 스테이지 클리어 시 쓰러진 동료 HP 40% 부활, 생존자 30% 회복
- 무기 보상 수령자: 파티 중 랜덤 1명 / 상자는 9초 안에 안 열면 AI 동료가 엶
- 합동 필살기: 키 입력 미니게임(P1) 대신 G 한 번으로 발동하는 간소화 버전
=======
# pixel-raid-client
>>>>>>> 3e2d4688e7810a5cc0dc90f8f73c46121ed69060
