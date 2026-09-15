using UnityEngine;
using CosmicRumble.Localization;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Lobi paneli — harita seçimi, bot sayısı (test amaçlı), oyun modu.
/// Kendi Canvas'ını programatik oluşturur.
/// MenuScene'e boş bir GameObject ekleyip scripti yapıştır.
/// </summary>
public class LobbyPanelUI : MonoBehaviour
{
    public static LobbyPanelUI Instance { get; private set; }

    // ── Renk paleti ───────────────────────────────────────────────────────
    static readonly Color BgColor       = UiTheme.Card;
    static readonly Color CardBg        = UiTheme.Card;
    static readonly Color PrimaryBtn    = UiTheme.Blue;
    static readonly Color PrimaryHover  = Color.Lerp(UiTheme.Blue, Color.white, 0.18f);
    static readonly Color DangerBtn     = UiTheme.Danger;
    static readonly Color DangerHover   = Color.Lerp(UiTheme.Danger, Color.white, 0.18f);
    static readonly Color SuccessColor  = UiTheme.Green;
    static readonly Color AccentColor   = UiTheme.Gold;
    static readonly Color TextSecondary = UiTheme.TextMuted;
    static readonly Color BorderColor   = UiTheme.Separator;

    // ── Runtime referanslar ───────────────────────────────────────────────
    GameObject      _root;
    GameObject      _card;
    // Varsayılan 1: 0 bot ile START'a basılırsa sahnede tek karakter kalır, TurnManager.CheckGameOver
    // ilk frame'de "tek takım hayatta" görüp maçı anında bitirir (bkz. TurnManager.cs CheckGameOver) —
    // test amaçlı bir bot maçının en az bir rakiple açılması gerekiyor.
    int             _botCount = 1;
    TextMeshProUGUI _botCountText;
    TextMeshProUGUI _botPreviewText;
    TextMeshProUGUI _startBtnLabel;
    Button          _startBtn;

    // ─────────────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        BuildUI();
        _root.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ════════════════════════════════════════════════════════════════════
    //  PUBLIC API
    // ════════════════════════════════════════════════════════════════════

    public void Show()
    {
        _root.SetActive(true);
        RefreshStartButton();
    }

    public void Hide() => _root.SetActive(false);

    // ════════════════════════════════════════════════════════════════════
    //  UI BUILD
    // ════════════════════════════════════════════════════════════════════

