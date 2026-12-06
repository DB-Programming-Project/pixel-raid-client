// 구운 원본 이펙트 재생기.
// · 스킬: 스킬 라이브러리(SKILL FORGE V16) 원본 코드를 라이브러리 구도(시전자→172px 앞 표적)로 30fps 프레임 굽기, 뒤/앞 2레이어, 원본 팔레트 양자화 포함.
//   왼쪽 조준이면 시전자 기준 좌우 반전, 조준 기울기만큼 회전. 이펙트 1px = 화면 2px (PPU 16).
// · 몬스터: 몬스터 랩 V11 원본 combatFx / deathFx 를 4방향 × 고정 거리로 굽기. 1px = 1px (PPU 32).
using System.Collections.Generic;
using UnityEngine;

namespace TLR.FX
{
  [System.Serializable] public class LayerMeta { public int x, y, w, h, cols, rows; public int[] empty; }
  [System.Serializable] public class SceneMeta { public float w, h, px, py, tx, ty, gy; }

  [System.Serializable]
  public class SkillFxMeta
  {
    public string key, name, cls, tag; public bool evo; public float dur; public float[] hits; public int fps, frames;
    public SceneMeta scene; public float[] pdx, pdy, pface, pscale, pmt, dark; public string[] ppose, ptint;
    public bool hasBack, hasTop; public LayerMeta back, top;
  }

  [System.Serializable]
  public class MonFxMeta
  {
    public string key, kind, sheet; public int sk, d, fps, frames; public bool basic; public float dur, ox, oy, tgx, tgy;
    public string[] pmode; public int[] pframe; public float[] padv;
    public bool hasFx; public LayerMeta fx;
  }

  public struct SkillPose { public float dx, dy, face, scale, motionTime; public string pose, tint; public bool flip, leap; }

  public static class FxCache
  {
    static readonly Dictionary<string, SkillFxMeta> skill = new Dictionary<string, SkillFxMeta>();
    static readonly Dictionary<string, MonFxMeta> mon = new Dictionary<string, MonFxMeta>();
    public static SkillFxMeta Skill(string key)
    {
      SkillFxMeta m; if (skill.TryGetValue(key, out m)) return m;
      m = Res.Json<SkillFxMeta>("Fx/Skills/" + key); skill[key] = m; return m;
    }
    public static MonFxMeta Mon(string key)
    {
      MonFxMeta m; if (mon.TryGetValue(key, out m)) return m;
      m = Res.Json<MonFxMeta>("Fx/Monsters/" + key); mon[key] = m; return m;
    }
    public static Sprite Frame(string texPath, LayerMeta L, int f, float ppu)
    {
      if (L == null || f < 0 || (L.empty != null && f < L.empty.Length && L.empty[f] == 1)) return null;
      var t = Res.FxTex(texPath); if (t == null) return null;
      return Res.FxFrame(t, f % L.cols, f / L.cols, L.w, L.h, 0, 0, ppu);
    }
  }

  // ───────── 스킬 이펙트 ─────────
  public class SkillFxPlayer : MonoBehaviour
  {
    class Inst { public SkillFxMeta m; public float t; public string caster; public bool flip, leap; public GameObject root; public SpriteRenderer back, top; }
    readonly List<Inst> list = new List<Inst>();
    SpriteRenderer dark;
    public const int BackOrder = -2000, TopOrder = 30000;

    void Awake()
    {
      var go = new GameObject("SkillDarken"); go.transform.SetParent(transform, false);
      dark = go.AddComponent<SpriteRenderer>(); dark.sprite = Res.White; dark.color = new Color(0.03f, 0.03f, 0.055f, 0);
      dark.sortingOrder = TopOrder - 1; go.transform.position = new Vector3(20, 11.25f, 0); go.transform.localScale = new Vector3(48, 30, 1);
    }

    // x,y: 시전 위치(타일), flip: 왼쪽 조준, aim: 기울기(rad, Y 위 +)
    public void Play(string fxKey, string casterId, Vector2 at, bool flip, float aim, bool leap)
    {
      var m = FxCache.Skill(fxKey); if (m == null) return;
      var root = new GameObject("SkillFx_" + m.name);
      root.transform.SetParent(transform, false);
      root.transform.position = new Vector3(at.x, at.y, 0);
      root.transform.localScale = new Vector3(flip ? -1 : 1, 1, 1);
      root.transform.localRotation = Quaternion.Euler(0, 0, (flip ? -aim : aim) * Mathf.Rad2Deg);
      var inst = new Inst { m = m, caster = casterId, flip = flip, leap = leap, root = root };
      if (m.hasBack) inst.back = Layer(root, m, m.back, BackOrder);
      if (m.hasTop) inst.top = Layer(root, m, m.top, TopOrder);
      list.Add(inst);
      Apply(inst);
    }

