using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CosmicRumble.Localization;

/// <summary>
/// SampleScene'e boş bir GameObject ekle, bu scripti yapıştır — bitti.
/// ESC → menü açılır/kapanır. Oyun DURMUYOR (Time.timeScale değişmez).
///
/// Menüde: Devam Et | Ayarlar | Ana Menüye Dön
/// </summary>
public class InGameMenu : MonoBehaviour
{
    [Header("Tuş")]
    [SerializeField] KeyCode toggleKey = KeyCode.Escape;

    // ── Runtime referanslar ───────────────────────────────────────
    GameObject _root;
    GameObject _mainPanel;
    GameObject _settingsPanel;

    GameObject _audioTab, _graphicsTab, _controlsTab;
    Image      _tabAudioBtn, _tabGraphicsBtn, _tabControlsBtn;

    Slider  _masterSlider, _musicSlider, _sfxSlider;
    Toggle  _fsToggle;
    Toggle  _vsyncToggle;
    CyclerControl _resolutionCycler, _qualityCycler;

    TextMeshProUGUI _btnMoveLeftLabel, _btnMoveRightLabel, _btnJumpLabel;
    string _awaitingRebindFor; // null | "MoveLeft" | "MoveRight" | "Jump"

    bool _isOpen;

    /// <summary>Simple prev/next value cycler used for Resolution/Quality settings rows.</summary>
    class CyclerControl
    {
        public int Index;
        public string[] Options;
        public TextMeshProUGUI Label;
        public System.Action<int> OnChanged;

        public void Set(int idx)
        {
            if (Options.Length == 0) return;
            Index = Mathf.Clamp(idx, 0, Options.Length - 1);
            Label.text = Options[Index];
            OnChanged?.Invoke(Index);
        }

        public void Step(int dir)
        {
            if (Options.Length == 0) return;
            Set(((Index + dir) % Options.Length + Options.Length) % Options.Length);
        }
    }

    // ── Kit renkleri ve ölçüleri ──────────────────────────────────
    // Hiçbir renk burada tanımlanmaz; hepsi UiTheme'den gelir (bkz. docs/UI_DESIGN_KIT.md).
    static readonly Color OverlayColor = UiTheme.Backdrop;
    static readonly Color PanelColor   = UiTheme.Card;
    static readonly Color BtnColor     = UiTheme.Blue;
    static readonly Color BtnDanger    = UiTheme.Danger;
    static readonly Color BtnResume    = UiTheme.Green;
    static readonly Color TabIdle      = UiTheme.Plate;
    static readonly Color TabActive    = UiTheme.Gold;

    // Dokunmatik ölçüler: mobilde her hedef UiTheme.MinTouchSize'ı (72 birim ≈ 48dp) geçer,
    // masaüstünde fareye uygun küçük plakalar korunur.
#if UNITY_ANDROID || UNITY_IOS
    const float BtnW = 420f, BtnH = 92f, BtnGap = 112f;
    const float TabW = 210f, TabH = UiTheme.MinTouchSize;
    const float RowW = 520f, SliderH = 26f, HandleSize = 52f;
    const float ArrowSide = UiTheme.MinTouchSize, ArrowX = 210f;
    static readonly Vector2 ToggleSize = new Vector2(120f, UiTheme.MinTouchSize);
    const float MainPanelW = 560f, MainPanelH = 480f;
    const float SetPanelW  = 720f, SetPanelH  = 700f;
    const float RebindW = 240f, RebindH = UiTheme.MinTouchSize;
    const float RowGap = 116f;
    const int   QualityRowIndex = 0;   // mobilde çözünürlük satırı yok
#else
    const float BtnW = 320f, BtnH = 76f, BtnGap = 92f;
    const float TabW = 160f, TabH = 52f;
    const float RowW = 420f, SliderH = 20f, HandleSize = 28f;
    const float ArrowSide = 34f, ArrowX = 160f;
    static readonly Vector2 ToggleSize = new Vector2(56f, 30f);
    const float MainPanelW = 460f, MainPanelH = 420f;
    const float SetPanelW  = 560f, SetPanelH  = 600f;
    const float RebindW = 180f, RebindH = 44f;
    const float RowGap = 96f;
    const int   QualityRowIndex = 1;   // masaüstünde çözünürlük satırından sonra gelir
#endif

