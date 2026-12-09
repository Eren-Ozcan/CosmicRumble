// Assets/Scripts/UI/ChestOddsPanelUI.cs
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CosmicRumble.Economy;
using CosmicRumble.Localization;

/// <summary>
/// Discloses the chest odds: the chance of each chest type a victory gives, and what each
/// chest type contains (Gold range, Gem amount, costume-drop chance). Google Play requires the
/// odds of paid random rewards to be shown before the purchase; the Epic chest is bought with
/// gems, so the shop's chest strip opens this panel (ShopPanelUI, ODDS button).
///
/// Every number is read from ChestManager at the moment the panel opens, and ChestManager's
/// rolls use the same methods, so nothing here can disagree with the real odds. Text is
/// localized templates with the numbers formatted in; no number is written in code or in
/// LocStrings. Without a ChestConfig the panel says the odds are unavailable instead of showing
/// the hard-coded fallbacks.
///
/// Built procedurally with UiKit, colours from UiTheme only. Created on first Open().
/// </summary>
public class ChestOddsPanelUI : MonoBehaviour
{
    public static ChestOddsPanelUI Instance { get; private set; }

    /// <summary>Above the shop (46) so it can open from the shop's chest strip.</summary>
    const int SortingOrder = 47;

    static readonly ChestType[] Types = { ChestType.Common, ChestType.Rare, ChestType.Epic };

    // Column centres of the contents table (card is 1000 wide).
    const float ColName    = -300f;
    const float ColGold    =  -40f;
    const float ColGem     =  170f;
    const float ColCostume =  350f;

    GameObject      _panelRoot;
    TextMeshProUGUI _winIntro;
    TextMeshProUGUI[] _winChance = new TextMeshProUGUI[3];
    TextMeshProUGUI[] _gold      = new TextMeshProUGUI[3];
    TextMeshProUGUI[] _gem       = new TextMeshProUGUI[3];
    TextMeshProUGUI[] _costume   = new TextMeshProUGUI[3];
    TextMeshProUGUI _costumeNote;
    GameObject      _content;
    TextMeshProUGUI _unavailable;

    public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

    /// <summary>Opens the odds panel, creating it on first use.</summary>
    public static void Open()
    {
        if (Instance == null) new GameObject("ChestOddsPanelUI").AddComponent<ChestOddsPanelUI>();
        Instance.Show();
    }

    /// <summary>Closes the panel if it exists.</summary>
    public static void Close() => Instance?.Hide();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildUI();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Show()
    {
        Refresh();
        _panelRoot.SetActive(true);
    }

    public void Hide() => _panelRoot.SetActive(false);

    // ════════════════════════════════════════════════════════════════════
    //  DATA
    // ════════════════════════════════════════════════════════════════════

    void Refresh()
    {
        var chest = ChestManager.Instance;
        bool ready = chest != null && chest.HasConfig;
        _content.SetActive(ready);
        _unavailable.gameObject.SetActive(!ready);
        if (!ready) return;

        _winIntro.text = string.Format(
            Loc.T("Win a match to earn a chest, up to {0} a day. Its type is random:"),
            chest.DailyChestLimit);

        for (int i = 0; i < Types.Length; i++)
        {
            var type = Types[i];
            _winChance[i].text = Percent(chest.GetWinChestTypeChance(type));

            var gold = chest.GetChestGoldRange(type);
            _gold[i].text = gold.x == gold.y ? Number(gold.x) : Number(gold.x) + "–" + Number(gold.y);

            long gem = chest.GetChestGem(type);
            _gem[i].text = gem > 0 ? Number(gem) : "—";

            float costume = chest.GetCostumeDropChance(type);
            _costume[i].text = costume > 0f ? Percent(costume * 100f) : "—";
        }

        int all      = chest.CountChestCostumes();
        int unowned  = chest.CountUnownedChestCostumes();
        bool anyDrop = false;
        foreach (var type in Types) anyDrop |= chest.GetConfiguredCostumeChance(type) > 0f;

        if (!anyDrop || all == 0)
            _costumeNote.text = string.Empty;
        else if (unowned > 0)
            _costumeNote.text = string.Format(
                Loc.T("A costume drop gives one of the {0} chest costumes you don't own yet."), unowned);
        else
            _costumeNote.text = string.Format(
                Loc.T("You own all {0} chest costumes, so chests drop no more costumes."), all);
    }

