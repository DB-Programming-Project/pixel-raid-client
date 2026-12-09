// 월드 위에 뜨는 글자: 이름표·피해 숫자·안내 문구. 화면 공간 캔버스에 월드 좌표를 맞춰 그린다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TLR.UI
{
  public class WorldUI : MonoBehaviour
  {
    class Label { public Text t; public int frame; }
    class Float { public Text t; public Vector3 at; public float age, dur, dx; public bool big; }
    readonly Dictionary<string, Label> labels = new Dictionary<string, Label>();
    readonly List<Float> floats = new List<Float>();
    RectTransform root; Camera cam; int frame;

    public static WorldUI Create(Transform canvas, Camera cam)
    {
      var rt = UiKit.Stretch("WorldUI", canvas);
      var w = rt.gameObject.AddComponent<WorldUI>(); w.root = rt; w.cam = cam; return w;
    }

    Vector2 ToCanvas(Vector3 world)
    {
      var sp = cam.WorldToScreenPoint(world); Vector2 lp;
      RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out lp);
      return lp;
    }

    Text NewText(int size)
    {
      var rt = UiKit.Rect("w", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(320, 30));
      var t = rt.gameObject.AddComponent<Text>(); t.font = Fonts.Main; t.fontSize = size; t.alignment = TextAnchor.LowerCenter; t.raycastTarget = false; t.alignByGeometry = true;
      t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.fontStyle = FontStyle.Bold;
      var o = rt.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.04f, 0.03f, 0.06f, 1); o.effectDistance = new Vector2(1.5f, -1.5f);
      return t;
    }

    // 매 프레임 호출해야 유지되는 이름표 (월드 좌표 위)
    public void Tag(string key, Vector3 world, string text, Color c, int size = 12)
    {
      Label l; if (!labels.TryGetValue(key, out l)) { l = new Label { t = NewText(size) }; labels[key] = l; }
      l.frame = frame; l.t.text = text; l.t.color = c; l.t.fontSize = size; l.t.enabled = true;
      ((RectTransform)l.t.transform).anchoredPosition = ToCanvas(world);
    }

    // 떠오르는 숫자/문구
    public void Pop(Vector3 world, string text, Color c, int size = 14, float dur = 0.9f, bool big = false)
    {
      var t = NewText(size); t.text = text; t.color = c;
      floats.Add(new Float { t = t, at = world, dur = dur, dx = Random.Range(-8f, 8f), big = big });
    }

    void LateUpdate()
    {
      foreach (var kv in labels) if (kv.Value.frame != frame) kv.Value.t.enabled = false;
      frame++;
      for (int i = floats.Count - 1; i >= 0; i--)
      {
        var f = floats[i]; f.age += Time.deltaTime; float k = f.age / f.dur;
        if (k >= 1) { Destroy(f.t.gameObject); floats.RemoveAt(i); continue; }
        var p = ToCanvas(f.at); float rise = 18 + Mathf.SmoothStep(0, 1, Mathf.Min(1, k * 1.4f)) * 28;
        ((RectTransform)f.t.transform).anchoredPosition = p + new Vector2(f.dx, rise);
        float s = k < 0.12f ? 1 + (0.12f - k) * (f.big ? 5 : 3) : 1; f.t.transform.localScale = new Vector3(s, s, 1);
        var c = f.t.color; c.a = 1 - Mathf.Clamp01((k - 0.7f) / 0.3f); f.t.color = c;
      }
    }

    public void ClearFloats() { foreach (var f in floats) Destroy(f.t.gameObject); floats.Clear(); }
  }
}
