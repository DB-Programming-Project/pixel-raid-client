// 전투 HUD (팀원 Hud.ts · AugmentPanel.ts · Inventory.ts 이식, uGUI 로 코드 생성)
// 단계 표시 · 보스 체력 · 파티 HP/MP · 내 HP/MP · 스킬 칸(좌클릭/Q/E/C/R) · 채팅 · 알림 · 증강 카드(원본 이펙트 미리보기) · 보상 카드 · 가방 · 전멸 화면
using System.Collections.Generic;
using TLR.Data;
using TLR.FX;
using TLR.Net;
using UnityEngine;
using UnityEngine.UI;

namespace TLR.UI
{
  public class Hud : MonoBehaviour
  {
    INetworkClient net; string myId; RectTransform root;
    Text stTitle, stSub, bossName, bossHp; Image bossFill; GameObject bossBar;
    readonly List<PartyFrame> party = new List<PartyFrame>();
    Text myName, myClass, myHpT, myMpT; Image myHp, myMp;
    readonly Dictionary<string, SlotUI> slots = new Dictionary<string, SlotUI>();
    RectTransform toastRoot; Text bannerTitle, bannerSub; CanvasGroup bannerGroup; float bannerT;
    RectTransform chatLog; InputField chatIn; readonly List<Text> chatLines = new List<Text>();
    GameObject retryBtn, retryWait; bool isHost = true;
    GameObject endPanel; Text endMsg; // 레이드 종료 (팀원 이탈 등) → 로비로
    // 다시 도전은 방장만 (서버 규칙과 같음). 방장이 아니면 버튼 대신 안내 문구
    public void SetHost(bool host) { isHost = host; if (retryBtn != null) { retryBtn.SetActive(host); retryWait.SetActive(!host); } }
    GameObject augmentPanel, rewardCard, bagPanel, failPanel; RectTransform augCards, bagList; Text rewardInfo; ItemDto rewardItem;
    readonly List<SkillPreview> previews = new List<SkillPreview>();
    SnapshotDto last; string offerId; int chatClosedFrame = -10;
    public System.Action onLeave;
    public float ShakeAmount { get; private set; }

    class PartyFrame { public GameObject go; public Text name, info; public Image hp, mp, bar; }
    class SlotUI { public Image bg, cd; public Text key, name, cdt, mp; public float flash; }
    SlotUI gSlot; Image gFill; // 합동 필살기 (G) 게이지

    public bool Blocking { get { return (endPanel != null && endPanel.activeSelf) || (augmentPanel != null && augmentPanel.activeSelf) || (bagPanel != null && bagPanel.activeSelf) || (chatIn != null && chatIn.isFocused); } }

    public static Hud Create(Transform canvas, INetworkClient net)
    {
      var rt = UiKit.Stretch("Hud", canvas);
      var h = rt.gameObject.AddComponent<Hud>(); h.net = net; h.myId = net.PlayerId; h.root = rt; h.Build(); return h;
    }

