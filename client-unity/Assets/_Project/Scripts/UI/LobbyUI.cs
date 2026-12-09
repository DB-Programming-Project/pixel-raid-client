// 로그인(게스트 닉네임) · 로비(4자리, 준비, 방장 시작) — 기능 정의서 G01
// 시연 권장안: 게스트만 지원 (POST /api/v1/auth/guest {nickname}). 지금은 목 서버로 동작.
using System;
using TLR.Net;
using UnityEngine;
using UnityEngine.UI;

namespace TLR.UI
{
  public class LobbyUI : MonoBehaviour
  {
    RectTransform root, login, room; InputField nick, stageIn; Text fastBtnText, roomCode, hint; Button readyBtn, startBtn; Text readyText;
    readonly Text[] seatName = new Text[4], seatState = new Text[4]; readonly Image[] seatImg = new Image[4], seatBox = new Image[4];
    bool fast; string myId; RunStateEv state;
    public Action<string, bool, int> onEnter; public Action<bool> onReady; public Action onStart, onBack, onOnline;

    public static LobbyUI Create(Transform canvas)
    {
      var rt = UiKit.Stretch("Lobby", canvas); var l = rt.gameObject.AddComponent<LobbyUI>(); l.root = rt; l.Build(); return l;
    }

    void Build()
    {
      UiKit.Img(root, Px.Hex("#0d0b13"), true);
      // ── 로그인
      login = UiKit.Stretch("login", root);
      var logo = UiKit.At("logo", login, 0.5f, 0.5f, 0, 150, 260, 260); var li = UiKit.Img(logo, Color.white);
      var lt = Resources.Load<Texture2D>("Art/UI/logo"); if (lt != null) li.sprite = Sprite.Create(lt, new Rect(0, 0, lt.width, lt.height), new Vector2(0.5f, 0.5f));
      var panel = UiKit.Box("panel", login, 0.5f, 0.5f, 0, -110, 420, 230, Px.Hex("#1c1726"));
      UiKit.TextAt("l", panel.transform, 0, 1, 20, -22, 200, 20, "닉네임 (게스트)", 13, UiKit.Sub, TextAnchor.MiddleLeft).rectTransform.pivot = new Vector2(0, 0.5f);
      nick = UiKit.MakeInput(panel.transform, 0.5f, 1, 0, -54, 380, 34, "모험가"); nick.characterLimit = 10;
      nick.text = PlayerPrefs.GetString("tlr.nick", "");
      var fb = UiKit.MakeButton(panel.transform, 0, 1, 20, -102, 170, 32, "", () => { fast = !fast; fastBtnText.text = "빠른 테스트: " + (fast ? "켬" : "끔"); });
      fastBtnText = fb.GetComponentInChildren<Text>(); fastBtnText.text = "빠른 테스트: 끔"; fastBtnText.fontSize = 13;
      // 한 줄 배치 (기준점=앵커라 x·y 는 상자 왼쪽 위/오른쪽 위 모서리): [빠른 테스트 20~190] [시작 단계 206~290] [입력칸 300~400], 셋 다 y -102~-134
      // 라벨도 버튼과 같은 높이 32 상자로 만들고 글자를 상자 안 세로 가운데에 둠 (pivot 을 바꾸면 글자가 아래로 밀림)
      UiKit.TextAt("sl", panel.transform, 0, 1, 206, -102, 84, 32, "시작 단계", 13, UiKit.Sub, TextAnchor.MiddleLeft);
      stageIn = UiKit.MakeInput(panel.transform, 1, 1, -20, -102, 100, 32, "1"); stageIn.contentType = InputField.ContentType.IntegerNumber;
      UiKit.MakeButton(panel.transform, 0.5f, 0, 0, 36, 380, 42, "혼자 테스트 (AI 봇 3명)", Enter, true);
      UiKit.MakeButton(login, 0.5f, 0.5f, 0, -256, 380, 38, "온라인 서버 접속", () => { if (onOnline != null) onOnline(); });
      UiKit.TextAt("foot", login, 0.5f, 0, 0, 30, 900, 20, "WASD 이동 · 좌클릭 평타(마우스 방향) · Q E C 스킬 · 좌클릭으로 상자 열기 · I 가방 · Enter 채팅", 12, UiKit.Sub);
      // ── 방
      room = UiKit.Stretch("room", root);
      var rp = UiKit.Box("panel", room, 0.5f, 0.5f, 0, 0, 760, 360, Px.Hex("#1c1726"));
      UiKit.TextAt("t", rp.transform, 0, 1, 24, -28, 300, 30, "레이드 대기실", 22, UiKit.Gold, TextAnchor.MiddleLeft).rectTransform.pivot = new Vector2(0, 0.5f);
      roomCode = UiKit.TextAt("code", rp.transform, 1, 1, -254, -28, 300, 30, "", 15, UiKit.Sub, TextAnchor.MiddleRight); // 칸 오른쪽 끝(-104)이 복사 버튼 왼쪽에 오도록
      UiKit.MakeButton(rp.transform, 1, 1, -54, -28, 64, 26, "복사", CopyCode); // 방 코드는 글자라 선택이 안 됨 → 클립보드로 복사
      for (int i = 0; i < 4; i++)
      {
        seatBox[i] = UiKit.Box("seat" + i, rp.transform, 0.5f, 0.5f, -270 + i * 180, 20, 166, 200, Px.Hex("#120f19"));
        var pr = UiKit.At("img", seatBox[i].transform, 0.5f, 1, 0, -60, 96, 88); seatImg[i] = UiKit.Img(pr, Color.white); seatImg[i].enabled = false;
        seatName[i] = UiKit.TextAt("n", seatBox[i].transform, 0.5f, 0, 0, 58, 160, 22, "", 14, Color.white);
        seatState[i] = UiKit.TextAt("s", seatBox[i].transform, 0.5f, 0, 0, 30, 160, 20, "", 12, UiKit.Sub);
      }
      readyBtn = UiKit.MakeButton(rp.transform, 1, 0, -330, 36, 120, 40, "준비", () => { bool r = false; if (state != null) foreach (var p in state.players) if (p.id == myId) r = p.ready; if (onReady != null) onReady(!r); });
      readyText = readyBtn.GetComponentInChildren<Text>();
      startBtn = UiKit.MakeButton(rp.transform, 1, 0, -180, 36, 160, 40, "레이드 시작", () => { if (onStart != null) onStart(); }, true);
      UiKit.MakeButton(rp.transform, 0, 0, 80, 36, 120, 40, "나가기", () => { if (onBack != null) onBack(); });
      hint = UiKit.TextAt("hint", rp.transform, 0.5f, 0, 0, 80, 700, 20, "", 12, UiKit.Sub);
      ShowLogin();
    }

