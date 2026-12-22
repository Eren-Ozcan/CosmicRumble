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
using CosmicRumble.Utilities;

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
        // On a cold start neither the login gate nor the menu exists yet after the first wait, so
        // keep passing the gate until the menu is really there. A menu that never comes still fails
        // in the checks below.
        float menuDeadline = Time.realtimeSinceStartup + 30f;
        while (true)
        {
            yield return UiInteractionAuditor.PassLoginGate();
            bool ready = ShopPanelUI.Instance != null && LobbyPanelUI.Instance != null && ChestManager.Instance != null;
            if (ready || Time.realtimeSinceStartup > menuDeadline) break;
            yield return new WaitForSecondsRealtime(0.5f);
        }

        yield return ChestOddsCheck();
        yield return ChestOddsTextFitCheck();
        yield return PurchaseReceiptCheck();
        yield return AccountDeletionCheck();
        CurrencySaveCheck();
        SavedFilesCheck();
        yield return PurchaseNoticeTextFitCheck();
        Step("Menu -> bot maci (devam)");

        if (LobbyPanelUI.Instance == null) { Fail("LobbyPanelUI kurulmadi - menuye girilemedi"); yield break; }
        LobbyPanelUI.Instance.Show();
        yield return new WaitForSecondsRealtime(0.5f);

        var plus = FindButton("btn_botPlus");
        if (plus == null) { Fail("btn_botPlus bulunamadi"); yield break; }
        plus.onClick.Invoke();                       // 1 -> 2 bots
        yield return new WaitForSecondsRealtime(0.2f);
        Pass("bot count raised to 2 (btn_botPlus clicked)");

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

        Step("Turn arrow");
        yield return null;
        foreach (var body in FindObjectsByType<GravityBody>(FindObjectsSortMode.None))
        {
            var highlight = body.GetComponent<CharacterHighlight>();
            Check(highlight != null && highlight.IsMarked == (TurnManager.Instance.CurrentCharacter == body),
                  body.name + ": the arrow shows only on the character whose turn it is");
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
        for (int i = 1; i < MapCatalog.All.Length; i++) yield return MapCheck(i);
    }

    /// <summary>
    /// The multi-planet maps: the right planets exist, players start on different big planets and
    /// stand on them, and an explosion digs into the planet it hits.
    /// </summary>
    IEnumerator MapCheck(int index)
    {
        var map = MapCatalog.All[index];
        Step("Map: " + map.Id);
        LobbyData.IsTraining = false;
        LobbyData.BotCount   = 1;
        LobbyData.MapName    = map.Id;
        var oldManager = TurnManager.Instance;
        UnityEngine.SceneManagement.SceneManager.LoadScene(SceneNames.Game);

        float deadline = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < deadline &&
               (TurnManager.Instance == null || TurnManager.Instance == oldManager || TurnManager.Instance.CurrentCharacter == null))
            yield return new WaitForSecondsRealtime(0.2f);
        if (TurnManager.Instance == null || TurnManager.Instance.CurrentCharacter == null) { Fail("the match did not start"); yield break; }
        yield return new WaitForSecondsRealtime(1.5f);

        Check(MatchMap.CurrentIndex == index, "the chosen map is active");
        var planets = FindObjectsByType<DestructiblePlanet>(FindObjectsSortMode.None);
        Check(planets.Length == map.Planets.Length, "planet count is " + map.Planets.Length + " (got " + planets.Length + ")");
        for (int i = 0; i < map.Planets.Length; i++)
        {
            var planet = DestructiblePlanet.FindByStableIndex(i);
            var spec   = map.Planets[i];
            if (planet == null) { Fail("planet " + i + " is missing"); continue; }
            Check(Vector2.Distance(planet.transform.position, spec.Position) < 0.01f, "planet " + i + " is in its place");
            float width = planet.GetComponent<PolygonCollider2D>().bounds.size.x;
            Check(Mathf.Abs(width - spec.Radius * 2f) < spec.Radius * 0.1f, "planet " + i + " collider width " + width.ToString("0.0") + " fits radius " + spec.Radius);
        }

        var homes = new HashSet<GravitySource>();
        foreach (var gb in TurnManager.Instance.characters)
        {
            if (gb == null) { Fail("a character died right after the start"); continue; }
            Check(gb.IsGrounded, gb.name + " stands on a planet");
            if (gb.DominantSource != null) homes.Add(gb.DominantSource);
        }
        Check(homes.Count == TurnManager.Instance.characters.Count, "each player starts on another planet");

        // Full lobbies: every slot is on the surface of a big planet and no two slots share a place.
        var sources = SpawnPositioning.GetSortedPlanets();
        foreach (int players in new[] { 4, 6, 8 })
        {
            var slots = SpawnPositioning.CalculateSpawnPositions(players, sources);
            bool onPlanets = slots.Count == players, apart = true;
            for (int a = 0; a < slots.Count; a++)
            {
                bool near = false;
                foreach (var spec in map.Planets)
                {
                    float height = Vector2.Distance(slots[a].position, spec.Position) - spec.Radius;
                    if (spec.GravityRadius >= sources[0].gravityRadius * SpawnPositioning.SpawnPlanetMinShare && height > 0f && height < 1.2f) near = true;
                }
                onPlanets &= near;
                for (int b = a + 1; b < slots.Count; b++)
                    apart &= Vector2.Distance(slots[a].position, slots[b].position) > 2f;
            }
            Check(onPlanets, players + " players: every spawn is on a big planet");
            Check(apart, players + " players: no two spawns share a place");
        }

        var target = DestructiblePlanet.FindByStableIndex(0);
        if (target == null) yield break;
        var body   = target.GetComponent<PolygonCollider2D>();
        Vector2 top = (Vector2)target.transform.position + Vector2.down * map.Planets[0].Radius;
        Vector2 probe = top + Vector2.up * 0.3f;
        bool solidBefore = body.OverlapPoint(probe);
        target.ExplodeWithForce(top, 0.6f, 0f);
        yield return new WaitForSecondsRealtime(0.3f);
        Check(solidBefore && !body.OverlapPoint(probe), "an explosion digs a hole");

        // Every hit used to freeze the game for about 70 ms. The best of three keeps a busy machine
        // from failing this; the normal value is about 4 ms.
        double best = double.MaxValue;
        for (int i = 0; i < 3; i++)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            target.ExplodeWithForce(top + Vector2.right * (i + 1) * 0.4f, 0.6f, 0f);
            best = System.Math.Min(best, clock.Elapsed.TotalMilliseconds);
            yield return null;
        }
        Check(best < 25.0, "an explosion takes " + best.ToString("0.0") + " ms (limit 25)");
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

        yield return TurnChecks(tm);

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

        var achievements = CosmicRumble.Achievements.AchievementManager.Instance;
        Check(achievements != null && achievements.IsUnlocked("FIRST_BLOOD"), "a won match opens First Blood");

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

    /// <summary>Whose turn it is and who gets paid: the bomb, a bot's turn, a death in the own turn.</summary>
    IEnumerator TurnChecks(TurnManager tm)
    {
        Step("Turns: bomb, bot turn, death in the own turn");
        const System.Reflection.BindingFlags Hidden =
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        IEnumerator WaitForTurn(bool bot)
        {
            float until = Time.realtimeSinceStartup + 120f;
            while (Time.realtimeSinceStartup < until)
            {
                var cur = tm.CurrentCharacter;
                if (cur != null && cur.isBot == bot && !tm.ProjectileInFlight) yield break;
                yield return null;
            }
            Fail("no " + (bot ? "bot" : "human") + " turn within 120 s");
        }

        yield return WaitForTurn(false);
        var human = tm.CurrentCharacter;
        if (human == null || human.isBot) yield break;

        // The bomb: ten weapons are promised, and this one was missing on the character.
        var bomb = human.GetComponent<Bomb>();
        Check(bomb != null && bomb.projectilePrefab != null && bomb.firePoint != null, "the character carries the bomb");
        if (bomb != null)
        {
            DestructiblePlanet planet = null;
            foreach (var p in FindObjectsByType<DestructiblePlanet>(FindObjectsSortMode.None))
                if (planet == null || Vector2.Distance(p.transform.position, human.transform.position) <
                                      Vector2.Distance(planet.transform.position, human.transform.position)) planet = p;
            var left   = typeof(DestructiblePlanet).GetField("nonCorePixelsRemaining", Hidden);
            int before = (int)left.GetValue(planet);
            Vector2 side = Vector3.Cross(human.transform.up, Vector3.forward);
            typeof(Bomb).GetMethod("SpawnAndInit", Hidden).Invoke(bomb, new object[] { (Vector2)human.transform.up * 3f + side * 4f });
            var thrown = FindFirstObjectByType<BombBehaviour>();
            Check(thrown != null && thrown.GetComponent<SpriteRenderer>() is SpriteRenderer sr && sr.sprite != null,
                  "the thrown bomb can be seen");
            float until = Time.realtimeSinceStartup + 10f;
            while (tm.ProjectileInFlight && Time.realtimeSinceStartup < until) yield return null;
            Check(!tm.ProjectileInFlight && FindFirstObjectByType<BombBehaviour>() == null, "the bomb went off and the turn goes on");
            Check((int)left.GetValue(planet) < before, "the bomb dug a hole (" + (before - (int)left.GetValue(planet)) + " pixels)");
        }

        // Counters go on from the saved value, and only a person's hits count.
        var am = CosmicRumble.Achievements.AchievementManager.Instance;
        if (am != null && !am.IsUnlocked("DAMAGE_250K"))
        {
            var bot = tm.characters.Find(gb => gb != null && gb.isBot);
            int start = am.GetProgress("DAMAGE_250K");
            TurnManager.NoteAttacker(bot);
            CosmicRumble.Achievements.PlayerCredit.GiveShooter(CosmicRumble.Achievements.Credit.Damage, 5);
            Check(am.GetProgress("DAMAGE_250K") == start, "a bot's damage is not the player's");
            TurnManager.NoteAttacker(human);
            CosmicRumble.Achievements.PlayerCredit.GiveShooter(CosmicRumble.Achievements.Credit.Damage, 5);
            Check(am.GetProgress("DAMAGE_250K") == start + 5, "the player's damage adds to the saved counter");
        }

        if (tm.CurrentCharacter == human) tm.RequestEndTurn();
        yield return WaitForTurn(true);
        var dying = tm.CurrentCharacter;
        if (dying == null || !dying.isBot) yield break;

        int turn = tm.CurrentTurnIndex;
        tm.RequestEndTurn();
        Check(tm.CurrentTurnIndex == turn && tm.CurrentCharacter == dying, "the player cannot end a bot's turn");

        if (tm.characters.Count < 3) { Fail("needs three characters for the turn order"); yield break; }
        var next = tm.characters[(tm.characters.IndexOf(dying) + 1) % tm.characters.Count];
        // Killed by the second pellet of a blast: one defeat, not none and not two.
        var dyingHealth = dying.GetComponent<CharacterHealth>();
        int defeats = 0;
        System.Action<string> countDefeat = _ => defeats++;
        CosmicRumble.Achievements.AchievementEvents.OnPlayerDefeated += countDefeat;
        TurnManager.NoteAttacker(human);
        CosmicRumble.Achievements.CombatEventReporter.BeginAttack("weapon_shotgun");
        CosmicRumble.Achievements.CombatEventReporter.ReportHit(dyingHealth, 1f, dying.transform.position);
        dyingHealth.TakeDamage(99999f);
        CosmicRumble.Achievements.CombatEventReporter.ReportHit(dyingHealth, 1f, dying.transform.position);
        CosmicRumble.Achievements.CombatEventReporter.ReportHit(dyingHealth, 1f, dying.transform.position);
        CosmicRumble.Achievements.AchievementEvents.OnPlayerDefeated -= countDefeat;
        Check(defeats == 1, "a kill by a later pellet counts once (" + defeats + ")");
        float limit = Time.realtimeSinceStartup + 8f;
        while (tm.CurrentCharacter == null || tm.CurrentCharacter == dying)
        {
            if (Time.realtimeSinceStartup > limit) break;
            yield return null;
        }
        Check(tm.CurrentCharacter == next && next.isActive.Value,
              "a death in the own turn passes the turn to the next in the order (" + next.gameObject.name + ")");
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

    /// <summary>
    /// D3: the shop's chest strip opens the odds panel before anything is bought, and the panel
    /// shows whatever ChestConfig holds. To prove there is no second copy of the numbers, the
    /// config is changed in memory (restored in finally, never saved) and the panel must follow.
    /// </summary>
    IEnumerator ChestOddsCheck()
    {
        Step("Chest odds (shop -> ODDS)");
        var chest = ChestManager.Instance;
        var cfg   = Resources.Load<ChestConfig>("Economy/ChestConfig");
        if (ShopPanelUI.Instance == null || chest == null || cfg == null || !chest.HasConfig)
        {
            Fail("shop, ChestManager or ChestConfig missing in the menu");
            yield break;
        }

        ShopPanelUI.Instance.Show();
        yield return new WaitForSecondsRealtime(0.4f);
        var odds = FindButton("btn_chest_odds");
        Check(odds != null, "the shop's chest strip has an ODDS button");
        if (odds == null) { ShopPanelUI.Instance.Hide(); yield break; }
        odds.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.3f);
        var panel = ChestOddsPanelUI.Instance;
        Check(panel != null && panel.IsOpen, "ODDS opens the chest odds panel over the shop");
        if (panel == null || !panel.IsOpen) { ShopPanelUI.Instance.Hide(); yield break; }

        string Tile(string type) => OddsText(panel, "Card/Content/Chance_" + type + "/Chance");
        string Cell(string type, string col) => OddsText(panel, "Card/Content/Row_" + type + "/" + col);

        Check(Tile("Common").Contains(Num(chest.GetWinChestTypeChance(ChestType.Common))) &&
              Tile("Rare").Contains(Num(chest.GetWinChestTypeChance(ChestType.Rare))) &&
              Tile("Epic").Contains(Num(chest.GetWinChestTypeChance(ChestType.Epic))),
              "type chances match the config: " + Tile("Common") + " / " + Tile("Rare") + " / " + Tile("Epic"));
        var epicGold = chest.GetChestGoldRange(ChestType.Epic);
        Check(Cell("Epic", "Gold").Contains(epicGold.x.ToString()) && Cell("Epic", "Gold").Contains(epicGold.y.ToString()),
              "Epic Gold range matches the config: " + Cell("Epic", "Gold"));
        Check(Cell("Epic", "Gem") == chest.GetChestGem(ChestType.Epic).ToString(),
              "Epic Gem amount matches the config: " + Cell("Epic", "Gem"));
        float epicCostume = chest.GetCostumeDropChance(ChestType.Epic);
        Check(epicCostume > 0f ? Cell("Epic", "Costume").Contains(Num(epicCostume * 100f))
                               : Cell("Epic", "Costume") == "—",
              "Epic costume chance matches what a roll would use: " + Cell("Epic", "Costume"));
        Check(Cell("Common", "Costume") == "—", "a Common chest shows no costume chance");

        float common = cfg.commonChance, rare = cfg.rareChance, epicProb = cfg.epicCostumeProbability;
        int   goldMin = cfg.epicGoldMin;
        try
        {
            cfg.commonChance = 40f; cfg.rareChance = 35f; cfg.epicCostumeProbability = 0.33f; cfg.epicGoldMin = 111;
            ChestOddsPanelUI.Close();
            ChestOddsPanelUI.Open();
            Check(Tile("Common").Contains("40") && Tile("Rare").Contains("35") && Tile("Epic").Contains("25"),
                  "a changed config changes the type chances (40/35/25): " +
                  Tile("Common") + " / " + Tile("Rare") + " / " + Tile("Epic"));
            Check(Cell("Epic", "Gold").Contains("111"), "a changed config changes the Gold range: " + Cell("Epic", "Gold"));
            Check(chest.CountUnownedChestCostumes() == 0 || Cell("Epic", "Costume").Contains("33"),
                  "a changed config changes the costume chance: " + Cell("Epic", "Costume"));
        }
        finally
        {
            cfg.commonChance = common; cfg.rareChance = rare;
            cfg.epicCostumeProbability = epicProb; cfg.epicGoldMin = goldMin;
        }

        ShopPanelUI.Instance.Hide();
        yield return new WaitForSecondsRealtime(0.2f);
        Check(!panel.IsOpen, "closing the shop closes the odds panel too");
    }

    /// <summary>
    /// D3 text fit: the odds labels use Ellipsis overflow, so a translation that does not fit is
    /// cut with "…" and nothing reports it. For each of the 7 languages this switches the
    /// language (test hook, no scene reload), rebuilds the shop and the odds panel, and fails on
    /// any truncated label under the ODDS button or the odds panel. It also checks the ODDS
    /// button's rect overlaps neither the CHESTS header, the chest offers nor the gem packs.
    /// The original language is restored and the shop rebuilt in it at the end.
    /// </summary>
    IEnumerator ChestOddsTextFitCheck()
    {
        Step("Chest odds: text fit in 7 languages");
        var loc  = LocalizationManager.Instance;
        var shop = ShopPanelUI.Instance;
        if (loc == null || shop == null) { Fail("LocalizationManager or ShopPanelUI missing"); yield break; }

        // Controls, so the check below cannot pass vacuously (e.g. if no glyphs were laid out in a
        // headless run). They sit in the shop card, under the same canvas and with the same font as
        // the labels they vouch for: a TMP label outside any canvas lays out nothing.
        shop.Show();
        yield return null;
        var controlParent = FindButton("btn_chest_odds");
        if (controlParent == null) { Fail("btn_chest_odds missing for the controls"); yield break; }
        const string controlText = "PROBABILIDADES DE LOS COFRES";
        var font = controlParent.GetComponentInChildren<TMP_Text>()?.font;
        TMP_Text narrow = FitControl(controlParent.transform.parent, font, controlText, new Vector2(160, 40));
        TMP_Text wide   = FitControl(controlParent.transform.parent, font, controlText, new Vector2(1600, 60));
        Check(narrow.isTextTruncated && VisibleChars(narrow) > 0,
              "control: a too-narrow label lays out some glyphs and is reported as cut (" +
              VisibleChars(narrow) + " of " + controlText.Length + " visible, cut=" + narrow.isTextTruncated + ")");
        Check(!wide.isTextTruncated && VisibleChars(wide) == controlText.Replace(" ", "").Length,
              "control: the same label with room lays out every glyph and is not cut (" +
              VisibleChars(wide) + " visible, cut=" + wide.isTextTruncated + ")");
        DestroyImmediate(narrow.gameObject);
        DestroyImmediate(wide.gameObject);

        var original = loc.CurrentLanguage;
        try
        {
            foreach (Language lang in System.Enum.GetValues(typeof(Language)))
            {
                loc.SetLanguageForTest(lang);
                shop.RebuildForTest();
                shop.Show();
                if (ChestOddsPanelUI.Instance != null) DestroyImmediate(ChestOddsPanelUI.Instance.gameObject);
                ChestOddsPanelUI.Open();
                yield return new WaitForSecondsRealtime(0.3f);   // UiKit.Pop scale-in
                Canvas.ForceUpdateCanvases();

                var oddsBtn = FindButton("btn_chest_odds");
                var panel   = ChestOddsPanelUI.Instance;
                if (oddsBtn == null || panel == null || !panel.IsOpen)
                {
                    Fail(lang + ": ODDS button or odds panel missing after the rebuild");
                    continue;
                }

                var texts = new List<TMP_Text>();
                texts.AddRange(oddsBtn.GetComponentsInChildren<TMP_Text>(false));
                texts.AddRange(panel.GetComponentsInChildren<TMP_Text>(false));
                var cut = new List<string>();
                int glyphs = 0;
                foreach (var t in texts)
                {
                    t.ForceMeshUpdate();
                    glyphs += VisibleChars(t);
                    if (t.isTextTruncated) cut.Add(t.name + " \"" + t.text + "\"");
                }
                Check(glyphs > 0, lang + ": the labels laid out glyphs (" + glyphs + ")");
                // The two auto-sized labels: report the size they settled at.
                var oddsLbl  = oddsBtn.GetComponentInChildren<TMP_Text>();
                var titleLbl = panel.transform.Find("ChestOddsCanvas/ChestOddsPanel/Card/Title")?.GetComponent<TMP_Text>();
                string sizes = " [ODDS " + (oddsLbl  != null ? oddsLbl.fontSize.ToString("0.#")  : "?") +
                               "pt, title " + (titleLbl != null ? titleLbl.fontSize.ToString("0.#") : "?") + "pt]";
                Check(cut.Count == 0, lang + ": no truncated label (" + texts.Count + " checked)" + sizes +
                      (cut.Count > 0 ? " -- cut: " + string.Join(", ", cut) : ""));

                var btnRect  = WorldRect((RectTransform)oddsBtn.transform);
                var overlaps = new List<string>();
                var header   = oddsBtn.transform.parent.Find("ChestHeader") as RectTransform;
                if (header == null) overlaps.Add("(ChestHeader not found)");
                else if (btnRect.Overlaps(WorldRect(header))) overlaps.Add("ChestHeader");
                foreach (var name in new[] { "btn_chest_rare", "btn_chest_epic" })
                {
                    var b = FindButton(name);
                    if (b != null && btnRect.Overlaps(WorldRect((RectTransform)b.transform))) overlaps.Add(name);
                }
                foreach (var rt in oddsBtn.transform.parent.GetComponentsInChildren<RectTransform>(false))
                    if (rt.name.StartsWith("Pack_") && btnRect.Overlaps(WorldRect(rt))) overlaps.Add(rt.name);
                Check(overlaps.Count == 0, lang + ": ODDS button overlaps nothing" +
                      (overlaps.Count > 0 ? " -- overlaps: " + string.Join(", ", overlaps) : ""));
            }
        }
        finally
        {
            loc.SetLanguageForTest(original);
            if (ChestOddsPanelUI.Instance != null) DestroyImmediate(ChestOddsPanelUI.Instance.gameObject);
            shop.RebuildForTest();
            shop.Hide();
        }
    }

    /// <summary>
    /// A pending gem order, without a store (IAPManager.HandlePending): a rejected receipt must
    /// grant nothing, not mark the transaction as processed, raise OnPurchaseFailedEvent with
    /// ReceiptValidationFailedReason and open the purchase notice through ShopPanelUI; a valid
    /// one grants the pack once; its redelivery is a silent replay. The gem balance and the
    /// processed-orders list are restored at the end.
    /// </summary>
    IEnumerator PurchaseReceiptCheck()
    {
        Step("IAP: rejected receipt vs replayed order");
        var iap      = CosmicRumble.Economy.IAP.IAPManager.Instance;
        var currency = CurrencyManager.Instance;
        var shop     = ShopPanelUI.Instance;
        if (iap == null || currency == null || shop == null) { Fail("IAPManager, CurrencyManager or ShopPanelUI missing"); yield break; }

        shop.Show();          // the way a player gets here; also makes sure the shop is subscribed
        yield return null;
        PurchaseNoticeUI.Close();

        var shown = new List<string>();
        foreach (var t in FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (t.name.StartsWith("Pack_gem_pack_")) shown.Add(t.name.Substring("Pack_".Length));
        shown.Sort(System.StringComparer.Ordinal);
        Check(string.Join(",", shown) == "gem_pack_100,gem_pack_1200,gem_pack_550",
              "shop shows only the packs on sale (" + string.Join(", ", shown) + ")");

        const string product = "gem_pack_100";
        long amount   = System.Array.Find(CosmicRumble.Economy.IAP.IAPManager.GemPacks, p => p.productId == product).gemAmount;
        string key    = CosmicRumble.Economy.IAP.IAPManager.ProcessedOrdersKey;
        string saved  = PlayerPrefs.GetString(key, "");
        long gemStart = currency.Get(CurrencyType.Gem);
        string tx     = "smoke-" + System.Guid.NewGuid().ToString("N");
        var failures  = new List<string>();
        System.Action<string, string> onFailed = (id, reason) => failures.Add(id + ":" + reason);
        iap.OnPurchaseFailedEvent += onFailed;
        bool granted = false;
        try
        {
            var o1 = iap.HandlePending(product, false, tx);
            Check(o1 == CosmicRumble.Economy.IAP.IAPManager.PendingOutcome.Rejected, "rejected receipt: outcome " + o1);
            Check(currency.Get(CurrencyType.Gem) == gemStart, "rejected receipt: no Gem granted");
            Check(failures.Count == 1 && failures[0] == product + ":" + CosmicRumble.Economy.IAP.IAPManager.ReceiptValidationFailedReason,
                  "rejected receipt: OnPurchaseFailedEvent raised once with the validation reason (" + string.Join(", ", failures) + ")");
            Check(!PlayerPrefs.GetString(key, "").Contains(tx), "rejected receipt: transaction not marked as processed");
            Check(PurchaseNoticeUI.Instance != null && PurchaseNoticeUI.Instance.IsOpen, "rejected receipt: the purchase notice is open");
            PurchaseNoticeUI.Close();

            failures.Clear();
            var o2 = iap.HandlePending(product, true, tx);
            granted = o2 == CosmicRumble.Economy.IAP.IAPManager.PendingOutcome.Granted;
            Check(granted, "valid receipt: outcome " + o2);
            Check(currency.Get(CurrencyType.Gem) == gemStart + amount, "valid receipt: +" + amount + " Gem");

            var o3 = iap.HandlePending(product, true, tx);
            Check(o3 == CosmicRumble.Economy.IAP.IAPManager.PendingOutcome.Replay, "redelivered order: outcome " + o3);
            Check(currency.Get(CurrencyType.Gem) == gemStart + amount, "redelivered order: no second grant");
            Check(failures.Count == 0, "valid and redelivered orders raise no failure (" + string.Join(", ", failures) + ")");
            Check(PurchaseNoticeUI.Instance == null || !PurchaseNoticeUI.Instance.IsOpen, "redelivered order: no notice");

            var o4 = iap.HandlePending("not_a_pack", true, "smoke-unknown");
            Check(o4 == CosmicRumble.Economy.IAP.IAPManager.PendingOutcome.UnknownProduct, "unknown product: outcome " + o4);
        }
        finally
        {
            iap.OnPurchaseFailedEvent -= onFailed;
            if (granted) currency.Spend(CurrencyType.Gem, amount);
            PlayerPrefs.SetString(key, saved);
            PlayerPrefs.Save();
            PurchaseNoticeUI.Close();
            shop.Hide();
        }
        Check(currency.Get(CurrencyType.Gem) == gemStart, "gem balance restored");
    }

    /// <summary>Which currency saves are accepted. Reads strings only, never the real file.</summary>
    void CurrencySaveCheck()
    {
        Step("Currency save signature");

        const string data = "{\"xp\":1,\"gold\":500,\"gem\":2}";
        string Signed(string body, string signature)
            => "{\"data\":\"" + body.Replace("\"", "\\\"") + "\",\"hmac\":\"" + signature + "\"}";
        string current   = Signed(data, SaveIntegrity.Sign(data));
        string oldDevice = Signed(data, SaveIntegrity.SignDeviceBound(data));
        string edited    = Signed(data.Replace("500", "999999"), SaveIntegrity.Sign(data));

        void Expect(string raw, bool seen, SignedSave.Verdict verdict, long gold, string what)
        {
            var got = SignedSave.Read(raw, seen, out string body);
            bool same = gold == 0 ? body == null : body != null && body.Contains("\"gold\":" + gold + ",");
            Check(got == verdict && same, what + " (" + got + ")");
        }
        Expect(data,      false, SignedSave.Verdict.OldFormat, 500, "unsigned save, first time: kept");
        Expect(data,      true,  SignedSave.Verdict.Refused,   0,   "unsigned save after a signed one: refused");
        Expect(current,   false, SignedSave.Verdict.Ok,        500, "signed save on a new device: kept");
        Expect(current,   true,  SignedSave.Verdict.Ok,        500, "signed save: kept");
        Expect(oldDevice, true,  SignedSave.Verdict.OldFormat, 500, "older device-bound signature: kept");
        Expect(edited,    true,  SignedSave.Verdict.Refused,   0,   "edited signed save: refused");
    }

    /// <summary>Every kind of save, as real files in a temporary folder: nothing may be lost.</summary>
    void SavedFilesCheck()
    {
        Step("Saves: old files, damage, cloud");

        string root = System.IO.Path.Combine(Application.temporaryCachePath, "saves-" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(root);
        var touched = new List<string>();
        try
        {
            // A filled old save of each manager must come back the same, then be signed.
            var managers = new System.Type[]
            {
                typeof(CurrencyManager), typeof(PlayerLevelManager), typeof(UnlockManager), typeof(QuestManager),
                typeof(ChestManager), typeof(LoginStreakManager), typeof(CostumeManager), typeof(AvatarManager),
                typeof(CosmicRumble.Achievements.AchievementManager)
            };
            foreach (var manager in managers)
            {
                var type = manager.GetNestedType("SaveData", System.Reflection.BindingFlags.NonPublic);
                object old = System.Activator.CreateInstance(type);
                Fill(old, 0);
                string expected = JsonUtility.ToJson(old);
                string path = System.IO.Path.Combine(root, "t_" + manager.Name + ".json");
                touched.Add(System.IO.Path.GetFileName(path));
                System.IO.File.WriteAllText(path, JsonUtility.ToJson(old, true));

                var load = typeof(SignedSave).GetMethod("Load").MakeGenericMethod(type);
                string Loaded(out bool lost)
                {
                    var args = new object[] { path, null };
                    string json = JsonUtility.ToJson(load.Invoke(null, args));
                    lost = (bool)args[1];
                    return json;
                }
                bool first  = Loaded(out bool lost1) == expected && !lost1;
                bool signed = SignedSave.HasValidSignature(System.IO.File.ReadAllText(path));
                bool again  = Loaded(out bool lost2) == expected && !lost2;
                Check(expected.Length > 20 && first && signed && again,
                      manager.Name + ": old save kept and signed (" + expected.Length + " characters)");
            }

            string file = System.IO.Path.Combine(root, "t_one.json");
            touched.Add("t_one.json");
            int Copies() => System.IO.Directory.GetFiles(root, "t_one" + SignedSave.RejectedMark + "*").Length;
            string Text(int n) { SignedSave.Write(file, new TestSave { value = n }); return System.IO.File.ReadAllText(file); }
            int Value(out bool lost) => SignedSave.Load<TestSave>(file, out lost).value;

            string seven = Text(7);
            System.IO.File.WriteAllText(file, "{\"value\":999}");
            Check(Value(out bool l1) == 0 && l1 && Copies() == 1, "typed-in save: refused, copy kept");
            System.Threading.Thread.Sleep(5);
            System.IO.File.WriteAllText(file, seven.Substring(0, seven.Length / 2));
            Check(Value(out bool l2) == 0 && l2 && Copies() == 2, "half-written save: defaults, copy kept");
            SignedSave.WriteFromCloud(file, "{\"value\":7}");
            Check(Value(out bool l3) == 7 && !l3 && Copies() == 2, "old unsigned cloud copy after a signed save: kept");

            // The cloud. "Common" is what both sides last agreed on.
            var sync = new CosmicRumble.Cloud.CloudSyncState();
            sync.UsePlayer("me");
            string common = Text(10);
            sync.Remember("k", "t_one.json", common);
            string offline = Text(25);
            Check(sync.Apply("k", file, common, true) == CosmicRumble.Cloud.CloudSyncState.Choice.KeepLocal && Value(out _) == 25,
                  "played offline, cloud unchanged: local progress kept");

            string other = Text(40);
            System.IO.File.WriteAllText(file, offline);
            Check(sync.Apply("k", file, other, false) == CosmicRumble.Cloud.CloudSyncState.Choice.TakeCloud && Value(out _) == 25,
                  "another device played on, managers loaded: file untouched");
            Check(sync.Apply("k", file, other, true) == CosmicRumble.Cloud.CloudSyncState.Choice.TakeCloud && Value(out _) == 40,
                  "another device played on: cloud copy taken");
            Check(sync.Apply("k", file, other, true) == CosmicRumble.Cloud.CloudSyncState.Choice.Same, "same content: nothing to do");

            System.IO.File.WriteAllText(file, "{\"value\":999}");
            Check(sync.Apply("k", file, other, true) == CosmicRumble.Cloud.CloudSyncState.Choice.TakeCloud && Value(out _) == 40,
                  "typed-in save: the cloud copy heals it");

            Text(1);
            sync.Forget("k", "t_one.json");
            sync.Apply("k", file, other, true);
            Check(Value(out _) == 40, "local save was lost: the cloud copy wins");

            Text(50);
            sync.UsePlayer("someone else");
            sync.Apply("k", file, other, true);
            Check(Value(out _) == 40, "another player signs in: the cloud copy wins");

            // An upload whose answer never came: the cloud has it, this device played on.
            sync.UsePlayer("me");
            string agreed = Text(60);
            sync.Remember("k", "t_one.json", agreed);
            string sent = Text(61);
            sync.MarkSending("k", "t_one.json", sent);
            Text(62);
            Check(sync.Apply("k", file, sent, true) == CosmicRumble.Cloud.CloudSyncState.Choice.KeepLocal && Value(out _) == 62,
                  "upload without an answer, played on: the newer local progress stays");
            Check(sync.IsUnsent("k", "t_one.json", System.IO.File.ReadAllText(file)), "that progress still counts as not uploaded");
            // The account got a name, so the file did too; the upload under the new name failed.
            sync.Remember("k", "t_guest.json", sent);
            string renamed = Text(63);
            sync.MarkSending("k", "t_one.json", renamed);
            Check(sync.Apply("k", file, sent, true) == CosmicRumble.Cloud.CloudSyncState.Choice.KeepLocal && Value(out _) == 63,
                  "new account name, first upload failed: the local progress stays");
            Check(!sync.BelongsToOther("me") && sync.BelongsToOther("someone else"), "the files know whose they are");

            // Trophies: unknown total, a match played before the server answered, a lost answer.
            Check(CosmicRumble.Cloud.LeaderboardManager.Reconcile(false, 0, false, 30, 500) == 530, "trophies: win before the total was known is added");
            Check(CosmicRumble.Cloud.LeaderboardManager.Reconcile(true, 530, true, 0, 500) == 530, "trophies: unsent local total stays");
            Check(CosmicRumble.Cloud.LeaderboardManager.Reconcile(true, 530, false, 0, 610) == 610, "trophies: the server's newer total wins");

            Check(System.IO.Directory.GetFiles(root, "*.tmp").Length == 0, "no temporary files left");
        }
        catch (System.Exception e) { Check(false, "save check threw " + e); }
        finally
        {
            foreach (string name in touched) SignedSave.Forget(name);
            System.IO.Directory.Delete(root, true);
        }
    }

    [System.Serializable]
    class TestSave { public int value; }

    // Gives every field a value that differs from its default, lists included.
    static void Fill(object target, int depth)
    {
        foreach (var field in target.GetType().GetFields())
        {
            var type = field.FieldType;
            if (type == typeof(string)) field.SetValue(target, "text " + field.Name);
            else if (type == typeof(int)) field.SetValue(target, 41);
            else if (type == typeof(long)) field.SetValue(target, 5000000000L);
            else if (type == typeof(bool)) field.SetValue(target, true);
            else if (typeof(System.Collections.IList).IsAssignableFrom(type) && type.IsGenericType && depth < 3)
            {
                var list = (System.Collections.IList)System.Activator.CreateInstance(type);
                var item = type.GetGenericArguments()[0];
                for (int i = 0; i < 2; i++)
                {
                    object value = item == typeof(string) ? "item " + i : System.Activator.CreateInstance(item);
                    if (item != typeof(string)) Fill(value, depth + 1);
                    list.Add(value);
                }
                field.SetValue(target, list);
            }
        }
    }

    /// <summary>
    /// Account deletion without touching the real account or the real save files: the server steps
    /// and the UI run with fakes, and the file wipe runs in a temporary folder.
    /// </summary>
    IEnumerator AccountDeletionCheck()
    {
        Step("Account deletion");

        // The real order: the account last, because every other step needs the signed-in player.
        var names = System.Array.ConvertAll(AccountDeletion.ServerSteps(), s => s.Name);
        Check(string.Join(",", names) == "friends,leaderboard,cloud save,account",
              "server steps end with the account (" + string.Join(", ", names) + ")");

        for (int failAt = 0; failAt <= 3; failAt++)
        {
            int failing = failAt;
            var ran = new List<int>();
            var steps = new List<AccountDeletion.ServerStep>();
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                steps.Add(new AccountDeletion.ServerStep("fake " + n, () =>
                {
                    ran.Add(n);
                    if (n == failing) throw new System.InvalidOperationException("test");
                    return System.Threading.Tasks.Task.CompletedTask;
                }));
            }
            var run = AccountDeletion.RunServerStepsAsync(steps);
            while (!run.IsCompleted) yield return null;
            bool expected = failing == 3;
            Check(run.Result == expected && ran.Count == (expected ? 3 : failing + 1),
                  expected ? "all server steps succeed: deletion goes on" : "server step " + failing + " fails: stops there, reports failure");
        }

        // The wipe removes this player's files and nothing else.
        string root = System.IO.Path.Combine(Application.temporaryCachePath, "wipe-" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "profiles"));
        try
        {
            var mine = new List<string>(CosmicRumble.Cloud.CloudSaveManager.SyncedFileNames)
                { "achievements_guest.json", "achievements_me.json", "profiles/me.json", "currency" + SignedSave.RejectedMark + "1.json",
                  "achievements_me" + SignedSave.RejectedMark + "1.json", "quests.json.tmp" };
            var others = new[] { "achievements_other.json", "achievements_other" + SignedSave.RejectedMark + "1.json", "profiles/other.json", "unrelated.txt" };
            foreach (string f in mine)   System.IO.File.WriteAllText(System.IO.Path.Combine(root, f), "x");
            foreach (string f in others) System.IO.File.WriteAllText(System.IO.Path.Combine(root, f), "x");
            AccountDeletion.WipeLocalFiles(root, "me");
            var left = mine.FindAll(f => System.IO.File.Exists(System.IO.Path.Combine(root, f)));
            Check(mine.Count == 14 && left.Count == 0, "wipe removes the player's " + mine.Count + " files" +
                  (left.Count > 0 ? " -- left: " + string.Join(", ", left) : ""));
            Check(System.Array.TrueForAll(others, f => System.IO.File.Exists(System.IO.Path.Combine(root, f))),
                  "wipe keeps other accounts' files");
        }
        finally { System.IO.Directory.Delete(root, true); }

        // The window: a quick double tap must not delete, a failure must offer a retry.
        int deletions = 0;
        AccountDeletionUI.DeleteAction = () => { deletions++; return System.Threading.Tasks.Task.FromResult(deletions > 1); };
        try
        {
            AccountDeletionUI.Open();
            yield return null;
            var card   = AccountDeletionUI.Instance.transform.Find("AccountDeletionCanvas/AccountDeletionPanel/Card");
            var delete = card.Find("btn_account_delete_confirm").GetComponent<UnityEngine.UI.Button>();
            var cancel = card.Find("btn_account_delete_cancel").GetComponent<UnityEngine.UI.Button>();

            delete.onClick.Invoke();
            delete.onClick.Invoke();
            Check(deletions == 0, "double tap on DELETE deletes nothing");
            yield return new WaitForSecondsRealtime(AccountDeletionUI.ArmDelay + 0.1f);
            delete.onClick.Invoke();
            yield return null;
            Check(deletions == 1 && delete.gameObject.activeSelf, "second tap deletes; a failure offers DELETE again");

            delete.onClick.Invoke();
            yield return new WaitForSecondsRealtime(AccountDeletionUI.ArmDelay + 0.1f);
            delete.onClick.Invoke();
            yield return null;
            Check(deletions == 2 && !delete.gameObject.activeSelf && cancel.gameObject.activeSelf,
                  "a success shows only the closing button");
            cancel.onClick.Invoke();
            yield return null;
            Check(AccountDeletionUI.Instance == null, "closing removes the window");
        }
        finally { AccountDeletionUI.ResetDeleteAction(); }

        yield return AccountDeletionTextFitCheck();
    }

    /// <summary>Every state of the deletion window in each language: no label cut.</summary>
    IEnumerator AccountDeletionTextFitCheck()
    {
        var loc = LocalizationManager.Instance;
        if (loc == null) { Fail("LocalizationManager missing"); yield break; }
        var original = loc.CurrentLanguage;
        try
        {
            foreach (Language lang in System.Enum.GetValues(typeof(Language)))
            {
                loc.SetLanguageForTest(lang);
                bool ok = false;
                AccountDeletionUI.DeleteAction = () => System.Threading.Tasks.Task.FromResult(ok);
                AccountDeletionUI.Open();
                yield return new WaitForSecondsRealtime(0.3f);   // UiKit.Pop scale-in
                var delete = AccountDeletionUI.Instance.transform
                    .Find("AccountDeletionCanvas/AccountDeletionPanel/Card/btn_account_delete_confirm").GetComponent<UnityEngine.UI.Button>();

                var cut = new List<string>();
                int glyphs = CollectCutLabels(cut);                     // asking
                delete.onClick.Invoke(); yield return null;
                glyphs += CollectCutLabels(cut);                        // armed
                yield return new WaitForSecondsRealtime(AccountDeletionUI.ArmDelay + 0.1f);
                delete.onClick.Invoke(); yield return null;
                glyphs += CollectCutLabels(cut);                        // failed
                ok = true;
                delete.onClick.Invoke();
                yield return new WaitForSecondsRealtime(AccountDeletionUI.ArmDelay + 0.1f);
                delete.onClick.Invoke(); yield return null;
                glyphs += CollectCutLabels(cut);                        // done
                AccountDeletionUI.Close();
                yield return null;

                Check(glyphs > 0 && cut.Count == 0, lang + ": no truncated label in the deletion window (" + glyphs + " glyphs)" +
                      (cut.Count > 0 ? " -- cut: " + string.Join(", ", cut) : ""));
            }
        }
        finally
        {
            AccountDeletionUI.ResetDeleteAction();
            loc.SetLanguageForTest(original);
            AccountDeletionUI.Close();
        }
    }

    static int CollectCutLabels(List<string> cut)
    {
        int glyphs = 0;
        foreach (var t in AccountDeletionUI.Instance.GetComponentsInChildren<TMP_Text>(false))
        {
            t.ForceMeshUpdate();
            glyphs += VisibleChars(t);
            if (t.isTextTruncated) cut.Add(t.name + " \"" + t.text + "\"");
        }
        return glyphs;
    }

    /// <summary>The purchase notice in each of the 7 languages: no label cut.</summary>
    IEnumerator PurchaseNoticeTextFitCheck()
    {
        Step("Purchase notice: text fit in 7 languages");
        var loc = LocalizationManager.Instance;
        if (loc == null) { Fail("LocalizationManager missing"); yield break; }
        var original = loc.CurrentLanguage;
        try
        {
            foreach (Language lang in System.Enum.GetValues(typeof(Language)))
            {
                loc.SetLanguageForTest(lang);
                if (PurchaseNoticeUI.Instance != null) DestroyImmediate(PurchaseNoticeUI.Instance.gameObject);
                PurchaseNoticeUI.Open();
                yield return new WaitForSecondsRealtime(0.3f);   // UiKit.Pop scale-in
                Canvas.ForceUpdateCanvases();

                var texts = PurchaseNoticeUI.Instance.GetComponentsInChildren<TMP_Text>(false);
                var cut = new List<string>();
                int glyphs = 0;
                foreach (var t in texts)
                {
                    t.ForceMeshUpdate();
                    glyphs += VisibleChars(t);
                    if (t.isTextTruncated) cut.Add(t.name + " \"" + t.text + "\"");
                }
                var body = PurchaseNoticeUI.Instance.transform.Find("PurchaseNoticeCanvas/PurchaseNoticePanel/Card/Body")?.GetComponent<TMP_Text>();
                Check(glyphs > 0 && cut.Count == 0, lang + ": no truncated label (" + texts.Length + " checked, " + glyphs +
                      " glyphs, body " + (body != null ? body.fontSize.ToString("0.#") : "?") + "pt)" +
                      (cut.Count > 0 ? " -- cut: " + string.Join(", ", cut) : ""));
            }
        }
        finally
        {
            loc.SetLanguageForTest(original);
            if (PurchaseNoticeUI.Instance != null) DestroyImmediate(PurchaseNoticeUI.Instance.gameObject);
        }
    }

    /// <summary>Axis-aligned world rect of a RectTransform (screen-space canvases are unrotated).</summary>
    static Rect WorldRect(RectTransform rt)
    {
        var c = new Vector3[4];
        rt.GetWorldCorners(c);
        return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
    }

    static string OddsText(ChestOddsPanelUI panel, string path)
    {
        var canvas = panel.transform.Find("ChestOddsCanvas/ChestOddsPanel");
        var t = canvas != null ? canvas.Find(path) : null;
        var txt = t != null ? t.GetComponent<TextMeshProUGUI>() : null;
        return txt != null ? txt.text : "(missing " + path + ")";
    }

    static string Num(float value) =>
        value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    // -- Yardimcilar --------------------------------------------------------

    /// <summary>Tek karelik pointer durumu kuyruga atar ve islenmesi icin bir kare bekler.</summary>
    /// <summary>Dunya uzayi bir RectTransform'un dort dunya kosesi.</summary>
    static TMP_Text FitControl(Transform parent, TMP_FontAsset font, string text, Vector2 size)
    {
        var go = new GameObject("FitControl", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var label = go.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.rectTransform.sizeDelta = size;
        label.fontSize         = UiTheme.FontButton;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode     = TextOverflowModes.Ellipsis;
        label.text             = text;
        Canvas.ForceUpdateCanvases();
        label.ForceMeshUpdate();
        return label;
    }

    /// <summary>Glyphs TMP actually drew (spaces and the characters an ellipsis hid excluded).</summary>
    static int VisibleChars(TMP_Text t)
    {
        int n = 0;
        var info = t.textInfo;
        for (int i = 0; i < info.characterCount; i++)
            if (info.characterInfo[i].isVisible) n++;
        return n;
    }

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