    void Build()
    {
      // 단계
      stTitle = UiKit.TextAt("stage", root, 0.5f, 1, 0, -8, 600, 26, "", 20, UiKit.Gold); ((RectTransform)stTitle.transform).pivot = new Vector2(0.5f, 1);
      stSub = UiKit.TextAt("stageSub", root, 0.5f, 1, 0, -34, 600, 18, "", 13, Px.Hex("#d8cfe6")); ((RectTransform)stSub.transform).pivot = new Vector2(0.5f, 1);
      var bb = UiKit.At("boss", root, 0.5f, 1, 0, -56, 440, 40); ((RectTransform)bb).pivot = new Vector2(0.5f, 1); bossBar = bb.gameObject;
      bossName = UiKit.TextAt("bn", bb, 0.5f, 1, 0, 0, 440, 16, "", 13, Px.Hex("#ffb0c0"));
      bossFill = UiKit.Bar(bb, 0.5f, 1, 0, -18, 440, 12, Px.Hex("#d8483c"), Px.Hex("#1a0a12"));
      bossHp = UiKit.TextAt("bh", bb, 0.5f, 1, 0, -18, 440, 12, "", 10, Color.white);
      // 파티
      for (int i = 0; i < 4; i++)
      {
        var f = new PartyFrame();
        var box = UiKit.Box("pf" + i, root, 0, 1, 12, -12 - i * 54, 196, 48, Px.Hex("#0e0a14", 0.8f)); ((RectTransform)box.transform).pivot = new Vector2(0, 1); f.go = box.gameObject;
        f.bar = UiKit.Img(UiKit.At("cls", box.transform, 0, 0.5f, 2, 0, 4, 44), Color.white);
        f.name = UiKit.TextAt("n", box.transform, 0, 1, 10, -3, 110, 18, "", 12, Color.white, TextAnchor.MiddleLeft); ((RectTransform)f.name.transform).pivot = new Vector2(0, 1);
        f.info = UiKit.TextAt("i", box.transform, 1, 1, -6, -3, 90, 18, "", 11, UiKit.Sub, TextAnchor.MiddleRight); ((RectTransform)f.info.transform).pivot = new Vector2(1, 1);
        f.hp = UiKit.Bar(box.transform, 0, 0, 10, 14, 178, 7, Px.Hex("#59e36b"), Px.Hex("#1a1220")); ((RectTransform)f.hp.transform.parent).pivot = new Vector2(0, 0.5f);
        f.mp = UiKit.Bar(box.transform, 0, 0, 10, 6, 178, 3, Px.Hex("#5fb6ff"), Px.Hex("#1a1220")); ((RectTransform)f.mp.transform.parent).pivot = new Vector2(0, 0.5f);
        party.Add(f);
      }
      // 내 상태 + 스킬 칸
      var mine = UiKit.Box("mine", root, 0.5f, 0, -190, 12, 210, 74, Px.Hex("#0e0a14", 0.85f)); ((RectTransform)mine.transform).pivot = new Vector2(0.5f, 0);
      myName = UiKit.TextAt("nm", mine.transform, 0, 1, 8, -4, 120, 16, "", 12, UiKit.Gold, TextAnchor.MiddleLeft); ((RectTransform)myName.transform).pivot = new Vector2(0, 1);
      myClass = UiKit.TextAt("cl", mine.transform, 0, 1, 8, -21, 194, 14, "", 11, Color.white, TextAnchor.MiddleLeft); ((RectTransform)myClass.transform).pivot = new Vector2(0, 1);
      myClass.horizontalOverflow = HorizontalWrapMode.Overflow; // 무기 이름이 길어도 줄바꿈 안 함
      myHp = UiKit.Bar(mine.transform, 0.5f, 0, 0, 24, 192, 13, Px.Hex("#4fd062"), Px.Hex("#1a1220")); myHpT = UiKit.TextAt("hpt", mine.transform, 0.5f, 0, 0, 24, 192, 13, "", 10, Color.white);
      myMp = UiKit.Bar(mine.transform, 0.5f, 0, 0, 8, 192, 11, Px.Hex("#4a8fd8"), Px.Hex("#1a1220")); myMpT = UiKit.TextAt("mpt", mine.transform, 0.5f, 0, 0, 8, 192, 11, "", 9, Color.white);
      string[] keys = { "A", "Q", "E", "C", "R" };
      for (int i = 0; i < keys.Length; i++)
      {
        var s = new SlotUI(); string k = keys[i];
        s.bg = UiKit.Box("slot" + k, root, 0.5f, 0, -36 + i * 60, 14, 54, 54, Px.Hex("#1a1424")); ((RectTransform)s.bg.transform).pivot = new Vector2(0.5f, 0);
        s.cd = UiKit.Img(UiKit.Rect("cd", s.bg.transform, Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), new Color(0, 0, 0, 0.72f));
        s.key = UiKit.TextAt("k", s.bg.transform, 0, 1, 3, -1, 40, 14, k == "A" ? "좌클릭" : k, 11, UiKit.Gold, TextAnchor.UpperLeft); ((RectTransform)s.key.transform).pivot = new Vector2(0, 1);
        s.name = UiKit.TextAt("n", s.bg.transform, 0.5f, 0.5f, 0, -6, 52, 30, "", 10, Color.white);
        s.cdt = UiKit.TextAt("t", s.bg.transform, 0.5f, 0.5f, 0, 0, 52, 30, "", 17, Color.white);
        s.mp = UiKit.TextAt("mp", s.bg.transform, 1, 0, -3, 2, 30, 12, "", 9, Px.Hex("#7fb6ff"), TextAnchor.LowerRight); ((RectTransform)s.mp.transform).pivot = new Vector2(1, 0);
        slots[k] = s;
      }
      // 합동 필살기 G: 게이지가 아래에서 위로 차오름. 네 직업이 모두 모여야 해금
      {
        var s = new SlotUI();
        s.bg = UiKit.Box("slotG", root, 0.5f, 0, -36 + 5 * 60 + 6, 14, 54, 54, Px.Hex("#1a1424")); ((RectTransform)s.bg.transform).pivot = new Vector2(0.5f, 0);
        gFill = UiKit.Img(UiKit.Rect("gauge", s.bg.transform, Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Px.Hex("#c99a3c", 0.55f));
        s.key = UiKit.TextAt("k", s.bg.transform, 0, 1, 3, -1, 40, 14, "G", 11, UiKit.Gold, TextAnchor.UpperLeft); ((RectTransform)s.key.transform).pivot = new Vector2(0, 1);
        s.name = UiKit.TextAt("n", s.bg.transform, 0.5f, 0.5f, 0, -6, 52, 30, "", 10, Color.white);
        var btn = s.bg.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => net.Send(Ev.ComboStart, new object()));
        gSlot = s;
      }
      // 오른쪽 위 버튼
      UiKit.MakeButton(root, 1, 1, -60, -26, 96, 32, "가방 (I)", ToggleBag);
      UiKit.MakeButton(root, 1, 1, -60, -64, 96, 32, "로비로", () => { if (onLeave != null) onLeave(); });
      // 알림 · 배너
      toastRoot = UiKit.At("toasts", root, 0.5f, 1, 0, -104, 600, 200); toastRoot.pivot = new Vector2(0.5f, 1);
      var vl = toastRoot.gameObject.AddComponent<VerticalLayoutGroup>(); vl.childAlignment = TextAnchor.UpperCenter; vl.spacing = 4; vl.childControlHeight = false; vl.childControlWidth = false; vl.childForceExpandHeight = false; vl.childForceExpandWidth = false;
      var bn = UiKit.At("banner", root, 0.5f, 0.6f, 0, 0, 900, 120); bannerGroup = bn.gameObject.AddComponent<CanvasGroup>(); bannerGroup.alpha = 0; bannerGroup.blocksRaycasts = false;
      bannerTitle = UiKit.TextAt("bt", bn, 0.5f, 0.5f, 0, 22, 900, 60, "", 44, UiKit.Gold); bannerSub = UiKit.TextAt("bs", bn, 0.5f, 0.5f, 0, -24, 900, 30, "", 16, Px.Hex("#efe6ff"));
      // 채팅
      chatLog = UiKit.At("chatLog", root, 0, 0, 12, 50, 320, 130); chatLog.pivot = new Vector2(0, 0);
      var cl = chatLog.gameObject.AddComponent<VerticalLayoutGroup>(); cl.childAlignment = TextAnchor.LowerLeft; cl.childControlHeight = false; cl.childForceExpandHeight = false; cl.childControlWidth = true;
      chatIn = UiKit.MakeInput(root, 0, 0, 12, 14, 300, 28, "Enter 로 채팅"); ((RectTransform)chatIn.transform).pivot = new Vector2(0, 0);
      chatIn.onEndEdit.AddListener(v => { if (!string.IsNullOrEmpty(v.Trim())) net.Send(Ev.Chat, new ChatCmd { message = v }); chatIn.text = ""; chatIn.DeactivateInputField(); chatClosedFrame = Time.frameCount; });
      BuildPanels();
    }

