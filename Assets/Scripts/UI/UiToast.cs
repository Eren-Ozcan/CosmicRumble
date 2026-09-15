// Assets/Scripts/UI/UiToast.cs
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Kısa ömürlü tek satırlık bildirim ("800 altın gerekli", "Lv6'da açılır"). Reddedilen bir
/// dokunuşun sessiz kalmaması için: buton pasifse ya da bir kilit varsa oyuncu NEDEN olmadığını
/// görmeli, yoksa build bozuk sanılıyor.
///
/// Sahneye kurulum gerekmez — ilk <see cref="Show"/> çağrısında kendi kalıcı canvas'ını yaratır.
/// Renk/tipografi UiTheme'den gelir (bkz. docs/UI_DESIGN_KIT.md).
/// </summary>
public class UiToast : MonoBehaviour
{
    const float Lifetime  = 2.2f;
    const float FadeTime  = 0.25f;
    const float Width     = 520f;
    const float Height    = 64f;
    const float Gap       = 10f;
    const float BottomPad = 120f;   // dokunmatik tepsi ve alt butonların üstünde kalsın
    const int   MaxOnScreen = 3;

    static UiToast s_instance;

    RectTransform _root;
    readonly List<RectTransform> _live = new List<RectTransform>();

    /// <summary>Tek satırlık bildirim gösterir. Aynı anda en fazla üç tanesi üst üste dizilir.</summary>
    public static void Show(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        Ensure();
        s_instance.Spawn(message);
    }

    static void Ensure()
    {
        if (s_instance != null) return;
        var go = new GameObject("UiToast");
        DontDestroyOnLoad(go);
        s_instance = go.AddComponent<UiToast>();
        s_instance.BuildRoot();
    }

    void BuildRoot()
    {
        var canvasGO = new GameObject("ToastCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;              // her panelin, modalın ve HUD'ın üstünde
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;
        // GraphicRaycaster YOK: bildirim hiçbir dokunuşu yutmamalı.

        _root = canvasGO.GetComponent<RectTransform>();
    }

    void Spawn(string message)
    {
        while (_live.Count >= MaxOnScreen)
        {
            var oldest = _live[0];
            _live.RemoveAt(0);
            if (oldest != null) Destroy(oldest.gameObject);
        }

        var go = new GameObject("Toast");
        go.transform.SetParent(_root, false);
        var img = go.AddComponent<Image>();
        img.color = UiTheme.Card;
        img.raycastTarget = false;
        UiKit.Round(img, UiTheme.CornerCard);

        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot     = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(Width, Height);

        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.text      = message;
        txt.fontSize  = UiTheme.FontButton;
        txt.color     = UiTheme.TextPrimary;
        txt.alignment = TextAlignmentOptions.Center;
        txt.raycastTarget = false;
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.overflowMode     = TextOverflowModes.Ellipsis;
        UiKit.BrawlText(txt);
        var txtRt = txt.rectTransform;
        txtRt.anchorMin = new Vector2(0f, 0f);
        txtRt.anchorMax = new Vector2(1f, 1f);
        txtRt.offsetMin = new Vector2(20f, 0f);
        txtRt.offsetMax = new Vector2(-20f, 0f);

        var group = go.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable   = false;

        _live.Add(rt);
        Layout();
        StartCoroutine(Run(rt, group));
    }

    /// <summary>Yaşayan bildirimleri alttan yukarı doğru dizer (en yenisi en altta).</summary>
    void Layout()
    {
        for (int i = 0; i < _live.Count; i++)
        {
            if (_live[i] == null) continue;
            int fromBottom = _live.Count - 1 - i;
            _live[i].anchoredPosition = new Vector2(0f, BottomPad + fromBottom * (Height + Gap));
        }
    }

    IEnumerator Run(RectTransform rt, CanvasGroup group)
    {
        float t = 0f;
        while (t < FadeTime && group != null)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(t / FadeTime);
            yield return null;
        }

        // Oyun duraklatılmış olabilir (maç içi menü) — bildirim yine de geçmeli.
        yield return new WaitForSecondsRealtime(Lifetime);

        t = 0f;
        while (t < FadeTime && group != null)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.Clamp01(t / FadeTime);
            yield return null;
        }

        _live.Remove(rt);
        if (rt != null) Destroy(rt.gameObject);
        Layout();
    }
}
