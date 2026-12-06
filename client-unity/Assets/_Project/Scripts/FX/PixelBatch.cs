// 픽셀 효과용 동적 메시: 매 프레임 1px 사각형·다각형을 모아 한 번에 그린다 (Phaser Graphics 대용).
// 좌표는 원본과 같은 "화면 px, Y 아래가 +" (MapToWorld 로 월드 변환). 각성·상자·전조·조준선 등 코드로 그리는 연출에 쓴다.
using System.Collections.Generic;
using UnityEngine;

namespace TLR.FX
{
  [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
  public class PixelBatch : MonoBehaviour
  {
    Mesh mesh;
    readonly List<Vector3> v = new List<Vector3>();
    readonly List<Color32> c = new List<Color32>();
    readonly List<int> tri = new List<int>();
    readonly List<Vector2> uv = new List<Vector2>();

    public static PixelBatch Create(string name, Transform parent, int sortingOrder)
    {
      var go = new GameObject(name);
      go.transform.SetParent(parent, false);
      var pb = go.AddComponent<PixelBatch>();
      var mr = go.GetComponent<MeshRenderer>();
      mr.sharedMaterial = Res.SpriteMaterial;
      mr.sortingOrder = sortingOrder;
      var tex = Res.White.texture;
      var mpb = new MaterialPropertyBlock(); mpb.SetTexture("_MainTex", tex); mr.SetPropertyBlock(mpb);
      return pb;
    }

    public int SortingOrder { set { GetComponent<MeshRenderer>().sortingOrder = value; } }

    void Awake()
    {
      mesh = new Mesh { name = "PixelBatch", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
      mesh.MarkDynamic();
      GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // 화면 px(Y 아래) → 월드
    public static Vector3 W(float x, float y) { return new Vector3(x / Px.PPU, (Px.MapH - y) / Px.PPU, 0); }

    public void Clear() { v.Clear(); c.Clear(); tri.Clear(); uv.Clear(); }

    public void Rect(float x, float y, float w, float h, Color col, float a = 1f)
    {
      if (a <= 0) return;
      col.a *= Mathf.Clamp01(a);
      float x0 = Mathf.Round(x), y0 = Mathf.Round(y), x1 = x0 + Mathf.Max(1, Mathf.Round(w)), y1 = y0 + Mathf.Max(1, Mathf.Round(h));
      Quad(W(x0, y0), W(x1, y0), W(x1, y1), W(x0, y1), col);
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col)
    {
      int i = v.Count; Color32 k = col;
      v.Add(a); v.Add(b); v.Add(d); v.Add(e);
      c.Add(k); c.Add(k); c.Add(k); c.Add(k);
      uv.Add(new Vector2(0.5f, 0.5f)); uv.Add(new Vector2(0.5f, 0.5f)); uv.Add(new Vector2(0.5f, 0.5f)); uv.Add(new Vector2(0.5f, 0.5f));
      tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
    }

    // 다각형 (화면 px 점들, 볼록) 채우기
    public void Poly(IList<Vector2> pts, Color col, float a = 1f)
    {
      if (pts.Count < 3 || a <= 0) return;
      col.a *= Mathf.Clamp01(a); Color32 k = col;
      int i0 = v.Count;
      for (int i = 0; i < pts.Count; i++) { v.Add(W(pts[i].x, pts[i].y)); c.Add(k); uv.Add(new Vector2(0.5f, 0.5f)); }
      for (int i = 1; i < pts.Count - 1; i++) { tri.Add(i0); tri.Add(i0 + i); tri.Add(i0 + i + 1); }
    }

    static readonly List<Vector2> tmp = new List<Vector2>();
    public void Disc(float x, float y, float r, Color col, float a = 1f, float sy = 1f)
    {
      if (r <= 0) return; tmp.Clear(); int n = Mathf.Clamp(Mathf.CeilToInt(r * 0.6f), 12, 48);
      for (int i = 0; i < n; i++) { float t = i * Mathf.PI * 2 / n; tmp.Add(new Vector2(x + Mathf.Cos(t) * r, y + Mathf.Sin(t) * r * sy)); }
      Poly(tmp, col, a);
    }
    public void Sector(float x, float y, float r, float a0, float a1, Color col, float a = 1f)
    {
      if (r <= 0) return; tmp.Clear(); tmp.Add(new Vector2(x, y)); int n = Mathf.Clamp(Mathf.CeilToInt((a1 - a0) * r / 6), 6, 40);
      for (int i = 0; i <= n; i++) { float t = Mathf.Lerp(a0, a1, i / (float)n); tmp.Add(new Vector2(x + Mathf.Cos(t) * r, y + Mathf.Sin(t) * r)); }
      Poly(tmp, col, a);
    }
    // 테두리 (점선 느낌의 2px 점)
    public void Ring(float x, float y, float rx, float ry, Color col, float w = 2, float a = 1f)
    {
      if (rx <= 0 || a <= 0) return; int n = Mathf.Max(16, Mathf.CeilToInt(rx * 0.9f));
      for (int i = 0; i < n; i++) { float t = i * Mathf.PI * 2 / n; Rect(x + Mathf.Cos(t) * rx - w / 2, y + Mathf.Sin(t) * ry - w / 2, w, w, col, a); }
    }
    public void Line(float x1, float y1, float x2, float y2, Color col, float w = 2, float a = 1f)
    {
      int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1)) / 2));
      for (int i = 0; i <= n; i++) Rect(x1 + (x2 - x1) * i / n - w / 2, y1 + (y2 - y1) * i / n - w / 2, w, w, col, a);
    }
    public void ArcLine(float x, float y, float r, float a0, float a1, Color col, float w = 2, float a = 1f)
    {
      int n = Mathf.Max(6, Mathf.CeilToInt((a1 - a0) * r / 2));
      for (int i = 0; i <= n; i++) { float t = Mathf.Lerp(a0, a1, i / (float)n); Rect(x + Mathf.Cos(t) * r - w / 2, y + Mathf.Sin(t) * r - w / 2, w, w, col, a); }
    }

    public void Commit()
    {
      mesh.Clear();
      if (v.Count == 0) return;
      mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0, false);
      mesh.RecalculateBounds();
    }
  }
}