    void BuildPanels()
    {
      // 증강
      var ap = UiKit.Stretch("augment", root); UiKit.Img(ap, new Color(0.02f, 0.01f, 0.04f, 0.6f), true); augmentPanel = ap.gameObject;
      var am = UiKit.Box("modal", ap, 0.5f, 0.5f, 0, 0, 760, 380, Px.Hex("#1f1829"));
      UiKit.TextAt("t", am.transform, 0.5f, 1, 0, -26, 700, 30, "LEVEL UP · 스킬 증강", 22, UiKit.Gold);
      UiKit.TextAt("s", am.transform, 0.5f, 1, 0, -52, 700, 20, "하나를 고르세요 · 카드의 이펙트는 스킬 라이브러리 원본", 13, UiKit.Sub);
      augCards = UiKit.At("cards", am.transform, 0.5f, 0.5f, 0, -24, 720, 280);
      augmentPanel.SetActive(false);
      // 보상 카드
      var rc = UiKit.Box("reward", root, 0.5f, 0.5f, 0, -150, 380, 150, Px.Hex("#1f1829")); rewardCard = rc.gameObject;
      UiKit.TextAt("t", rc.transform, 0.5f, 1, 0, -20, 360, 26, "무기 획득!", 18, UiKit.Gold);
      rewardInfo = UiKit.TextAt("i", rc.transform, 0.5f, 0.5f, 0, 6, 360, 50, "", 14, Color.white);
      UiKit.MakeButton(rc.transform, 0.5f, 0, -70, 26, 120, 34, "장착", () => { if (rewardItem != null) net.Send(Ev.Equip, new EquipCmd { inventoryId = rewardItem.inventoryId }); rewardCard.SetActive(false); }, true);
      UiKit.MakeButton(rc.transform, 0.5f, 0, 70, 26, 120, 34, "가방에 두기", () => rewardCard.SetActive(false));
      rewardCard.SetActive(false);
      // 가방
      var bp = UiKit.Box("bag", root, 0.5f, 0.5f, 0, 0, 520, 420, Px.Hex("#1f1829")); bagPanel = bp.gameObject;
      UiKit.TextAt("t", bp.transform, 0.5f, 1, 0, -24, 500, 28, "가방", 20, UiKit.Gold);
      bagList = UiKit.At("list", bp.transform, 0.5f, 1, 0, -50, 480, 300); bagList.pivot = new Vector2(0.5f, 1);
      var bl = bagList.gameObject.AddComponent<VerticalLayoutGroup>(); bl.spacing = 6; bl.childControlHeight = false; bl.childForceExpandHeight = false; bl.childControlWidth = true; bl.childAlignment = TextAnchor.UpperCenter;
      UiKit.MakeButton(bp.transform, 0.5f, 0, 0, 30, 120, 34, "닫기 (I)", ToggleBag);
      bagPanel.SetActive(false);
      // 전멸
      var fp = UiKit.Stretch("fail", root); UiKit.Img(fp, new Color(0.02f, 0.01f, 0.04f, 0.6f), true); failPanel = fp.gameObject;
      var fm = UiKit.Box("modal", fp, 0.5f, 0.5f, 0, 0, 380, 170, Px.Hex("#1f1829"));
      UiKit.TextAt("t", fm.transform, 0.5f, 1, 0, -30, 360, 34, "전멸", 26, Px.Hex("#ff5a6a"));
      UiKit.TextAt("s", fm.transform, 0.5f, 0.5f, 0, 4, 360, 22, "같은 단계를 직업·장비 그대로 다시 도전합니다", 13, UiKit.Sub);
      retryBtn = UiKit.MakeButton(fm.transform, 0.5f, 0, 0, 28, 180, 36, "다시 도전", () => net.Send(Ev.Retry, new object()), true).gameObject;
      retryWait = UiKit.TextAt("w", fm.transform, 0.5f, 0, 0, 30, 360, 24, "방장이 다시 도전을 누르면 시작합니다", 14, UiKit.Gold).gameObject;
      SetHost(isHost);
      failPanel.SetActive(false);
      // 레이드 종료
      var ep = UiKit.Stretch("runEnd", root); UiKit.Img(ep, new Color(0.02f, 0.01f, 0.04f, 0.72f), true); endPanel = ep.gameObject;
      var em = UiKit.Box("modal", ep, 0.5f, 0.5f, 0, 0, 400, 170, Px.Hex("#1f1829"));
      UiKit.TextAt("t", em.transform, 0.5f, 1, 0, -30, 380, 34, "레이드 종료", 26, UiKit.Gold);
      endMsg = UiKit.TextAt("s", em.transform, 0.5f, 0.5f, 0, 4, 380, 22, "", 13, Px.Hex("#efe6ff"));
      UiKit.MakeButton(em.transform, 0.5f, 0, 0, 28, 180, 36, "로비로", () => { if (onLeave != null) onLeave(); }, true);
      endPanel.SetActive(false);
    }

