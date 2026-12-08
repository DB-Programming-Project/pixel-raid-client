// 온라인 접속 화면: 서버 주소 + 로그인(토큰 또는 아이디/비밀번호) → 방 목록·방 만들기·방 ID로 입장.
// 입장에 성공하면 OnlineClient 를 GameManager 에 넘기고 기존 대기실(LobbyUI) 화면으로 간다.
//
// 토큰: 서버 저장소의 `node scripts/local-online.mjs` 가 테스트 토큰 4개를 출력함 (로컬 4인 테스트용).
// 아이디 로그인: REST /api/v1/auth/login (서버 A 브랜치부터 로그인 토큰으로 게임 소켓까지 접속 가능). 회원가입은 /auth/register.
using System;
using System.Collections.Generic;
using TLR.Net;
using UnityEngine;
using UnityEngine.UI;

namespace TLR.UI
{
  public class OnlineLobbyUI : MonoBehaviour
  {
    RectTransform root, connect, rooms, list;
    InputField server, token, loginId, password, roomTitle, roomIdIn;
    Text status, roomStatus, whoText;
    OnlineClient client; bool busy;
    readonly List<GameObject> rows = new List<GameObject>();
    public Action<OnlineClient> onJoined; public Action onBack;

    public static OnlineLobbyUI Create(Transform canvas)
    {
      var rt = UiKit.Stretch("OnlineLobby", canvas); var u = rt.gameObject.AddComponent<OnlineLobbyUI>(); u.root = rt; u.Build(); u.gameObject.SetActive(false); return u;
    }

    void Build()
    {
      UiKit.Img(root, Px.Hex("#0d0b13"), true);

      // ── 접속
      connect = UiKit.Stretch("connect", root);
      var p = UiKit.Box("panel", connect, 0.5f, 0.5f, 0, 0, 560, 440, Px.Hex("#1c1726"));
      Left(p.transform, -26, "온라인 서버 접속", 22, UiKit.Gold);
      Left(p.transform, -66, "서버 주소", 13, UiKit.Sub);
      server = UiKit.MakeInput(p.transform, 0.5f, 1, 0, -96, 500, 32, DeployServer); server.characterLimit = 200;
      server.text = PageOrigin() ?? PlayerPrefs.GetString("tlr.server", DeployServer);

      Left(p.transform, -138, "테스트 토큰 (서버의 local-online.mjs 가 출력)", 13, UiKit.Sub);
      token = UiKit.MakeInput(p.transform, 0.5f, 1, -70, -168, 360, 32, "eyJhbGciOi..."); token.characterLimit = 2000;
      token.text = PlayerPrefs.GetString("tlr.token", "");
      UiKit.MakeButton(p.transform, 0.5f, 1, 190, -168, 120, 32, "토큰으로 접속", () => UseToken(token.text), true);

      Left(p.transform, -214, "또는 계정 로그인 (회원가입 시 닉네임 = 아이디)", 13, UiKit.Sub);
      loginId = UiKit.MakeInput(p.transform, 0.5f, 1, -165, -244, 170, 32, "아이디"); loginId.characterLimit = 40;
      loginId.text = PlayerPrefs.GetString("tlr.login", "");
      password = UiKit.MakeInput(p.transform, 0.5f, 1, 15, -244, 170, 32, "비밀번호"); password.contentType = InputField.ContentType.Password; password.characterLimit = 64;
      UiKit.MakeButton(p.transform, 0.5f, 1, 190, -244, 120, 32, "로그인", Login);
      UiKit.MakeButton(p.transform, 0.5f, 1, 190, -282, 120, 28, "회원가입", Register);

      status = UiKit.TextAt("status", p.transform, 0.5f, 0, 0, 96, 500, 60, "", 13, UiKit.Sub);
      status.horizontalOverflow = HorizontalWrapMode.Wrap;
      UiKit.MakeButton(p.transform, 0.5f, 0, 0, 36, 200, 38, "뒤로", Back);

      // ── 방 목록
      rooms = UiKit.Stretch("rooms", root);
      var rp = UiKit.Box("panel", rooms, 0.5f, 0.5f, 0, 0, 760, 520, Px.Hex("#1c1726"));
      Left(rp.transform, -28, "방 목록", 22, UiKit.Gold);
      whoText = UiKit.TextAt("who", rp.transform, 1, 1, -24, -28, 360, 24, "", 13, UiKit.Sub, TextAnchor.MiddleRight); whoText.rectTransform.pivot = new Vector2(1, 0.5f);
      list = UiKit.At("list", rp.transform, 0.5f, 1, 0, -60, 712, 300); list.pivot = new Vector2(0.5f, 1);
      UiKit.MakeButton(rp.transform, 0, 1, 80, -390, 120, 34, "새로고침", Refresh);
      roomTitle = UiKit.MakeInput(rp.transform, 0, 1, 290, -390, 200, 34, "방 제목 (선택)"); roomTitle.characterLimit = 20;
      UiKit.MakeButton(rp.transform, 0, 1, 470, -390, 130, 34, "방 만들기", CreateRoom, true);
      roomIdIn = UiKit.MakeInput(rp.transform, 0, 1, 175, -436, 270, 34, "방 코드 (4글자)"); roomIdIn.characterLimit = 64;
      UiKit.MakeButton(rp.transform, 0, 1, 385, -436, 120, 34, "코드로 입장", JoinCode);
      UiKit.MakeButton(rp.transform, 1, 1, -80, -436, 120, 34, "접속 끊기", Disconnect);
      roomStatus = UiKit.TextAt("rs", rp.transform, 0.5f, 0, 0, 24, 700, 20, "", 12, UiKit.Sub);
    }

