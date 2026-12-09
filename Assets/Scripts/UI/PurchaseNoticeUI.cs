// Assets/Scripts/UI/PurchaseNoticeUI.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CosmicRumble.Localization;

/// <summary>
/// Tells the player that a gem purchase could not be verified. This happens when the store took
/// the order but its receipt failed validation (IAPManager.ReceiptValidationFailedReason): the
/// player may have been charged and received nothing, so the message must not be a toast that is
/// gone in two seconds. It stays until dismissed and says where to get help.
///
/// Built procedurally with UiKit, colours from UiTheme only. Created on first Open().
/// </summary>
public class PurchaseNoticeUI : MonoBehaviour
{
    public static PurchaseNoticeUI Instance { get; private set; }

    /// <summary>Above the shop (46) and the chest odds (47).</summary>
    const int SortingOrder = 48;

    GameObject _panelRoot;

    public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

    /// <summary>Shows the "purchase not verified" notice, creating it on first use.</summary>
    public static void Open()
    {
        if (Instance == null) new GameObject("PurchaseNoticeUI").AddComponent<PurchaseNoticeUI>();
        Instance.Show();
    }

    /// <summary>Closes the notice if it exists.</summary>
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

    public void Show() => _panelRoot.SetActive(true);

    public void Hide() => _panelRoot.SetActive(false);

    void BuildUI()
    {
        var canvasGO = new GameObject("PurchaseNoticeCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        _panelRoot = new GameObject("PurchaseNoticePanel");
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
        cardRt.sizeDelta = new Vector2(820, 440);
        cardRt.anchoredPosition = Vector2.zero;

        // Title: one line, shrinking before it is cut; clear of the close button's corner.
        var title = Text(card, "Title", Loc.T("PURCHASE NOT VERIFIED"), UiTheme.FontPanelTitle,
            UiTheme.Gold, new Vector2(0, 160), new Vector2(560, 48));
        title.fontStyle        = FontStyles.Bold;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.enableAutoSizing = true;
        title.fontSizeMin      = UiTheme.FontButton;
        title.fontSizeMax      = UiTheme.Readable(UiTheme.FontPanelTitle);

        var body = Text(card, "Body",
            Loc.T("We couldn't verify this purchase, so no gems were added. If you were charged, contact us through the game's Google Play page."),
            UiTheme.FontBody, UiTheme.TextPrimary, new Vector2(0, 30), new Vector2(700, 170));
        body.enableAutoSizing = true;
        body.fontSizeMin      = UiTheme.FontBodySmall;
        body.fontSizeMax      = UiTheme.Readable(UiTheme.FontBody);

        BuildOkButton(card, new Vector2(0, -140));

        // Last child, so nothing is drawn over the kit's X.
        UiKit.CloseButton(card, Hide);

        _panelRoot.AddComponent<EscapeListener>().OnEscape = Hide;
        _panelRoot.SetActive(false);
    }

    void BuildOkButton(GameObject parent, Vector2 pos)
    {
        var go = new GameObject("btn_purchase_notice_ok");
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = UiTheme.Green;
        UiKit.Round(img, UiTheme.CornerPlate);
        UiKit.BottomEdge(go, UiTheme.GreenEdge);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(260, UiTheme.MinTouchSize + 8f);
        rt.anchoredPosition = pos;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(UiTheme.Green);
        btn.onClick.AddListener(Hide);
        UiKit.Press(go);
        UiKit.Hover(go);

        var lbl = Text(go, "Lbl", Loc.T("OK"), UiTheme.FontButtonBig, UiTheme.TextPrimary,
            Vector2.zero, Vector2.zero);
        lbl.fontStyle        = FontStyles.Bold;
        lbl.textWrappingMode = TextWrappingModes.NoWrap;
        lbl.enableAutoSizing = true;
        lbl.fontSizeMin      = UiTheme.FontBodySmall;
        lbl.fontSizeMax      = UiTheme.Readable(UiTheme.FontButtonBig);
        Stretch(lbl.rectTransform);
        lbl.rectTransform.offsetMin = new Vector2(12f, 0f);
        lbl.rectTransform.offsetMax = new Vector2(-12f, 0f);
    }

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