    void BuildUI()
    {
        // ── Canvas ───────────────────────────────────────────────────────
        var canvasGO = new GameObject("LobbyCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // ── Root (tam ekran dolgu) ────────────────────────────────────────
        _root = new GameObject("LobbyRoot");
        _root.transform.SetParent(canvasGO.transform, false);
        var bgImg = _root.AddComponent<Image>();
        bgImg.color = BgColor;
        var rootRt = bgImg.rectTransform;
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;

        // Panel govdesi kart: baslik ve alt buton satiri onceden dogrudan perdenin
        // uzerindeydi ve ana menunun basligi/hizli eslesme seridiyle cakisiyordu.
        _card = MakeCard(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(1080, 760));
        UiKit.Stroke(_card, UiTheme.Stroke);
        UiKit.Pop(_card);

        MakeText(_card, "Title", Loc.T("LOBBY"), 30,
            new Vector2(0.5f, 0.93f), new Vector2(400, 46), UiTheme.Gold);

        UiKit.CloseButton(_card, Hide);

        // ── Two columns ─────────────────────────────────────────────────────
        BuildLeftColumn();
        BuildRightColumn();

        _root.AddComponent<EscapeListener>().OnEscape = Hide;

        var startBtnGO = MakeButtonGO(_card, "btn_start",
            new Vector2(0.5f, 0.09f), new Vector2(300, 76),
            PrimaryBtn, PrimaryHover, OnStartClicked);
        _startBtn      = startBtnGO.GetComponent<Button>();
        _startBtnLabel = startBtnGO.GetComponentInChildren<TextMeshProUGUI>();
        RefreshStartButton();
    }

    void BuildLeftColumn()
    {
        // Kart
        var card = MakeCard(_card, "LeftCard", new Vector2(0.27f, 0.56f), new Vector2(420, 460));

        MakeText(card, "hdr", Loc.T("CREATE LOBBY"), 18,
            new Vector2(0.5f, 0.90f), new Vector2(280, 30), Color.white);

        // Player name — "Misafir/Guest" görünmez, PlayerIdentity tek kaynak
        string playerName = PlayerIdentity.Get();

        MakeText(card, "playerName", playerName, 16,
            new Vector2(0.5f, 0.78f), new Vector2(280, 26), SuccessColor);

        // Bot count selector — test amaçlı, kontrol edilebilir bot ekler
        MakeText(card, "bot_lbl", Loc.T("Bot Count (Test)"), 15,
            new Vector2(0.5f, 0.64f), new Vector2(280, 24), TextSecondary);

        // [-] [0] [+]
        MakeSmallButton(card, "btn_botMinus", "−",
            new Vector2(0.25f, 0.53f), new Vector2(72, 72), OnBotMinus);

        _botCountText = MakeText(card, "bot_val", _botCount.ToString(), 22,
            new Vector2(0.5f, 0.53f), new Vector2(60, 40), Color.white);

        MakeSmallButton(card, "btn_botPlus", "+",
            new Vector2(0.75f, 0.53f), new Vector2(72, 72), OnBotPlus);

        // Preview
        // 0.43 -> 0.36: iki satirlik onizleme yazisi -/+ dugmelerinin uzerine biniyordu.
        _botPreviewText = MakeText(card, "bot_preview", GetBotPreviewText(), 12,
            new Vector2(0.5f, 0.36f), new Vector2(340, 44), TextSecondary);
    }

    void BuildRightColumn()
    {
        var card = MakeCard(_card, "RightCard", new Vector2(0.73f, 0.56f), new Vector2(420, 460));

        // Map
        MakeText(card, "map_hdr", Loc.T("SELECT MAP"), 18,
            new Vector2(0.5f, 0.90f), new Vector2(280, 30), Color.white);

        var mapCard = MakeCard(card, "MapCard",
            new Vector2(0.5f, 0.70f), new Vector2(220, 130));
        mapCard.GetComponent<Image>().color = UiTheme.CardDeep;
        // Secili kutu: kitin kendi konturu. Onceki "Border" hilesi karttan 2 px tasan duz bir
        // Image'ti — koseleri kare kaliyor ve yuvarlak kosenin disina tasiyordu.
        UiKit.Stroke(mapCard, AccentColor);

        // Harita onizlemesi: mac sahnesindeki gezegenin kendisi (Resources/Maps/cosmic_arena,
        // Art/Sprites/Planet/planet.png'den kuculterek uretildi). Sprite bulunamazsa eski duz
        // renk dolguya duser — lobinin acilmasi bir asset'e bagli kalmasin.
        var mapVisual = new GameObject("MapVisual");
        mapVisual.transform.SetParent(mapCard.transform, false);
        var mv = mapVisual.AddComponent<Image>();
        var mapSprite = Resources.Load<Sprite>("Maps/cosmic_arena");
        if (mapSprite != null)
        {
            mv.sprite            = mapSprite;
            mv.color             = Color.white;
            mv.preserveAspect    = true;
        }
        else
        {
            mv.color = UiTheme.Slot;
            UiKit.Round(mv, 1.4f);
        }
        var mvRt = mv.rectTransform;
        mvRt.anchorMin = new Vector2(0.05f, 0.30f);
        mvRt.anchorMax = new Vector2(0.95f, 0.95f);
        mvRt.offsetMin = mvRt.offsetMax = Vector2.zero;

        MakeText(mapCard, "map_name", "Cosmic Arena", 14,
            new Vector2(0.5f, 0.12f), new Vector2(200, 22), Color.white);

        // Game mode
        MakeText(card, "mode_hdr", Loc.T("GAME MODE"), 18,
            new Vector2(0.5f, 0.36f), new Vector2(280, 30), Color.white);

        var modeCard = MakeCard(card, "ModeCard",
            new Vector2(0.5f, 0.18f), new Vector2(220, 52));
        modeCard.GetComponent<Image>().color = UiTheme.CardDeep;
        UiKit.Stroke(modeCard, AccentColor);
        MakeText(modeCard, "mode_name", "Deathmatch", 16,
            new Vector2(0.5f, 0.5f), new Vector2(200, 34), Color.white);
    }

    // ════════════════════════════════════════════════════════════════════
    //  CALLBACKS
    // ════════════════════════════════════════════════════════════════════

    void OnBotMinus()
    {
        _botCount = Mathf.Max(0, _botCount - 1);
        RefreshBotUI();
    }

    void OnBotPlus()
    {
        _botCount = Mathf.Min(3, _botCount + 1);
        RefreshBotUI();
    }

    void RefreshBotUI()
    {
        if (_botCountText)   _botCountText.text   = _botCount.ToString();
        if (_botPreviewText) _botPreviewText.text  = GetBotPreviewText();
    }

    string GetBotPreviewText() =>
        _botCount == 0
            ? "Total: 1 player (no bots)"
            : $"Total: {_botCount + 1} players (1 human + {_botCount} test bot, all controllable)";

    void RefreshStartButton()
    {
        // Mobil akış: oturum açılışta sessizce kurulur (misafir varsayılan), giriş kapısı yok.
        if (_startBtnLabel == null) return;
        _startBtnLabel.text = Loc.T("START GAME");
    }

    void OnStartClicked()
    {
        // LobbyData doldur
        LobbyData.IsTraining   = false; // önceki bir Antrenman denemesinden kalmış olabilir
        LobbyData.BotCount     = _botCount;
        LobbyData.MapName      = "CosmicArena";
        LobbyData.SelectedMode = CosmicRumble.Data.GameModeType.Duel1v1;

        if (GameConfig.Instance != null) GameConfig.Instance.Save();

        SceneManager.LoadScene(SceneNames.Game);
    }

    void OnBackClicked() => Hide();

    // ════════════════════════════════════════════════════════════════════
    //  UI HELPERS
    // ════════════════════════════════════════════════════════════════════

    static TextMeshProUGUI MakeText(GameObject parent, string name, string content,
        int size, Vector2 anchor, Vector2 sizeDelta, Color color)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.text      = content;
        txt.fontSize  = size;
        txt.color     = color;
        txt.alignment = TextAlignmentOptions.Center;
        var rt = txt.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = sizeDelta;
        rt.anchoredPosition = Vector2.zero;
        return txt;
    }

