// 서버 없이 개발할 때 쓰는 네트워크 클라이언트 (게임 기능 정의서 07장: INetworkClient 뒤에 통신을 숨긴다).
// 같은 이벤트·DTO 를 MockServer 가 만들어 준다. 실서버가 생기면 RealtimeClient(Socket.IO 또는 WebSocket)로 교체.
using System;
using System.Collections.Generic;
using TLR.Mock;

namespace TLR.Net
{
  public class MockNetworkClient : INetworkClient
  {
    public string PlayerId { get; private set; }
    public string Mode { get { return "mock"; } }
    public event Action<string, object> OnEvent;

    readonly MockServer server;
    readonly Queue<KeyValuePair<string, object>> inbox = new Queue<KeyValuePair<string, object>>();
    readonly Queue<KeyValuePair<string, object>> outbox = new Queue<KeyValuePair<string, object>>();
    float latency;     // 왕복 지연 흉내 (초)
    float sendT;

    public MockNetworkClient(string nickname, bool fast, int startStage, float latencyMs = 40)
    {
      latency = latencyMs / 1000f;
      server = new MockServer((t, o) => inbox.Enqueue(new KeyValuePair<string, object>(t, o)), nickname, fast, startStage);
      PlayerId = server.MyId;
      server.Begin();
    }

    public void Send(string type, object payload) { outbox.Enqueue(new KeyValuePair<string, object>(type, payload)); }

    public void Tick(float dt)
    {
      sendT += dt;
      if (sendT >= latency * 0.5f)
      {
        sendT = 0;
        while (outbox.Count > 0) { var m = outbox.Dequeue(); server.Receive(PlayerId, m.Key, m.Value); }
      }
      server.Update(dt);
      while (inbox.Count > 0)
      {
        var e = inbox.Dequeue();
        var h = OnEvent; if (h == null) continue;
        try { h(e.Key, e.Value); } catch (System.Exception ex) { UnityEngine.Debug.LogException(ex); } // 이벤트 하나가 터져도 나머지는 처리
      }
    }

    public void Dispose() { OnEvent = null; }
  }
}