    static void Left(Transform parent, float y, string text, int size, Color c)
    {
      var t = UiKit.TextAt("t", parent, 0, 1, 30, y, 500, 24, text, size, c, TextAnchor.MiddleLeft); t.rectTransform.pivot = new Vector2(0, 0.5f);
    }

    public void Show() { gameObject.SetActive(true); ShowConnect(client != null && client.LastError != null ? client.LastError : ""); }
    void ShowConnect(string msg) { connect.gameObject.SetActive(true); rooms.gameObject.SetActive(false); status.text = msg; }
    void ShowRooms() { connect.gameObject.SetActive(false); rooms.gameObject.SetActive(true); whoText.text = client.Nickname + " (#" + client.PlayerId + ")"; Refresh(); }

    // 배포 서버 주소 (EC2). 웹 빌드는 게임 페이지가 열린 주소를 그대로 서버 주소로 씀 (Nginx 가 /socket.io, /api 를 서버로 넘김)
    public const string DeployServer = "http://3.37.89.174";
    static string PageOrigin()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
      var u = Application.absoluteURL;
      if (!string.IsNullOrEmpty(u) && u.StartsWith("http") && Uri.TryCreate(u, UriKind.Absolute, out var uri)) return uri.GetLeftPart(UriPartial.Authority);
#endif
      return null;
    }

    string Server() { var s = (server.text ?? "").Trim(); if (s.Length == 0) s = PageOrigin() ?? DeployServer; if (!s.Contains("://")) s = "http://" + s; return s.TrimEnd('/'); }

    void Login()
    {
      if (busy) return;
      string id = (loginId.text ?? "").Trim(), pw = password.text ?? "";
      if (id.Length == 0 || pw.Length == 0) { status.text = "아이디와 비밀번호를 입력하세요."; return; }
      busy = true; status.text = "로그인 중…";
      PlayerPrefs.SetString("tlr.login", id);
      Rest.Post(Server() + "/api/v1/auth/login", null, Json.Obj("loginId", id, "password", pw), (ok, json, err) =>
      {
        busy = false;
        if (!ok) { status.text = "로그인 실패: " + err; return; }
        UseToken(Json.S(json, "accessToken"));
      });
    }

    void Register()
    {
      if (busy) return;
      string id = (loginId.text ?? "").Trim(), pw = password.text ?? "";
      if (id.Length == 0 || pw.Length == 0) { status.text = "아이디와 비밀번호를 입력하세요."; return; }
      busy = true; status.text = "가입 중…";
      Rest.Post(Server() + "/api/v1/auth/register", null, Json.Obj("loginId", id, "password", pw, "nickname", id), (ok, json, err) =>
      {
        busy = false;
        if (!ok) { status.text = "가입 실패: " + err; return; }
        status.text = "가입 완료. 로그인합니다…"; Login();
      });
    }

