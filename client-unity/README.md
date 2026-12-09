# THE LAST RAID — Unity 클라이언트 (P0)

팀원 Phaser 버전(`last-raid-client`)의 조작/규칙을 Unity 6.3 LTS로 옮긴 버전입니다.

- **조작**: WASD 이동 · 마우스 좌클릭(누르고 있기) 기본공격 · Q/E/C 스킬 · R(궁극기, 예약 슬롯) · G 합동 필살기(네 직업이 모이고 게이지 100%) · Enter 채팅 · I 가방
- **스테이지당 몬스터 1마리**, 1~10 스테이지 + 클리어 후 연습 스테이지
- **이펙트는 원본 그대로**: 팀원의 `skillforge.js`(SKILL FORGE V16) / `monsterforge.js`(MONSTER LAB V11) 코드를 헤드리스 크롬에서 실제로 돌려 프레임 시트로 구워 넣었습니다(`Resources/Fx`). 직업 각성 연출(상자/광선/디졸브)과 루팅 연출은 C#으로 포팅.
- 서버 없이 바로 플레이할 수 있도록 **Mock 서버**(팀원 `MockServer.ts` 포팅 + AI 봇 3명) 내장.

## 0. 팀원이 받아서 실행하기

1. Unity Hub에 **6000.6.12f1** 설치 (다른 버전이면 업그레이드 창이 뜸 — 팀 전원 같은 버전 권장)
2. `git clone <저장소 주소>`
3. Unity Hub → **Add → Add project from disk** → 클론한 저장소 안의 **`client-unity` 폴더** 선택 → 열기 (처음엔 Library 생성으로 몇 분 걸림)
4. Game 탭을 **16:9** 로 맞추고 ▶ Play

## 1. 처음부터 새 프로젝트에 넣는 경우

1. Unity Hub → **New project → Universal 2D** 템플릿, 에디터 **6000.6.12f1 (Unity 6.6)** — 팀 전원 같은 버전
2. 이 폴더의 `Assets/_Project` 를 새 프로젝트의 `Assets/` 아래로 복사 (또는 이 폴더 자체를 프로젝트로 열어도 됨 — `Packages/`·`ProjectSettings/`는 Unity가 생성)
3. **Package Manager → Input System** 설치 확인 → `Project Settings > Player > Active Input Handling = Input System Package (New)` (또는 Both)
4. 아무 씬(빈 SampleScene 가능)에서 **Play** → `GameManager`가 자동 생성되어 로비가 뜹니다
   - 자동 부팅을 끄려면 씬에 `NoAutoBoot` 이름의 오브젝트를 하나 두세요.
5. 한글 폰트: `Resources/Fonts/Korean.otf` (Noto Sans CJK KR Medium, 한글·영문만 남긴 서브셋, SIL OFL 1.1 — 상업적 사용·재배포 가능) 포함. 픽셀 폰트로 바꾸려면 같은 이름으로 교체

> ⚠️ 이 C# 코드는 작성 환경에 컴파일러가 없어 **컴파일 검증을 못 했습니다**(괄호/시그니처 정적 검사만 통과). 첫 Play 때 Console에 에러가 나오면 그대로 붙여 주세요.

## 2. 디버그 키 (Mock 모드)

| 키 | 동작 |
|---|---|
| N | 현재 몬스터 즉사 → 다음 스테이지 |
| Shift+N | 10스테이지(보스)로 점프 |
| L | 내 캐릭터 레벨업(증강 선택) |
| F8 | 합동 필살기 게이지 100% |

로그인 화면의 "시작 스테이지"로 원하는 스테이지부터 시작할 수 있습니다.

## 3. 폴더 구조