    public void ShowRunEnd(string message)
    {
      endMsg.text = message; endPanel.SetActive(true); endPanel.transform.SetAsLastSibling();
      if (failPanel != null) failPanel.SetActive(false); if (augmentPanel != null) augmentPanel.SetActive(false); if (bagPanel != null) bagPanel.SetActive(false);
    }

    // ───────── 갱신 ─────────
    public void Refresh(SnapshotDto s)
    {
      last = s; if (s == null) return;
      stTitle.text = s.stage != null ? (s.stage.practice ? "연습장" : "STAGE " + s.stage.label) : "";
      EnemyDto boss = null; int alive = 0; foreach (var e in s.enemies) if (e.alive) { alive++; if (e.boss) boss = e; }
      string sub = s.stage != null ? s.stage.title : "";
      if (s.status == "REWARD") sub = s.reward == null ? "보상 정리 중…" : s.reward.kind == "CLASS" ? "직업 상자를 열어 보세요 (누구든 열 수 있음)" : "보상 상자를 열어 보세요";
      stSub.text = sub;
      bossBar.SetActive(boss != null);
      if (boss != null) { bossName.text = boss.name; UiKit.SetBar(bossFill, boss.maxHp > 0 ? (float)boss.hp / boss.maxHp : 0); bossHp.text = boss.hp + " / " + boss.maxHp; }
      for (int i = 0; i < party.Count; i++)
      {
        var f = party[i]; var p = i < s.players.Count ? s.players[i] : null; f.go.SetActive(p != null); if (p == null) continue;
        int cid = p.classId ?? 0;
        f.name.text = p.nickname + (p.id == myId ? " (나)" : ""); f.name.color = p.id == myId ? UiKit.Gold : Color.white;
        f.info.text = "Lv." + p.level + " " + ClassData.Names[cid]; f.bar.color = Px.Hex(ClassData.Colors[cid]);
        UiKit.SetBar(f.hp, p.maxHp > 0 ? (float)p.hp / p.maxHp : 0); UiKit.SetBar(f.mp, p.maxMp > 0 ? p.mp / p.maxMp : 0);
        var cg = f.go.GetComponent<CanvasGroup>(); if (cg == null) cg = f.go.AddComponent<CanvasGroup>(); cg.alpha = p.alive ? 1 : 0.45f;
      }
      RefreshCombo(s);
      PlayerDto me = null; foreach (var p in s.players) if (p.id == myId) me = p;
      if (me != null)
      {
        int cid = me.classId ?? 0;
        myName.text = "Lv." + me.level + " " + me.nickname; myClass.text = ClassData.Names[cid] + (me.weapon != null ? " · " + me.weapon.name : ""); myClass.color = Px.Hex(ClassData.Colors[cid]);
        UiKit.SetBar(myHp, me.maxHp > 0 ? (float)me.hp / me.maxHp : 0); myHpT.text = me.hp + " / " + me.maxHp;
        UiKit.SetBar(myMp, me.maxMp > 0 ? me.mp / me.maxMp : 0); myMpT.text = Mathf.FloorToInt(me.mp) + " / " + me.maxMp;
        foreach (var kv in slots)
        {
          var u = kv.Value; u.flash = Mathf.Max(0, u.flash - Time.deltaTime);
          if (kv.Key == "A") { u.name.text = me.classId.HasValue ? (cid == 2 || cid == 4 ? "원거리" : "기본 공격") : "원투"; u.cd.rectTransform.anchorMax = new Vector2(1, 0); u.cdt.text = ""; u.mp.text = ""; u.bg.color = Px.Hex("#1a1424"); continue; }
          SkillSlotDto sl = null; foreach (var q in me.skills) if (q.slot == kv.Key) sl = q;
          if (sl == null) { u.name.text = kv.Key == "R" ? "궁극기\n(예정)" : "빈 칸"; u.name.color = UiKit.Sub; u.cd.rectTransform.anchorMax = new Vector2(1, 0); u.cdt.text = ""; u.mp.text = ""; }
          else
          {
            u.name.text = sl.name; u.name.color = sl.isEvolved ? Px.Hex("#ffd36b") : Color.white;
            float r = sl.cooldownMs > 0 ? Mathf.Clamp01((float)sl.remainingMs / sl.cooldownMs) : 0;
            u.cd.rectTransform.anchorMax = new Vector2(1, r);
            u.cdt.text = sl.remainingMs > 50 ? (sl.remainingMs < 1000 ? (sl.remainingMs / 1000f).ToString("0.0") : Mathf.CeilToInt(sl.remainingMs / 1000f).ToString()) : "";
            u.name.enabled = sl.remainingMs <= 50;
            u.mp.text = sl.mpCost > 0 ? sl.mpCost.ToString() : ""; u.mp.color = me.mp < sl.mpCost ? Px.Hex("#ff6a6a") : Px.Hex("#7fb6ff");
          }
          u.bg.color = u.flash > 0 ? Px.Hex("#6a1a24") : Px.Hex("#1a1424");
        }
      }
      failPanel.SetActive(s.status == "FAILED");
      if (augmentPanel.activeSelf && (s.self == null || s.self.augment == null || s.self.augment.offerId != offerId)) HideAugment();
      if (bagPanel.activeSelf) RefreshBag();
    }