    // ═════════════════════════════════════════════════════════════
    //  AWAKE — UI inşa et, kapalı başla
    // ═════════════════════════════════════════════════════════════

    void Awake()
    {
        BuildUI();
        SetOpen(false);
    }

    // ═════════════════════════════════════════════════════════════
    //  UPDATE — ESC dinle
    // ═════════════════════════════════════════════════════════════

    void Update()
    {
        if (_awaitingRebindFor != null)
        {
            if (TryGetAnyKeyDown(out var pressed))
            {
                if (pressed != KeyCode.Escape)
                {
                    var cfg = GameConfig.Instance;
                    if (cfg != null)
                    {
                        switch (_awaitingRebindFor)
                        {
                            case "MoveLeft":  cfg.MoveLeftKey  = pressed; break;
                            case "MoveRight": cfg.MoveRightKey = pressed; break;
                            case "Jump":      cfg.JumpKey      = pressed; break;
                        }
                        cfg.Save();
                    }
                }
                _awaitingRebindFor = null;
                RefreshControlsLabels();
            }
            return;
        }

        // Tuş okuma yok: ESC / donanım Back tek yerden, BackButtonRouter üzerinden gelir.
        // toggleKey Escape değilse (masaüstünde yeniden atanmışsa) burada dinlenir.
        if (toggleKey != KeyCode.Escape && !FreeCameraController.IsActive &&
            Input.GetKeyDown(toggleKey))
            SetOpen(!_isOpen);
    }

    // ── Back / ESC ────────────────────────────────────────────────
    void OnEnable()  => BackButtonRouter.Register(HandleBack, BackButtonRouter.PriorityPauseMenu);
    void OnDisable() => BackButtonRouter.Unregister(HandleBack);

    /// <summary>Maçta Back: serbest kamera veya tuş ataması sırasında yok sayılır; ayarlar
    /// açıkken bir üst seviyeye (ana menü paneline) döner; aksi halde menüyü açar/kapatır.</summary>
    bool HandleBack()
    {
        if (_awaitingRebindFor != null) return false;
        if (FreeCameraController.IsActive) return false;

        if (_isOpen && _settingsPanel != null && _settingsPanel.activeSelf)
        {
            ShowMain();
            return true;
        }

        SetOpen(!_isOpen);
        return true;
    }

    static readonly KeyCode[] AllKeyCodes = (KeyCode[])System.Enum.GetValues(typeof(KeyCode));

    static bool TryGetAnyKeyDown(out KeyCode pressed)
    {
        foreach (var kc in AllKeyCodes)
        {
            if (kc == KeyCode.None) continue;
            if (Input.GetKeyDown(kc)) { pressed = kc; return true; }
        }
        pressed = KeyCode.None;
        return false;
    }

    // ═════════════════════════════════════════════════════════════
    //  PANEL AÇMA / KAPAMA
    // ═════════════════════════════════════════════════════════════

    /// <summary>Menüyü açıp kapatır. Escape tuşu olmayan mobilde HUD'daki duraklat butonu
    /// (MatchHudUI) bu yolu kullanır — yoksa telefonda menüyü açmanın hiçbir yolu yok.</summary>
    public void ToggleMenu() => SetOpen(!_isOpen);

    /// <summary>Menü şu an açık mı (HUD butonunun ikonunu/erişimini ayarlamak için).</summary>
    public bool IsOpen => _isOpen;

    void SetOpen(bool open)
    {
        _isOpen = open;
        _root.SetActive(open);

        if (open)
        {
            LoadSettingsValues();
            ShowMain();
        }
    }

    void ShowMain()
    {
        _mainPanel.SetActive(true);
        _settingsPanel.SetActive(false);
    }

    void ShowSettings()
    {
        _mainPanel.SetActive(false);
        _settingsPanel.SetActive(true);
        ShowSettingsTab(_audioTab);
    }

