// 최소 Socket.IO v4 클라이언트 (서버: socket.io 4.x, Engine.IO 4, 웹소켓 전송만).
// 외부 패키지 없이 쓰려고 직접 구현. 기본 네임스페이스("/")만 지원.
//
// Engine.IO 패킷: 0=open  1=close  2=ping  3=pong  4=message
// Socket.IO 패킷(4 뒤): 0=CONNECT  1=DISCONNECT  2=EVENT  3=ACK  4=CONNECT_ERROR
//   예) 보내기 42["chat",{"message":"hi"}]   응답 받기 4212["room:join",{...}] → 서버가 4312[{...}]
using System;
using System.Collections.Generic;
using UnityEngine;

namespace TLR.Net
{
  public class SocketIO : IDisposable
  {
    IWsTransport ws;
    string authJson;
    int ackSeq;
    readonly Dictionary<int, Action<object>> acks = new Dictionary<int, Action<object>>();
    bool wasOpen;

    public bool Connected { get; private set; }
    public string LastError { get; private set; }

    public event Action OnConnected;
    public event Action<string> OnDisconnected;   // 이유
    public event Action<string, object> OnEvent;  // 이벤트 이름, 첫 번째 인자(JSON 파싱 결과)

    // serverUrl: http://127.0.0.1:3000 같은 주소 (http → ws, https → wss 로 바꿔 씀)
    public void Connect(string serverUrl, string token)
    {
      Dispose();
      LastError = null; Connected = false; wasOpen = false; acks.Clear();
      authJson = Json.Write(Json.Obj("token", token));
      string u = serverUrl.Trim().TrimEnd('/');
      if (u.StartsWith("https://")) u = "wss://" + u.Substring(8);
      else if (u.StartsWith("http://")) u = "ws://" + u.Substring(7);
      else if (!u.StartsWith("ws://") && !u.StartsWith("wss://")) u = "ws://" + u;
      ws = WsFactory.Create();
      ws.Connect(u + "/socket.io/?EIO=4&transport=websocket");
    }

    public void Emit(string ev, object payload, Action<object> ack = null)
    {
      if (ws == null || !ws.IsOpen) return;
      string head = "42";
      if (ack != null) { int id = ++ackSeq; acks[id] = ack; head += id.ToString(); }
      var args = new List<object> { ev };
      if (payload != null) args.Add(payload);
      ws.Send(head + Json.Write(args));
    }

    // 메인 스레드에서 매 프레임 호출
    public void Tick()
    {
      if (ws == null) return;
      if (ws.IsOpen) wasOpen = true;
      string m;
      int guard = 0;
      while (ws != null && guard++ < 200 && ws.TryReceive(out m)) Handle(m);
      if (ws != null && ws.IsClosed) Close(ws.Error ?? (wasOpen ? "연결이 끊어졌습니다." : "서버에 연결할 수 없습니다."));
    }

    void Handle(string m)
    {
      if (string.IsNullOrEmpty(m)) return;
      switch (m[0])
      {
        case '0': ws.Send("40" + authJson); break;   // 엔진 연결됨 → 소켓 연결 요청(인증 포함)
        case '2': ws.Send("3"); break;               // ping → pong
        case '1': Close("서버가 연결을 닫았습니다."); break;
        case '4': HandleSocket(m.Substring(1)); break;
      }
    }

    void HandleSocket(string p)
    {
      if (p.Length == 0) return;
      char type = p[0];
      int i = 1;
      // 네임스페이스("/ns,")는 기본 네임스페이스만 쓰므로 건너뜀
      if (i < p.Length && p[i] == '/') { int c = p.IndexOf(',', i); i = c < 0 ? p.Length : c + 1; }
      int idStart = i;
      while (i < p.Length && char.IsDigit(p[i])) i++;
      int ackId = i > idStart ? int.Parse(p.Substring(idStart, i - idStart)) : -1;
      object data = null;
      if (i < p.Length)
      {
        try { data = Json.Parse(p.Substring(i)); }
        catch (Exception e) { Debug.LogWarning("[TLR] 소켓 메시지 해석 실패: " + e.Message + " / " + p); return; }
      }
      switch (type)
      {
        case '0':
          Connected = true;
          OnConnected?.Invoke();
          break;
        case '4':
          LastError = Json.S(data, "message") ?? "연결이 거절되었습니다.";
          Close(LastError);
          break;
        case '1':
          Close("서버가 연결을 끊었습니다.");
          break;
        case '2':
          {
            var arr = Json.A(data); if (arr == null || arr.Count == 0) return;
            string name = arr[0] as string; if (name == null) return;
            OnEvent?.Invoke(name, arr.Count > 1 ? arr[1] : null);
            break;
          }
        case '3':
          {
            Action<object> cb;
            if (ackId >= 0 && acks.TryGetValue(ackId, out cb))
            {
              acks.Remove(ackId);
              var arr = Json.A(data);
              cb(arr != null && arr.Count > 0 ? arr[0] : null);
            }
            break;
          }
      }
    }

    void Close(string why)
    {
      bool notify = ws != null;
      if (ws != null) { ws.Dispose(); ws = null; }
      bool was = Connected; Connected = false;
      if (LastError == null && !was) LastError = why;
      if (notify) OnDisconnected?.Invoke(why);
    }

    public void Dispose()
    {
      if (ws != null) { ws.Dispose(); ws = null; }
      Connected = false;
    }
  }
}