    void Update()
    {
      if (bannerT > 0) { bannerT -= Time.deltaTime; bannerGroup.alpha = Mathf.Clamp01(bannerT / 0.3f); }
      ShakeAmount = Mathf.Max(0, ShakeAmount - Time.deltaTime * 18);
      foreach (var p in previews) p.Tick(Time.deltaTime);
      var kb = UnityEngine.InputSystem.Keyboard.current;
      if (kb != null)
      {
        if (kb.enterKey.wasPressedThisFrame && !chatIn.isFocused && Time.frameCount - chatClosedFrame > 2) { chatIn.Select(); chatIn.ActivateInputField(); }
        if (kb.iKey.wasPressedThisFrame && !chatIn.isFocused) ToggleBag();
        if (kb.escapeKey.wasPressedThisFrame) { bagPanel.SetActive(false); rewardCard.SetActive(false); }
      }
    }

    // ───────── 알림 ─────────
    public void Toast(string msg, Color c, string sub = null)
    {
      var box = UiKit.Box("toast", toastRoot, 0.5f, 1, 0, 0, 420, sub != null ? 42 : 28, Px.Hex("#100a18", 0.9f));
      // 글자 칸을 상자 안에 늘려 붙임 (위치 계산 없이 상자 가운데에 맞춰짐)
      var main = UiKit.Rect("t", box.transform, new Vector2(0, sub != null ? 0.45f : 0), Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
      main.offsetMin = new Vector2(6, main.offsetMin.y); main.offsetMax = new Vector2(-6, 0);
      UiKit.Label(main, msg, 14, c);
      if (sub != null) { var sr = UiKit.Rect("s", box.transform, Vector2.zero, new Vector2(1, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); sr.offsetMin = new Vector2(6, 2); sr.offsetMax = new Vector2(-6, 0); UiKit.Label(sr, sub, 11, UiKit.Sub, TextAnchor.MiddleCenter, FontStyle.Normal); }
      Destroy(box.gameObject, 2.8f);
      while (toastRoot.childCount > 5) DestroyImmediate(toastRoot.GetChild(0).gameObject);
    }
    public void Banner(string title, string sub, float dur) { bannerTitle.text = title; bannerSub.text = sub; bannerT = dur; bannerGroup.alpha = 1; }
    public void Shake(float v) { ShakeAmount = Mathf.Max(ShakeAmount, v); }
    void RefreshCombo(SnapshotDto s)
    {
      if (gSlot == null) return;
      float g = Mathf.Clamp(s.comboGauge, 0, 100);
      gFill.rectTransform.anchorMax = new Vector2(1, s.comboUnlocked ? g / 100f : 0);
      bool ready = s.comboUnlocked && g >= 100 && s.combo == null && s.status == "COMBAT";
      if (!s.comboUnlocked) { gSlot.name.text = "합동\n4직업 필요"; gSlot.name.color = UiKit.Sub; }
      else if (s.combo != null) { gSlot.name.text = "결속 중"; gSlot.name.color = UiKit.Gold; }
      else if (ready) { gSlot.name.text = "합동\n발동!"; gSlot.name.color = Color.white; }
      else { gSlot.name.text = "합동\n" + Mathf.FloorToInt(g) + "%"; gSlot.name.color = Color.white; }
      float pulse = ready ? 0.5f + 0.5f * Mathf.Sin(Time.time * 6) : 0;
      gSlot.bg.color = Color.Lerp(Px.Hex("#1a1424"), Px.Hex("#7a5a1e"), pulse);
    }

    public void FlashSlot(string slot) { SlotUI u; if (slots.TryGetValue(slot, out u)) u.flash = 0.25f; }
    public void Chat(string nick, string msg, bool sys)
    {
      var rt = UiKit.Rect("line", chatLog, Vector2.zero, Vector2.zero, new Vector2(0, 0), Vector2.zero, new Vector2(320, 18));
      UiKit.Img(rt, new Color(0, 0, 0, 0.35f));
      var t = UiKit.Label(rt, sys ? msg : "<color=#ffe3a2>" + Esc(nick) + "</color> " + Esc(msg), 12, sys ? Px.Hex("#a99cc0") : Color.white, TextAnchor.MiddleLeft, sys ? FontStyle.Italic : FontStyle.Normal);
      ((RectTransform)t.transform).offsetMin = new Vector2(6, 0);
      chatLines.Add(t);
      while (chatLog.childCount > 7) DestroyImmediate(chatLog.GetChild(0).gameObject);
    }
    static string Esc(string s) { return (s ?? "").Replace("<", "‹").Replace(">", "›"); }

    // ───────── 증강 카드 ─────────
    public void ShowAugment(AugmentOfferDto offer)
    {
      HideAugment(); offerId = offer.offerId;
      for (int i = 0; i < offer.options.Count; i++)
      {
        var o = offer.options[i]; var d = SkillData.Find(o.skillId, o.isEvolved); if (d == null) continue;
        var card = UiKit.Box("card" + i, augCards, 0.5f, 0.5f, -240 + i * 240, 0, 224, 270, Px.Hex("#120f19"));
        var btn = card.gameObject.AddComponent<Button>(); string opt = o.optionId;
        btn.onClick.AddListener(() => { net.Send(Ev.AugmentSelect, new AugmentSelectCmd { offerId = offerId, optionId = opt }); HideAugment(); });
        var pv = UiKit.At("preview", card.transform, 0.5f, 1, 0, -8, 216, 126); pv.pivot = new Vector2(0.5f, 1); UiKit.Img(pv, Px.Hex("#232533"));
        var mask = pv.gameObject.AddComponent<RectMask2D>();
        previews.Add(new SkillPreview(pv, d));
        UiKit.TextAt("k", card.transform, 0, 1, 10, -140, 200, 16, (o.isEvolved ? "진화 · " : "새 스킬 · ") + (o.slot ?? "") + " 칸", 11, o.isEvolved ? Px.Hex("#ffb347") : Px.Hex("#7dff9a"), TextAnchor.MiddleLeft).rectTransform.pivot = new Vector2(0, 1);
        UiKit.TextAt("n", card.transform, 0, 1, 10, -158, 204, 22, d.name, 16, Color.white, TextAnchor.MiddleLeft).rectTransform.pivot = new Vector2(0, 1);
        UiKit.TextAt("d", card.transform, 0, 1, 10, -184, 204, 54, d.desc, 12, Px.Hex("#c9c0d8"), TextAnchor.UpperLeft).rectTransform.pivot = new Vector2(0, 1);
        UiKit.TextAt("m", card.transform, 0, 0, 10, 8, 204, 16, "재사용 " + d.cd + "초" + (d.mp > 0 ? " · 마나 " + d.mp : ""), 11, UiKit.Sub, TextAnchor.MiddleLeft).rectTransform.pivot = new Vector2(0, 0);
      }
      augmentPanel.SetActive(true);
    }
    void HideAugment()
    {
      previews.Clear(); offerId = null;
      for (int i = augCards.childCount - 1; i >= 0; i--) Destroy(augCards.GetChild(i).gameObject);
      augmentPanel.SetActive(false);
    }

    // ───────── 보상 카드 · 가방 ─────────
    public void ShowRewardCard(ItemDto item)
    {
      rewardItem = item; var def = ItemData.Get(item.itemId);
      rewardInfo.text = "<color=" + ItemData.RarityColor[item.rarity] + ">" + item.name + " [" + ItemData.RarityName[item.rarity] + "]</color>\n" + ClassData.Names[item.classId] + " 전용 · " + ItemData.Stats(item.itemId, item.atk);
      rewardCard.SetActive(true);
    }
    void ToggleBag() { bagPanel.SetActive(!bagPanel.activeSelf); if (bagPanel.activeSelf) RefreshBag(); }
    string bagKey;
    void RefreshBag()
    {
      if (last == null || last.self == null) return;
      PlayerDto me = null; foreach (var p in last.players) if (p.id == myId) me = p;
      string key = (me != null && me.weapon != null ? me.weapon.inventoryId : "-") + "|" + last.self.inventory.Count; foreach (var i in last.self.inventory) key += i.inventoryId;
      if (key == bagKey) return; bagKey = key;
      for (int i = bagList.childCount - 1; i >= 0; i--) Destroy(bagList.GetChild(i).gameObject);
      if (me != null && me.weapon != null) Row(me.weapon, true, me);
      foreach (var it in last.self.inventory) Row(it, false, me);
      if ((me == null || me.weapon == null) && last.self.inventory.Count == 0) UiKit.Label(UiKit.Rect("empty", bagList, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480, 40)), "아직 무기가 없어요 (1-5 ~ 1-9 보상 상자)", 13, UiKit.Sub);
    }
    void Row(ItemDto it, bool equipped, PlayerDto me)
    {
      var rt = UiKit.Rect("row", bagList, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480, 48)); UiKit.Img(rt, Px.Hex("#120f19"));
      var icon = UiKit.At("icon", rt, 0, 0.5f, 8, 0, 40, 40); icon.pivot = new Vector2(0, 0.5f);
      var img = UiKit.Img(icon, Color.white); img.sprite = Res.Slice("Art/UI/weapon_icons", ItemData.RarityIndex(it.rarity) * 24, (it.classId - 1) * 24, 24, 24, 12, 12);
      var t = UiKit.TextAt("t", rt, 0, 0.5f, 56, 0, 300, 44, "<color=" + ItemData.RarityColor[it.rarity] + ">" + it.name + "</color>\n<size=11><color=#9d93ad>" + ClassData.Names[it.classId] + " 전용 · " + ItemData.Stats(it.itemId, it.atk) + "</color></size>", 13, Color.white, TextAnchor.MiddleLeft); t.rectTransform.pivot = new Vector2(0, 0.5f);
      if (equipped) UiKit.TextAt("eq", rt, 1, 0.5f, -14, 0, 100, 30, "장착 중", 12, Px.Hex("#7dff9a"), TextAnchor.MiddleRight).rectTransform.pivot = new Vector2(1, 0.5f);
      else
      {
        bool can = me != null && me.classId.HasValue && me.classId.Value == it.classId; string inv = it.inventoryId;
        var b = UiKit.MakeButton(rt, 1, 0.5f, -50, 0, 80, 30, can ? "장착" : "직업 다름", () => net.Send(Ev.Equip, new EquipCmd { inventoryId = inv }));
        b.interactable = can;
      }
    }
  }