    void Enter()
    {
      string n = (nick.text ?? "").Trim(); if (n.Length == 0) n = "모험가"; PlayerPrefs.SetString("tlr.nick", n);
      int st; if (!int.TryParse(stageIn.text, out st)) st = 1;
      if (onEnter != null) onEnter(n, fast, Mathf.Clamp(st, 1, 11));
    }

    public void ShowLogin() { gameObject.SetActive(true); login.gameObject.SetActive(true); room.gameObject.SetActive(false); }
    public void ShowRoom(string me)
    {
      myId = me; gameObject.SetActive(true); login.gameObject.SetActive(false); room.gameObject.SetActive(true);
      // 방 정보가 오기 전: 빈 자리로 표시 (그림 없는 칸이 흰 네모로 보이지 않게)
      state = null; fullCode = ""; roomCode.text = ""; hint.text = "방 정보를 받는 중…";
      for (int i = 0; i < 4; i++) { seatImg[i].enabled = false; seatName[i].text = "빈 자리"; seatName[i].color = UiKit.Sub; seatState[i].text = ""; seatBox[i].color = Px.Hex("#120f19"); }
      startBtn.interactable = false; readyText.text = "준비";
    }
    public void Hide() { gameObject.SetActive(false); }

    string fullCode = "";
    void CopyCode()
    {
      if (string.IsNullOrEmpty(fullCode)) return;
      GUIUtility.systemCopyBuffer = fullCode;
      hint.text = "방 코드 " + fullCode + " 복사됨 — 다른 창의 '방 코드' 칸에 입력하세요.";
    }

    public void UpdateRoom(RunStateEv s)
    {
      state = s; fullCode = OnlineClient.ShortCode(s.roomCode); roomCode.text = "방 코드  " + fullCode;
      bool allReady = s.players.Count == 4; bool meReady = false;
      for (int i = 0; i < 4; i++)
      {
        LobbySeat p = null; foreach (var q in s.players) if (q.seatNo == i) p = q;
        seatImg[i].enabled = p != null;
        if (p == null) { seatName[i].text = "빈 자리"; seatName[i].color = UiKit.Sub; seatState[i].text = "참가 대기"; seatBox[i].color = Px.Hex("#120f19"); allReady = false; continue; }
        seatImg[i].sprite = Game.Sheets.Novice("idle", "down", 0);
        seatName[i].text = p.nickname + (p.id == s.hostId ? " ★" : ""); seatName[i].color = p.id == myId ? UiKit.Gold : Color.white;
        seatState[i].text = (p.id == myId ? "나 · " : p.isBot ? "AI · " : "") + (p.ready ? "준비 완료" : "대기 중"); seatState[i].color = p.ready ? Px.Hex("#59e36b") : Px.Hex("#a08a6a");
        seatBox[i].color = p.ready ? Px.Hex("#15261a") : Px.Hex("#120f19");
        if (!p.ready) allReady = false; if (p.id == myId) meReady = p.ready;
      }
      readyText.text = meReady ? "준비 해제" : "준비";
      startBtn.interactable = allReady && s.hostId == myId;
      hint.text = s.players.Count < 4 ? s.players.Count + "/4명 · 4명이 모여야 시작할 수 있어요 (3인 시작 불가)" : allReady ? "모두 준비 완료! 방장이 시작하세요." : "4명이 모두 준비해야 방장이 시작할 수 있어요.";
    }
  }
}
