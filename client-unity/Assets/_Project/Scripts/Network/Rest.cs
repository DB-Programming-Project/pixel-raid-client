// REST 호출 (UnityWebRequest). 로그인 /api/v1/auth/*, 방 목록·만들기 /api/rooms.
// 결과는 메인 스레드 콜백으로: (성공 여부, 파싱된 JSON, 실패 메시지)
using System;
using System.Text;
using UnityEngine.Networking;

namespace TLR.Net
{
  public static class Rest
  {
    public static void Get(string url, string token, Action<bool, object, string> done) { Send("GET", url, token, null, done); }
    public static void Post(string url, string token, object body, Action<bool, object, string> done) { Send("POST", url, token, body ?? Json.Obj(), done); }

    static void Send(string method, string url, string token, object body, Action<bool, object, string> done)
    {
      var req = new UnityWebRequest(url, method);
      if (body != null)
      {
        req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(Json.Write(body)));
        req.SetRequestHeader("Content-Type", "application/json");
      }
      req.downloadHandler = new DownloadHandlerBuffer();
      if (!string.IsNullOrEmpty(token)) req.SetRequestHeader("Authorization", "Bearer " + token);
      req.timeout = 10;
      UnityWebRequestAsyncOperation op;
      try { op = req.SendWebRequest(); }
      catch (Exception e)
      {
        // 예: http 주소인데 Player 설정의 "Allow downloads over HTTP" 가 꺼져 있으면 여기서 예외 → 화면이 "…중"에서 멈추지 않게 오류로 돌려줌
        req.Dispose();
        string msg = e.Message.Contains("Insecure") ? "http 연결이 막혀 있습니다 (Player 설정 Allow downloads over HTTP → Always allowed)" : e.Message;
        done(false, null, msg); return;
      }
      op.completed += _ =>
      {
        object json = null; string text = req.downloadHandler != null ? req.downloadHandler.text : null;
        try { json = Json.Parse(text); } catch (Exception) { }
        bool ok = req.result == UnityWebRequest.Result.Success;
        string err = ok ? null : ErrorMessage(json) ?? (req.responseCode == 0 ? "서버에 연결할 수 없습니다." : req.error);
        if (ok && Json.Has(json, "ok") && !Json.B(json, "ok")) { ok = false; err = ErrorMessage(json) ?? "요청이 거절되었습니다."; }
        req.Dispose();
        done(ok, json, err);
      };
    }

    // 서버 오류 형식 두 가지: { ok:false, error:{code,message} } / { error:{code,message,details} }
    public static string ErrorMessage(object json)
    {
      var e = Json.GetO(json, "error");
      return e != null ? Json.S(e, "message") : null;
    }

    // JWT 가운데 부분(payload)만 풀어 봄 — 서명 검증은 서버가 함. userId·nickname 표시용
    public static object DecodeJwt(string token)
    {
      try
      {
        var parts = token.Split('.'); if (parts.Length < 2) return null;
        string b = parts[1].Replace('-', '+').Replace('_', '/');
        while (b.Length % 4 != 0) b += "=";
        return Json.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(b)));
      }
      catch (Exception) { return null; }
    }
  }
}
