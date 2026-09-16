using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// İki şeyi gerçek bir parti ve gerçek bir arkadaş listesi olmadan doğrular:
///
///   1. Davet listesi GERÇEK bir bindirme mi — açıkken arkasındaki START/LEAVE butonlarına
///      raycast ulaşmamalı, zemini tam opak ve kart gibi yuvarlatılmış olmalı. Bu düzeltme
///      (fix(party): make the invite list a real overlay) şimdiye kadar yalnız kodda
///      doğrulanmıştı: cihazda görmek için parti + çevrimiçi arkadaş gerekiyordu.
///   2. Donanım Back tuşu yönlendirmesi — üst üste iki panel açıkken tek basış yalnız
///      üsttekini kapatmalı (bkz. <see cref="BackButtonRouter"/>).
///
/// Roster ekranı ağa çıkmadan, panelin kendi alanları yansımayla açılarak kurulur; böylece
/// test hiçbir parti oturumu yaratmaz ve hiçbir davet göndermez.
///
/// Editör sürücüsü: Tools > UI > Run Party Invite Test (Play Mode).
/// </summary>
public class PartyInviteTestRunner : MonoBehaviour
{
    public const string ReportFileName = "party-invite-report.txt";
    public const string CountPrefix    = "FAILURES:";

    static readonly List<string> s_lines = new List<string>();
    static int  s_failures;
    static bool s_running;