```
Assets/_Project/
  Resources/Art      스프라이트 시트(영웅/몬스터/UI) — 에디터 임포터가 Point/무압축/PPU32 자동 설정
  Resources/Fx       구운 이펙트 (*.json 메타 + *.bytes PNG 시트)
  Scripts/Core       GameManager(부트), Res(리소스 로더), Px(좌표 변환)
  Scripts/Data       SkillData/MonsterData(팀원 테이블에서 자동 생성), ItemData(DB 아이템 101~407)
  Scripts/Network    Protocol(DTO/이벤트), INetworkClient, MockNetworkClient
  Scripts/Mock       MockServer (서버팀 구현 전까지 사용)
  Scripts/FX         PixelBatch(텔레그래프 메시), BakedFx(이펙트 재생), RewardFx(각성/루팅)
  Scripts/Game       RaidScene(입력·보간·이벤트 처리), Views(영웅/몬스터)
  Scripts/UI         Hud, LobbyUI, WorldUI, UiKit (uGUI를 코드로 생성)
Tools/EffectBaker    이펙트 재굽기 도구 (아래 5번)
```

좌표계: 정의서 V3.0 기준 **타일 단위, 원점 좌하단, +Y 위쪽** (1280×720px 맵 = 40×22.5 타일). Mock 서버 내부는 px(y-down)로 돌고 경계에서 타일 DTO로 변환합니다.

## 4. 서버팀 전달사항 (★ 프로토콜 변경 제안)

WASD/1몬스터 결정에 맞춰 서버 정의서 V1.1에서 바뀌어야 할 부분입니다. `Network/Protocol.cs` 참고.

- `move_dir {dx, dy}` — 목표 좌표 이동 대신 방향 입력(키가 바뀔 때만 전송, 0,0=정지)
- `basic_attack {angle}` — 마우스 방향 기본공격(라디안, +Y 위 기준)
- `skill_cast {slot, aim}` → 브로드캐스트 `skill_cast {skillId, isEvolved, x, y, aim, flip}`
- `monster_action {kind, skillKey, dir, x, y, ...}` — 몬스터 공격 연출 동기화
- `loot_pickup`, `reward_opened` — 보상 상자/루팅
- 데미지 이벤트는 `hpAfter` 포함, 쿨다운은 `self.cooldowns[].remainingMs`

실서버 연결은 `INetworkClient`를 구현한 WebSocket 클라이언트를 하나 추가하고 `GameManager.StartMock()` 대신 연결하면 됩니다.

## 5. 이펙트 트레이드오프 & 재굽기

원본 코드를 그대로 구운 대신:
- 스킬은 **좌/우 + 기울기 ±0.35rad** 로만 조준되고, 조준점은 캐릭터 앞 172px(원본 라이브러리 기준 거리) 고정입니다. 판정도 이펙트 모양 그대로(= 보이는 곳이 맞는 곳).
- 몬스터 공격은 4방향 고정 거리(원본 캐논 거리)에서 나가도록 몬스터가 위치를 잡습니다.
- R(궁극기)은 구워져 있지만 팀원 쪽도 "다음 작업"이라 아직 슬롯에만 있습니다.

이펙트를 수정했으면 `Tools/EffectBaker`:
```
pip install playwright && playwright install chromium
node extract.js            # 팀원 skillTable.ts / monsterTable.ts → tables.json
python run_bake.py         # ONLY=skills|mon|death 로 일부만, FPS=30
python gen_data.py         # SkillData.cs / MonsterData.cs 재생성
python package.py          # out/ → Assets/_Project/Resources 로 복사
```
(경로는 `db_team/` 아래에 `last-raid-client.zip-main`, `pixel-raid-client`가 있다고 가정합니다.)

추후 리소스가 늘면 `Resources` → **Addressables** 로 옮기는 걸 권장합니다(로더는 `Core/Res.cs` 한 곳).

## 6. WebGL(홈페이지) 빌드

`File > Build Profiles > Web` → Compression **Brotli** (S3+CloudFront면 `Content-Encoding: br` 메타데이터 필요, 안 되면 Gzip/Disabled) → 빌드 폴더를 S3 업로드.

## 7. 설치 없이 테스트 (GitHub Pages)

1. Unity Hub → Installs → 6000.6.12f1 → Add modules → **Web Build Support**
2. `File > Build Profiles > Web` → Switch Platform → Player Settings > Publishing Settings: **Compression Format = Disabled** (GitHub Pages는 Brotli 헤더를 못 붙임)
3. Build → 출력 폴더를 `docs/` 로 지정 (또는 gh-pages 브랜치에 올림)
4. GitHub 저장소 Settings → Pages → 브랜치/폴더 선택 → 나온 주소를 팀원에게 공유