  // 증강 카드: 스킬 라이브러리 원래 장면(시전자 + 이펙트) 반복 재생
  public class SkillPreview
  {
    readonly SkillFxMeta m; readonly Image back, top, caster; readonly string cls; float t; readonly RectTransform scene;
    public SkillPreview(RectTransform parent, SkillDef d)
    {
      m = FxCache.Skill(d.fxKey); cls = d.cls; if (m == null) return;
      // 굽기 장면(360x210)을 0.6배로
      scene = UiKit.Rect("scene", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(-m.scene.w * 0.3f - 6, m.scene.h * 0.3f + 4), new Vector2(m.scene.w, m.scene.h));
      scene.localScale = new Vector3(0.6f, 0.6f, 1);
      back = Layer(m.hasBack ? m.back : null);
      var cr = UiKit.Rect("caster", scene, new Vector2(0, 1), new Vector2(0, 1), new Vector2(57f / 120f, 12f / 92f), new Vector2(m.scene.px, -m.scene.py), new Vector2(120, 92));
      cr.localScale = new Vector3(0.6f, 0.6f, 1); caster = cr.gameObject.AddComponent<Image>(); caster.raycastTarget = false;
      top = Layer(m.hasTop ? m.top : null);
      Tick(0); // 첫 프레임에 그림 없는 Image(흰 네모)가 보이지 않게 바로 채움
    }
    Image Layer(LayerMeta L)
    {
      if (L == null) return null;
      var rt = UiKit.Rect("layer", scene, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(L.x, -L.y), new Vector2(L.w, L.h));
      var img = rt.gameObject.AddComponent<Image>(); img.raycastTarget = false; return img;
    }
    public void Tick(float dt)
    {
      if (m == null) return;
      t = (t + dt) % (m.dur + 0.4f); float tt = Mathf.Min(t, m.dur); int f = Mathf.Min(m.frames - 1, Mathf.FloorToInt(tt * m.fps));
      if (back != null) { var s = FxCache.Frame("Fx/Skills/" + m.key + "_back", m.back, f, Px.PPU / 2); back.sprite = s; back.enabled = s != null; }
      if (top != null) { var s = FxCache.Frame("Fx/Skills/" + m.key + "_top", m.top, f, Px.PPU / 2); top.sprite = s; top.enabled = s != null; }
      bool atk = m.ppose[f] == "atk" || m.ppose[f] == "atk0";
      caster.sprite = atk ? Game.Sheets.Hero(cls, "attack", Mathf.FloorToInt(m.pmt[f] * 17) % 8) : Game.Sheets.Hero(cls, "idle", 0);
      float face = m.pface[f] == 0 ? 1 : m.pface[f];
      caster.rectTransform.anchoredPosition = new Vector2(m.scene.px + m.pdx[f], -(m.scene.py + m.pdy[f]));
      caster.rectTransform.localScale = new Vector3(0.6f * face * Mathf.Max(0.1f, m.pscale[f]), 0.6f * Mathf.Max(0.1f, m.pscale[f]), 1);
    }
  }
}