    static void Pass(string what)           { s_lines.Add("  ok   " + what); }
    static void Fail(string what)           { s_lines.Add("  FAIL " + what); s_failures++; }
    static void Check(bool ok, string what) { if (ok) Pass(what); else Fail(what); }
    static void Step(string title)          { s_lines.Add(""); s_lines.Add("-- " + title); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { s_running = false; }

    IEnumerator Start()
    {
        if (s_running) { Destroy(gameObject); yield break; }
        s_running = true;

        s_lines.Clear();
        s_failures = 0;

        yield return Run();

        var sb = new StringBuilder();
        sb.AppendLine("CosmicRumble - davet listesi ve Back tusu testi");
        foreach (var l in s_lines) sb.AppendLine(l);
        sb.AppendLine();
        sb.AppendLine(CountPrefix + " " + s_failures);

        string report = sb.ToString();
        try { File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), ReportFileName), report); }
        catch (IOException e) { Debug.LogError("[party invite] rapor yazilamadi: " + e.Message); }
        Debug.Log(report);

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    IEnumerator Run()
    {
        Step("Menu");
        yield return new WaitForSecondsRealtime(1.5f);
        yield return UiInteractionAuditor.PassLoginGate();

        var party = PartyLobbyPanelUI.Instance;
        if (party == null) { Fail("PartyLobbyPanelUI kurulmadi - menuye girilemedi"); yield break; }

        // -- Roster ekranini agsiz kur --------------------------------------
        Step("Roster ekrani (ag yok)");
        party.ShowModeSelect();
        yield return new WaitForSecondsRealtime(0.6f);

        var modeSelect  = Field<GameObject>(party, "_modeSelectRoot");
        var roster      = Field<GameObject>(party, "_rosterRoot");
        var inviteList  = Field<GameObject>(party, "_inviteListRoot");
        var inviteBtnGO = Field<GameObject>(party, "_inviteBtn");
        if (roster == null || inviteList == null || inviteBtnGO == null)
        {
            Fail("panel alanlari bulunamadi (_rosterRoot/_inviteListRoot/_inviteBtn) - test yapisi eskimis");
            yield break;
        }

        modeSelect?.SetActive(false);
        roster.SetActive(true);
        inviteBtnGO.SetActive(true);
        inviteList.SetActive(false);
        yield return new WaitForSecondsRealtime(0.5f);
        Pass("roster ekrani acildi (parti kurulmadi, davet gonderilmedi)");

        var startBtn  = FindIn(roster, "btn_start");
        var leaveBtn  = FindIn(roster, "btn_cancel_roster");
        var inviteBtn = inviteBtnGO.GetComponent<Button>();
        if (startBtn == null || leaveBtn == null || inviteBtn == null)
        {
            Fail("btn_start / btn_cancel_roster / davet butonu bulunamadi");
            yield break;
        }

        Check(UiInteractionAuditor.IsReachable(startBtn.gameObject, out _),
              "liste kapaliyken START tiklanabilir (on kosul)");

        // -- Davet listesi bindirmesi ---------------------------------------
        Step("Davet listesi bindirmesi");
        inviteBtn.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.6f);

        Check(inviteList.activeInHierarchy, "DAVET ET butonu listeyi aciyor");

        var bg = inviteList.GetComponent<Image>();
        if (bg == null) Fail("davet listesinin zemin Image'i yok - arkasi gorunur kalir");
        else
        {
            Check(Mathf.Approximately(bg.color.a, 1f),
                  $"zemin tam opak (alfa {bg.color.a:0.00}) - roster arkadan sizmiyor");
            Check(bg.raycastTarget, "zemin raycast hedefi - alttaki butonlar tiklanamaz");
            Check(bg.sprite != null, "zemin kart gibi yuvarlatilmis (sprite atanmis)");
        }

        Check(!UiInteractionAuditor.IsReachable(startBtn.gameObject, out string startBlocker),
              $"liste acikken START'a raycast ulasmiyor (onunde: {startBlocker})");
        Check(!UiInteractionAuditor.IsReachable(leaveBtn.gameObject, out string leaveBlocker),
              $"liste acikken LEAVE'e raycast ulasmiyor (onunde: {leaveBlocker})");

        // Liste bos da olsa (testte arkadas servisi yok) kullaniciya bir aciklama gosterilmeli.
        var content = Field<RectTransform>(party, "_inviteListContent");
        Check(content != null && content.childCount > 0,
              "liste bos degil - ya arkadas satirlari ya da aciklama metni var");

        inviteBtn.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.5f);
        Check(!inviteList.activeInHierarchy, "ikinci tiklama listeyi kapatiyor");
        Check(UiInteractionAuditor.IsReachable(startBtn.gameObject, out _),
              "liste kapaninca START tekrar tiklanabilir");

        // -- Back tusu yonlendirmesi ----------------------------------------
        Step("Back tusu yonlendirmesi");
        bool consumed = BackButtonRouter.Dispatch();
        yield return new WaitForSecondsRealtime(0.5f);
        Check(consumed, "Back basisi bir isleyici tarafindan tuketiliyor");

        // Ust uste iki panel: magaza parti panelinin uzerine acilir, tek Back yalnizca onu kapatir.
        party.ShowModeSelect();
        yield return new WaitForSecondsRealtime(0.5f);
        ShopPanelUI.Instance?.Show();
        yield return new WaitForSecondsRealtime(0.8f);
        if (!IsShopOpen()) { Fail("magaza paneli acilmadi - katman testi yapilamadi"); yield break; }

        BackButtonRouter.Dispatch();
        yield return new WaitForSecondsRealtime(0.5f);
        Check(!IsShopOpen(), "Back en ustteki paneli (magaza) kapatiyor");
        Check(IsPanelOpen(party), "alttaki parti paneli ayni basista kapanmiyor");

        BackButtonRouter.Dispatch();
        yield return new WaitForSecondsRealtime(0.5f);
        Check(!IsPanelOpen(party), "ikinci Back alttaki parti panelini kapatiyor");
    }

    // -- Yardimcilar --------------------------------------------------------

    static bool IsPanelOpen(PartyLobbyPanelUI party)
    {
        var root = Field<GameObject>(party, "_panelRoot");
        return root != null && root.activeInHierarchy;
    }

    static bool IsShopOpen()
    {
        var root = Field<GameObject>(ShopPanelUI.Instance, "_panelRoot");
        return root != null && root.activeInHierarchy;
    }

    static T Field<T>(object target, string name) where T : class
    {
        if (target == null) return null;
        var f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        return f?.GetValue(target) as T;
    }

    static Button FindIn(GameObject root, string name)
    {
        foreach (var b in root.GetComponentsInChildren<Button>(true))
            if (b.name == name) return b;
        return null;
    }
}
