using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using CosmicRumble.Economy;
using CosmicRumble.Localization;

/// <summary>
/// Canlı maç dumanı testi: menüden bot maçı başlatır, bir turu gerçekten oynar ve maç
/// HUD'ının tasarım kitinden gelen üç parçasını (tur bandı, "POWER % · °" nişan okuması,
/// duraklat butonu) çalışırken doğrular. Buton denetimi (<see cref="UiInteractionAuditor"/>)
/// yalnızca erişilebilirliğe bakar; bu koşu davranışa bakar.
///
/// Editör sürücüsü: Tools > UI > Run Match Smoke Test (Play Mode). Oyunun normal akışında
/// bu bileşen hiç oluşturulmaz.
/// </summary>
public class MatchSmokeTestRunner : MonoBehaviour
{
    public const string ReportFileName = "match-smoke-report.txt";
    public const string CountPrefix    = "FAILURES:";

    static readonly List<string> s_lines = new List<string>();
    static int  s_failures;
    /// <summary>Editor surucusu domain reload sirasinda ikinci bir surucu kurabiliyor;
    /// iki koroutine ayni statik rapora yazinca satirlar birbirine giriyor.</summary>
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
        sb.AppendLine("CosmicRumble - canli mac dumani testi");
        foreach (var l in s_lines) sb.AppendLine(l);
        sb.AppendLine();
        sb.AppendLine(CountPrefix + " " + s_failures);

