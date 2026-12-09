using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CosmicRumble.Localization;

public class TurnTimerUI : MonoBehaviour
{
    public static TurnTimerUI Instance;

    [Header("Radial Bar")]
    public Image radialImage;

    [Header("Sayısal Metin (Opsiyonel)")]
    public TextMeshProUGUI timerText;

    [Header("Renkler")]
    public Color startColor = Color.green;
    public Color dangerColor = Color.red;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        BuildTrackRing();
        BuildSkipButton();
        StyleTimer();
    }

    /// <summary>Kit font and size for the number; the scene object still has the default font.</summary>
    private void StyleTimer()
    {
        startColor  = UiTheme.GreenBright;
        dangerColor = UiTheme.Danger;
        if (radialImage != null) radialImage.rectTransform.sizeDelta = new Vector2(120f, 120f);
        if (timerText == null) return;
        timerText.font = TMP_Settings.defaultFontAsset;
        UiKit.BrawlText(timerText);
        timerText.enableAutoSizing = false;
        timerText.fontSize         = 46f;
        timerText.alignment        = TextAlignmentOptions.Center;
        timerText.rectTransform.sizeDelta = new Vector2(100f, 70f);
    }

    /// <summary>
    /// Sayacin arkasindaki sabit halka. Radyal dolgu tek basina ciziliyordu, sure azalinca
    /// ekranin tepesinde havada duran ince bir dilim gibi gorunuyordu; tasarim 16'da dolgunun
    /// arkasinda hep duran koyu bir halka var.
    /// </summary>
    private void BuildTrackRing()
    {
        if (radialImage == null || radialImage.transform.Find("Track") != null) return;

        var go = new GameObject("Track");
        go.transform.SetParent(radialImage.transform, false);
        go.transform.SetAsFirstSibling();
        var img = go.AddComponent<Image>();
        img.sprite = radialImage.sprite;
        img.type   = Image.Type.Simple;
        img.color  = UiTheme.Slot;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        // A disc smaller than the ring: it is drawn over its parent and would hide it otherwise.
        rt.offsetMin = new Vector2(11f, 11f);
        rt.offsetMax = new Vector2(-11f, -11f);
    }

    // Dokunmatik/fare için tur pas butonu — Tab kısayolunun mobilde karşılığı yoktu ve online
    // client'ın turunu erken bitirecek HİÇBİR yolu yoktu (Tab yalnız server'da işleniyordu).
    // TurnManager.RequestEndTurn üç modda da (offline/host/client) doğru yoldan geçer; sırası
    // olmayanın isteğini server zaten reddeder, buton her zaman görünür kalabilir.
    private void BuildSkipButton()
    {
        if (radialImage == null) return;

        var go = new GameObject("SkipTurnButton");
        go.transform.SetParent(radialImage.transform, false);

        var img = go.AddComponent<Image>();
        img.color = UiTheme.Plate;
        UiKit.Round(img, UiTheme.CornerPlate);
        UiKit.BottomEdge(go, UiTheme.PlateEdge, 5f, UiTheme.CornerPlate);

        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -10f);
        rt.sizeDelta = new Vector2(180f, UiTheme.MinTouchSize);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(UiTheme.Plate);
        btn.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlayClick();
            TurnManager.Instance?.RequestEndTurn();
        });
        UiKit.Press(go);
        UiKit.Hover(go);

        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.text = Loc.T("SKIP");
        txt.fontSize = 30f;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        UiKit.BrawlText(txt);
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
    }

    public void UpdateTimerDisplay(float timeLeft, float maxTime)
    {
        // Doluluk oranı
        float ratio = Mathf.Clamp01(timeLeft / maxTime);
        radialImage.fillAmount = ratio;

        // Renk geçişi
        radialImage.color = (timeLeft <= 5f) ? dangerColor : startColor;

        // Sayısal gösterim varsa
        if (timerText != null)
        {
            timerText.text = Mathf.CeilToInt(timeLeft).ToString();
            timerText.color = (timeLeft <= 5f) ? dangerColor : Color.white;
        }
    }
}