    static GameObject MakeCard(GameObject parent, string name, Vector2 anchor, Vector2 size)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = CardBg;
        // Kart, kitteki diger panellerle ayni kaplama: yuvarlak kose + ince kontur + golge.
        // Onceden duz gri bir dikdortgendi ve menunun geri kalanina yabanci duruyordu.
        UiKit.Round(img);
        UiKit.Stroke(go, UiTheme.Stroke);
        UiKit.Shadow(go, 6f, 0.50f);
        var rt  = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        return go;
    }

    void MakeButton(GameObject parent, string name, string label,
        Vector2 anchor, Vector2 size, Color normal, Color hover,
        UnityEngine.Events.UnityAction callback)
    {
        MakeButtonGO(parent, name, anchor, size, normal, hover, callback)
            .GetComponentInChildren<TextMeshProUGUI>().text = label;
    }

    static GameObject MakeButtonGO(GameObject parent, string name,
        Vector2 anchor, Vector2 size, Color normal, Color hover,
        UnityEngine.Events.UnityAction callback)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = normal;
        // Kit plakasi: yuvarlak kose + alt kenar. Onceden duz keskin dikdortgenlerdi.
        UiKit.Round(img, 1.4f);
        UiKit.BottomEdge(go, UiKit.EdgeOf(normal), 5f, 1.4f);
        UiKit.Shadow(go, 3f, 0.35f);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = new ColorBlock
        {
            normalColor      = normal,
            highlightedColor = hover,
            pressedColor     = new Color(normal.r * 0.7f, normal.g * 0.7f, normal.b * 0.7f),
            selectedColor    = hover,
            colorMultiplier  = 1f,
            fadeDuration     = 0.1f
        };
        btn.onClick.AddListener(callback);
        UiKit.Press(go, 0.96f);
        UiKit.Hover(go);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;

        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        var txt   = txtGO.AddComponent<TextMeshProUGUI>();
        txt.text      = name;
        txt.fontSize  = 17;
        txt.color     = Color.white;
        UiKit.BrawlText(txt);
        txt.alignment = TextAlignmentOptions.Center;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;

        return go;
    }

    static void MakeSmallButton(GameObject parent, string name, string label,
        Vector2 anchor, Vector2 size, UnityEngine.Events.UnityAction callback)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = PrimaryBtn;
        UiKit.Round(img, 1.6f);
        UiKit.BottomEdge(go, UiKit.EdgeOf(PrimaryBtn), 5f, 1.6f);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(PrimaryBtn);
        btn.onClick.AddListener(callback);
        UiKit.Press(go, 0.95f);
        UiKit.Hover(go);
        var rt  = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;

        var txtGO = new GameObject("Lbl"); txtGO.transform.SetParent(go.transform, false);
        var txt   = txtGO.AddComponent<TextMeshProUGUI>();
        txt.text      = label;
        txt.fontSize  = 22;
        txt.color     = Color.white;
        txt.alignment = TextAlignmentOptions.Center;
        UiKit.BrawlText(txt);
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
    }
}
