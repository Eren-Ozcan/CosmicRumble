using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CosmicRumble.Localization;

/// <summary>
/// Maç HUD'ının tasarım kitindeki (16 · In-match HUD) ek parçaları — sahneye elle bir şey
/// eklemeden, Game sahnesi yüklenince runtime'da kurulur:
///   • Üst ortada "YOUR TURN / {isim}" bandı (TurnManager'ın sırasını okur).
///   • Nişan alırken "POWER 68% · 42°" okuması (TrajectoryDots.AimChanged olayını dinler).
///   • Silah tepsisindeki 10 slotun köşesine tasarımdaki slot numarası etiketi.
/// Sahnedeki mevcut HUD (tepsi, tur sayacı, tepsi toggle butonu) olduğu gibi kalır; burada
/// yalnızca eksik olan tasarım öğeleri eklenir, hiçbir buton kopyalanmaz.
/// </summary>
public class MatchHudUI : MonoBehaviour
{
    public static MatchHudUI Instance { get; private set; }

    TextMeshProUGUI _turnLabel;
    TextMeshProUGUI _turnName;
    GameObject      _aimReadout;
    TextMeshProUGUI _aimText;
    RectTransform   _turnPlate;
    Image           _turnPlateImg;

    int   _lastTurnIndex = -99;
    float _nextBannerRefresh;
    bool _slotLabelsDone;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (scene.name != SceneNames.Game) return;
            if (FindFirstObjectByType<MatchHudUI>() != null) return;
            new GameObject("MatchHudUI").AddComponent<MatchHudUI>();
        };
    }

    void Awake()
    {
        Instance = this;
        Build();
    }

    void OnEnable()
    {
        TrajectoryDots.AimChanged += OnAimChanged;
        TrajectoryDots.AimEnded   += OnAimEnded;
    }

    void OnDisable()
    {
        TrajectoryDots.AimChanged -= OnAimChanged;
        TrajectoryDots.AimEnded   -= OnAimEnded;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ── Kurulum ──────────────────────────────────────────────────────────────
    void Build()
    {
        var canvasGO = new GameObject("MatchHudCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;                 // tepsinin üstünde, dokunmatik kontrollerin (50) altında
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;
        // Bu katman tamamen bilgilendirici: hiçbir grafiği dokunuşu yakalamamalı, yoksa
        // altındaki silah tepsisi/karakter tıklamaları engellenir. GraphicRaycaster EKLENMEZ.

        var safe = new GameObject("SafeArea", typeof(RectTransform));
        safe.transform.SetParent(canvasGO.transform, false);
        var safeRt = (RectTransform)safe.transform;
        safeRt.anchorMin = Vector2.zero;
        safeRt.anchorMax = Vector2.one;
        safeRt.offsetMin = safeRt.offsetMax = Vector2.zero;
        safe.AddComponent<SafeArea>();

        BuildTurnBanner(safeRt);
        BuildAimReadout(safeRt);
        BuildPauseButton();
    }

    /// <summary>
    /// Tasarımdaki sağ üst duraklat butonu. Kendi canvas'ında durur çünkü bilgilendirme
    /// katmanı bilerek raycast almıyor. Mobilde Escape tuşu yok — bu buton olmadan oyuncunun
    /// maç içinde menüyü açmasının (ve menüye dönmesinin) hiçbir yolu yok.
    /// </summary>
    void BuildPauseButton()
    {
        var canvasGO = new GameObject("MatchHudButtonsCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        var safe = new GameObject("SafeArea", typeof(RectTransform));
        safe.transform.SetParent(canvasGO.transform, false);
        var safeRt = (RectTransform)safe.transform;
        safeRt.anchorMin = Vector2.zero;
        safeRt.anchorMax = Vector2.one;
        safeRt.offsetMin = safeRt.offsetMax = Vector2.zero;
        safe.AddComponent<SafeArea>();

        var go = new GameObject("btn_pause");
        go.transform.SetParent(safe.transform, false);
        var img = go.AddComponent<Image>();
        img.color = UiTheme.Plate;
        UiKit.Round(img, UiTheme.CornerPlate);
        UiKit.Shadow(go, 4f, 0.45f);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(UiTheme.Plate);
        btn.onClick.AddListener(OnPauseClicked);
        UiKit.Press(go);
        UiKit.Hover(go);

        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot     = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -24f);
        rt.sizeDelta = new Vector2(96f, 96f);

        var lbl = MakeText(go, "Lbl", "II", 40f, UiTheme.TextPrimary,
                           TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f),
                           Vector2.zero, new Vector2(96f, 96f));
        UiKit.BrawlText(lbl);
    }

    void OnPauseClicked()
    {
        AudioManager.Instance?.PlayClick();
        var menu = FindFirstObjectByType<InGameMenu>(FindObjectsInactive.Include);
        if (menu != null) menu.ToggleMenu();
    }

    void BuildTurnBanner(RectTransform parent)
    {
        var go = new GameObject("TurnBanner", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        // Tasarim 16'da tur plakasi SOL ustte durur; ust-ortayi tur sayaci ile SKIP kullanir.
        // Banda ust-ortada oldugu icin sayac plakanin arkasinda kaliyor, ekranin tepesinden
        // yalnizca ince bir dilim gorunuyordu.
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot     = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(24f, -24f);
        rt.sizeDelta = new Vector2(560f, 88f);

        var edge = go.AddComponent<Image>();
        edge.color = UiTheme.PlateEdge;
        edge.raycastTarget = false;
        UiKit.Round(edge, UiTheme.CornerPlate);

        var faceGO = new GameObject("Face", typeof(RectTransform));
        faceGO.transform.SetParent(go.transform, false);
        var face = faceGO.AddComponent<Image>();
        face.color = UiTheme.Plate;
        face.raycastTarget = false;
        UiKit.Round(face, UiTheme.CornerPlate);
        var frt = face.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(0f, UiTheme.PlateEdgeHeight);
        frt.offsetMax = Vector2.zero;
        _turnPlateImg = face;
        _turnPlate    = rt;

        _turnLabel = MakeText(faceGO, "Label", Loc.T("YOUR TURN"), 30f, UiTheme.Gold,
                              TextAlignmentOptions.Left, new Vector2(0f, 0.5f),
                              new Vector2(22f, 0f), new Vector2(250f, 56f));
        UiKit.BrawlText(_turnLabel);

        _turnName = MakeText(faceGO, "Name", "", 26f, UiTheme.TextPrimary,
                             TextAlignmentOptions.Right, new Vector2(1f, 0.5f),
                             new Vector2(-22f, 0f), new Vector2(255f, 56f));
        UiKit.BrawlText(_turnName);
        foreach (var t in new[] { _turnLabel, _turnName })
        {
            t.enableAutoSizing = true;
            t.fontSizeMin      = 16f;
            t.fontSizeMax      = t.fontSize;
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    void BuildAimReadout(RectTransform parent)
    {
        var go = new GameObject("AimReadout", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot     = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 250f);   // tepsinin hemen üstü
        rt.sizeDelta = new Vector2(440f, 68f);

        var bg = go.AddComponent<Image>();
        bg.color = new Color(UiTheme.BgDeep.r, UiTheme.BgDeep.g, UiTheme.BgDeep.b, 0.82f);
        bg.raycastTarget = false;
        UiKit.Round(bg, UiTheme.CornerChip);

        _aimText = MakeText(go, "Text", "", 32f, UiTheme.TextPrimary,
                            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f),
                            Vector2.zero, new Vector2(420f, 60f));
        UiKit.BrawlText(_aimText);

        _aimReadout = go;
        _aimReadout.SetActive(false);
    }

    static TextMeshProUGUI MakeText(GameObject parent, string name, string text, float size,
                                    Color color, TextAlignmentOptions align, Vector2 anchor,
                                    Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent.transform, false);
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.text          = text;
        txt.fontSize      = size;
        txt.color         = color;
        txt.alignment     = align;
        txt.raycastTarget = false;
        var rt = txt.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot     = new Vector2(anchor.x, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        return txt;
    }

    // ── Nişan okuması ────────────────────────────────────────────────────────
    void OnAimChanged(float power01, float angleDeg)
    {
        if (_aimReadout == null) return;
        if (!_aimReadout.activeSelf) _aimReadout.SetActive(true);

        // Açı 0..360 yerine okunabilir -180..180 aralığında gösterilir.
        int deg = Mathf.RoundToInt(Mathf.DeltaAngle(0f, angleDeg));
        _aimText.text  = string.Format(Loc.T("POWER {0}%  ·  {1}°"),
                                       Mathf.RoundToInt(power01 * 100f), deg);
        _aimText.color = Color.Lerp(UiTheme.GreenBright, UiTheme.DangerLight, power01);
    }

    void OnAimEnded()
    {
        if (_aimReadout != null) _aimReadout.SetActive(false);
    }

    // ── Tur bandı ────────────────────────────────────────────────────────────
    void Update()
    {
        RefreshTurnBanner();
        if (!_slotLabelsDone) StyleTrayOnce();
    }

    void RefreshTurnBanner()
    {
        var tm = TurnManager.Instance;
        if (tm == null || _turnPlate == null) return;

        // Tur sahibi okunur, ateş eden değil: TurnManager.CurrentShooter yalnızca silah
        // onaylanmış/mermi havadayken dolu olduğu için band turun büyük bölümünde "WAITING"de
        // kalırdı. Ad ağ değişkeninden geç gelebildiği için sıra değişmese de yarım saniyede
        // bir tazelenir (her kare string ayırmadan).
        bool turnChanged = tm.CurrentTurnIndex != _lastTurnIndex;
        if (!turnChanged && Time.unscaledTime < _nextBannerRefresh) return;
        _lastTurnIndex     = tm.CurrentTurnIndex;
        _nextBannerRefresh = Time.unscaledTime + 0.5f;

        var shooter = tm.CurrentCharacter;
        if (shooter == null)
        {
            _turnName.text  = "";
            _turnLabel.text = Loc.T("WAITING");
            return;
        }

        bool mine = IsLocalPlayer(shooter);
        _turnLabel.text  = mine ? Loc.T("YOUR TURN") : Loc.T("TURN");
        _turnLabel.color = mine ? UiTheme.Gold : UiTheme.TextMuted;
        _turnName.text   = ShooterName(shooter);
        _turnPlateImg.color = mine ? UiTheme.Plate : UiTheme.Slot;
    }

    static bool IsLocalPlayer(GravityBody shooter)
    {
        var netObj = shooter.GetComponent<Unity.Netcode.NetworkObject>();
        // Offline hotseat'te ağ nesnesi spawn edilmez: sıra insan karakterinde "senin",
        // bot slotlarında değil. Bot da aynı klavyeyle oynanır ama band "YOUR TURN /
        // Bot_1" derse hangi karakterin sırası olduğu okunmuyordu.
        if (netObj == null || !netObj.IsSpawned) return !shooter.isBot;
        // The host also owns bots and the characters of players who dropped out.
        return netObj.IsOwner && !shooter.HasNoPlayer;
    }

    static string ShooterName(GravityBody shooter)
    {
        string net = shooter.playerName.Value.ToString();
        if (!string.IsNullOrEmpty(net)) return net;
        return shooter.gameObject.name;
    }

    // ── Tepsi tek seferlik bicimleme ────────────────────────────────────────
    void StyleTrayOnce()
    {
        var ui = UIManager.Instance;
        if (ui == null || ui.filterImages == null || ui.filterImages.Length == 0) return;

        PaintTrayBackground();
        StyleTraySlots();
        StyleTrayToggle();
        _slotLabelsDone = true;
    }

    /// <summary>
    /// Tepsi slotlarini tasarim 17'deki plakalara cevirir: her slot yuvarlak kose bir kutu,
    /// ikon icinde, sol ustte slot numarasi, sag altta mermi/kilit yazisi; slotlar esit
    /// aralikla tepsinin ortasina dizilir.
    ///
    /// Sahnede slotlar elle yerlestirilmis ciplak ikonlardi: kutu yok, aralar esitsiz,
    /// numaralar ikonun uzerine biniyordu. Slotun kendi Image'i ikon tasidigi icin ikon
    /// yeni bir cocuga tasinir (parent grafigi cocuklardan ONCE cizilir, plaka aksi halde
    /// ikonu orterdi) ve slotun kendi Image'i plakaya donusur.
    /// </summary>
    void StyleTraySlots()
    {
        var ui = UIManager.Instance;
        if (ui == null || ui.filterImages == null || ui.filterImages.Length == 0) return;

        const float slotSize = 96f;
        const float gap      = 12f;

        int n = ui.filterImages.Length;
        float totalW = n * slotSize + (n - 1) * gap;
        float startX = -totalW * 0.5f + slotSize * 0.5f;

        Transform container = null;

        for (int i = 0; i < n; i++)
        {
            var filter = ui.filterImages[i];
            if (filter == null) continue;
            var slot = filter.transform.parent;
            if (slot == null) continue;
            if (container == null) container = slot.parent;

            var slotImg = slot.GetComponent<Image>();
            if (slotImg != null && slot.Find("Icon") == null)
            {
                if (slotImg.sprite != null)
                {
                    var iconGO = new GameObject("Icon", typeof(RectTransform));
                    iconGO.transform.SetParent(slot, false);
                    iconGO.transform.SetAsFirstSibling();
                    var icon = iconGO.AddComponent<Image>();
                    icon.sprite         = slotImg.sprite;
                    icon.color          = Color.white;
                    icon.preserveAspect = true;
                    icon.raycastTarget  = false;
                    var irt = icon.rectTransform;
                    irt.anchorMin = Vector2.zero;
                    irt.anchorMax = Vector2.one;
                    irt.offsetMin = new Vector2(14f, 14f);
                    irt.offsetMax = new Vector2(-14f, -14f);
                }

                slotImg.sprite = UiKit.RoundedSprite;
                slotImg.type   = Image.Type.Sliced;
                slotImg.pixelsPerUnitMultiplier = 1.6f;
                slotImg.color  = UiTheme.Slot;
                UiKit.Stroke(slot.gameObject, UiTheme.Stroke, 1.6f);
            }

            var srt = (RectTransform)slot;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot     = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(slotSize, slotSize);
            srt.anchoredPosition = new Vector2(startX + i * (slotSize + gap), 0f);

            // Durum kaplamalari (filter + kontur animasyonu) plakayi tam ortmeli
            StretchInside(filter.rectTransform, 2f);
            var outline = slot.Find("OutlineAnimImage");
            if (outline != null) StretchInside((RectTransform)outline, 0f);

            // Slot numarasi sol ust, sayac sag alt.
            // Dokunmatikte klavye rakami anlamsiz: parmakla oynayan oyuncunun basacagi bir
            // "3" tusu yok, rakam sadece ikonun uzerinde gorsel gurultu. Masaustunde durur.
            var number = slot.Find("Skill_Number");
            if (number != null)
            {
                if (TouchTray)
                {
                    number.gameObject.SetActive(false);
                }
                else
                {
                    number.gameObject.SetActive(true);
                    Corner((RectTransform)number, new Vector2(0f, 1f), new Vector2(6f, -4f), 26f);
                    var numTxt = number.GetComponent<TextMeshProUGUI>();
                    if (numTxt != null)
                    {
                        numTxt.fontSize     = 22f;
                        numTxt.color        = UiTheme.TextFaint;
                        numTxt.alignment    = TextAlignmentOptions.TopLeft;
                        numTxt.raycastTarget = false;
                    }
                }
            }
            if (ui.countTexts != null && i < ui.countTexts.Length && ui.countTexts[i] != null)
            {
                var count = ui.countTexts[i];
                Corner(count.rectTransform, new Vector2(1f, 0f), new Vector2(-8f, 6f), 56f);
                // Sahnedeki sayaclar 0.5 olceke kucultulmus buyuk puntolardi; olcegi 1'e
                // cekince telefonda "Lv10" plakanin disina tasti. Punto acikca verilir.
                count.font          = TMP_Settings.defaultFontAsset;
                count.fontSize      = 26f;
                count.alignment     = TextAlignmentOptions.BottomRight;
                count.raycastTarget = false;

                // Sayac dogrudan ikonun uzerine biniyor ve kilitli slotlardaki "Lv10" okunmuyordu
                // (teleport/sandik ikonlari acik renk). Yazinin arkasina kitteki kucuk koyu rozet
                // konur; rozet sayactan ONCE cizilsin diye hemen onune sokulur.
                CountBadge(count.rectTransform);
                count.transform.SetAsLastSibling();
            }
        }

        // Slot satiri tepsinin tam ortasinda dursun
        if (container is RectTransform crt)
        {
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot     = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(totalW, slotSize);
            crt.anchoredPosition = Vector2.zero;
        }
    }

    /// <summary>The scene's tray toggle is a plain white box; give it the pause button's plate.</summary>
    static void StyleTrayToggle()
    {
        var toggle = GameObject.Find("SkillTrayToggleButton");
        if (toggle == null || !toggle.TryGetComponent<Button>(out var btn)) return;

        var img = btn.GetComponent<Image>();
        if (img == null) return;
        img.sprite = null;
        img.color  = UiTheme.Blue;
        UiKit.Round(img, UiTheme.CornerPlate);
        UiKit.BottomEdge(btn.gameObject, UiKit.EdgeOf(UiTheme.Blue), 6f, UiTheme.CornerPlate);
        btn.targetGraphic = img;
        btn.colors        = UiKit.ButtonColors(UiTheme.Blue);
        UiKit.Press(btn.gameObject);
        ((RectTransform)btn.transform).sizeDelta = new Vector2(96f, 96f);

        foreach (var t in btn.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            t.color     = UiTheme.TextPrimary;
            t.fontSize  = 44f;
            t.alignment = TextAlignmentOptions.Center;
            UiKit.BrawlText(t);
            t.transform.SetAsLastSibling();
        }
    }

    static void StretchInside(RectTransform rt, float pad)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, pad);
        rt.offsetMax = new Vector2(-pad, -pad);
        rt.localScale = Vector3.one;
    }

    /// <summary>Tepsi dokunmatik modda mi (klavye kisayollari gecersiz).</summary>
    static bool TouchTray => Application.isMobilePlatform || TouchControlsUI.ForceEnabled;

    /// <summary>Sayac yazisinin arkasina koyu, yuvarlak kose bir rozet koyar (bir kez).</summary>
    static void CountBadge(RectTransform countRt)
    {
        // Rozet sayacla AYNI ebeveyne konur: sayac sahnede slotun altinda da olabilir, baska bir
        // ara objenin altinda da — ankor/konum degerleri ancak ayni ebeveynde anlam tasir.
        var parent   = countRt.parent;
        var existing = parent.Find("CountBadge");
        RectTransform badgeRt;
        if (existing != null)
        {
            badgeRt = (RectTransform)existing;
        }
        else
        {
            var go = new GameObject("CountBadge", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite        = UiKit.RoundedSprite;
            img.type          = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 2.4f;
            img.color         = new Color(0f, 0f, 0f, 0.72f);
            img.raycastTarget = false;
            badgeRt = img.rectTransform;
        }

        badgeRt.anchorMin = badgeRt.anchorMax = countRt.anchorMin;
        badgeRt.pivot     = countRt.pivot;
        badgeRt.sizeDelta = countRt.sizeDelta + new Vector2(6f, 2f);
        badgeRt.anchoredPosition = countRt.anchoredPosition + new Vector2(3f, -1f);
        badgeRt.SetSiblingIndex(countRt.GetSiblingIndex());
    }

    static void Corner(RectTransform rt, Vector2 corner, Vector2 offset, float width)
    {
        rt.anchorMin = rt.anchorMax = corner;
        rt.pivot     = corner;
        rt.sizeDelta = new Vector2(width, 30f);
        rt.anchoredPosition = offset;
        rt.localScale = Vector3.one;
    }

    /// <summary>
    /// Silah tepsisinin zemini sahnede acik gri (%24 alfa) olarak serilesmisti ve gezegenin
    /// uzerinde solgun bir bant gibi duruyordu. Tasarimda tepsi koyu bir plaka; UIManager
    /// slot renklerini nasil calisma aninda tazeliyorsa zemin de burada temadan boyanir.
    /// </summary>
    void PaintTrayBackground()
    {
        var ui = UIManager.Instance;
        if (ui == null || ui.filterImages == null || ui.filterImages.Length == 0) return;

        var slot = ui.filterImages[0] != null ? ui.filterImages[0].transform : null;
        // filter -> slot -> container -> tepsi paneli
        var panel = slot != null && slot.parent != null && slot.parent.parent != null
            ? slot.parent.parent.parent
            : null;
        if (panel == null) return;

        var img = panel.GetComponent<Image>();
        if (img != null) img.color = UiTheme.Plate;

        // Kilitli slotlarin "Lv10" yazisi 33x36'lik kucuk kutusunda uc satira sariyor ve
        // tepsinin altindan tasiyordu; sayac yazilari tek satir kalmali.
        if (ui.countTexts == null) return;
        foreach (var t in ui.countTexts)
        {
            if (t == null) continue;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode     = TextOverflowModes.Overflow;
            t.alignment        = TextAlignmentOptions.Center;
        }
    }
}
