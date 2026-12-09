// 리소스 로딩 & 스프라이트 자르기.
// · 캐릭터·몬스터·UI 그림: Resources/Art (Editor/PixelArtImporter 가 Point 필터·압축 없음으로 자동 설정)
// · 구운 원본 이펙트: Resources/Fx/**  (*.bytes = PNG 원본 바이트, *.json = 프레임 정보) → 필요할 때 디코딩, 단계가 바뀌면 해제
// ※ 지금은 Resources 로 시작하고, 정의서의 Addressables(asset_key 주소)로 옮길 때 이 파일만 바꾸면 된다.
using System.Collections.Generic;
using UnityEngine;

namespace TLR
{
  public static class Res
  {
    static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    static readonly Dictionary<string, Texture2D> fxTex = new Dictionary<string, Texture2D>();
    static Material spriteMat;

    public static Texture2D Tex(string path)
    {
      Texture2D t;
      if (tex.TryGetValue(path, out t) && t != null) return t;
      t = Resources.Load<Texture2D>(path);
      if (t == null) { Debug.LogError("[TLR] 그림을 찾을 수 없음: Resources/" + path); t = Texture2D.whiteTexture; }
      t.filterMode = FilterMode.Point;
      tex[path] = t; return t;
    }

    // (x,y)=왼쪽 위 기준 px, pivot=왼쪽 위 기준 px
    public static Sprite Slice(string path, int x, int y, int w, int h, float pivotX, float pivotY, float ppu = Px.PPU)
    {
      string key = path + "|" + x + "|" + y + "|" + w + "|" + h + "|" + pivotX + "|" + pivotY + "|" + ppu;
      Sprite s; if (sprites.TryGetValue(key, out s) && s != null) return s;
      var t = Tex(path);
      s = Sprite.Create(t, new Rect(x, t.height - y - h, w, h), new Vector2(pivotX / w, 1f - pivotY / h), ppu, 0, SpriteMeshType.FullRect);
      s.name = key; sprites[key] = s; return s;
    }

    // ── 구운 이펙트 (PNG 바이트)
    public static Texture2D FxTex(string path)
    {
      Texture2D t;
      if (fxTex.TryGetValue(path, out t) && t != null) return t;
      var ta = Resources.Load<TextAsset>(path);
      if (ta == null) { Debug.LogWarning("[TLR] 이펙트 없음: Resources/" + path); return null; }
      t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = path };
      t.LoadImage(ta.bytes, true);
      Resources.UnloadAsset(ta);
      fxTex[path] = t; return t;
    }

    public static T Json<T>(string path) where T : class
    {
      var ta = Resources.Load<TextAsset>(path);
      if (ta == null) { Debug.LogWarning("[TLR] JSON 없음: Resources/" + path); return null; }
      var o = JsonUtility.FromJson<T>(ta.text);
      Resources.UnloadAsset(ta);
      return o;
    }

    // 쓰지 않는 이펙트 텍스처 해제 (keep 에 든 접두어는 남김)
    public static void PurgeFx(ICollection<string> keepPrefixes)
    {
      var drop = new List<string>();
      foreach (var k in fxTex.Keys)
      {
        bool keep = false;
        foreach (var p in keepPrefixes) if (k.StartsWith(p)) { keep = true; break; }
        if (!keep) drop.Add(k);
      }
      foreach (var k in drop) { if (fxTex[k] != null) Object.Destroy(fxTex[k]); fxTex.Remove(k); }
      var sdrop = new List<string>();
      foreach (var kv in sprites) if (kv.Value == null || kv.Value.texture == null) sdrop.Add(kv.Key);
      foreach (var k in sdrop) sprites.Remove(k);
    }

    public static Sprite FxFrame(Texture2D t, int col, int row, int w, int h, float pivotX, float pivotY, float ppu)
    {
      string key = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(t) + "|" + col + "|" + row + "|" + ppu + "|" + pivotX + "|" + pivotY;
      Sprite s; if (sprites.TryGetValue(key, out s) && s != null) return s;
      s = Sprite.Create(t, new Rect(col * w, t.height - (row + 1) * h, w, h), new Vector2(pivotX / w, 1f - pivotY / h), ppu, 0, SpriteMeshType.FullRect);
      sprites[key] = s; return s;
    }

    // 현재 렌더 파이프라인의 기본 스프라이트 재질 (URP 2D 면 Sprite-Lit-Default, 내장이면 Sprites-Default)
    public static Material SpriteMaterial
    {
      get
      {
        if (spriteMat != null) return spriteMat;
        var go = new GameObject("tmp"); var sr = go.AddComponent<SpriteRenderer>();
        spriteMat = sr.sharedMaterial; Object.Destroy(go);
        if (spriteMat == null) spriteMat = new Material(Shader.Find("Sprites/Default"));
        return spriteMat;
      }
    }

    // 1x1 유닛 흰 스프라이트 (사각형·막대·화면 덮개용)
    static Sprite white;
    public static Sprite White
    {
      get
      {
        if (white != null) return white;
        var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var c = new Color32[16]; for (int i = 0; i < 16; i++) c[i] = new Color32(255, 255, 255, 255);
        t.SetPixels32(c); t.Apply();
        white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4); // 1x1 유닛
        return white;
      }
    }
  }
}
