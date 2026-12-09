// 웹소켓 한 줄짜리 전송층. 에디터·PC 빌드 = .NET ClientWebSocket, 웹(WebGL) 빌드 = 브라우저 WebSocket (Plugins/WebGL/TlrWebSocket.jslib).
// 받은 메시지는 큐에 쌓아 두고 메인 스레드(Update)에서 꺼내 쓴다 — Unity API 는 메인 스레드에서만 부를 수 있어서.
using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TLR.Net
{
  public interface IWsTransport : IDisposable
  {
    void Connect(string url);
    void Send(string text);
    bool TryReceive(out string text);
    bool IsOpen { get; }
    bool IsClosed { get; }
    string Error { get; }
  }

  public static class WsFactory
  {
    public static IWsTransport Create()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
      return new BrowserWs();
#else
      return new NativeWs();
#endif
    }
  }

#if !UNITY_WEBGL || UNITY_EDITOR
  class NativeWs : IWsTransport
  {
    System.Net.WebSockets.ClientWebSocket ws;
    readonly CancellationTokenSource cts = new CancellationTokenSource();
    readonly ConcurrentQueue<string> inbox = new ConcurrentQueue<string>(), outbox = new ConcurrentQueue<string>();
    readonly SemaphoreSlim signal = new SemaphoreSlim(0);
    volatile bool open, closed; volatile string error;

    public bool IsOpen => open && !closed;
    public bool IsClosed => closed;
    public string Error => error;

    public void Connect(string url)
    {
      ws = new System.Net.WebSockets.ClientWebSocket();
      Task.Run(async () =>
      {
        try
        {
          await ws.ConnectAsync(new Uri(url), cts.Token);
          open = true;
          var sender = SendLoop();
          await ReceiveLoop();
        }
        catch (Exception e) { if (!cts.IsCancellationRequested) error = e.Message; }
        finally { closed = true; }
      });
    }

    async Task SendLoop()
    {
      try
      {
        while (!cts.IsCancellationRequested)
        {
          await signal.WaitAsync(cts.Token);
          string s;
          while (outbox.TryDequeue(out s))
          {
            var bytes = Encoding.UTF8.GetBytes(s);
            await ws.SendAsync(new ArraySegment<byte>(bytes), System.Net.WebSockets.WebSocketMessageType.Text, true, cts.Token);
          }
        }
      }
      catch (Exception e) { if (!cts.IsCancellationRequested) error = e.Message; }
    }

    async Task ReceiveLoop()
    {
      var buf = new byte[16384];
      var acc = new System.IO.MemoryStream();
      while (ws.State == System.Net.WebSockets.WebSocketState.Open && !cts.IsCancellationRequested)
      {
        var r = await ws.ReceiveAsync(new ArraySegment<byte>(buf), cts.Token);
        if (r.MessageType == System.Net.WebSockets.WebSocketMessageType.Close) { error = error ?? "서버가 연결을 닫았습니다."; break; }
        acc.Write(buf, 0, r.Count);
        if (!r.EndOfMessage) continue;
        if (r.MessageType == System.Net.WebSockets.WebSocketMessageType.Text) inbox.Enqueue(Encoding.UTF8.GetString(acc.GetBuffer(), 0, (int)acc.Length));
        acc.SetLength(0);
      }
    }

    public void Send(string text) { if (!IsOpen) return; outbox.Enqueue(text); signal.Release(); }
    public bool TryReceive(out string text) { return inbox.TryDequeue(out text); }

    public void Dispose()
    {
      if (closed && ws == null) return;
      // 나가기(room:leave)처럼 끊기 직전에 보낸 메시지가 버려지지 않게 최대 0.3초 기다렸다가 닫음
      var until = DateTime.UtcNow.AddMilliseconds(300);
      while (open && !closed && !outbox.IsEmpty && DateTime.UtcNow < until) Thread.Sleep(10);
      if (open && !closed) Thread.Sleep(50);
      cts.Cancel(); closed = true;
      try { ws?.Abort(); ws?.Dispose(); } catch (Exception) { }
    }
  }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
  class BrowserWs : IWsTransport
  {
    [DllImport("__Internal")] static extern int TlrWs_Open(string url);
    [DllImport("__Internal")] static extern int TlrWs_State(int id);
    [DllImport("__Internal")] static extern void TlrWs_Send(int id, string text);
    [DllImport("__Internal")] static extern string TlrWs_Next(int id);
    [DllImport("__Internal")] static extern string TlrWs_Error(int id);
    [DllImport("__Internal")] static extern void TlrWs_Close(int id);

    int id = -1; bool disposed;
    public bool IsOpen => id >= 0 && !disposed && TlrWs_State(id) == 1;
    public bool IsClosed => disposed || (id >= 0 && TlrWs_State(id) == 3);
    public string Error => id >= 0 ? TlrWs_Error(id) : null;

    public void Connect(string url) { id = TlrWs_Open(url); }
    public void Send(string text) { if (IsOpen) TlrWs_Send(id, text); }
    public bool TryReceive(out string text) { text = id >= 0 && !disposed ? TlrWs_Next(id) : null; return text != null; }
    public void Dispose() { if (disposed) return; disposed = true; if (id >= 0) TlrWs_Close(id); }
  }
#endif
}