        string report = sb.ToString();
        try { File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), ReportFileName), report); }
        catch (IOException e) { Debug.LogError("[match smoke] rapor yazilamadi: " + e.Message); }
        Debug.Log(report);

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    IEnumerator Run()
    {
        Step("Menu -> bot maci");
        yield return new WaitForSecondsRealtime(1.5f);
        yield return UiInteractionAuditor.PassLoginGate();

        if (LobbyPanelUI.Instance == null) { Fail("LobbyPanelUI kurulmadi - menuye girilemedi"); yield break; }
        LobbyPanelUI.Instance.Show();
        yield return new WaitForSecondsRealtime(0.5f);

        var plus = FindButton("btn_botPlus");
        if (plus == null) { Fail("btn_botPlus bulunamadi"); yield break; }
        plus.onClick.Invoke();                       // 1 bot
        yield return new WaitForSecondsRealtime(0.2f);
        Pass("bot sayisi 1'e cikarildi (btn_botPlus tiklandi)");

        var start = FindButton("btn_start");
        if (start == null) { Fail("btn_start bulunamadi"); yield break; }
        start.onClick.Invoke();
        Pass("btn_start tiklandi - mac sahnesi yukleniyor");

        // -- Mac kurulumu ---------------------------------------------------
        Step("Mac kurulumu");
        GravityBody shooter = null;
        float deadline = Time.realtimeSinceStartup + 30f;
        while (Time.realtimeSinceStartup < deadline)
        {
            var tm = TurnManager.Instance;
            if (tm != null && tm.CurrentCharacter != null) { shooter = tm.CurrentCharacter; break; }
            yield return new WaitForSecondsRealtime(0.25f);
        }
        if (shooter == null) { Fail("30 sn icinde TurnManager sirayi baslatmadi"); yield break; }
        Pass("mac basladi, siradaki karakter: " + shooter.gameObject.name);
        Check(TurnManager.Instance.characters != null && TurnManager.Instance.characters.Count >= 2,
              "sira listesinde en az 2 karakter var (oyuncu + bot): " +
              (TurnManager.Instance.characters == null ? 0 : TurnManager.Instance.characters.Count));

        CheckCostumes(TurnManager.Instance.characters);

        if (MatchHudUI.Instance == null) { Fail("MatchHudUI sahneye kurulmadi"); yield break; }
        yield return new WaitForSecondsRealtime(1f);

        // -- 1. Tur bandi ---------------------------------------------------
        Step("HUD: tur bandi");
        var turnLabel = FindText("Label");
        var turnName  = FindText("Name");
        if (turnLabel == null || turnName == null) { Fail("TurnBanner metinleri bulunamadi"); yield break; }
        Check(!string.IsNullOrEmpty(turnLabel.text) && turnLabel.text != "WAITING",
              "tur etiketi doldu: \"" + turnLabel.text + "\"");
        Check(!string.IsNullOrEmpty(turnName.text),
              "tur adi doldu: \"" + turnName.text + "\"");
        // Cevrimdisi hot-seat'te bot slotlari da ayni klavyeyle oynanir ama band "YOUR TURN"
        // yerine "TURN" demeli - yoksa sira bottayken ekran "YOUR TURN / Bot_1" gosterir.
        var owner = TurnManager.Instance.CurrentCharacter;
        if (owner != null)
        {
            string expected = Loc.T(owner.isBot ? "TURN" : "YOUR TURN");
            Check(turnLabel.text == expected,
                  "band etiketi tur sahibiyle uyumlu (bot=" + owner.isBot + ", beklenen \"" +
                  expected + "\", gelen \"" + turnLabel.text + "\")");
        }
        int turnIndexBefore = TurnManager.Instance.CurrentTurnIndex;

        // -- 2. Duraklat butonu ---------------------------------------------
        Step("HUD: duraklat butonu (gercek tik)");
        var pause = FindButton("btn_pause");
        var menu  = FindFirstObjectByType<InGameMenu>(FindObjectsInactive.Include);
        if (pause == null)     Fail("btn_pause bulunamadi");
        else if (menu == null) Fail("InGameMenu sahnede yok");
        else
        {
            pause.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.6f);
            Check(menu.IsOpen, "duraklat tiklaninca oyun ici menu acildi");
            if (menu.IsOpen)
            {
                pause.onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.6f);
                Check(!menu.IsOpen, "ikinci tikta menu kapandi");
            }
        }

        // -- 3. Karakter etiketleri (isim ustte, can bari altta) --------------
        // Artboard 16: isim ayri bir satir, can bari onun altinda. Ikisi de dunya uzayi
        // canvas'i. Kamera gezegen yuzeyine gore dondugu icin etiketler DUNYA eksenine
        // degil KAMERAYA gore dik durmali; dunyaya sabitlenince oyuncu yurudukce ekranda
        // yatiyorlardi. Ust/alt sirasi da bu yuzden kameranin yukari ekseninde olculur.
        Step("Karakter etiketleri: isim / can bari");
        var nameCanvas = shooter.transform.Find("NameTagCanvas");
        var barCanvas  = shooter.transform.Find("HealthBarCanvas") as RectTransform;
        var viewCam    = Camera.main;
        if (nameCanvas == null || barCanvas == null)
        {
            Fail("NameTagCanvas veya HealthBarCanvas karakterde yok");
        }
        else if (viewCam == null)
        {
            Fail("Camera.main yok - etiket hizasi olculemiyor");
        }
        else
        {
            Check(Quaternion.Angle(nameCanvas.rotation, viewCam.transform.rotation) < 0.5f,
                  "isim etiketi ekranda dik duruyor (kamera hizasinda)");
            Check(Quaternion.Angle(barCanvas.rotation, viewCam.transform.rotation) < 0.5f,
                  "can bari ekranda dik duruyor (kamera hizasinda)");
            var camAligned = viewCam.transform.rotation;

            var nameLabel = nameCanvas.GetComponentInChildren<TextMeshPro>();
            if (nameLabel == null)
            {
                Fail("isim etiketinde TextMeshPro yok");
            }
            else
            {
                // Yazinin gercek cizim kutusu olculur, kutusu degil: punto rect'ten
                // tasarsa tasan glifler burada yakalanir.
                Vector3 up = viewCam.transform.up;
                float nameBottom = AxisExtent(TextWorldCorners(nameLabel), up, false);
                float barTop     = AxisExtent(RectWorldCorners(barCanvas),  up, true);
                Check(nameBottom > barTop,
                      "isim yazisi can barinin ustunde kaliyor (isim alti " +
                      nameBottom.ToString("F2") + " > bar ustu " + barTop.ToString("F2") + ")");
            }

            // Mac basinda kamera acisi 0'a yakin olabilir; oyle bir karede "dunyaya
            // sabit" ile "kameraya hizali" ayirt edilemez. Kamerayi bir kareligine
            // egip etiketlerin onu takip ettigini dogruluyoruz (CameraController
            // sonraki karelerde kendi acisina geri lerp'ler).
            viewCam.transform.rotation = Quaternion.Euler(0f, 0f, 40f);
            yield return null;
            yield return null;
            var camRot = viewCam.transform.rotation;
            Check(Quaternion.Angle(camRot, Quaternion.identity) > 5f,
                  "kamera egik durumda olculdu (" +
                  Quaternion.Angle(camRot, Quaternion.identity).ToString("F1") + " derece)");
            Check(Quaternion.Angle(nameCanvas.rotation, camRot) < 0.5f,
                  "isim etiketi kamera egilince onunla birlikte dondu");
            Check(Quaternion.Angle(barCanvas.rotation, camRot) < 0.5f,
                  "can bari kamera egilince onunla birlikte dondu");
            viewCam.transform.rotation = camAligned;   // olcum sonrasi eski aciyi geri ver
            yield return null;
        }


        // -- 2b. OGRETMEN: mentor bagi + kredi olayi --------------------------
        // Basarim MENTORUN cihazinda acilir ama kosul OGRENCININ cihazinda gerceklesir; iki
        // cihazli akisin kendisi ancak iki gercek surecle dogrulanabilir, burada test edilen
        // her iki YARI: (a) mentor bagi dogru kosullarda kuruluyor mu, (b) kredi olayi gelince
        // basarim aciliyor mu.
        Step("OGRETMEN: mentor bagi ve kredi olayi");
        {
            string savedMentor = PlayerPrefs.GetString("cr_mentor_id", "");
            int    savedSent   = PlayerPrefs.GetInt("cr_mentor_credit_sent", 0);
            int    savedSeen   = PlayerPrefs.GetInt("cr_tutorial_seen", 0);

            // (a) Egitimi gormus biri "yeni oyuncu" degildir — bag KURULMAMALI.
            PlayerPrefs.DeleteKey("cr_mentor_id");
            PlayerPrefs.SetInt("cr_tutorial_seen", 1);
            CosmicRumble.Social.MentorLink.RecordMentor("mentor_A");
            Check(string.IsNullOrEmpty(CosmicRumble.Social.MentorLink.MentorId),
                  "egitimi gormus oyuncuya mentor atanmiyor");

            // (b) Yeni oyuncuya bag kurulur ve ILK davet eden mentor kalir.
            PlayerPrefs.SetInt("cr_tutorial_seen", 0);
            CosmicRumble.Social.MentorLink.RecordMentor("mentor_A");
            CosmicRumble.Social.MentorLink.RecordMentor("mentor_B");
            Check(CosmicRumble.Social.MentorLink.MentorId == "mentor_A",
                  "ilk davet eden mentor kaliyor (gelen: " +
                  (CosmicRumble.Social.MentorLink.MentorId ?? "yok") + ")");

            // (c) Kredi olayi mentorun cihazinda basarimi aciyor mu.
            var am = CosmicRumble.Achievements.AchievementManager.Instance;
            if (am == null) Fail("AchievementManager yok - OGRETMEN kontrol edilemiyor");
            else
            {
                CosmicRumble.Achievements.AchievementEvents.FireMenteeTutorialCompleted();
                yield return null;
                Check(am.IsUnlocked("OGRETMEN"), "kredi olayi gelince OGRETMEN acildi");
            }

            PlayerPrefs.SetString("cr_mentor_id", savedMentor);
            PlayerPrefs.SetInt("cr_mentor_credit_sent", savedSent);
            PlayerPrefs.SetInt("cr_tutorial_seen", savedSeen);
            PlayerPrefs.Save();
        }

        // -- 3. Bot turu (BotBrain gercekten oynuyor mu) ----------------------
        // Botlar uzun sure tamamen pasifti; simdi BotBrain hedef secip yorunge cozup ates
        // ediyor. Testin ayirt ettigi sey su: bot turu SURE DOLARAK degil, botun kendi
        // aksiyonuyla bitmeli — pasif bir bot turu her seferinde turnDuration kadar surer.
        Step("Bot turu: BotBrain hedefe ates ediyor");
        var tmForBot = TurnManager.Instance;
        tmForBot.RequestEndTurn();

        GravityBody botShooter = null;
        for (float t = 0f; t < 20f; t += 0.25f)
        {
            var cur = tmForBot.CurrentCharacter;
            if (cur != null && cur.isBot) { botShooter = cur; break; }
            yield return new WaitForSecondsRealtime(0.25f);
        }

        if (botShooter == null)
        {
            Fail("20 sn icinde sira bota gecmedi");
        }
        else
        {
            Check(botShooter.GetComponent<BotBrain>() != null,
                  "bot karakterde BotBrain var: " + botShooter.gameObject.name);

            int   botTurnIndex = tmForBot.CurrentTurnIndex;
            float started      = Time.realtimeSinceStartup;
            float limit        = tmForBot.turnDuration + 8f;
            bool  moved        = false;

            while (Time.realtimeSinceStartup - started < limit)
            {
                if (tmForBot.CurrentTurnIndex != botTurnIndex) { moved = true; break; }
                yield return new WaitForSecondsRealtime(0.25f);
            }

            float elapsed = Time.realtimeSinceStartup - started;
            Check(moved, "bot turu ilerledi (" + elapsed.ToString("F1") + " sn)");
            Check(moved && elapsed < tmForBot.turnDuration,
                  "bot turu sure dolmadan bitti — yani bot aksiyon aldi (" +
                  elapsed.ToString("F1") + " sn < " + tmForBot.turnDuration.ToString("F0") + " sn)");
        }

        // -- 3. Nisan okumasi + gercek atis ---------------------------------
        Step("HUD: POWER % - derece okumasi ve atis");
        var abilities = shooter.GetComponent<CharacterAbilities>();
        if (abilities == null) { Fail("aktif karakterde CharacterAbilities yok"); yield break; }

        // Bot turu adimi sirayi yalnizca BIR karakter ilerletir; iki bot varken sira hala
        // botlardadir. Sirasi olmayan karakter nisan alamaz (TurnManager onayi), o yuzden
        // once atici tekrar sira sahibi olana kadar beklenir — eskiden burada botun turunda
        // suruklenip "nisan okumasi cikmadi" diye hatali bulgu uretiliyordu.
        bool ourTurn = false;
        float turnWait = Time.realtimeSinceStartup + 90f;
        while (Time.realtimeSinceStartup < turnWait)
        {
            if (TurnManager.Instance.CurrentCharacter == shooter) { ourTurn = true; break; }
            yield return new WaitForSecondsRealtime(0.25f);
        }
        Check(ourTurn, "sira tekrar aticiya geldi: " + shooter.gameObject.name);
        if (!ourTurn) yield break;

        abilities.SelectSkill(0);                 // Pistol
        yield return null;
        abilities.ConfirmSkill(0);
        yield return null;
        Pass("Pistol secildi ve onaylandi");

        // Surukleme ile nisan alma yalniz GERCEK bir pointer'la denenebilir: batchmode'da
        // odaklanmis bir Game view olmadigi icin Input System kuyruga atilan fare olaylarini
        // cihaza hic islemiyor (pozisyon (0,0)'da, press hic basilmiyor kaliyor) — sanal cihaz
        // eklemek de bunu degistirmiyor. Bu yuzden headless kosuda adim ATLANIR (hata degil);
        // Tools > UI > Run Match Smoke Test ile editorden kosuldugunda gercekten denenir.
        if (Application.isBatchMode)
            s_lines.Add("  --   nisan suruklemesi atlandi: batchmode'da pointer olaylari islenmiyor " +
                        "(editorden kosuldugunda denenir)");

        bool canDrag = !Application.isBatchMode && Mouse.current != null;
        if (!canDrag && !Application.isBatchMode) Fail("Mouse cihazi yok - pointer suruklemesi taklit edilemiyor");
        if (canDrag)
        {
            var cam = Camera.main;
            Vector3 origin = shooter.transform.position;
            // Slingshot: pull = dragStart - pointer, yani atis yonu suruklemenin tersi.
            // Gezegenden disari (karakterin "yukari"si) dogru guclu bir cekis.
            Vector2 downPos = cam.WorldToScreenPoint(origin + shooter.transform.up * 2.5f);
            Vector2 dragPos = cam.WorldToScreenPoint(origin + shooter.transform.up * 0.5f);

            yield return Pointer(downPos, true);                               // basis

            // Surukleme birakilana kadar surer: okumanin gorunmesi bir kare gecikebildigi icin
            // tek bir bakis yerine kisa bir pencere boyunca beklenir (yoksa test titrer).
            GameObject aimGO = null;
            float aimDeadline = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < aimDeadline)
            {
                yield return Pointer(dragPos, true);
                aimGO = FindGameObject("AimReadout");
                if (aimGO != null && aimGO.activeInHierarchy) break;
            }

            var aimText = FindText("Text");
            Check(aimGO != null && aimGO.activeInHierarchy,
                  "nisan okumasi suruklerken gorunur oldu " + ActiveChain(aimGO));
            if (aimText != null)
                Check(Regex.IsMatch(aimText.text, @"\d+%.*-?\d+"),
                      "okuma bicimi dogru: \"" + aimText.text + "\"");
            else
                Fail("AimReadout metni bulunamadi");

            yield return Pointer(dragPos, false);      // birakis = ates

            // Mermi cok kisa yasayabilir (carpma/menzil) — tek bir gecikmeli bakis kacirir.
            bool sawProjectile = false;
            float watchUntil = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < watchUntil && !sawProjectile)
            {
                sawProjectile = FindFirstObjectByType<ProjectileBase>() != null
                             || TurnManager.Instance.ProjectileInFlight;
                yield return null;
            }
            Check(aimGO == null || !aimGO.activeInHierarchy, "ates sonrasi nisan okumasi gizlendi");
            Check(sawProjectile, "mermi sahneye cikti (yetenek kullanildi=" +
                  abilities.HasUsedSkillThisTurn + ")");

        }   // canDrag

        // -- 4. Tur devri ---------------------------------------------------
        Step("Tur devri");
        deadline = Time.realtimeSinceStartup + 40f;
        bool turned = false;
        while (Time.realtimeSinceStartup < deadline)
        {
            if (TurnManager.Instance.CurrentTurnIndex != turnIndexBefore) { turned = true; break; }
            yield return new WaitForSecondsRealtime(0.25f);
        }
        Check(turned, "atistan sonra sira bir sonraki karaktere gecti");
        if (turned)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            Check(!string.IsNullOrEmpty(turnName.text),
                  "yeni tur icin band guncellendi: \"" + turnLabel.text + " / " + turnName.text + "\"");
        }

        yield return MatchEnd();
    }

    /// <summary>
    /// Mac sonu: son rakip olunce game-over ekrani cikiyor mu, kazananin adini yaziyor mu ve
    /// XP/Gold odulu gercekten hesaba geciyor mu. Cihazda bunu gormek icin biri olene kadar
    /// oynamak gerekiyordu; burada kalan rakipler dogrudan oldurulerek ayni kod yolu kosulur
    /// (TurnManager.CheckGameOver -> TriggerGameOver -> FinishMatchLocally).
    /// </summary>
    IEnumerator MatchEnd()
    {
        Step("Mac sonu: game-over ekrani ve odul");

        var tm = TurnManager.Instance;
        var ui = UIManager.Instance;
        if (tm == null || ui == null) { Fail("TurnManager ya da UIManager yok - mac sonu denenemedi"); yield break; }
        if (ui.gameOverPanel == null) { Fail("UIManager.gameOverPanel atanmamis - mac sonu ekrani hic acilamaz"); yield break; }

        Check(!ui.gameOverPanel.activeInHierarchy, "mac surerken game-over ekrani kapali (on kosul)");

        long xpBefore   = CurrencyManager.Instance != null ? CurrencyManager.Instance.Get(CurrencyType.XP)   : 0;
        long goldBefore = CurrencyManager.Instance != null ? CurrencyManager.Instance.Get(CurrencyType.Gold) : 0;

        // Insan oyuncuyu ayakta birak, kalan herkesi oldur: kazanan belirli olsun.
        var survivor = tm.characters.Find(gb => gb != null && !gb.isBot);
        if (survivor == null) { Fail("insan karakter bulunamadi"); yield break; }

        int killed = 0;
        foreach (var gb in new List<GravityBody>(tm.characters))
        {
            if (gb == null || gb == survivor) continue;
            var hp = gb.GetComponent<CharacterHealth>();
            if (hp == null) continue;
            hp.TakeDamage(99999f);
            killed++;
        }
        Check(killed > 0, "kalan rakipler olduruldu (" + killed + ")");

        bool over = false;
        float deadline = Time.realtimeSinceStartup + 15f;
        while (Time.realtimeSinceStartup < deadline)
        {
            if (ui.gameOverPanel.activeInHierarchy) { over = true; break; }
            yield return new WaitForSecondsRealtime(0.25f);
        }
        Check(over, "son rakip olunce game-over ekrani acildi");
        if (!over) yield break;

        yield return new WaitForSecondsRealtime(0.5f);

        if (ui.winnerText == null) Fail("winnerText atanmamis - kazanan adi hic yazilamaz");
        else Check(ui.winnerText.text.Contains(survivor.gameObject.name),
                   "kazanan adi ekranda: \"" + ui.winnerText.text + "\"");

        if (ui.xpEarnedText != null)
            Check(Regex.IsMatch(ui.xpEarnedText.text, @"\d"), "XP satiri dolu: \"" + ui.xpEarnedText.text + "\"");
        if (ui.goldEarnedText != null)
            Check(Regex.IsMatch(ui.goldEarnedText.text, @"\d"), "Gold satiri dolu: \"" + ui.goldEarnedText.text + "\"");

        if (CurrencyManager.Instance != null)
        {
            long xpAfter   = CurrencyManager.Instance.Get(CurrencyType.XP);
            long goldAfter = CurrencyManager.Instance.Get(CurrencyType.Gold);
            Check(xpAfter   > xpBefore,   "XP hesaba gecti ("   + xpBefore   + " -> " + xpAfter   + ")");
            Check(goldAfter > goldBefore, "Gold hesaba gecti (" + goldBefore + " -> " + goldAfter + ")");
        }

        // OK -> maç sonu menüsü: oyuncunun menuye donebildigi tek yol bu.
        var okBtn = FindButton("btn_ok") ?? FindButton("OKButton");
        if (okBtn != null)
        {
            okBtn.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.6f);
            Check(!ui.gameOverPanel.activeInHierarchy, "OK sonucu kapatti");
            if (ui.endGameMenuPanel != null)
                Check(ui.endGameMenuPanel.activeInHierarchy, "mac sonu menusu acildi");
        }
        else if (ui.endGameMenuPanel != null)
        {
            // Buton adi bulunamadiysa da akis dogrulanabilir: UIManager'in kendi giris noktasi.
            ui.OnOKButtonClicked();
            yield return new WaitForSecondsRealtime(0.6f);
            Check(ui.endGameMenuPanel.activeInHierarchy, "mac sonu menusu acildi (OnOKButtonClicked)");
        }
    }

    /// <summary>
    /// The human draws the local equipped costume's in-match sprite, or the default body while
    /// that costume has no in-match art; bots never get a costume. (CharacterCostumeView,
    /// GameInitializer offline path.)
    /// </summary>
    static void CheckCostumes(List<GravityBody> characters)
    {
        Step("Costume on the character");
        if (characters == null) { Fail("no character list"); return; }

        GravityBody human = null;
        foreach (var gb in characters)
            if (gb != null && !gb.isBot) { human = gb; break; }
        if (human == null) { Fail("no human character in the turn list"); return; }

        var view     = human.GetComponent<CharacterCostumeView>();
        var renderer = human.GetComponent<SpriteRenderer>();
        Check(view != null, "the human character has a CharacterCostumeView");
        Check(renderer != null && renderer.sprite != null, "the human character draws a body sprite");
        if (view == null || renderer == null) return;

        string equipped = CharacterCostumeView.LocalEquippedCostumeId();
        var    expected = CharacterCostumeView.ResolveMatchSprite(equipped);
        if (expected != null)
            Check(renderer.sprite == expected && view.AppliedCostumeId == equipped,
                  "the body shows the equipped costume \"" + equipped + "\"");
        else
            Check(string.IsNullOrEmpty(view.AppliedCostumeId),
                  "the equipped costume \"" + equipped + "\" has no in-match art, so the default body is drawn");

        foreach (var gb in characters)
        {
            if (gb == null || !gb.isBot) continue;
            var botView = gb.GetComponent<CharacterCostumeView>();
            Check(botView == null || string.IsNullOrEmpty(botView.AppliedCostumeId),
                  "bot " + gb.gameObject.name + " keeps the default body");
        }

        CheckCostumeSwap(view, renderer, equipped);
    }

    /// <summary>
    /// No costume has in-match art yet, so the check above always takes the default-body branch.
    /// This one runs the swap itself: it lends a character costume a temporary in-memory sprite
    /// (never saved: the field is restored in finally and the asset is not marked dirty), applies
    /// it, then applies an empty id and expects the default body back. The colour must not change
    /// on the way (ShieldSkill owns SpriteRenderer.color).
    /// </summary>
    static void CheckCostumeSwap(CharacterCostumeView view, SpriteRenderer renderer, string equipped)
    {
        var db = CharacterCostumeView.Database();
        if (db == null) { Fail("CostumeDatabase not found in Resources"); return; }

        CostumeDefinition def = string.IsNullOrEmpty(equipped) ? null : db.GetById(equipped);
        if (def == null || def.costumeType != CostumeType.Character)
        {
            def = null;
            foreach (var c in db.allCostumes)
                if (c != null && c.costumeType == CostumeType.Character && !string.IsNullOrEmpty(c.costumeId))
                { def = c; break; }
        }
        if (def == null) { Fail("no character costume in the database to test the swap with"); return; }

        var    originalArt = def.matchSprite;
        var    texture     = new Texture2D(4, 4);
        var    tempSprite  = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        tempSprite.name    = "SmokeTestCostumeSprite";
        Color  colourBefore = renderer.color;
        try
        {
            def.matchSprite = null;
            view.ApplyCostume(string.Empty);
            var defaultSprite = renderer.sprite;
            Check(defaultSprite != null && string.IsNullOrEmpty(view.AppliedCostumeId),
                  "an empty costume id draws the default body (" + (defaultSprite != null ? defaultSprite.name : "null") + ")");

            def.matchSprite = tempSprite;
            view.ApplyCostume(def.costumeId);
            Check(renderer.sprite == tempSprite && view.AppliedCostumeId == def.costumeId,
                  "a costume with in-match art swaps the body sprite (\"" + def.costumeId + "\")");
            Check(renderer.color == colourBefore, "the costume swap leaves SpriteRenderer.color alone");

            view.ApplyCostume("no_such_costume");
            Check(renderer.sprite == defaultSprite && string.IsNullOrEmpty(view.AppliedCostumeId),
                  "an unknown costume id falls back to the default body");

            view.ApplyCostume(def.costumeId);
            view.ApplyCostume(string.Empty);
            Check(renderer.sprite == defaultSprite && string.IsNullOrEmpty(view.AppliedCostumeId),
                  "applying an empty id after a costume restores the default body");
        }
        finally
        {
            def.matchSprite = originalArt;
            view.ApplyCostume(equipped);   // back to what the match started with
            Object.Destroy(tempSprite);
            Object.Destroy(texture);
        }
    }

    // -- Yardimcilar --------------------------------------------------------

    /// <summary>Tek karelik pointer durumu kuyruga atar ve islenmesi icin bir kare bekler.</summary>
    /// <summary>Dunya uzayi bir RectTransform'un dort dunya kosesi.</summary>
    static Vector3[] RectWorldCorners(RectTransform rt)
    {
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        return corners;
    }

    /// <summary>TMP yazisinin gercek cizim kutusunun dort dunya kosesi.</summary>
    static Vector3[] TextWorldCorners(TextMeshPro label)
    {
        label.ForceMeshUpdate();
        Bounds b = label.textBounds;
        var t = label.transform;
        return new[]
        {
            t.TransformPoint(new Vector3(b.min.x, b.min.y, 0f)),
            t.TransformPoint(new Vector3(b.max.x, b.min.y, 0f)),
            t.TransformPoint(new Vector3(b.min.x, b.max.y, 0f)),
            t.TransformPoint(new Vector3(b.max.x, b.max.y, 0f)),
        };
    }

    /// <summary>Kose kumesinin verilen eksendeki en ust (max) ya da en alt (min) izdusumu.</summary>
    static float AxisExtent(Vector3[] corners, Vector3 axis, bool max)
    {
        float best = Vector3.Dot(corners[0], axis);
        for (int i = 1; i < corners.Length; i++)
        {
            float v = Vector3.Dot(corners[i], axis);
            best = max ? Mathf.Max(best, v) : Mathf.Min(best, v);
        }
        return best;
    }

    static IEnumerator Pointer(Vector2 screenPos, bool pressed)
    {
        var state = new MouseState { position = screenPos };
        InputSystem.QueueStateEvent(Mouse.current, state.WithButton(MouseButton.Left, pressed));
        // Batchmode'da pencere hic odaklanmaz; kuyruk kendiliginden islenmeyebilir, bu yuzden
        // olay burada acikca islenir (yoksa basis hicbir zaman wasPressedThisFrame olmuyor ve
        // nisan suruklemesi sessizce hicbir sey yapmiyordu).
        InputSystem.Update();
        yield return null;
    }

    static Button FindButton(string name)
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (b.gameObject.activeInHierarchy && b.name == name) return b;
        return null;
    }

    static TextMeshProUGUI FindText(string name)
    {
        var hud = MatchHudUI.Instance;
        if (hud == null) return null;
        foreach (var t in hud.GetComponentsInChildren<TextMeshProUGUI>(true))
            if (t.name == name) return t;
        return null;
    }

    /// <summary>Bir nesnenin ve atalarinin aktiflik zinciri - "gorunur degil" bulgularinda
    /// hangi halkanin kapali oldugunu gosterir.</summary>
    static string ActiveChain(GameObject go)
    {
        if (go == null) return "(nesne yok)";
        var sb = new StringBuilder("[");
        for (var t = go.transform; t != null; t = t.parent)
            sb.Append(t.name).Append(t.gameObject.activeSelf ? ":on " : ":OFF ");
        return sb.Append("]").ToString();
    }

    static GameObject FindGameObject(string name)
    {
        var hud = MatchHudUI.Instance;
        if (hud == null) return null;
        foreach (var t in hud.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t.gameObject;
        return null;
    }
}
