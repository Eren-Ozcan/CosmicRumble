using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CosmicRumble.Localization;

/// <summary>
/// Dresses the match-end objects of the scene (UIManager.gameOverPanel / endGameMenuPanel) in the
/// UI kit: backdrop, card, readable result and touch-sized buttons. The scene keeps the objects
/// and their click wiring.
/// </summary>
public static class MatchEndStyle
{
    const int SortingOrder = 400;   // above the HUD canvases, below the pause menu (500)

    public static void ApplyResult(UIManager ui)
    {
        if (ui.gameOverPanel == null) return;
        var card = BuildCard(ui.gameOverPanel, new Vector2(900f, 560f));
        if (card == null) return;   // already dressed

        if (ui.winnerText != null)
        {
            Place(ui.winnerText, card, new Vector2(0f, 165f), new Vector2(820f, 100f), 64f, UiTheme.Gold);
            UiKit.BrawlText(ui.winnerText);
        }
        Reward(ui.xpEarnedText,   card, -205f, UiTheme.IceBlue, withCoin: false);
        Reward(ui.goldEarnedText, card,  205f, UiTheme.Gold,    withCoin: true);
        Button(ui.okButton, card, Loc.T("OK"), new Vector2(0f, -180f), new Vector2(380f, 100f), UiTheme.Green, UiTheme.TextPrimary);
    }

    public static void ApplyMenu(UIManager ui)
    {
        if (ui.endGameMenuPanel == null) return;
        var old = ui.returnToMenuButton != null ? ui.returnToMenuButton.transform.parent : null;
        var card = BuildCard(ui.endGameMenuPanel, new Vector2(760f, 560f));
        if (card == null) return;

        var title = old != null ? old.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        if (title != null)
        {
            title.text = Loc.T("MATCH OVER");
            Place(title, card, new Vector2(0f, 205f), new Vector2(680f, 80f), 52f, UiTheme.Gold);
            UiKit.BrawlText(title);
        }

        var size    = new Vector2(560f, 100f);
        // Asked from the match, not from the socket: a host that leaves after the result must not
        // turn a finished online match into an offline one.
        bool offline = TurnManager.Instance != null && !TurnManager.Instance.WasOnline;
        float y = 85f;
        if (offline && ui.returnToMenuButton != null)
        {
            var again = NewButton(card, "btn_play_again");
            again.onClick.AddListener(ui.OnPlayAgainClicked);
            Button(again, card, Loc.T("PLAY AGAIN"), new Vector2(0f, y), size, UiTheme.Gold, UiTheme.Ink);
            y -= 120f;
        }
        Button(ui.returnToMenuButton, card, Loc.T("Return to Main Menu"), new Vector2(0f, y), size, UiTheme.Blue, UiTheme.TextPrimary);
        Button(ui.freeCameraButton, card, Loc.T("Free Camera"), new Vector2(0f, y - 120f), size, UiTheme.Plate, UiTheme.TextPrimary);
        if (old != null && old.TryGetComponent<Image>(out var oldCard)) oldCard.enabled = false;
    }

    /// <summary>
    /// Draws the panel above the whole HUD. Called right after the panel is activated, because
    /// Unity ignores overrideSorting while the object is inactive.
    /// </summary>
    public static void BringToFront(GameObject panel)
    {
        if (!panel.TryGetComponent<Canvas>(out var canvas))
        {
            canvas = panel.AddComponent<Canvas>();
            panel.AddComponent<GraphicRaycaster>();
        }
        canvas.overrideSorting = true;
        canvas.sortingOrder    = SortingOrder;
    }

    static GameObject BuildCard(GameObject panel, Vector2 size)
    {
        if (panel.transform.Find("KitCard") != null) return null;
        if (panel.TryGetComponent<Image>(out var bg)) { bg.sprite = null; bg.color = UiTheme.Backdrop; }

        var card = new GameObject("KitCard");
        card.transform.SetParent(panel.transform, false);
        var img = card.AddComponent<Image>();
        img.color = UiTheme.Card;
        UiKit.Round(img);
        UiKit.Shadow(card, 8f, 0.55f);
        UiKit.Stroke(card, UiTheme.Stroke);
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        img.rectTransform.sizeDelta = size;
        UiKit.Pop(card);
        UiKit.FitCard(card);
        return card;
    }

    static void Reward(TextMeshProUGUI txt, GameObject card, float x, Color color, bool withCoin)
    {
        if (txt == null) return;
        var chip = new GameObject("Chip_" + txt.name);
        chip.transform.SetParent(card.transform, false);
        var img = chip.AddComponent<Image>();
        img.color = UiTheme.Slot;
        img.raycastTarget = false;
        UiKit.Round(img, UiTheme.CornerPlate);
        img.rectTransform.sizeDelta = new Vector2(380f, 110f);
        img.rectTransform.anchoredPosition = new Vector2(x, 10f);
        if (withCoin) UiKit.CurrencyIcon(chip, false, new Vector2(0f, 0.5f), new Vector2(56f, 0f), 60f);
        Place(txt, chip, new Vector2(withCoin ? 34f : 0f, 0f), new Vector2(withCoin ? 270f : 350f, 70f), 42f, color);
        UiKit.BrawlText(txt);
    }

    static Button NewButton(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var lbl = new GameObject("Label");
        lbl.transform.SetParent(go.transform, false);
        lbl.AddComponent<TextMeshProUGUI>();
        return btn;
    }

    static void Button(Button btn, GameObject card, string label, Vector2 pos, Vector2 size, Color color, Color ink)
    {
        if (btn == null) return;
        btn.transform.SetParent(card.transform, false);
        var rt = (RectTransform)btn.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;

        var img = btn.GetComponent<Image>();
        img.color = color;
        UiKit.Round(img, UiTheme.CornerPlate);
        UiKit.BottomEdge(btn.gameObject, UiKit.EdgeOf(color), 7f, UiTheme.CornerPlate);
        btn.transition = Selectable.Transition.ColorTint;
        btn.colors = UiKit.ButtonColors(color);
        UiKit.Press(btn.gameObject, 0.96f);
        UiKit.Hover(btn.gameObject);

        var txt = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (txt == null) return;
        txt.text = label;
        txt.font = TMP_Settings.defaultFontAsset;
        txt.color = ink;
        txt.alignment = TextAlignmentOptions.Center;
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 20f;
        txt.fontSizeMax = 36f;
        txt.raycastTarget = false;
        UiKit.BrawlText(txt);
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(18f, 6f); trt.offsetMax = new Vector2(-18f, -6f);
        txt.transform.SetAsLastSibling();
    }

    static void Place(TextMeshProUGUI txt, GameObject parent, Vector2 pos, Vector2 size, float fontSize, Color color)
    {
        txt.transform.SetParent(parent.transform, false);
        var rt = txt.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = color;
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 22f;
        txt.fontSizeMax = fontSize;
        txt.font = TMP_Settings.defaultFontAsset;   // the scene objects carry the old font
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.raycastTarget = false;
    }
}
