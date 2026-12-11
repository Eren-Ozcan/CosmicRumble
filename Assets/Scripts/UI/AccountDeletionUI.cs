// Assets/Scripts/UI/AccountDeletionUI.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CosmicRumble.Localization;

/// <summary>
/// The confirmation in front of AuthManager.DeleteAccountAsync, opened from Settings > Account.
/// It says what is lost, and DELETE needs a second tap that a double tap cannot give by accident.
/// While the deletion runs the window cannot be closed; a failure keeps it open with a retry, a
/// success survives the scene reload and is confirmed on top of the login screen.
///
/// Built procedurally with UiKit, colours from UiTheme only. Created on first Open().
/// </summary>
public class AccountDeletionUI : MonoBehaviour
{
    public static AccountDeletionUI Instance { get; private set; }

    /// <summary>Above the login screen (85) and its panels (95, 96), under the toasts.</summary>
    const int SortingOrder = 97;

    /// <summary>The second tap counts only after this long, so a double tap cannot confirm.</summary>
    public const float ArmDelay = 1f;

    enum State { Ask, Armed, Working, Failed, Done }

    /// <summary>What the confirmed DELETE runs. Tests replace it; the game never does.</summary>
    public static System.Func<System.Threading.Tasks.Task<bool>> DeleteAction = RealDelete;

    static System.Threading.Tasks.Task<bool> RealDelete() =>
        AuthManager.Instance != null
            ? AuthManager.Instance.DeleteAccountAsync()
            : System.Threading.Tasks.Task.FromResult(false);

    /// <summary>Puts the real deletion back after a test.</summary>
    public static void ResetDeleteAction() => DeleteAction = RealDelete;

    State           _state;
    float           _armedAt;
    TextMeshProUGUI _body, _deleteLabel, _cancelLabel;
    GameObject      _deleteBtn, _closeBtn, _cancelBtn;

    /// <summary>Shows the confirmation from its first step.</summary>
    public static void Open()
    {
        if (Instance != null) return;
        new GameObject("AccountDeletionUI").AddComponent<AccountDeletionUI>();
    }