    void UseToken(string t)
    {
      t = (t ?? "").Trim();
      if (t.Length == 0) { status.text = "토큰을 붙여 넣으세요."; return; }
      PlayerPrefs.SetString("tlr.server", Server()); PlayerPrefs.SetString("tlr.token", t);
      if (client != null) client.Dispose();
      client = new OnlineClient(Server(), t);
      status.text = "서버에 연결 중…";
      waitConnect = 8f;
    }

    float waitConnect;

    void Update()
    {
      if (client == null) return;
      client.Tick(Time.deltaTime);
      if (waitConnect > 0)
      {
        if (client.Connected) { waitConnect = 0; ShowRooms(); return; }
        if (client.LastError != null) { waitConnect = 0; status.text = "연결 실패: " + client.LastError + Hint(client.LastError); client.Dispose(); client = null; return; }
        waitConnect -= Time.deltaTime;
        if (waitConnect <= 0) { status.text = "연결 시간 초과. 서버가 켜져 있는지, 주소가 맞는지 확인하세요."; client.Dispose(); client = null; }
      }
    }

    static string Hint(string err)
    {
      if (err.Contains("로그인")) return "\n(로그인이 만료됐거나 예전 토큰입니다. 다시 로그인하세요)";
      return "";
    }

    void Refresh()
    {
      if (client == null) return;
      roomStatus.text = "방 목록을 불러오는 중…";
      OnlineClient.ListRooms(client.ServerUrl, client.Token, (found, err) =>
      {
        if (this == null) return;
        foreach (var r in rows) Destroy(r); rows.Clear();
        if (err != null) { roomStatus.text = "방 목록 실패: " + err; return; }
        roomStatus.text = found.Count == 0 ? "열린 방이 없습니다. 방을 만들어 보세요." : found.Count + "개 방";
        for (int i = 0; i < found.Count && i < 6; i++) AddRow(i, found[i]);
      });
    }

    void AddRow(int i, RoomInfo r)
    {
      var row = UiKit.Box("row" + i, list, 0.5f, 1, 0, -26 - i * 48, 712, 42, Px.Hex("#120f19"));
      var t = UiKit.TextAt("title", row.transform, 0, 0.5f, 16, 0, 360, 24, r.title, 14, Color.white, TextAnchor.MiddleLeft); t.rectTransform.pivot = new Vector2(0, 0.5f);
      UiKit.TextAt("host", row.transform, 0.5f, 0.5f, 110, 0, 220, 24, "방장 " + r.host + "  ·  " + OnlineClient.ShortCode(r.roomCode ?? r.roomId), 12, UiKit.Sub);
      UiKit.TextAt("n", row.transform, 1, 0.5f, -170, 0, 60, 24, r.members + "/" + r.maxMembers, 13, UiKit.Gold);
      string id = r.roomId;
      UiKit.MakeButton(row.transform, 1, 0.5f, -66, 0, 100, 30, "입장", () => Join(id), true);
      rows.Add(row.gameObject);
    }

    void CreateRoom()
    {
      if (client == null || busy) return;
      busy = true; roomStatus.text = "방 만드는 중…";
      client.CreateRoom((roomTitle.text ?? "").Trim(), err => { busy = false; Joined(err); });
    }

    void Join(string id)
    {
      if (client == null || busy || string.IsNullOrEmpty(id)) return;
      busy = true; roomStatus.text = "입장 중…";
      client.JoinRoom(id, err => { busy = false; Joined(err); });
    }

    void JoinCode()
    {
      if (client == null || busy) return;
      busy = true; roomStatus.text = "방 찾는 중…";
      client.JoinByCode(roomIdIn.text, err => { busy = false; Joined(err); });
    }

    void Joined(string err)
    {
      if (err != null) { roomStatus.text = err; return; }
      var c = client; client = null; // 이제부터는 GameManager 가 Tick
      gameObject.SetActive(false);
      if (onJoined != null) onJoined(c);
    }

    void Disconnect() { if (client != null) { client.Dispose(); client = null; } ShowConnect("접속을 끊었습니다."); }
    void Back() { if (client != null) { client.Dispose(); client = null; } gameObject.SetActive(false); if (onBack != null) onBack(); }
  }
}