    void ShowSettingsTab(GameObject tab)
    {
        _audioTab.SetActive(tab == _audioTab);
        _graphicsTab.SetActive(tab == _graphicsTab);
        _controlsTab.SetActive(tab == _controlsTab);

        // Aktif sekme altın plaka (ana menünün ayar panelindeki desen) — eskiden hangi sekmede
        // olduğun hiçbir yerde görünmüyordu.
        PaintTab(_tabAudioBtn,    tab == _audioTab);
        PaintTab(_tabGraphicsBtn, tab == _graphicsTab);
        PaintTab(_tabControlsBtn, tab == _controlsTab);

        if (tab == _controlsTab) RefreshControlsLabels();
    }

    static void PaintTab(Image plate, bool active)
    {
        if (plate == null) return;
        var color = active ? TabActive : TabIdle;
        plate.color = color;
        var btn = plate.GetComponent<Button>();
        if (btn != null) btn.colors = UiKit.ButtonColors(color);

        var label = plate.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null) label.color = active ? UiTheme.BgDeep : UiTheme.TextPrimary;
    }

    // ═════════════════════════════════════════════════════════════
    //  CALLBACKS
    // ═════════════════════════════════════════════════════════════

    void OnResume()       => SetOpen(false);

    void OnQuitToMenu()
    {
        GameConfig.Instance?.Save();
        if (SceneFader.Instance != null)
            SceneFader.Instance.FadeToScene(SceneNames.Menu);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(SceneNames.Menu);
    }

    // ═════════════════════════════════════════════════════════════
    //  UI BUILD
    // ═════════════════════════════════════════════════════════════

    void BuildUI()
    {
        EnsureSingletons();

        // Root canvas
        var canvasGO = new GameObject("InGameMenuCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas  = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler  = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        _root = canvasGO;

        // Yarı saydam overlay (tıklamayı bloklasın ama görüntü geçsin)
        var overlay = MakeRect(_root, "Overlay");
        var overlayImg = overlay.AddComponent<Image>();
        overlayImg.color = OverlayColor;
        StretchFull(overlayImg.rectTransform);

        // ── Ana Menü Paneli ──────────────────────────────────────
        _mainPanel = MakeCenteredPanel("MainPanel", MainPanelW, MainPanelH);
        _mainPanel.transform.SetParent(_root.transform, false);

        MakeTitle(_mainPanel, Loc.T("GAME MENU"));
        MakeBtn(_mainPanel, Loc.T("Resume"),               BtnGap,  OnResume,     BtnResume);
        MakeBtn(_mainPanel, Loc.T("Settings"),             0f,      ShowSettings, BtnColor);
        MakeBtn(_mainPanel, Loc.T("Return to Main Menu"), -BtnGap,  OnQuitToMenu, BtnDanger);

        // ── Settings Panel ───────────────────────────────────────
        _settingsPanel = MakeCenteredPanel("SettingsPanel", SetPanelW, SetPanelH);
        _settingsPanel.transform.SetParent(_root.transform, false);

        MakeTitle(_settingsPanel, Loc.T("SETTINGS"));

        // Sekme satırı başlığın altında; içerik sekmeleri ile alt BACK butonu arasında kalır.
        float tabY = SetPanelH * 0.5f - 130f;
        // Mobilde tuş ataması yok (klavye/Esc yok): Controls sekmesi hiç gösterilmez.
#if UNITY_ANDROID || UNITY_IOS
        _tabAudioBtn    = MakeTabBtn(_settingsPanel, Loc.T("Audio"),    -(TabW * 0.55f), tabY, () => ShowSettingsTab(_audioTab));
        _tabGraphicsBtn = MakeTabBtn(_settingsPanel, Loc.T("Graphics"),  (TabW * 0.55f), tabY, () => ShowSettingsTab(_graphicsTab));
#else
        _tabAudioBtn    = MakeTabBtn(_settingsPanel, Loc.T("Audio"),    -(TabW + 12f), tabY, () => ShowSettingsTab(_audioTab));
        _tabGraphicsBtn = MakeTabBtn(_settingsPanel, Loc.T("Graphics"),  0f,           tabY, () => ShowSettingsTab(_graphicsTab));
        _tabControlsBtn = MakeTabBtn(_settingsPanel, Loc.T("Controls"),  (TabW + 12f), tabY, () => ShowSettingsTab(_controlsTab));
#endif

        _audioTab    = MakeRect(_settingsPanel, "AudioTab");
        _graphicsTab = MakeRect(_settingsPanel, "GraphicsTab");
        _controlsTab = MakeRect(_settingsPanel, "ControlsTab");
        StretchFull(_audioTab.GetComponent<RectTransform>());
        StretchFull(_graphicsTab.GetComponent<RectTransform>());
        StretchFull(_controlsTab.GetComponent<RectTransform>());

        BuildAudioTab(_audioTab);
        BuildGraphicsTab(_graphicsTab);
#if !UNITY_ANDROID && !UNITY_IOS
        BuildControlsTab(_controlsTab);
#endif

        // BACK kartın İÇİNDE durur: eski sabit -240 ofseti buton gövdesini ve alt kalınlık
        // şeridini panelin dışına taşırıyordu.
        MakeBtn(_settingsPanel, "← " + Loc.T("Back"), -(SetPanelH * 0.5f - BtnH * 0.5f - 26f), () => {
            GameConfig.Instance?.Save();
            ShowMain();
        }, BtnColor);

        ShowSettingsTab(_audioTab);
    }

    void BuildAudioTab(GameObject parent)
    {
        // Satırlar sekme şeridinin altından başlar ve BACK butonunun üstünde biter.
        _masterSlider = MakeLabeledSlider(parent, Loc.T("Master Volume"), 0f, 1f, 0.8f, RowY(0));
        _musicSlider  = MakeLabeledSlider(parent, Loc.T("Music"),         0f, 1f, 0.7f, RowY(1));
        _sfxSlider    = MakeLabeledSlider(parent, Loc.T("SFX"),           0f, 1f, 1f,   RowY(2));

        _masterSlider.onValueChanged.AddListener(v => {
            if (GameConfig.Instance != null) GameConfig.Instance.MasterVolume = v; });
        _musicSlider.onValueChanged.AddListener(v => {
            if (GameConfig.Instance != null) GameConfig.Instance.MusicVolume  = v; });
        _sfxSlider.onValueChanged.AddListener(v => {
            if (GameConfig.Instance != null) GameConfig.Instance.SfxVolume    = v; });
    }

    /// <summary>Ayar sekmelerindeki i. satırın panel merkezine göre y'si.</summary>
    static float RowY(int index) => SetPanelH * 0.5f - 230f - index * RowGap;

    /// <summary>Kalite satırı: mobilde ilk satır, masaüstünde çözünürlüğün altındaki satır.</summary>
    static float QualityRow => RowY(QualityRowIndex);

    void BuildGraphicsTab(GameObject parent)
    {
        var cfg = GameConfig.Instance;

        // Mobilde çözünürlük satırı yok — bkz. GameConfig.ApplyGraphics.
#if !UNITY_ANDROID && !UNITY_IOS
        MakeTxt(parent, Loc.T("Resolution"), RowY(0) + 46f, UiTheme.FontBody, TextAlignmentOptions.Center, UiTheme.TextPrimary);

        var resolutions = Screen.resolutions;
        var resOptions  = new string[resolutions.Length];
        for (int i = 0; i < resolutions.Length; i++)
            resOptions[i] = $"{resolutions[i].width} x {resolutions[i].height}";
        if (resOptions.Length == 0) resOptions = new[] { $"{Screen.width} x {Screen.height}" };

        int startRes = cfg != null
            ? Mathf.Clamp(cfg.ResolutionIndex, 0, resOptions.Length - 1)
            : Mathf.Max(0, resOptions.Length - 1);
        _resolutionCycler = MakeCycler(parent, "res", RowY(0), resOptions, startRes,
            idx => { if (GameConfig.Instance != null) GameConfig.Instance.ResolutionIndex = idx; });
#endif

        MakeTxt(parent, Loc.T("Quality"), QualityRow + 46f, UiTheme.FontBody, TextAlignmentOptions.Center, UiTheme.TextPrimary);

        var qualityOptions = QualitySettings.names;
        int startQuality = cfg != null
            ? Mathf.Clamp(cfg.QualityLevel, 0, Mathf.Max(0, qualityOptions.Length - 1))
            : QualitySettings.GetQualityLevel();
        _qualityCycler = MakeCycler(parent, "quality", QualityRow, qualityOptions, startQuality,
            idx => { if (GameConfig.Instance != null) GameConfig.Instance.QualityLevel = idx; });

        MakeTxt(parent, "VSync", QualityRow - RowGap + 46f, UiTheme.FontBody, TextAlignmentOptions.Center, UiTheme.TextPrimary);
        _vsyncToggle = MakeToggle(parent, QualityRow - RowGap);
        _vsyncToggle.isOn = cfg == null || cfg.VSync;
        _vsyncToggle.onValueChanged.AddListener(v => { if (GameConfig.Instance != null) GameConfig.Instance.VSync = v; });

        MakeBtn(parent, Loc.T("Apply"), QualityRow - RowGap * 2f, () => {
            GameConfig.Instance?.ApplyGraphics();
            GameConfig.Instance?.Save();
        }, BtnResume);
    }

    void BuildControlsTab(GameObject parent)
    {
        MakeTxt(parent, Loc.T("Move Left"), RowY(0) + 46f, UiTheme.FontBody, TextAlignmentOptions.Center, UiTheme.TextPrimary);
        _btnMoveLeftLabel = MakeRebindBtn(parent, RowY(0), () => BeginRebind("MoveLeft"));

        MakeTxt(parent, Loc.T("Move Right"), RowY(1) + 46f, UiTheme.FontBody, TextAlignmentOptions.Center, UiTheme.TextPrimary);
        _btnMoveRightLabel = MakeRebindBtn(parent, RowY(1), () => BeginRebind("MoveRight"));

        MakeTxt(parent, Loc.T("Jump"), RowY(2) + 46f, UiTheme.FontBody, TextAlignmentOptions.Center, UiTheme.TextPrimary);
        _btnJumpLabel = MakeRebindBtn(parent, RowY(2), () => BeginRebind("Jump"));

        MakeTxt(parent, Loc.T("Click a button, then press the new key (Esc to cancel)"), RowY(3),
            UiTheme.FontHelper, TextAlignmentOptions.Center, UiTheme.TextDim);

        RefreshControlsLabels();
    }

    // ── Controls tab: rebinding ─────────────────────────────────────

    void BeginRebind(string action)
    {
        _awaitingRebindFor = action;
        RefreshControlsLabels();
    }

    void RefreshControlsLabels()
    {
        var cfg = GameConfig.Instance;
        KeyCode left  = cfg != null ? cfg.MoveLeftKey  : KeyCode.A;
        KeyCode right = cfg != null ? cfg.MoveRightKey : KeyCode.D;
        KeyCode jump  = cfg != null ? cfg.JumpKey      : KeyCode.Space;

        string waiting = Loc.T("Press a key…");
        if (_btnMoveLeftLabel)  _btnMoveLeftLabel.text  = _awaitingRebindFor == "MoveLeft"  ? waiting : left.ToString();
        if (_btnMoveRightLabel) _btnMoveRightLabel.text = _awaitingRebindFor == "MoveRight" ? waiting : right.ToString();
        if (_btnJumpLabel)      _btnJumpLabel.text       = _awaitingRebindFor == "Jump"      ? waiting : jump.ToString();
    }

    void LoadSettingsValues()
    {
        var cfg = GameConfig.Instance;
        if (cfg == null) return;
        if (_masterSlider) _masterSlider.value = cfg.MasterVolume;
        if (_musicSlider)  _musicSlider.value  = cfg.MusicVolume;
        if (_sfxSlider)    _sfxSlider.value    = cfg.SfxVolume;
    }

    // ═════════════════════════════════════════════════════════════
    //  UI HELPERS
    // ═════════════════════════════════════════════════════════════

    void EnsureSingletons()
    {
        if (GameConfig.Instance == null)
            new GameObject("GameConfig").AddComponent<GameConfig>();
        if (SceneFader.Instance == null)
            new GameObject("SceneFader").AddComponent<SceneFader>();
    }

    GameObject MakeCenteredPanel(string name, float w, float h)
    {
        var go  = new GameObject(name);
        var img = go.AddComponent<Image>();
        img.color = PanelColor;
        // Kit karti: yuvarlak kose + golge + ince kontur. Onceden duz keskin bir kutuydu.
        UiKit.Round(img);
        UiKit.Shadow(go, 8f, 0.55f);
        UiKit.Stroke(go, UiTheme.Stroke);
        var rt  = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = Vector2.zero;
        return go;
    }

    void MakeTitle(GameObject parent, string text)
    {
        var go  = new GameObject("Title");
        go.transform.SetParent(parent.transform, false);
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.text      = text;
        txt.fontSize  = UiTheme.FontPanelTitle;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color     = UiTheme.Gold;
        UiKit.BrawlText(txt);
        var rt = txt.rectTransform;
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
        rt.pivot     = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(0, 0); rt.offsetMax = new Vector2(0, 0);
        rt.anchoredPosition = new Vector2(0, -34);
        rt.sizeDelta = new Vector2(0, 48);
    }

    void MakeBtn(GameObject parent, string label, float yOff,
                 UnityEngine.Events.UnityAction cb, Color color)
    {
        var go  = new GameObject("Btn_" + label);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        UiKit.Round(img, 1.4f);
        UiKit.BottomEdge(go, UiKit.EdgeOf(color), 6f, 1.4f);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(color);
        btn.onClick.AddListener(cb);
        UiKit.Press(go, 0.96f);
        UiKit.Hover(go);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(BtnW, BtnH);
        rt.anchoredPosition = new Vector2(0, yOff);

        var tGO = new GameObject("Label"); tGO.transform.SetParent(go.transform, false);
        var txt = tGO.AddComponent<TextMeshProUGUI>();
        txt.text = label; txt.fontSize = UiTheme.FontButton;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = UiTheme.TextPrimary;
        UiKit.BrawlText(txt);
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
    }

    Slider MakeLabeledSlider(GameObject parent, string label, float min, float max, float val, float yOff)
    {
        // Etiket SOLDA, yüzde değeri SAĞDA, ikisi de rayın ÜSTÜNDE: eski düzende etiket
        // slider'ın üstüne biniyordu ve okunan bir değer hiç yoktu.
        var lGO = new GameObject("Lbl_" + label); lGO.transform.SetParent(parent.transform, false);
        var ltxt = lGO.AddComponent<TextMeshProUGUI>();
        ltxt.text = label;
        ltxt.fontSize = UiTheme.FontBody;
        ltxt.color = UiTheme.TextPrimary;
        ltxt.alignment = TextAlignmentOptions.Left;
        var lrt = ltxt.rectTransform;
        lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(RowW * 0.6f, 28);
        lrt.anchoredPosition = new Vector2(-RowW * 0.2f, yOff + 46f);

        var vGO = new GameObject("Val_" + label); vGO.transform.SetParent(parent.transform, false);
        var vtxt = vGO.AddComponent<TextMeshProUGUI>();
        vtxt.fontSize = UiTheme.FontBody;
        vtxt.color = UiTheme.Gold;
        vtxt.alignment = TextAlignmentOptions.Right;
        var vrt = vtxt.rectTransform;
        vrt.anchorMin = vrt.anchorMax = new Vector2(0.5f, 0.5f);
        vrt.sizeDelta = new Vector2(RowW * 0.35f, 28);
        vrt.anchoredPosition = new Vector2(RowW * 0.32f, yOff + 46f);

        var slider = MakeSlider(parent, "Sl_" + label, min, max, val, yOff);
        slider.onValueChanged.AddListener(v => vtxt.text = Mathf.RoundToInt(v * 100f) + "%");
        vtxt.text = Mathf.RoundToInt(slider.value * 100f) + "%";
        return slider;
    }

    Slider MakeSlider(GameObject parent, string name, float min, float max, float val, float yOff)
    {
        var go = new GameObject(name); go.transform.SetParent(parent.transform, false);
        var sl = go.AddComponent<Slider>();
        sl.minValue = min; sl.maxValue = max; sl.value = val;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(RowW, HandleSize);   // tutamak yüksekliği = satır yüksekliği
        rt.anchoredPosition = new Vector2(0, yOff);

        var bgGO = new GameObject("Bg"); bgGO.transform.SetParent(go.transform, false);
        var bgImg = bgGO.AddComponent<Image>();
        bgImg.color = UiTheme.SliderTrack;
        UiKit.Round(bgImg, UiTheme.CornerChip);
        var bgRt = bgImg.rectTransform;
        bgRt.anchorMin = new Vector2(0f, 0.5f); bgRt.anchorMax = new Vector2(1f, 0.5f);
        bgRt.sizeDelta = new Vector2(0f, SliderH);
        bgRt.anchoredPosition = Vector2.zero;

        var fa = new GameObject("FillArea"); fa.transform.SetParent(go.transform, false);
        var faRt = fa.AddComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.5f); faRt.anchorMax = new Vector2(1f, 0.5f);
        faRt.sizeDelta = new Vector2(-HandleSize, SliderH);
        faRt.anchoredPosition = Vector2.zero;

        var fill = new GameObject("Fill"); fill.transform.SetParent(fa.transform, false);
        var fillImg = fill.AddComponent<Image>();
        fillImg.color = UiTheme.Gold;
        UiKit.Round(fillImg, UiTheme.CornerChip);
        var fillRt = fillImg.rectTransform;
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;

        var ha = new GameObject("HandleArea"); ha.transform.SetParent(go.transform, false);
        var haRt = ha.AddComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(HandleSize * 0.5f, 0f);
        haRt.offsetMax = new Vector2(-HandleSize * 0.5f, 0f);

        var handle = new GameObject("Handle"); handle.transform.SetParent(ha.transform, false);
        var handleImg = handle.AddComponent<Image>();
        handleImg.sprite = UiKit.CircleSprite;
        handleImg.color  = Color.white;
        var handleRt = handleImg.rectTransform;
        // Slider.UpdateVisuals tutamağın DİKEY anchor'larını her karede 0..1'e sıfırlar, yani
        // sizeDelta.y alanın yüksekliğine EKLENİR — sabit bir yükseklik verince tutamak dikey
        // bir yumurtaya dönüşüp üstteki etiketi örtüyordu. Yükseklik alandan gelsin diye 0.
        handleRt.sizeDelta = new Vector2(HandleSize, 0f);

        sl.fillRect = fillRt; sl.handleRect = handleRt; sl.targetGraphic = handleImg;
        return sl;
    }

    GameObject MakeRect(GameObject parent, string name)
    {
        var go = new GameObject(name); go.transform.SetParent(parent.transform, false);
        go.AddComponent<RectTransform>(); return go;
    }

    void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // ── Settings-tab helpers ─────────────────────────────────────

    Image MakeTabBtn(GameObject parent, string label, float xOff, float yOff, UnityEngine.Events.UnityAction cb)
    {
        var go  = new GameObject("tab_" + label);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = TabIdle;
        UiKit.Round(img, UiTheme.CornerPlate);
        UiKit.Shadow(go, 3f, 0.35f);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(TabIdle);
        btn.onClick.AddListener(cb);
        UiKit.Press(go, 0.96f);
        UiKit.Hover(go);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(TabW, TabH);
        rt.anchoredPosition = new Vector2(xOff, yOff);

        var tGO = new GameObject("Label"); tGO.transform.SetParent(go.transform, false);
        var txt = tGO.AddComponent<TextMeshProUGUI>();
        txt.text = label;
        txt.fontSize = UiTheme.FontButton;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = UiTheme.TextPrimary;
        UiKit.BrawlText(txt);
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
        return img;
    }

    GameObject MakeTxt(GameObject parent, string text, float yOff, float fontSize,
                        TextAlignmentOptions align, Color color)
    {
        var go = new GameObject("Txt_" + text);
        go.transform.SetParent(parent.transform, false);
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.text = text; txt.fontSize = fontSize; txt.alignment = align; txt.color = color;
        var rt = txt.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(RowW, 28);
        rt.anchoredPosition = new Vector2(0, yOff);
        return go;
    }

    Toggle MakeToggle(GameObject parent, float yOff)
    {
        var go = new GameObject("Toggle_VSync");
        go.transform.SetParent(parent.transform, false);
        var toggle = go.AddComponent<Toggle>();
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = ToggleSize;
        rt.anchoredPosition = new Vector2(0, yOff);

        var bgGO = new GameObject("Bg"); bgGO.transform.SetParent(go.transform, false);
        var bgImg = bgGO.AddComponent<Image>();
        bgImg.color = UiTheme.Slot;
        UiKit.Round(bgImg, UiTheme.CornerChip);
        var bgRt = bgImg.rectTransform;
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;

        var checkGO = new GameObject("Checkmark"); checkGO.transform.SetParent(bgGO.transform, false);
        var checkImg = checkGO.AddComponent<Image>();
        checkImg.color = BtnResume;
        UiKit.Round(checkImg, UiTheme.CornerChip);
        var checkRt = checkImg.rectTransform;
        checkRt.anchorMin = new Vector2(0.10f, 0.14f);
        checkRt.anchorMax = new Vector2(0.90f, 0.86f);
        checkRt.offsetMin = checkRt.offsetMax = Vector2.zero;

        toggle.targetGraphic = bgImg;
        toggle.graphic       = checkImg;
        return toggle;
    }

    CyclerControl MakeCycler(GameObject parent, string name, float yOff, string[] options,
                              int startIndex, System.Action<int> onChanged)
    {
        var labelGO = new GameObject(name + "_Value");
        labelGO.transform.SetParent(parent.transform, false);
        var label = labelGO.AddComponent<TextMeshProUGUI>();
        label.fontSize = UiTheme.FontBody;
        label.alignment = TextAlignmentOptions.Center;
        label.color = UiTheme.TextPrimary;
        var lrt = label.rectTransform;
        lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(ArrowX * 1.6f, 28);
        lrt.anchoredPosition = new Vector2(0, yOff);

        var cycler = new CyclerControl { Options = options, Label = label, OnChanged = onChanged };

        // "<" ">" — ◀▶ glifleri kitin fontlarında yok (kutu olarak çiziliyorlardı).
        MakeArrowBtn(parent, name + "_Prev", "<", new Vector2(-ArrowX, yOff), () => cycler.Step(-1));
        MakeArrowBtn(parent, name + "_Next", ">", new Vector2( ArrowX, yOff), () => cycler.Step(1));

        cycler.Set(startIndex);
        return cycler;
    }

    void MakeArrowBtn(GameObject parent, string name, string glyph, Vector2 pos, UnityEngine.Events.UnityAction cb)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = UiTheme.Plate;
        UiKit.Round(img, UiTheme.CornerPlate);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(UiTheme.Plate);
        btn.onClick.AddListener(cb);
        UiKit.Press(go, 0.94f);
        UiKit.Hover(go);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(ArrowSide, ArrowSide);
        rt.anchoredPosition = pos;

        var tGO = new GameObject("Glyph"); tGO.transform.SetParent(go.transform, false);
        var txt = tGO.AddComponent<TextMeshProUGUI>();
        txt.text = glyph;
        txt.fontSize = ArrowSide * 0.55f;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = UiTheme.TextPrimary;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
    }

    TextMeshProUGUI MakeRebindBtn(GameObject parent, float yOff, UnityEngine.Events.UnityAction cb)
    {
        var go = new GameObject("RebindBtn");
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = UiTheme.Plate;
        UiKit.Round(img, UiTheme.CornerPlate);
        UiKit.BottomEdge(go, UiKit.EdgeOf(UiTheme.Plate), 4f, UiTheme.CornerPlate);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(UiTheme.Plate);
        btn.onClick.AddListener(cb);
        UiKit.Press(go, 0.96f);
        UiKit.Hover(go);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(RebindW, RebindH);
        rt.anchoredPosition = new Vector2(0, yOff);

        var tGO = new GameObject("Label"); tGO.transform.SetParent(go.transform, false);
        var txt = tGO.AddComponent<TextMeshProUGUI>();
        txt.fontSize = UiTheme.FontBody;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = UiTheme.TextPrimary;
        UiKit.BrawlText(txt);
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;

        return txt;
    }
}