    static SpriteRenderer Layer(GameObject root, SkillFxMeta m, LayerMeta L, int order)
    {
      var go = new GameObject(order < 0 ? "back" : "top"); go.transform.SetParent(root.transform, false);
      // 라이브러리 1px = 화면 2px → 월드 = (px * 2) / 32
      go.transform.localPosition = new Vector3((L.x - m.scene.px) * 2f / Px.PPU, -(L.y - m.scene.py) * 2f / Px.PPU, 0);
      var sr = go.AddComponent<SpriteRenderer>(); sr.sortingOrder = order; return sr;
    }

    void Apply(Inst i)
    {
      int f = Mathf.Min(i.m.frames - 1, Mathf.FloorToInt(i.t * i.m.fps));
      if (i.back != null) i.back.sprite = FxCache.Frame("Fx/Skills/" + i.m.key + "_back", i.m.back, f, Px.PPU / 2f);
      if (i.top != null) i.top.sprite = FxCache.Frame("Fx/Skills/" + i.m.key + "_top", i.m.top, f, Px.PPU / 2f);
    }

    public bool PoseFor(string casterId, out SkillPose pose)
    {
      foreach (var i in list)
        if (i.caster == casterId && i.t < i.m.dur)
        {
          int f = Mathf.Min(i.m.frames - 1, Mathf.FloorToInt(i.t * i.m.fps));
          pose = new SkillPose { dx = i.m.pdx[f], dy = i.m.pdy[f], face = i.m.pface[f], scale = i.m.pscale[f], motionTime = i.m.pmt[f], pose = i.m.ppose[f], tint = i.m.ptint[f], flip = i.flip, leap = i.leap };
          return true;
        }
      pose = default(SkillPose); return false;
    }

    public void Clear() { foreach (var i in list) Destroy(i.root); list.Clear(); }

    void Update()
    {
      float d = 0;
      for (int k = list.Count - 1; k >= 0; k--)
      {
        var i = list[k]; i.t += Time.deltaTime;
        if (i.t >= i.m.dur) { Destroy(i.root); list.RemoveAt(k); continue; }
        Apply(i);
        int f = Mathf.Min(i.m.frames - 1, Mathf.FloorToInt(i.t * i.m.fps));
        if (i.m.dark != null && f < i.m.dark.Length) d = Mathf.Max(d, i.m.dark[f]);
      }
      var c = dark.color; c.a = d; dark.color = c;
    }
  }

  // ───────── 몬스터 기술·기본 공격·사망 이펙트 ─────────
  public class MonsterFxPlayer : MonoBehaviour
  {
    class Inst { public MonFxMeta m; public float t, dur; public GameObject root; public SpriteRenderer sr; public string tex; }
    readonly List<Inst> list = new List<Inst>();

    public static string ActKey(int sk, bool basic, int species, int d) { return basic ? "mbasic_" + species.ToString("00") + "_d" + d : "mskill_" + sk.ToString("00") + "_d" + d; }

    public MonFxMeta Meta(string key) { return FxCache.Mon(key); }

    // at: 몬스터 발 위치(월드), elapsed: 이미 지난 시간
    public void Play(string key, Vector2 at, float scale, int order, float elapsed = 0)
    {
      var m = FxCache.Mon(key); if (m == null || !m.hasFx) return;
      var root = new GameObject("MonFx_" + key); root.transform.SetParent(transform, false);
      root.transform.position = new Vector3(at.x, at.y, 0); root.transform.localScale = new Vector3(scale, scale, 1);
      var go = new GameObject("fx"); go.transform.SetParent(root.transform, false);
      go.transform.localPosition = new Vector3((m.fx.x - m.ox) / Px.PPU, -(m.fx.y - m.oy) / Px.PPU, 0);
      var sr = go.AddComponent<SpriteRenderer>(); sr.sortingOrder = order;
      var inst = new Inst { m = m, t = elapsed, dur = m.dur, root = root, sr = sr, tex = "Fx/Monsters/" + (string.IsNullOrEmpty(m.sheet) ? m.key : m.sheet) + "_png" };
      list.Add(inst); Apply(inst);
    }

    void Apply(Inst i)
    {
      int f = Mathf.Min(i.m.frames - 1, Mathf.FloorToInt(i.t * i.m.fps));
      i.sr.sprite = FxCache.Frame(i.tex, i.m.fx, f, Px.PPU);
    }

    public void Clear() { foreach (var i in list) Destroy(i.root); list.Clear(); }

    void Update()
    {
      for (int k = list.Count - 1; k >= 0; k--)
      {
        var i = list[k]; i.t += Time.deltaTime;
        if (i.t >= i.dur) { Destroy(i.root); list.RemoveAt(k); continue; }
        Apply(i);
      }
    }
  }
}