    /// <summary>A chance in percent through the localized "{0}%" template ("%65" in Turkish).</summary>
    static string Percent(float percent) =>
        string.Format(Loc.T("{0}%"), percent.ToString("0.##", CultureInfo.InvariantCulture));

    static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    // ════════════════════════════════════════════════════════════════════
    //  UI BUILD
    // ════════════════════════════════════════════════════════════════════

    void BuildUI()
    {
        var canvasGO = new GameObject("ChestOddsCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // Backdrop: blocks the shop behind it while the odds are open.
        _panelRoot = new GameObject("ChestOddsPanel");
        _panelRoot.transform.SetParent(canvasGO.transform, false);
        var backdrop = _panelRoot.AddComponent<Image>();
        backdrop.color = UiTheme.Backdrop;
        Stretch(backdrop.rectTransform);

        var card = new GameObject("Card");
        card.transform.SetParent(_panelRoot.transform, false);
        var cardImg = card.AddComponent<Image>();
        cardImg.color = UiTheme.Card;
        UiKit.Round(cardImg, UiTheme.CornerCard);
        UiKit.Shadow(card, 8f, 0.55f);
        UiKit.Stroke(card, UiTheme.Stroke);
        UiKit.Pop(card);
        UiKit.FitCard(card);
        var cardRt = cardImg.rectTransform;
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(1000, 680);
        cardRt.anchoredPosition = Vector2.zero;

        var title = Text(card, "Title", Loc.T("CHEST ODDS"), UiTheme.FontPanelTitle, UiTheme.Gold,
            new Vector2(0, 290), new Vector2(620, 44));
        title.fontStyle = FontStyles.Bold;
        // Up to 28 characters ("PROBABILIDADES DE LOS COFRES"): one line, shrinking if needed.
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.enableAutoSizing = true;
        title.fontSizeMin      = UiTheme.FontButtonBig;
        title.fontSizeMax      = UiTheme.Readable(UiTheme.FontPanelTitle);

        _unavailable = Text(card, "Unavailable", Loc.T("The odds can't be shown right now."),
            UiTheme.FontBody, UiTheme.TextDim, new Vector2(0, 0), new Vector2(800, 60));

        _content = new GameObject("Content", typeof(RectTransform));
        _content.transform.SetParent(card.transform, false);
        Stretch((RectTransform)_content.transform);

        // ── Victory chest: chance of each type ──────────────────────────
        var winHead = Text(_content, "WinHeader", Loc.T("VICTORY CHEST"), UiTheme.FontButton,
            UiTheme.TextPrimary, new Vector2(0, 228), new Vector2(800, 30));
        winHead.fontStyle = FontStyles.Bold;

        _winIntro = Text(_content, "WinIntro", string.Empty, UiTheme.FontBody, UiTheme.TextDim,
            new Vector2(0, 194), new Vector2(880, 28));

        for (int i = 0; i < Types.Length; i++)
            _winChance[i] = BuildChanceTile(_content, Types[i], new Vector2(-300 + i * 300, 128));

        // ── Contents of each chest type ─────────────────────────────────
        var contentsHead = Text(_content, "ContentsHeader", Loc.T("WHAT A CHEST CONTAINS"),
            UiTheme.FontButton, UiTheme.TextPrimary, new Vector2(0, 52), new Vector2(800, 30));
        contentsHead.fontStyle = FontStyles.Bold;

        const float headY = 14f;
        Text(_content, "ColGold",    Loc.T("GOLD"),    UiTheme.FontBodySmall, UiTheme.GoldChip,
            new Vector2(ColGold, headY), new Vector2(200, 24));
        Text(_content, "ColGem",     Loc.T("GEM"),     UiTheme.FontBodySmall, UiTheme.GemChip,
            new Vector2(ColGem, headY), new Vector2(180, 24));
        Text(_content, "ColCostume", Loc.T("COSTUME"), UiTheme.FontBodySmall, UiTheme.TextMuted,
            new Vector2(ColCostume, headY), new Vector2(180, 24));

        for (int i = 0; i < Types.Length; i++)
            BuildContentsRow(_content, i, -34f - i * 52f);

        // ── Notes ───────────────────────────────────────────────────────
        Text(_content, "ShopNote",
            Loc.T("Chests bought in the shop are always the type you pay for; only their contents are random."),
            UiTheme.FontBodySmall, UiTheme.TextMuted, new Vector2(0, -214), new Vector2(900, 50));

        _costumeNote = Text(_content, "CostumeNote", string.Empty, UiTheme.FontBodySmall,
            UiTheme.TextMuted, new Vector2(0, -270), new Vector2(900, 50));

        // Last child, so nothing in the content stretch is drawn over the kit's X.
        UiKit.CloseButton(card, Hide);

        _panelRoot.AddComponent<EscapeListener>().OnEscape = Hide;
        _panelRoot.SetActive(false);
    }

    TextMeshProUGUI BuildChanceTile(GameObject parent, ChestType type, Vector2 pos)
    {
        var tile = new GameObject("Chance_" + type);
        tile.transform.SetParent(parent.transform, false);
        var img = tile.AddComponent<Image>();
        img.color = UiTheme.Row;
        img.raycastTarget = false;
        UiKit.Round(img, UiTheme.CornerRow);
        UiKit.Stroke(tile, RarityColour(type), UiTheme.CornerRow);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(270, 92);
        rt.anchoredPosition = pos;

        Text(tile, "Name", ChestName(type), UiTheme.FontBodySmall, RarityColour(type),
            new Vector2(0, 22), new Vector2(250, 24)).fontStyle = FontStyles.Bold;

        var chance = Text(tile, "Chance", string.Empty, UiTheme.FontScreenTitle, UiTheme.TextPrimary,
            new Vector2(0, -12), new Vector2(250, 44));
        chance.fontStyle = FontStyles.Bold;
        return chance;
    }

    void BuildContentsRow(GameObject parent, int index, float y)
    {
        var type = Types[index];
        var row = new GameObject("Row_" + type);
        row.transform.SetParent(parent.transform, false);
        var img = row.AddComponent<Image>();
        img.color = index % 2 == 0 ? UiTheme.Row : UiTheme.RowAlt;
        img.raycastTarget = false;
        UiKit.Round(img, UiTheme.CornerRow);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(920, 46);
        rt.anchoredPosition = new Vector2(0, y);

        Text(row, "Name", ChestName(type), UiTheme.FontBody, RarityColour(type),
            new Vector2(ColName, 0), new Vector2(280, 40)).fontStyle = FontStyles.Bold;
        _gold[index]    = Text(row, "Gold",    string.Empty, UiTheme.FontBody, UiTheme.TextPrimary,
            new Vector2(ColGold, 0), new Vector2(200, 40));
        _gem[index]     = Text(row, "Gem",     string.Empty, UiTheme.FontBody, UiTheme.TextPrimary,
            new Vector2(ColGem, 0), new Vector2(180, 40));
        _costume[index] = Text(row, "Costume", string.Empty, UiTheme.FontBody, UiTheme.TextPrimary,
            new Vector2(ColCostume, 0), new Vector2(180, 40));
    }

    static string ChestName(ChestType type) => type switch
    {
        ChestType.Common => Loc.T("COMMON CHEST"),
        ChestType.Rare   => Loc.T("RARE CHEST"),
        ChestType.Epic   => Loc.T("EPIC CHEST"),
        _                => type.ToString()
    };

    static Color RarityColour(ChestType type) => type switch
    {
        ChestType.Rare => UiTheme.RarityRare,
        ChestType.Epic => UiTheme.RarityEpic,
        _              => UiTheme.RarityCommon
    };

    // ════════════════════════════════════════════════════════════════════
    //  HELPERS
    // ════════════════════════════════════════════════════════════════════

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI Text(GameObject parent, string name, string content, float size,
        Color color, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.text          = content;
        txt.fontSize      = size;
        txt.color         = color;
        txt.alignment     = TextAlignmentOptions.Center;
        txt.raycastTarget = false;
        txt.textWrappingMode = TextWrappingModes.Normal;
        txt.overflowMode  = TextOverflowModes.Ellipsis;
        var rt = txt.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = sizeDelta;
        rt.anchoredPosition = pos;
        UiKit.Readable(txt);
        return txt;
    }
}
