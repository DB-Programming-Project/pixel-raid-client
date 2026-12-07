// 웹(WebGL) 빌드용 브라우저 WebSocket 연결. C# 쪽은 Scripts/Network/WebSocketTransport.cs 의 BrowserWs.
// 받은 메시지는 JS 배열에 쌓아 두고 C#이 매 프레임 TlrWs_Next 로 하나씩 꺼낸다.
mergeInto(LibraryManager.library, {
  TlrWs_Open: function (urlPtr) {
    var url = UTF8ToString(urlPtr);
    if (!Module.tlrWs) Module.tlrWs = { next: 1, map: {} };
    var id = Module.tlrWs.next++;
    var s = { ws: null, q: [], state: 0, err: '' };
    Module.tlrWs.map[id] = s;
    try {
      s.ws = new WebSocket(url);
      s.ws.onopen = function () { s.state = 1; };
      s.ws.onmessage = function (e) { if (typeof e.data === 'string') s.q.push(e.data); };
      s.ws.onerror = function () { if (!s.err) s.err = '웹소켓 연결 오류'; };
      s.ws.onclose = function (e) { s.state = 3; if (!s.err) s.err = '연결 종료 (' + e.code + ')'; };
    } catch (e) {
      s.state = 3; s.err = String(e);
    }
    return id;
  },

  TlrWs_State: function (id) {
    var s = Module.tlrWs && Module.tlrWs.map[id];
    return s ? s.state : 3;
  },

  TlrWs_Send: function (id, textPtr) {
    var s = Module.tlrWs && Module.tlrWs.map[id];
    if (s && s.state === 1) s.ws.send(UTF8ToString(textPtr));
  },

  TlrWs_Next: function (id) {
    var s = Module.tlrWs && Module.tlrWs.map[id];
    if (!s || !s.q.length) return 0;
    var str = s.q.shift();
    var n = lengthBytesUTF8(str) + 1;
    var buf = _malloc(n);
    stringToUTF8(str, buf, n);
    return buf;
  },

  TlrWs_Error: function (id) {
    var s = Module.tlrWs && Module.tlrWs.map[id];
    if (!s || !s.err) return 0;
    var n = lengthBytesUTF8(s.err) + 1;
    var buf = _malloc(n);
    stringToUTF8(s.err, buf, n);
    return buf;
  },

  TlrWs_Close: function (id) {
    var s = Module.tlrWs && Module.tlrWs.map[id];
    if (!s) return;
    try { if (s.ws) s.ws.close(); } catch (e) {}
    delete Module.tlrWs.map[id];
  }
});
