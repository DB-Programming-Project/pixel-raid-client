// 작은 JSON 파서/작성기. Unity JsonUtility 는 최상위 배열·사전·null 값을 못 다뤄서 Socket.IO 메시지용으로 따로 둔다.
// 파싱 결과: 객체 = Dictionary<string, object>, 배열 = List<object>, 숫자 = double, 문자열 = string, true/false = bool, null = null
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TLR.Net
{
  public static class Json
  {
    // ───────── 읽기 ─────────
    public static object Parse(string s)
    {
      if (string.IsNullOrEmpty(s)) return null;
      int i = 0; var v = Value(s, ref i); return v;
    }

    static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

    static object Value(string s, ref int i)
    {
      Ws(s, ref i);
      if (i >= s.Length) throw new FormatException("JSON 끝");
      char c = s[i];
      if (c == '{') return PObj(s, ref i);
      if (c == '[') return PArr(s, ref i);
      if (c == '"') return PStr(s, ref i);
      if (c == 't' && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
      if (c == 'f' && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
      if (c == 'n' && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
      return PNum(s, ref i);
    }

    static Dictionary<string, object> PObj(string s, ref int i)
    {
      var d = new Dictionary<string, object>(); i++;
      Ws(s, ref i); if (i < s.Length && s[i] == '}') { i++; return d; }
      while (i < s.Length)
      {
        Ws(s, ref i); string k = PStr(s, ref i); Ws(s, ref i);
        if (i >= s.Length || s[i] != ':') throw new FormatException("JSON ':' 없음"); i++;
        d[k] = Value(s, ref i); Ws(s, ref i);
        if (i < s.Length && s[i] == ',') { i++; continue; }
        if (i < s.Length && s[i] == '}') { i++; return d; }
        throw new FormatException("JSON 객체 형식");
      }
      throw new FormatException("JSON 객체 끝 없음");
    }

    static List<object> PArr(string s, ref int i)
    {
      var l = new List<object>(); i++;
      Ws(s, ref i); if (i < s.Length && s[i] == ']') { i++; return l; }
      while (i < s.Length)
      {
        l.Add(Value(s, ref i)); Ws(s, ref i);
        if (i < s.Length && s[i] == ',') { i++; continue; }
        if (i < s.Length && s[i] == ']') { i++; return l; }
        throw new FormatException("JSON 배열 형식");
      }
      throw new FormatException("JSON 배열 끝 없음");
    }

    static string PStr(string s, ref int i)
    {
      if (s[i] != '"') throw new FormatException("JSON 문자열 아님");
      var sb = new StringBuilder(); i++;
      while (i < s.Length)
      {
        char c = s[i++];
        if (c == '"') return sb.ToString();
        if (c != '\\') { sb.Append(c); continue; }
        char e = s[i++];
        switch (e)
        {
          case 'n': sb.Append('\n'); break;
          case 't': sb.Append('\t'); break;
          case 'r': sb.Append('\r'); break;
          case 'b': sb.Append('\b'); break;
          case 'f': sb.Append('\f'); break;
          case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
          default: sb.Append(e); break;
        }
      }
      throw new FormatException("JSON 문자열 끝 없음");
    }

    static double PNum(string s, ref int i)
    {
      int st = i;
      while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
      if (i == st) throw new FormatException("JSON 값 아님: " + s[i]);
      return double.Parse(s.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    // ───────── 쓰기 ─────────
    public static string Write(object o) { var sb = new StringBuilder(); W(sb, o); return sb.ToString(); }

    static void W(StringBuilder sb, object o)
    {
      if (o == null) { sb.Append("null"); return; }
      if (o is string) { WStr(sb, (string)o); return; }
      if (o is bool) { sb.Append((bool)o ? "true" : "false"); return; }
      if (o is int || o is long || o is short || o is byte) { sb.Append(Convert.ToInt64(o).ToString(CultureInfo.InvariantCulture)); return; }
      if (o is float || o is double || o is decimal) { sb.Append(Convert.ToDouble(o).ToString("R", CultureInfo.InvariantCulture)); return; }
      var dict = o as IDictionary;
      if (dict != null)
      {
        sb.Append('{'); bool first = true;
        foreach (DictionaryEntry kv in dict) { if (!first) sb.Append(','); first = false; WStr(sb, kv.Key.ToString()); sb.Append(':'); W(sb, kv.Value); }
        sb.Append('}'); return;
      }
      var list = o as IEnumerable;
      if (list != null)
      {
        sb.Append('['); bool first = true;
        foreach (var v in list) { if (!first) sb.Append(','); first = false; W(sb, v); }
        sb.Append(']'); return;
      }
      WStr(sb, o.ToString());
    }

    static void WStr(StringBuilder sb, string s)
    {
      sb.Append('"');
      foreach (char c in s)
      {
        switch (c)
        {
          case '"': sb.Append("\\\""); break;
          case '\\': sb.Append("\\\\"); break;
          case '\n': sb.Append("\\n"); break;
          case '\r': sb.Append("\\r"); break;
          case '\t': sb.Append("\\t"); break;
          default:
            if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c);
            break;
        }
      }
      sb.Append('"');
    }

    // ───────── 꺼내기 도우미 ─────────
    public static Dictionary<string, object> O(object o) { return o as Dictionary<string, object>; }
    public static List<object> A(object o) { return o as List<object>; }
    public static object Get(object o, string k) { var d = O(o); object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
    public static Dictionary<string, object> GetO(object o, string k) { return O(Get(o, k)); }
    public static List<object> GetA(object o, string k) { return A(Get(o, k)); }
    public static string S(object o, string k, string def = null)
    {
      var v = Get(o, k); if (v == null) return def;
      if (v is double) return ((double)v).ToString(CultureInfo.InvariantCulture);
      return v.ToString();
    }
    public static double D(object o, string k, double def = 0) { var v = Get(o, k); return v is double ? (double)v : def; }
    public static float F(object o, string k, float def = 0) { return (float)D(o, k, def); }
    public static int I(object o, string k, int def = 0) { var v = Get(o, k); return v is double ? (int)Math.Round((double)v) : def; }
    public static bool B(object o, string k, bool def = false) { var v = Get(o, k); return v is bool ? (bool)v : def; }
    public static bool Has(object o, string k) { var d = O(o); return d != null && d.ContainsKey(k); }

    // 짧게 사전 만들기: Json.Obj("a", 1, "b", "x")
    public static Dictionary<string, object> Obj(params object[] kv)
    {
      var d = new Dictionary<string, object>();
      for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
      return d;
    }
  }
}