    /// <summary>Closes the window, unless a deletion is running.</summary>
    public static void Close()
    {
        if (Instance != null) Instance.TryClose();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildUI();
        SetState(State.Ask);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void TryClose()
    {
        if (_state == State.Working) return;
        Instance = null;          // Open() works again in the same frame
        Destroy(gameObject);
    }

    void OnDeleteClicked()
    {
        switch (_state)
        {
            case State.Ask:
            case State.Failed:
                _armedAt = Time.unscaledTime;
                SetState(State.Armed);
                break;
            case State.Armed:
                if (Time.unscaledTime - _armedAt >= ArmDelay) RunDeletion();
                break;
        }
    }

    async void RunDeletion()
    {
        SetState(State.Working);
        DontDestroyOnLoad(gameObject);   // a success reloads the scene

        bool ok = false;
        try { ok = await DeleteAction(); }
        catch (System.Exception e) { Debug.LogException(e); }

        if (this == null) return;        // play mode ended meanwhile
        SetState(ok ? State.Done : State.Failed);
    }

    void SetState(State state)
    {
        _state = state;
        switch (state)
        {
            case State.Ask:
            case State.Armed:
                _body.text = Loc.T("This permanently deletes your account, progress, gold, gems, costumes and friends list, on this device and on our servers. Purchases are not refunded. This cannot be undone.");
                break;
            case State.Working:
                _body.text = Loc.T("Deleting...");
                break;
            case State.Failed:
                _body.text = Loc.T("The deletion could not be finished. Your progress on this device was kept. Check your connection and try again, or use yilkgames.com/account-deletion.");
                break;
            case State.Done:
                _body.text = Loc.T("Your account and its data were deleted.");
                break;
        }

        bool working = state == State.Working, done = state == State.Done;
        _deleteLabel.text = Loc.T(state == State.Armed ? "TAP AGAIN TO DELETE" : "DELETE");
        _cancelLabel.text = Loc.T(done ? "OK" : "CANCEL");
        _deleteBtn.SetActive(!working && !done);
        _cancelBtn.SetActive(!working);
        _closeBtn.SetActive(!working);
        ((RectTransform)_cancelBtn.transform).anchoredPosition = new Vector2(done ? 0f : -190f, ButtonY);
    }

    // ── Building ─────────────────────────────────────────────────────────

    const float ButtonY = -165f;

    void BuildUI()
    {
        var canvasGO = new GameObject("AccountDeletionCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        var panel = new GameObject("AccountDeletionPanel");
        panel.transform.SetParent(canvasGO.transform, false);
        var backdrop = panel.AddComponent<Image>();
        backdrop.color = UiTheme.Backdrop;
        Stretch(backdrop.rectTransform);

        var card = new GameObject("Card");
        card.transform.SetParent(panel.transform, false);
        var cardImg = card.AddComponent<Image>();
        cardImg.color = UiTheme.Card;
        UiKit.Round(cardImg, UiTheme.CornerCard);
        UiKit.Shadow(card, 8f, 0.55f);
        UiKit.Stroke(card, UiTheme.Stroke);
        UiKit.Pop(card);
        UiKit.FitCard(card);
        var cardRt = cardImg.rectTransform;
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(860, 500);
        cardRt.anchoredPosition = Vector2.zero;

        var title = Text(card, "Title", Loc.T("DELETE ACCOUNT"), UiTheme.FontPanelTitle,
            new Vector2(0, 190), new Vector2(600, 48));
        title.color            = UiTheme.Gold;
        title.fontStyle        = FontStyles.Bold;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        FitText(title, UiTheme.FontButton, UiTheme.FontPanelTitle);

        _body = Text(card, "Body", "", UiTheme.FontBody, new Vector2(0, 30), new Vector2(740, 240));
        FitText(_body, UiTheme.FontBodySmall, UiTheme.FontBody);

        (_cancelBtn, _cancelLabel) = MakeButton(card, "btn_account_delete_cancel", UiTheme.Green,
            UiTheme.GreenEdge, -190f, TryClose);
        (_deleteBtn, _deleteLabel) = MakeButton(card, "btn_account_delete_confirm", UiTheme.Danger,
            UiTheme.DangerEdge, 190f, OnDeleteClicked);

        // Last child, so nothing is drawn over the kit's X.
        int before = card.transform.childCount;
        UiKit.CloseButton(card, TryClose);
        _closeBtn = card.transform.GetChild(before).gameObject;

        panel.AddComponent<EscapeListener>().OnEscape = TryClose;
    }

    static (GameObject, TextMeshProUGUI) MakeButton(GameObject parent, string name, Color color,
        Color edge, float x, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        UiKit.Round(img, UiTheme.CornerPlate);
        UiKit.BottomEdge(go, edge);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(340, UiTheme.MinTouchSize + 8f);
        rt.anchoredPosition = new Vector2(x, ButtonY);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(color);
        btn.onClick.AddListener(onClick);
        UiKit.Press(go);
        UiKit.Hover(go);

        var lbl = Text(go, "Lbl", "", UiTheme.FontButtonBig, Vector2.zero, Vector2.zero);
        lbl.fontStyle        = FontStyles.Bold;
        lbl.textWrappingMode = TextWrappingModes.NoWrap;
        FitText(lbl, UiTheme.FontBodySmall, UiTheme.FontButtonBig);
        Stretch(lbl.rectTransform);
        lbl.rectTransform.offsetMin = new Vector2(12f, 0f);
        lbl.rectTransform.offsetMax = new Vector2(-12f, 0f);
        return (go, lbl);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void FitText(TextMeshProUGUI txt, float min, float max)
    {
        txt.enableAutoSizing = true;
        txt.fontSizeMin      = min;
        txt.fontSizeMax      = UiTheme.Readable(max);
    }

    static TextMeshProUGUI Text(GameObject parent, string name, string content, float size,
        Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.text             = content;
        txt.fontSize         = size;
        txt.color            = UiTheme.TextPrimary;
        txt.alignment        = TextAlignmentOptions.Center;
        txt.raycastTarget    = false;
        txt.textWrappingMode = TextWrappingModes.Normal;
        txt.overflowMode     = TextOverflowModes.Ellipsis;
        var rt = txt.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = sizeDelta;
        rt.anchoredPosition = pos;
        UiKit.Readable(txt);
        return txt;
    }
}
