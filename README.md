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
- 오프라인 모드는 1단계 완료 결과 화면으로 종료

## 폴더 구조 (github_guide 기준)

```
index.html              게임 진입점 (타이틀 → 로비 → 게임)
src/config.js           기본 오프라인, 로컬 온라인 주소에 ?online=1
src/data/gameData.js    직업·무기 28종·스킬·몬스터·스테이지 (DB 정의서 값 + 임시 밸런스)
src/net/localServer.js  브라우저 내장 서버 시뮬레이터 (B 게임 서버 + A 보상 트랜잭션 역할) + AI 동료
src/net/transport.js    네트워크 어댑터: local / online(Socket.IO + /api/rooms)
src/render/sprites.js   스프라이트 시트 규격 & 그리기
src/render/effects.js   픽셀 이펙트 (데미지 숫자, 폭발, 낙검, 번개 …)
src/render/world.js     전장 렌더 (snapshot 보간, 텔레그래프, 상자, 포탈, 합동기)
src/ui/hud.js, style.css  파티창·스킬바·보스바·모달
src/game/main.js        화면 전환, 서버 이벤트 → 연출, 입력 → 서버 명령, 렌더 루프
assets/                 랩 HTML 에서 추출한 PNG (heroes / monsters / ui)
```

## 현재 서버와 로컬 온라인 실행

두 저장소를 같은 상위 폴더에 내려받고, `pixel-raid-server`에서 `npm ci` 후 `node scripts/local-online.mjs`를 실행한 뒤 터미널에 표시된 주소를 엽니다. 실행 전 Node.js 24와 서버 의존성이 필요합니다. 터미널을 닫지 않은 상태에서 브라우저 탭 4개를 열고 온라인을 선택합니다.

1. 각 탭에 서로 다른 테스트 토큰을 입력합니다.
2. 첫 탭은 방 코드를 비워서 방을 만듭니다. 나머지 탭에는 첫 탭에 표시된 방 코드를 입력합니다.
3. 네 탭 모두 준비를 누르고 첫 탭에서 레이드를 시작합니다.
4. 우클릭으로 이동하고 적을 좌클릭해 공격합니다. 상자를 클릭하고, 방장은 보상 처리 후 포탈을 클릭해 다음 스테이지로 진행합니다.

테스트 토큰은 실행할 때마다 새로 발급되고 메모리 저장소를 씁니다. 정식 로그인, 외부 배포와는 별도입니다. 온라인 연결은 `POST /api/rooms`와 현재 서버의 기본 Socket.IO 네임스페이스를 사용합니다. 서버가 접속 토큰, 이동, 피해, 보상을 판정합니다. 늑대 구간까지 서버 흐름을 연결하되, 클라이언트에 없는 후속 종족 이미지는 해골 이미지로 표시합니다.

브라우저 검증은 `pixel-raid-server`에서 `node scripts/test-online.mjs`를 실행합니다. 기본 브라우저는 Windows Edge이고, 설치 경로가 다르면 `RAID_TEST_BROWSER`를 설정합니다.

## 임시값 / 제안 사항 (팀 확정 필요)

- 몬스터 HP·ATK·패턴: DB `monsters` 가 NULL(DRAFT) → `gameData.js` 의 임시값. `ENEMY_DMG` 로 전체 난이도 조절
- 몬스터 이름: 몬스터 랩 V11 기준(해골 검사·방패병·궁수…)으로 표시 — DB 의 이름(약한 해골·해골 병사…)과 다름
- 직업 획득 시 Q·W 기본 스킬 지급, E·R 은 1-10 증강으로 획득 (DB: "QWE 일반 / R 궁극, 미획득 슬롯 비활성")
- 스테이지 클리어 시 쓰러진 동료 HP 40% 부활, 생존자 30% 회복
- 무기 보상 수령자: 파티 중 랜덤 1명 / 상자는 9초 안에 안 열면 AI 동료가 엶
- 합동 필살기: 키 입력 미니게임(P1) 대신 G 한 번으로 발동하는 간소화 버전
