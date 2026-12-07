// 게임 상태 관리 (기능 정의서 07장 Core/GameManager): 로그인 → 로비 → 레이드. 화면 전환은 서버 run_state 로만 한다.
// 씬에 아무것도 배치하지 않아도 Boot 가 자동으로 만든다 (Universal 2D 템플릿의 빈 씬에서 바로 ▶).
using System;
using TLR.Game;
using TLR.Net;
using TLR.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace TLR
{
  public class GameManager : MonoBehaviour
  {
    Camera cam; Canvas canvas; INetworkClient net; LobbyUI lobby; OnlineLobbyUI online; RaidScene raid; Hud hud; WorldUI wui;
    Vector3 camHome = new Vector3(Px.MapW / Px.PPU / 2, Px.MapH / Px.PPU / 2, -10);

    void Awake()
    {
      Application.targetFrameRate = 60;
      SetupCamera(); SetupLight(); SetupCanvas();
      lobby = LobbyUI.Create(canvas.transform);
      lobby.onEnter = StartMock;
      lobby.onReady = r => { if (net != null) net.Send(Ev.Ready, new ReadyCmd { ready = r }); };
      lobby.onStart = () => { if (net != null) net.Send(Ev.StartRun, new object()); };
      lobby.onBack = Leave;
      online = OnlineLobbyUI.Create(canvas.transform);
      lobby.onOnline = () => { lobby.Hide(); online.Show(); };
      online.onBack = () => lobby.ShowLogin();
      online.onJoined = StartOnline;
    }

    void StartOnline(OnlineClient c)
    {
      if (net != null) net.Dispose();
      net = c;
      net.OnEvent += OnEvent;
      c.OnDisconnected += why => { Debug.LogWarning("[TLR] 서버 연결 끊김: " + why); if (net == c) Leave(); };
      lobby.ShowRoom(c.PlayerId);
      c.ReplayRoom();
    }

    void SetupCamera()
    {
      cam = Camera.main;
      if (cam == null) { var go = new GameObject("Main Camera"); go.tag = "MainCamera"; cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); }
      cam.orthographic = true; cam.orthographicSize = Px.MapH / Px.PPU / 2; // 11.25 유닛 = 720px 높이
      cam.transform.position = camHome; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Px.Hex("#0b0910");
    }

    // URP 2D 렌더러면 Global Light 2D 가 있어야 스프라이트가 보인다 → 없으면 반사로 하나 만든다 (내장 파이프라인이면 건너뜀)
    void SetupLight()
    {
      try
      {
        var t = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
        if (t == null || UnityEngine.Object.FindAnyObjectByType(t) != null) return;
        var go = new GameObject("Global Light 2D"); var l = go.AddComponent(t);
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        var lt = t.GetProperty("lightType", flags);
        bool ok = false;
        if (lt != null && lt.CanWrite) { try { lt.SetValue(l, Enum.Parse(lt.PropertyType, "Global")); ok = true; } catch (Exception) { } }
        if (!ok) { var f = t.GetField("m_LightType", flags); if (f != null) f.SetValue(l, Enum.Parse(f.FieldType, "Global")); }
        var it = t.GetProperty("intensity"); if (it != null) it.SetValue(l, 1f);
      }
      catch (Exception e) { Debug.LogWarning("[TLR] Global Light 2D 생성 실패: " + e.Message); }
    }

    void SetupCanvas()
    {
      var go = new GameObject("Canvas"); canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
      var sc = go.AddComponent<UnityEngine.UI.CanvasScaler>(); sc.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
      go.AddComponent<UnityEngine.UI.GraphicRaycaster>();
      if (FindAnyObjectByType<EventSystem>() == null) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>(); }
    }

    void StartMock(string nickname, bool fast, int startStage)
    {
      if (net != null) net.Dispose();
      net = new MockNetworkClient(nickname, fast, startStage);
      net.OnEvent += OnEvent;
      lobby.ShowRoom(net.PlayerId);
    }

    void OnEvent(string type, object o)
    {
      if (type != Ev.RunState) return;
      var s = (RunStateEv)o;
      if (s.status == "LOBBY") { lobby.UpdateRoom(s); return; }
      if (raid == null) EnterRaid();
      if (hud != null && !string.IsNullOrEmpty(s.hostId)) hud.SetHost(s.hostId == net.PlayerId);
    }

    void EnterRaid()
    {
      lobby.Hide();
      wui = WorldUI.Create(canvas.transform, cam);
      hud = Hud.Create(canvas.transform, net); hud.onLeave = Leave;
      raid = RaidScene.Create(net, cam, hud, wui);
    }

    void Leave()
    {
      bool wasOnline = net is OnlineClient;
      if (raid != null) Destroy(raid.gameObject); if (hud != null) Destroy(hud.gameObject); if (wui != null) Destroy(wui.gameObject);
      raid = null; hud = null; wui = null;
      if (net != null) { net.Dispose(); net = null; }
      cam.transform.position = camHome;
      if (wasOnline) { lobby.Hide(); online.Show(); } // 온라인이면 접속 화면으로 (서버 주소·토큰은 저장돼 있음)
      else lobby.ShowLogin();
    }

    // 창을 닫거나 플레이를 멈출 때도 서버에 나가기(room:leave)를 보내서, 팀원들이 30초 동안 기다리지 않게 함
    void OnApplicationQuit() { if (net != null) { net.Dispose(); net = null; } }

    void Update()
    {
      if (canvas != null) Fonts.Prewarm(canvas.scaleFactor); // 화면 크기가 바뀔 때만 실제로 다시 함
      if (net != null) net.Tick(Time.deltaTime);
      if (raid != null && hud != null)
      {
        raid.InputBlocked = hud.Blocking;
        hud.Refresh(raid.Latest);
        float s = hud.ShakeAmount / Px.PPU;
        cam.transform.position = camHome + (s > 0 ? new Vector3(UnityEngine.Random.Range(-s, s), UnityEngine.Random.Range(-s, s), 0) : Vector3.zero);
      }
    }
  }

  public static class Boot
  {
    // 씬에 GameManager 가 없으면 자동 생성 (다른 씬에서 끄고 싶으면 이름이 "NoAutoBoot" 인 오브젝트를 두면 됨)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
      if (UnityEngine.Object.FindAnyObjectByType<GameManager>() != null || GameObject.Find("NoAutoBoot") != null) return;
      new GameObject("TheLastRaid").AddComponent<GameManager>();
    }
  }
}
