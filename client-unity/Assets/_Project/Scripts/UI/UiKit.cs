// 코드로 uGUI 를 만드는 도우미 + 한글 폰트.
// 한글 폰트: Resources/Fonts/Korean.ttf 가 있으면 그것(WebGL 필수), 없으면 OS 폰트(Windows: 맑은 고딕)로 대체.
using UnityEngine;
using UnityEngine.UI;

namespace TLR.UI
{
  public static class Fonts
  {
    static Font font;
    public static Font Main
    {
      get
      {
        if (font != null) return font;
        font = Resources.Load<Font>("Fonts/Korean");
        if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans KR", "NanumGothic" }, 16);
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return font;
      }
    }

    // 게임에서 쓰는 글자를 미리 폰트 텍스처에 올려 둠.
    // (동적 폰트는 처음 보는 글자가 나오면 텍스처를 다시 만드는데, 웹에서는 그 순간 글자가 흰 네모로 보임)
    const string Used = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]^_`abcdefghijklmnopqrstuvwxyz{|}~·×…‹›→★✓가각간갈감강같개거걸검게격견결겹경계고골곳공관광괴교구군굵궁궤귀그극근금기까깨꺼꼴꽃꾼꿰끌끔끝끼나낙난날내냥넓네녕노뇌누눈느는늘니닉님닝다닥단닫달담당닿대던덩덫도독돋돌동되두둔둥뒤드득든들딕딜따때떡떨뚫뛰뜨라람랐래랙략러레려력령례로록뢰료류륙륜르른를름리릭린림링마막만맑망맞매멈메며면멸명모무묶물밀바박반받발방백버번범법베벽변별병보복본볼봉부분불붉브블비빈빙빛빠빨사살삼상새생샷서석선설섬섯성세소속솜솟송쇄수순스슬습승시식신실심십쌍쌓써쓰씩아안암앙앞애야약어얼업없었에엘여역연열영옆예오옥온올완왕요용우운울웅원월위유으은을음의이인일임입잇있자작잡장재쟁저적전절점정제져조족존좌주준줄줍중증지직진짐집짧째쪽찌찍차착참창찾채처천철체쳐초추축춘출충층치카칸칼커케켬켭코쿨크큰클큼킬타탄탱터테텍통투튐트팅파판팡패퍼펙평포폭표풍프피필하한할합해향허험헤혈형호혼홀화확환활황회획후휘흔흡희힌힐";
    static float warmedScale = -1;
    public static void Prewarm(float scale)
    {
      if (Mathf.Abs(scale - warmedScale) < 0.01f) return; warmedScale = scale;
      var f = Main;
      // 처음 뜨는 글자가 나오는 곳(머리 위 스킬 이름·데미지·알림)만 준비. 너무 많이 올리면 폰트 텍스처가 커져 글자가 뭉개짐
      foreach (var sz in new[] { 12, 14 }) f.RequestCharactersInTexture(Used, Mathf.RoundToInt(sz * scale), FontStyle.Bold);
    }
  }

  public static class UiKit
  {
    public static readonly Color Panel = Px.Hex("#17131f", 0.94f), Line = Px.Hex("#3a2f48"), Gold = Px.Hex("#ffe3a2"), Gold2 = Px.Hex("#c6a36b"), Sub = Px.Hex("#9d93ad"), Txt = Px.Hex("#ece6f4");

    public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
      var go = new GameObject(name, typeof(RectTransform));
      var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
      rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
      return rt;
    }
    public static RectTransform At(string name, Transform parent, float ax, float ay, float x, float y, float w, float h)
    {
      return Rect(name, parent, new Vector2(ax, ay), new Vector2(ax, ay), new Vector2(ax, ay), new Vector2(x, y), new Vector2(w, h));
    }
    public static RectTransform Stretch(string name, Transform parent)
    {
      var rt = Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); return rt;
    }

    public static Image Img(RectTransform rt, Color c, bool raycast = false)
    {
      var i = rt.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = raycast; return i;
    }
    public static Image Box(string name, Transform parent, float ax, float ay, float x, float y, float w, float h, Color bg, bool border = true)
    {
      var rt = At(name, parent, ax, ay, x, y, w, h); var img = Img(rt, bg, true);
      if (border) { var o = rt.gameObject.AddComponent<Outline>(); o.effectColor = Line; o.effectDistance = new Vector2(2, -2); }
      return img;
    }

    public static Text Label(Transform parent, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
    {
      var rt = Stretch("txt", parent);
      var t = rt.gameObject.AddComponent<Text>();
      t.font = Fonts.Main; t.text = text; t.fontSize = size; t.color = c; t.alignment = align; t.fontStyle = style;
      t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; t.alignByGeometry = true; // 한글 OS 폰트의 위아래 여백 때문에 글자가 아래로 처지는 문제 방지
      var sh = rt.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.85f); sh.effectDistance = new Vector2(1, -1);
      return t;
    }
    public static Text TextAt(string name, Transform parent, float ax, float ay, float x, float y, float w, float h, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter)
    {
      var rt = At(name, parent, ax, ay, x, y, w, h); var t = Label(rt, text, size, c, align); return t;
    }

    public static Button MakeButton(Transform parent, float ax, float ay, float x, float y, float w, float h, string text, System.Action onClick, bool primary = false)
    {
      var img = Box("btn_" + text, parent, ax, ay, x, y, w, h, primary ? Px.Hex("#a97a35") : Px.Hex("#2a2236"));
      var b = img.gameObject.AddComponent<Button>();
      var cb = b.colors; cb.highlightedColor = new Color(1.15f, 1.1f, 1f); cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f); b.colors = cb;
      b.onClick.AddListener(() => { if (onClick != null) onClick(); });
      Label(img.transform, text, 15, primary ? Px.Hex("#1a1008") : Txt);
      return b;
    }

    public static InputField MakeInput(Transform parent, float ax, float ay, float x, float y, float w, float h, string placeholder)
    {
      var img = Box("input", parent, ax, ay, x, y, w, h, Px.Hex("#0f0c15"));
      // 글자 영역: 상자 안쪽 여백 10/4, 한 줄, 그림자 없음 (InputField 캐럿·선택 영역과 위치가 어긋나지 않게)
      var area = Rect("textArea", img.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
      area.offsetMin = new Vector2(10, 4); area.offsetMax = new Vector2(-10, -4);
      area.gameObject.AddComponent<RectMask2D>();
      var t = Plain(area, 14, Txt, FontStyle.Normal); t.supportRichText = false;
      var ph = Plain(area, 14, Sub, FontStyle.Normal); ph.text = placeholder;
      var f = img.gameObject.AddComponent<InputField>(); f.textComponent = t; f.placeholder = ph; f.characterLimit = 80;
      f.lineType = InputField.LineType.SingleLine; f.caretWidth = 2; f.customCaretColor = true; f.caretColor = Txt;
      return f;
    }
    static Text Plain(Transform parent, int size, Color c, FontStyle style)
    {
      var rt = Stretch("txt", parent);
      var t = rt.gameObject.AddComponent<Text>();
      t.font = Fonts.Main; t.fontSize = size; t.color = c; t.fontStyle = style; t.alignment = TextAnchor.MiddleLeft;
      t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Truncate; t.raycastTarget = false; t.alignByGeometry = true; // 한글 OS 폰트의 위아래 여백 때문에 글자가 아래로 처지는 문제 방지
      return t;
    }

    // 가로 막대 (fill 0~1)
    public static Image Bar(Transform parent, float ax, float ay, float x, float y, float w, float h, Color fill, Color bg)
    {
      var b = At("bar", parent, ax, ay, x, y, w, h); Img(b, bg);
      var f = Rect("fill", b, Vector2.zero, new Vector2(1, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
      var img = Img(f, fill); return img;
    }
    public static void SetBar(Image fill, float v) { var rt = (RectTransform)fill.transform; rt.anchorMax = new Vector2(Mathf.Clamp01(v), 1); }
  }
}
