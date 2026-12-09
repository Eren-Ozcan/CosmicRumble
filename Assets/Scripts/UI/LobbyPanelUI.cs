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
    static readonly Color CardBg        = UiTheme.Card;
    static readonly Color PrimaryBtn    = UiTheme.Blue;
    static readonly Color AccentColor   = UiTheme.Gold;
    static readonly Color TextSecondary = UiTheme.TextMuted;

    // ── Runtime referanslar ───────────────────────────────────────────────
    GameObject      _root;
    GameObject      _card;
    // Varsayılan 1: 0 bot ile START'a basılırsa sahnede tek karakter kalır, TurnManager.CheckGameOver
    // ilk frame'de "tek takım hayatta" görüp maçı anında bitirir (bkz. TurnManager.cs CheckGameOver) —
    // test amaçlı bir bot maçının en az bir rakiple açılması gerekiyor.
    int             _botCount = 1;
    int             _mapIndex;
    Image[]         _mapFrames;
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
        bgImg.color = UiTheme.Backdrop;
        var rootRt = bgImg.rectTransform;
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;

        // Panel govdesi kart: baslik ve alt buton satiri onceden dogrudan perdenin
        // uzerindeydi ve ana menunun basligi/hizli eslesme seridiyle cakisiyordu.
        _card = MakeCard(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(UiTheme.PanelW, UiTheme.PanelH));
        UiKit.Stroke(_card, UiTheme.Stroke);
        UiKit.Pop(_card);
        UiKit.FitCard(_card);

        MakeText(_card, "Title", Loc.T("BOT MATCH"), 30,
            new Vector2(0.5f, 0.925f), new Vector2(400, 46), UiTheme.Gold);

        UiKit.CloseButton(_card, Hide);

        // ── Two columns ─────────────────────────────────────────────────────
        BuildLeftColumn();
        BuildRightColumn();

        _root.AddComponent<EscapeListener>().OnEscape = Hide;

        var startBtnGO = MakeButtonGO(_card, "btn_start",
            new Vector2(0.5f, 0.11f), new Vector2(460, 96),
            AccentColor, OnStartClicked);
        _startBtn      = startBtnGO.GetComponent<Button>();
        _startBtnLabel = startBtnGO.GetComponentInChildren<TextMeshProUGUI>();
        RefreshStartButton();
    }

    void BuildLeftColumn()
    {
        var card = MakeCard(_card, "LeftCard", new Vector2(0.17f, 0.525f), new Vector2(320, 390));

        MakeText(card, "hdr", Loc.T("OPPONENTS"), 24,
            new Vector2(0.5f, 0.88f), new Vector2(290, 40), Color.white);

        MakeSmallButton(card, "btn_botMinus", "−",
            new Vector2(0.20f, 0.50f), new Vector2(84, 84), OnBotMinus);

        _botCountText = MakeText(card, "bot_val", _botCount.ToString(), 72,
            new Vector2(0.5f, 0.50f), new Vector2(90, 96), AccentColor);
        UiKit.BrawlText(_botCountText);

        MakeSmallButton(card, "btn_botPlus", "+",
            new Vector2(0.80f, 0.50f), new Vector2(84, 84), OnBotPlus);

        _botPreviewText = MakeText(card, "bot_preview", GetBotPreviewText(), 16,
            new Vector2(0.5f, 0.16f), new Vector2(290, 60), TextSecondary);
    }

    void BuildRightColumn()
    {
        var card = MakeCard(_card, "RightCard", new Vector2(0.65f, 0.525f), new Vector2(720, 390));

        MakeText(card, "map_hdr", Loc.T("SELECT MAP"), 24,
            new Vector2(0.5f, 0.88f), new Vector2(500, 40), Color.white);

        _mapFrames = new Image[MapCatalog.All.Length];
        for (int i = 0; i < MapCatalog.All.Length; i++)
            BuildMapCard(card, i);
        SelectMap(MapCatalog.IndexOf(LobbyData.MapName));
    }

    void BuildMapCard(GameObject parent, int index)
    {
        const float cellW = 216f, cellH = 262f, gap = 14f;
        var map = MapCatalog.All[index];
        float x = (index - (MapCatalog.All.Length - 1) * 0.5f) * (cellW + gap);

        // Selection frame: a slightly larger plate behind the cell.
        var frame = new GameObject("MapFrame_" + index);
        frame.transform.SetParent(parent.transform, false);
        _mapFrames[index] = frame.AddComponent<Image>();
        _mapFrames[index].color = AccentColor;
        _mapFrames[index].raycastTarget = false;
        UiKit.Round(_mapFrames[index], 1.4f);
        _mapFrames[index].rectTransform.sizeDelta = new Vector2(cellW + 10f, cellH + 10f);
        _mapFrames[index].rectTransform.anchoredPosition = new Vector2(x, -34f);

        var go = new GameObject("btn_map_" + index);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = UiTheme.CardDeep;
        UiKit.Round(img, 1.4f);
        img.rectTransform.sizeDelta = new Vector2(cellW, cellH);
        img.rectTransform.anchoredPosition = new Vector2(x, -34f);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(UiTheme.CardDeep);
        btn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); SelectMap(index); });
        UiKit.Hover(go);

        MapPreview.Build(go, map, new Vector2(0f, 26f), new Vector2(180f, 170f));
        MakeText(go, "map_name", Loc.T(map.Name), 17,
            new Vector2(0.5f, 0.12f), new Vector2(cellW - 16f, 40), Color.white);
    }

    void SelectMap(int index)
    {
        _mapIndex = index;
        for (int i = 0; i < _mapFrames.Length; i++)
            _mapFrames[i].enabled = i == index;
    }

    // ════════════════════════════════════════════════════════════════════
    //  CALLBACKS
    // ════════════════════════════════════════════════════════════════════

    void OnBotMinus()
    {
        _botCount = Mathf.Max(1, _botCount - 1);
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

    string GetBotPreviewText() => _botCount == 1
        ? Loc.T("You against 1 bot")
        : string.Format(Loc.T("You against {0} bots"), _botCount);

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
        LobbyData.MapName      = MapCatalog.All[_mapIndex].Id;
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
        UiKit.Readable(txt);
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

    static GameObject MakeButtonGO(GameObject parent, string name,
        Vector2 anchor, Vector2 size, Color normal,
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
        btn.colors = UiKit.ButtonColors(normal);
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
        txt.fontSize  = 25;
        txt.color     = normal == AccentColor ? UiTheme.Ink : Color.white;
        UiKit.BrawlText(txt);
        UiKit.Readable(txt);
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
        txt.fontSize  = 40;
        txt.color     = Color.white;
        txt.alignment = TextAlignmentOptions.Center;
        UiKit.BrawlText(txt);
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
    }
}
