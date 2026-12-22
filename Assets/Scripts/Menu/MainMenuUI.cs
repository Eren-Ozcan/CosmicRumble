using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CosmicRumble.Economy;
using CosmicRumble.Economy.IAP;
using CosmicRumble.Achievements;
using CosmicRumble.Cloud;
using CosmicRumble.Localization;
using CosmicRumble.Legal;

/// <summary>
/// MenuScene'e boş bir GameObject ekle, bu scripti yapıştır — bitti.
/// Tüm UI runtime'da programatik oluşturulur.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    // ── Palette — tek kaynak: UiTheme (CosmicRumble UI Kit tasarım dosyası) ──
    static readonly Color BgDeep       = UiTheme.BgDeep;
    static readonly Color BgCard       = UiTheme.Card;
    static readonly Color BgCardDark   = UiTheme.CardDeep;
    static readonly Color AccBlue      = UiTheme.Blue;
    static readonly Color AccBlueHov   = Color.Lerp(UiTheme.Blue, Color.white, 0.18f);
    static readonly Color AccPurple    = UiTheme.Purple;
    static readonly Color AccPurpleHov = Color.Lerp(UiTheme.Purple, Color.white, 0.18f);
    static readonly Color AccGold      = UiTheme.Gold;
    static readonly Color AccGoldHov   = Color.Lerp(UiTheme.Gold, Color.white, 0.18f);
    static readonly Color AccGreen     = UiTheme.Green;
    static readonly Color AccGreenHov  = Color.Lerp(UiTheme.Green, Color.white, 0.18f);
    static readonly Color AccRed       = UiTheme.Danger;
    static readonly Color AccRedHov    = Color.Lerp(UiTheme.Danger, Color.white, 0.18f);
    static readonly Color AccCyan      = UiTheme.Cyan;
    static readonly Color AccCyanHov   = Color.Lerp(UiTheme.Cyan, Color.white, 0.18f);
    static readonly Color AccPress     = UiTheme.BlueEdge;
    static readonly Color TextPrimary  = UiTheme.TextPrimary;
    static readonly Color TextDim      = UiTheme.TextDim;
    static readonly Color BarBg        = UiTheme.Slot;
    static readonly Color Separator    = UiTheme.Separator;

    // ── Brawl Stars plaka paleti ────────────────────────────────────────────
    static readonly Color PlateDark    = UiTheme.Plate;      // koyu füme plaka
    static readonly Color PlateEdge    = UiTheme.PlateEdge;  // plakanın alt kenarı
    static readonly Color BrawlYellow  = UiTheme.Gold;       // OYNA/DÜKKAN sarısı
    static readonly Color YellowEdge   = UiTheme.GoldEdge;
    static readonly Color NameBlue     = UiTheme.NameBlue;   // oyuncu adı mavisi

    // Tasarim dosyasi (UI Kit Landscape) 960x540 mantiksal artboard uzerinde cizildi;
    // canvas referansi 1920x1080 oldugu icin her olcu ikiyle carpilarak tasindi.
    const float TopBarInset = 88f;   // tasarim: left/right 44
    const float TopBarTop   = 44f;   // tasarim: top 22
    const float RailInset   = 88f;   // sol menu kolonu
    const float RailTop     = 220f;  // tasarim: top 110
    const float RailW       = 236f;  // tasarim: 118
    const float RailH       = 118f;
    const float RailGap     = 20f;
    const float PlayW       = 600f;  // tasarim: 300x106, sag-alt
    const float PlayH       = 212f;
    const float PlayInset   = 104f;  // tasarim: right 52
    const float PlayBottom  = 72f;   // tasarim: bottom 36
    const float SetInset    = 104f;  // ayarlar ekrani yan bosluk (tasarim: 52)
    const float SetTop      = 68f;   // ayarlar baslik satiri (tasarim: 24 + plaka yarisi)

    static readonly Color PlateInk   = UiTheme.Ink;
    static readonly Color XpTrack    = UiTheme.Slot;
    static readonly Color XpFillTop  = UiTheme.Blue;
    static readonly Color XpFillBot  = UiTheme.IceBlue;

    const string VERSION = "v0.8.2";
    const int    BTN_W   = 290;
    const int    BTN_H   = 56;
    const int    BTN_GAP = 68;

    // ── Panel refs ────────────────────────────────────────────────────────────
    GameObject _mainPanel;
    GameObject _mainSafe;   // _mainPanel'in guvenli alan (centik/nav bar) icine daraltilmis cocugu
    GameObject _settingsPanel;

    GameObject _audioTab, _graphicsTab, _controlsTab, _accountTab;

    Slider _masterSlider, _musicSlider, _sfxSlider;
    Toggle _fsToggle;

    Toggle _vsyncToggle;
    CyclerControl _resolutionCycler, _qualityCycler;

    TextMeshProUGUI _btnMoveLeftLabel, _btnMoveRightLabel, _btnJumpLabel;
    string _awaitingRebindFor; // null | "MoveLeft" | "MoveRight" | "Jump"

    CyclerControl _languageCycler;

    // Ayarlar paneli "OK" ile onaylanana kadar hiçbir gerçek ayar (GameConfig.Instance,
    // LocalizationManager, Screen) değişmez — her kontrol sadece bu pending alanları günceller.
    // Panel her açıldığında (OpenSettingsPanel) bu alanlar güncel cfg/dil değerinden yeniden
    // tohumlanır, böylece "BACK" ile bırakılan yarım değişiklikler bir sonraki açılışa taşınmaz.
    float    _pendingMaster, _pendingMusic, _pendingSfx;
    bool     _pendingFullscreen, _pendingVSync;
    int      _pendingResolutionIndex, _pendingQualityIndex;
    KeyCode  _pendingMoveLeftKey, _pendingMoveRightKey, _pendingJumpKey;
    Language _pendingLanguage;

    TextMeshProUGUI _accountStatusText;
    TextMeshProUGUI _googleStatusText, _cosmicStatusText;
    GameObject _googleLinkBtn, _cosmicLinkBtn, _logoutBtn, _deleteAccountBtn;

    Image           _avatarImg;
    TextMeshProUGUI _avatarInitialTxt;

    /// <summary>Simple prev/next value cycler used for Resolution/Quality settings rows.</summary>
    class CyclerControl
    {
        public int Index;
        public string[] Options;
        public TextMeshProUGUI Label;
        public System.Action<int> OnChanged;

        public void Set(int idx)
        {
            if (Options.Length == 0) return;
            Index = Mathf.Clamp(idx, 0, Options.Length - 1);
            Label.text = Options[Index];
            OnChanged?.Invoke(Index);
        }

        public void Step(int dir)
        {
            if (Options.Length == 0) return;
            Set(((Index + dir) % Options.Length + Options.Length) % Options.Length);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────

    void Awake()
    {
        StartCoroutine(BootstrapSequence());
    }

    // ════════════════════════════════════════════════════════════════════════
    //  SINGLETONS
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Sıra önemli: CloudSaveManager ve buluttan çekme işlemi, progress manager'ları
    /// (CurrencyManager vb.) oluşturulmadan ÖNCE tamamlanmalı — aksi halde o manager'ların
    /// kendi Awake/Load'u henüz senkronlanmamış (eski) yerel dosyayı okur.
    /// </summary>
    IEnumerator BootstrapSequence()
    {
        EnsureCoreSingletons();

        // Açılış perdesi: sessiz giriş + bulut senkronu bitene kadar menü görünmez.
        LoadingScreenUI.Instance?.Show(Loc.T("Connecting..."));

        // 1) Sessiz oturum kurtarma: session token bağlı hesabı geri yükler; Android'de
        //    ayrıca sessiz GPGS bağlama denenir. IsGuest/CurrentUsername kimliklerden dolar
        //    (eskiden restore edilen bağlı hesap bile misafir sayılıyordu — kapı her açılışta
        //    çıkıyordu; artık çıkmaz).
        if (AuthManager.Instance != null)
        {
            var silentTask = AuthManager.Instance.TrySilentSignInAsync();
            while (!silentTask.IsCompleted) yield return null;
        }

        // 2) Giriş kapısı: adlı/platform hesabı yoksa TAM EKRAN giriş ekranı (popup değil).
        //    Cihazda atlanamaz; Editor'da "MİSAFİR OLARAK DEVAM (TEST)" butonu var.
        bool named = AuthManager.Instance != null && AuthManager.Instance.HasNamedAccount;
        // Misafir olarak devam etmeyi bir kez seçtiyse kapı bir daha çıkmaz: oturum gerçekten
        // geri yüklendiği sürece (IsLoggedIn) sessizce misafir olarak devam edilir. Aksi halde
        // kapı her sahne yüklemesinde — maç dönüşünde, dil değişiminde — yeniden çıkıyordu.
        bool guestSession = AuthManager.Instance != null
                         && AuthManager.Instance.IsLoggedIn
                         && AuthManager.GuestChoiceRemembered;
        if (!named && !guestSession && LoginScreenUI.Instance != null)
        {
            LoadingScreenUI.Instance?.Hide();
            var waitTask = LoginScreenUI.Instance.ShowAndWaitAsync();
            while (!waitTask.IsCompleted) yield return null;
            // Not: Cosmic ID Login() sahneyi yeniden yükler — o durumda bu coroutine ölür ve
            // yeni bootstrap sessiz restore ile devam eder; buraya hiç dönülmez.
            LoadingScreenUI.Instance?.Show(Loc.T("Fetching cloud save..."));
        }
        else
        {
            LoadingScreenUI.Instance?.SetStatus(Loc.T("Fetching cloud save..."));
        }

        // 3) Bulut senkronu — progress manager'lar oluşturulmadan ÖNCE bitmeli.
        if (CloudSaveManager.Instance != null)
        {
            yield return CloudSaveManager.Instance.InitializeAndPull();

            // Zaman aşımı/erişilemezlik durumunda kullanıcıya "bir şey mi bozuldu" hissi vermek
            // yerine kısa, sakin bir "çevrimdışı" bildirimi göster (önceden sessizce sonraki
            // adıma atlıyordu — ağ yoksa açılış donmuş gibi görünebiliyordu).
            if (CloudSaveManager.Instance.IsUnavailable)
            {
                LoadingScreenUI.Instance?.SetStatus(Loc.T("Playing offline"));
                yield return new WaitForSecondsRealtime(0.8f);
            }
        }

        // 4) Offline/başarısızlık emniyeti: hâlâ oturum yoksa misafir olarak devam (oyun offline
        //    da açılmalı) — "Misafir" UI'da görünmez, PlayerIdentity takma ad üretir.
        if (AuthManager.Instance != null && !AuthManager.Instance.IsLoggedIn)
        {
            var guestTask = AuthManager.Instance.LoginAsGuest();
            while (!guestTask.IsCompleted) yield return null;
        }

        LoadingScreenUI.Instance?.SetStatus(Loc.T("Loading profile..."));
        EnsureProgressSingletons();

        // UGS player name'i (Nova731#1234) erken eşitle — SOSYAL panelin arkadaş kodu ve
        // leaderboard görünen adı buna bağlı (eskiden sadece leaderboard açılınca yapılıyordu).
        if (CosmicRumble.Cloud.LeaderboardManager.Instance != null)
        {
            var nameTask = CosmicRumble.Cloud.LeaderboardManager.Instance.SyncPlayerNameAsync();
            while (!nameTask.IsCompleted) yield return null;
            _ = CosmicRumble.Cloud.LeaderboardManager.Instance.SyncTrophiesAsync();
        }

        // Arkadaş sistemi — oturum kesinleştikten sonra (hesap değişiminde sahne reload'u yine
        // buradan geçer, yeni PlayerId ile yeniden init olur). Boot'u bloklamaz.
        if (CosmicRumble.Social.FriendsManager.Instance != null)
            _ = CosmicRumble.Social.FriendsManager.Instance.EnsureInitializedAsync();

        // Crash raporlama Player Settings üzerinden otomatik (Cloud Diagnostics paketi + native
        // CrashReportHandler) — kod gerekmiyor. Analitik veri toplama burada başlatılıyor.
        CosmicRumble.Analytics.AnalyticsManager.Instance?.EnsureStarted();

        BuildUI();
        ShowPanel(_mainPanel);
        LoadingScreenUI.Instance?.Hide();
    }

    void EnsureCoreSingletons()
    {
        if (LocalizationManager.Instance == null) new GameObject("LocalizationManager").AddComponent<LocalizationManager>();
        if (GameConfig.Instance      == null) new GameObject("GameConfig").AddComponent<GameConfig>();
        if (SceneFader.Instance      == null) new GameObject("SceneFader").AddComponent<SceneFader>();
        if (AuthManager.Instance     == null) new GameObject("AuthManager").AddComponent<AuthManager>();
        if (AudioManager.Instance    == null) new GameObject("AudioManager").AddComponent<AudioManager>();
        if (CloudSaveManager.Instance == null) new GameObject("CloudSaveManager").AddComponent<CloudSaveManager>();
        if (CosmicRumble.Analytics.AnalyticsManager.Instance == null)
            new GameObject("AnalyticsManager").AddComponent<CosmicRumble.Analytics.AnalyticsManager>();
        if (CosmicRumble.Notifications.LocalNotificationManager.Instance == null)
            new GameObject("LocalNotificationManager").AddComponent<CosmicRumble.Notifications.LocalNotificationManager>();
        if (CosmicRumble.Social.FriendsManager.Instance == null)
            new GameObject("FriendsManager").AddComponent<CosmicRumble.Social.FriendsManager>();

        // Açılış ekranları — sahne ömürlü (DontDestroyOnLoad değil), her menü dönüşünde yeniden kurulur.
        if (LoadingScreenUI.Instance == null) new GameObject("LoadingScreenUI").AddComponent<LoadingScreenUI>();
        if (LoginScreenUI.Instance   == null) new GameObject("LoginScreenUI").AddComponent<LoginScreenUI>();
    }

    void EnsureProgressSingletons()
    {
        // Economy/achievement backend
        if (CurrencyManager.Instance    == null) new GameObject("CurrencyManager").AddComponent<CurrencyManager>();
        if (CostumeManager.Instance     == null) new GameObject("CostumeManager").AddComponent<CostumeManager>();
        if (PlayerLevelManager.Instance == null) new GameObject("PlayerLevelManager").AddComponent<PlayerLevelManager>();
        if (UnlockManager.Instance      == null) new GameObject("UnlockManager").AddComponent<UnlockManager>();
        if (QuestManager.Instance       == null) new GameObject("QuestManager").AddComponent<QuestManager>();
        if (ChestManager.Instance       == null) new GameObject("ChestManager").AddComponent<ChestManager>();
        bool streakLoaded = LoginStreakManager.Instance != null;
        if (!streakLoaded) new GameObject("LoginStreakManager").AddComponent<LoginStreakManager>();
        // They live through every match: a new day may have begun since they were built.
        QuestManager.Instance.CheckResets();
        // A new one pays in its Start, once the level manager listens to the XP.
        if (streakLoaded) LoginStreakManager.Instance.ProcessLogin();
        if (AchievementManager.Instance == null)
        {
            new GameObject("AchievementManager").AddComponent<AchievementManager>();
            // Awake() alone loads the guest file by default -- after a Login-triggered scene
            // reload this recreates AchievementManager fresh, so it must be told the *current*
            // identity explicitly here, same as AuthManager.Login()/Register() already do on the
            // instance that's about to be destroyed.
            var auth = AuthManager.Instance;
            string userKey = (auth != null && auth.HasNamedAccount) ? auth.UserFileKey : null;
            AchievementManager.Instance.LoadForUser(userKey);
        }
        if (AchievementTracker.Instance == null) new GameObject("AchievementTracker").AddComponent<AchievementTracker>();
        if (IAPManager.Instance          == null) new GameObject("IAPManager").AddComponent<IAPManager>();
        if (LeaderboardManager.Instance  == null) new GameObject("LeaderboardManager").AddComponent<LeaderboardManager>();
        // Paneller MenuScene'e bağlı yaşar (DontDestroyOnLoad değil) — her menü dönüşünde yeniden kurulur.
        if (LeaderboardPanelUI.Instance  == null) new GameObject("LeaderboardPanelUI").AddComponent<LeaderboardPanelUI>();
        if (AchievementsPanelUI.Instance == null) new GameObject("AchievementsPanelUI").AddComponent<AchievementsPanelUI>();
        if (SocialPanelUI.Instance       == null) new GameObject("SocialPanelUI").AddComponent<SocialPanelUI>();
        if (PartyLobbyPanelUI.Instance   == null) new GameObject("PartyLobbyPanelUI").AddComponent<PartyLobbyPanelUI>();
        if (InvitePopupUI.Instance       == null) new GameObject("InvitePopupUI").AddComponent<InvitePopupUI>();
        if (WardrobePanelUI.Instance     == null) new GameObject("WardrobePanelUI").AddComponent<WardrobePanelUI>();
        if (AvatarManager.Instance       == null) new GameObject("AvatarManager").AddComponent<AvatarManager>();
        if (AvatarPickerUI.Instance      == null) new GameObject("AvatarPickerUI").AddComponent<AvatarPickerUI>();
    }

    // ════════════════════════════════════════════════════════════════════════
    //  BUILD UI
    // ════════════════════════════════════════════════════════════════════════

    void BuildUI()
    {
        // ── Canvas ───────────────────────────────────────────────────────────
        var canvasGO = new GameObject("MenuCanvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();

        // ── Background — canlı mor sahne (Brawl Stars lobi zemini gibi) ─────
        var bg = MakeStretch(canvasGO, "Background", Color.white);
        UiKit.Gradient(bg, UiTheme.MenuGradTop, UiTheme.MenuGradBot);
        BuildStarfield(canvasGO, 90);
        BuildNebulaGlow(canvasGO);
        BuildPattern(canvasGO, 34);

        // ── Panels ───────────────────────────────────────────────────────────
        _mainPanel     = MakePanel(canvasGO, "MainPanel");
        _settingsPanel = MakePanel(canvasGO, "SettingsPanel");

        BuildMainPanel();
        BuildSettingsPanel();
        // Footer yok — BS lobisinde alt bilgi çubuğu bulunmaz (sürüm no Ayarlar'a taşındı).
    }

    // ────────────────────────────────────────────────────────────────────────
    //  TITLE BLOCK
    // ────────────────────────────────────────────────────────────────────────

    // ────────────────────────────────────────────────────────────────────────
    //  MAIN PANEL
    // ────────────────────────────────────────────────────────────────────────

    // ── Brawl Stars tarzı lobi ana ekranı ────────────────────────────────────
    // Araştırma bulguları (Brawl Stars + modern mobil lobi kalıpları):
    //  • Ana ekran bir menü listesi değil, HUB'dır — merkez temiz kalır.
    //  • Tek birincil eylem: BÜYÜK SARI OYNA, sağ-alt (yatay tutuşta başparmak bölgesi).
    //  • Üst bar: sol = profil + kupa, sağ = para birimleri (dokunmatikten uzak bilgi alanı).
    //  • İkincil özellikler sol kenarda dikey buton yığını.
    void BuildMainPanel()
    {
        // Kenara yapisan her sey (profil, kupa, ☰, sol ray, PLAY kumesi, cekmece) guvenli
        // alanin cocugu olur. Landscape'te uc tuslu gezinme cubugu sag kenardan ~90 px yiyor
        // ve cekmecenin kirmizi X'i yarim ekran disinda kaliyordu. Dekor (gezegen/ay) tam
        // ekranda kalir — onun kenara dayanmasi zaten istenen goruntu.
        _mainSafe = MakePanel(_mainPanel, "SafeRoot");
        _mainSafe.AddComponent<SafeArea>();

        BuildLobbyDecor();
        BuildTopBar();
        BuildLeftRail();
        BuildPlayCluster();
        BuildDrawer(); // en son: her şeyin üstünde render edilsin
    }

    /// <summary>Dekor: alt ufukta büyük gezegen + küçük bir ay (derinlik hissi).</summary>
    void BuildLobbyDecor()
    {
        // MakeCircleDecor puts each object first in the hierarchy, so the LAST one made is drawn
        // furthest back: planet, then the thin rim behind it, then the soft halo.
        var planet = MakeCircleDecor(_mainPanel, "PlanetHorizon", new Vector2(HeroAnchorX, 0f),
            new Vector2(0, HeroPlanetY), HeroPlanetDia, new Color(0.11f, 0.09f, 0.24f, 1f));
        var art = MapArt.Planet(0);
        if (art != null)
        {
            // The solid body is 1024 of the art's 1280 px.
            planet.sprite = art;
            planet.color  = new Color(0.62f, 0.66f, 0.86f, 1f);
            planet.rectTransform.sizeDelta = Vector2.one * (HeroPlanetDia * 1280f / 1024f);
        }
        MakeCircleDecor(_mainPanel, "PlanetRim", new Vector2(HeroAnchorX, 0f),
            new Vector2(0, HeroPlanetY + 8f), HeroPlanetDia + 6f, new Color(0.45f, 0.62f, 1f, 0.55f));
        var halo = MakeCircleDecor(_mainPanel, "HeroHalo", new Vector2(HeroAnchorX, 0f),
            new Vector2(0, 380f), 1150f, new Color(0.56f, 0.40f, 1f, 0.40f));
        halo.sprite = UiKit.GlowSprite;
        MakeCircleDecor(_mainPanel, "Moon", new Vector2(0.74f, 0.72f), Vector2.zero,
            72, new Color(0.24f, 0.22f, 0.42f, 1f));

        BuildHero();
    }

    const float HeroAnchorX   = 0.43f;
    const float HeroPlanetDia = 1250f;
    const float HeroPlanetY   = -455f;   // top of the planet sits at 170 units
    const float HeroHeight    = 560f;

    Image           _heroImg;
    TextMeshProUGUI _heroName;

    /// <summary>
    /// The equipped character stands in the middle of the menu; tapping it opens the wardrobe.
    /// Art: the same full-body sprite the match uses.
    /// </summary>
    void BuildHero()
    {
        var go = new GameObject("btn_hero");
        go.transform.SetParent(_mainPanel.transform, false);
        go.transform.SetSiblingIndex(_mainSafe.transform.GetSiblingIndex());
        _heroImg = go.AddComponent<Image>();
        _heroImg.preserveAspect = true;
        var rt = _heroImg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(HeroAnchorX, 0f);
        rt.pivot     = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0, HeroPlanetY + HeroPlanetDia * 0.5f - 14f);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = _heroImg;
        btn.colors = UiKit.ButtonColors(Color.white);
        btn.onClick.AddListener(() => { Click(); WardrobePanelUI.Instance?.Show(); });
        UiKit.Pulse(go, 0.008f, 1.8f);

        _heroName = MakeTxt(_mainPanel, "HeroName", "", 40, FontStyles.Normal, Color.white,
            TextAlignmentOptions.Center, new Vector2(HeroAnchorX, 0f), new Vector2(460, 56), new Vector2(0, 84));
        _heroName.transform.SetSiblingIndex(_mainSafe.transform.GetSiblingIndex());
        UiKit.BrawlText(_heroName);
        _heroName.raycastTarget = false;

        RefreshHero();
    }

    void RefreshHero()
    {
        if (_heroImg == null) return;
        var def = EquippedCostume(c => c.matchSprite != null);
        bool has = def != null;
        _heroImg.gameObject.SetActive(has);
        _heroName.gameObject.SetActive(has);
        if (!has) return;
        var size = def.matchSprite.rect.size;
        _heroImg.sprite = def.matchSprite;
        // One scale for everyone keeps the size difference between the characters.
        _heroImg.rectTransform.sizeDelta = size * (HeroHeight / 531f);
        _heroName.text = CharacterNames.Get(def.characterId).ToUpperInvariant();
    }

    Image MakeCircleDecor(GameObject parent, string name, Vector2 anchor, Vector2 pos, float dia, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.SetAsFirstSibling(); // butonların arkasında kalsın
        var img = go.AddComponent<Image>();
        img.sprite = UiKit.CircleSprite;
        img.color  = color;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(dia, dia);
        rt.anchoredPosition = pos;
        return img;
    }

    /// <summary>
    /// Brawl Stars üst barı: sol = [avatar+ad plakası][kupa kutusu] (iki ayrı koyu plaka),
    /// sağ = [gold][gem] para plakaları + [☰] menü (Ayarlar'ı açar).
    /// </summary>
    void BuildTopBar()
    {
        string playerName = PlayerIdentity.Get();

        // ── Profil plakası (sol-üst) → Sıralama açılır ───────────────────
        var profile = MakePlate(_mainSafe, "ProfilePlate", new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(TopBarInset, -TopBarTop), new Vector2(420, 124),
            () => { Click(); LeaderboardPanelUI.Instance?.Show(); });

        var avatarGO = new GameObject("Avatar");
        avatarGO.transform.SetParent(profile.transform, false);
        _avatarImg = avatarGO.AddComponent<Image>();
        _avatarImg.raycastTarget = false;
        var avatarRt = _avatarImg.rectTransform;
        avatarRt.anchorMin = avatarRt.anchorMax = new Vector2(0f, 0.5f);
        avatarRt.sizeDelta = new Vector2(92, 92);
        avatarRt.anchoredPosition = new Vector2(62, 0);
        _avatarInitialTxt = MakeTxt(avatarGO, "Initial", "",
            40, FontStyles.Normal, Color.white,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(92, 92), Vector2.zero);
        UiKit.BrawlText(_avatarInitialTxt);
        _avatarInitialTxt.raycastTarget = false;
        ApplyAvatarVisuals(AvatarManager.Instance?.GetSelected(), playerName);

        if (AvatarManager.Instance != null)
        {
            AvatarManager.Instance.OnAvatarChanged -= OnAvatarChangedForTopBar;
            AvatarManager.Instance.OnAvatarChanged += OnAvatarChangedForTopBar;
        }

        // Avatar ikonu yoksa plaka kuşanılı kostümün önizlemesini gösteriyor (bkz.
        // ApplyAvatarVisuals) — o yüzden gardıropta KUŞAN'a basmak da bu daireyi değiştirmeli.
        // Eskiden yalnızca menü sahnesi yeniden kurulunca güncelleniyordu.
        if (CostumeManager.Instance != null)
        {
            CostumeManager.Instance.OnCostumeEquipped -= OnCostumeEquippedForTopBar;
            CostumeManager.Instance.OnCostumeEquipped += OnCostumeEquippedForTopBar;
        }

        // Avatar köşesinde küçük "düzenle" rozeti — kendi Button/raycast hedefi, plakanın geri
        // kalanı (Sıralama açan tıklama) etkilenmez, yalnızca bu küçük alan avatar seçiciyi açar.
        var editBadgeGO = new GameObject("btn_edit_avatar");
        editBadgeGO.transform.SetParent(avatarGO.transform, false);
        var editBadgeImg = editBadgeGO.AddComponent<Image>();
        // Görünen rozet küçük kalsın ama dokunma hedefi kit'in alt sınırını tuttursun:
        // butonun kendi Image'ı saydam ve 72 birim, içindeki daire yalnızca görsel.
        editBadgeImg.color  = new Color(0f, 0f, 0f, 0f);
        var editBadgeBtn = editBadgeGO.AddComponent<Button>();
        editBadgeBtn.targetGraphic = editBadgeImg;
        editBadgeBtn.onClick.AddListener(() => { Click(); AvatarPickerUI.Instance?.Show(); });
        UiKit.Hover(editBadgeGO);
        var editBadgeRt = editBadgeImg.rectTransform;
        editBadgeRt.anchorMin = editBadgeRt.anchorMax = new Vector2(1f, 0f);
        editBadgeRt.sizeDelta = new Vector2(UiTheme.MinTouchSize, UiTheme.MinTouchSize);
        editBadgeRt.anchoredPosition = new Vector2(10, -10);

        var badgeDotGO = new GameObject("Dot");
        badgeDotGO.transform.SetParent(editBadgeGO.transform, false);
        var badgeDot = badgeDotGO.AddComponent<Image>();
        badgeDot.sprite        = UiKit.CircleSprite;
        badgeDot.color         = UiTheme.Blue;
        badgeDot.raycastTarget = false;
        var badgeDotRt = badgeDot.rectTransform;
        badgeDotRt.anchorMin = badgeDotRt.anchorMax = new Vector2(0.5f, 0.5f);
        badgeDotRt.sizeDelta = new Vector2(38, 38);
        badgeDotRt.anchoredPosition = Vector2.zero;
        var editBadgeLbl = MakeTxt(editBadgeGO, "Lbl", "+", 26, FontStyles.Bold, Color.white,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        editBadgeLbl.raycastTarget = false;
        editBadgeLbl.rectTransform.anchorMin = Vector2.zero;
        editBadgeLbl.rectTransform.anchorMax = Vector2.one;
        editBadgeLbl.rectTransform.offsetMin = editBadgeLbl.rectTransform.offsetMax = Vector2.zero;

        var nameTxt = MakeTxt(profile, "Name", playerName, 32, FontStyles.Normal, NameBlue,
            TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(250, 50), new Vector2(250, 18));
        UiKit.BrawlText(nameTxt);
        nameTxt.overflowMode = TextOverflowModes.Ellipsis;

        BuildLevelRow(profile);

        // ── Kupa kutusu (profilin sağında) → Sıralama açılır ─────────────
        var trophyPlate = MakePlate(_mainSafe, "TrophyPlate", new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(TopBarInset + 440, -TopBarTop), new Vector2(430, 88),
            () => { Click(); LeaderboardPanelUI.Instance?.Show(); });

        MakeTrophyGlyph(trophyPlate, new Vector2(38, 0), 44f);

        int trophies = CosmicRumble.Cloud.LeaderboardManager.Instance != null
            ? CosmicRumble.Cloud.LeaderboardManager.Instance.Trophies : 0;
        var trophyNum = MakeTxt(trophyPlate, "Count", trophies.ToString(), 30, FontStyles.Normal, AccGold,
            TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(90, 40), new Vector2(115, 0));
        UiKit.BrawlText(trophyNum);
        // Lig adı sayının SAĞINDA, aynı satırda (tasarım: "🏆 830 Gold League").
        _trophyText = MakeTxt(trophyPlate, "League",
            CosmicRumble.Cloud.LeaderboardManager.GetLeagueName(trophies), 25, FontStyles.Normal,
            TextDim, TextAlignmentOptions.Left,
            new Vector2(0f, 0.5f), new Vector2(250, 34), new Vector2(285, 0));
        _trophyText.textWrappingMode = TextWrappingModes.NoWrap;
        _trophyText.overflowMode       = TextOverflowModes.Ellipsis;

        // ── Sağ-üst: ☰ menü (Ayarlar) + para plakaları ───────────────────
        var menuBtn = MakePlate(_mainSafe, "MenuBtn", new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-TopBarInset, -TopBarTop), new Vector2(92, 92),
            () => { Click(); SetDrawer(true); });
        for (int i = 0; i < 3; i++)
        {
            var bar = new GameObject($"Bar{i}");
            bar.transform.SetParent(menuBtn.transform, false);
            var barImg = bar.AddComponent<Image>();
            barImg.sprite = UiKit.RoundedSprite;
            barImg.type = Image.Type.Sliced;
            barImg.pixelsPerUnitMultiplier = 4f;
            barImg.color = Color.white;
            barImg.raycastTarget = false;
            var barRt = barImg.rectTransform;
            barRt.anchorMin = barRt.anchorMax = new Vector2(0.5f, 0.5f);
            barRt.sizeDelta = new Vector2(40, 6);
            barRt.anchoredPosition = new Vector2(0, 14 - i * 14);
        }

        _gemText  = BuildCurrencyChip("GemChip",  new Vector2(-(TopBarInset + 108), -TopBarTop), GemChipColor, AccBlue);
        _goldText = BuildCurrencyChip("GoldChip", new Vector2(-(TopBarInset + 334), -TopBarTop), GoldChipColor, AccGold);
        RefreshCurrencyChips();
        if (CurrencyManager.Instance != null)
            CurrencyManager.Instance.OnCurrencyChanged += OnCurrencyChangedForTopBar;
    }

    /// <summary>Koyu, hafif eğik Brawl plakası — üst bar ve raylardaki temel yüzey.</summary>
    GameObject MakePlate(GameObject parent, string name, Vector2 anchor, Vector2 pivot,
                         Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction callback)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = PlateDark;
        UiKit.Round(img, 1.2f);
        UiKit.Skew(img, 0.07f);
        UiKit.Shadow(go, 4f, 0.5f);

        if (callback != null)
        {
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = UiKit.ButtonColors(PlateDark);
            btn.onClick.AddListener(callback);
            UiKit.Press(go, 0.96f);
            UiKit.Hover(go);
        }

        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return go;
    }

    /// <summary>Plaka içinde küçük renkli ikon dairesi (art asset'i yok — harfli rozet).</summary>
    void MakeIconCircle(GameObject parent, Color color, string letter, Vector2 pos, float dia = 34f)
    {
        var go = new GameObject("Icon");
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.sprite = UiKit.CircleSprite;
        img.color = color;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(dia, dia);
        rt.anchoredPosition = pos;

        var lbl = MakeTxt(go, "Lbl", letter, (int)(dia * 0.5f), FontStyles.Normal, Color.white,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(dia, dia), Vector2.zero);
        UiKit.BrawlText(lbl);
        lbl.raycastTarget = false;
    }

    void MakeIconPicture(GameObject parent, Sprite picture, Vector2 pos, float size)
    {
        var go = new GameObject("Icon");
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.sprite = picture;
        img.preserveAspect = true;
        img.raycastTarget  = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = pos;
    }

    static readonly Color GoldChipColor = UiTheme.GoldChip;
    static readonly Color GemChipColor  = UiTheme.GemChip;
    TextMeshProUGUI _goldText, _gemText, _trophyText;

    TextMeshProUGUI BuildCurrencyChip(string name, Vector2 pos, Color accent, Color plusColor)
    {
        var chip = MakePlate(_mainSafe, name, new Vector2(1f, 1f), new Vector2(1f, 1f),
            pos, new Vector2(210, 72),
            () => { Click(); ShopPanelUI.Instance?.Show(); });

        UiKit.CurrencyIcon(chip, plusColor != AccGold, new Vector2(0f, 0.5f), new Vector2(34, 0), 42f);

        var txt = MakeTxt(chip, "Value", "0", 29, FontStyles.Normal, TextPrimary,
            TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(96, 38), new Vector2(110, 0));
        UiKit.BrawlText(txt);

        // Tasarımdaki kare "+" rozeti: çipin tamamı zaten Market'i açıyor, bu yalnızca
        // "buradan para eklenir" işareti — kendi butonu yok, aksi halde aynı eylemi iki
        // ayrı dokunma hedefi açardı ve buton denetimi de iki kez sayardı.
        var plusGO = new GameObject("Plus");
        plusGO.transform.SetParent(chip.transform, false);
        var plusImg = plusGO.AddComponent<Image>();
        plusImg.color = plusColor;
        UiKit.Round(plusImg, 2.4f);
        plusImg.raycastTarget = false;
        var plusRt = plusImg.rectTransform;
        plusRt.anchorMin = plusRt.anchorMax = new Vector2(1f, 0.5f);
        plusRt.sizeDelta = new Vector2(44, 44);
        plusRt.anchoredPosition = new Vector2(-30, 0);
        var plusLbl = MakeTxt(plusGO, "Lbl", "+", 26, FontStyles.Bold,
            plusColor == AccGold ? PlateInk : Color.white,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(44, 44), Vector2.zero);
        plusLbl.raycastTarget = false;
        return txt;
    }

    /// <summary>Kupa kadehi — ikon art'ı yok, üç ilkelden çiziliyor (kâse + sap + taban).</summary>
    void MakeTrophyGlyph(GameObject parent, Vector2 pos, float size)
    {
        var root = new GameObject("TrophyGlyph");
        root.transform.SetParent(parent.transform, false);
        var rootRt = root.AddComponent<RectTransform>();
        rootRt.anchorMin = rootRt.anchorMax = new Vector2(0f, 0.5f);
        rootRt.sizeDelta = new Vector2(size, size);
        rootRt.anchoredPosition = pos;

        AddShape(root, "Cup",  UiKit.CircleSprite,  AccGold, new Vector2(size * 0.72f, size * 0.46f), new Vector2(0, size * 0.18f));
        AddShape(root, "Stem", UiKit.RoundedSprite, AccGold, new Vector2(size * 0.14f, size * 0.20f), new Vector2(0, -size * 0.12f));
        AddShape(root, "Base", UiKit.RoundedSprite, AccGold, new Vector2(size * 0.48f, size * 0.12f), new Vector2(0, -size * 0.28f));
    }

    /// <summary>Tek parça ilkel şekil — glyph'ler (kupa, tişört, sepet ...) bundan kuruluyor.</summary>
    Image AddShape(GameObject parent, string name, Sprite sprite, Color color, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        if (sprite == UiKit.RoundedSprite) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 3f; }
        img.color = color;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return img;
    }

    /// <summary>Profil plakasındaki "LV n" + deneyim çubuğu satırı (tasarım 04).</summary>
    void BuildLevelRow(GameObject profile)
    {
        var progress = PlayerLevelManager.Instance != null
            ? PlayerLevelManager.Instance.GetProgress()
            : new PlayerProgressData { currentLevel = 1, levelProgress = 0f };

        var lvl = MakeTxt(profile, "Level", "LV " + progress.currentLevel, 23, FontStyles.Normal,
            TextDim, TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(84, 30), new Vector2(170, -20));
        lvl.raycastTarget = false;

        var trackGO = new GameObject("XPTrack");
        trackGO.transform.SetParent(profile.transform, false);
        var trackImg = trackGO.AddComponent<Image>();
        trackImg.color = XpTrack;
        UiKit.Round(trackImg, 3f);
        trackImg.raycastTarget = false;
        var trackRt = trackImg.rectTransform;
        trackRt.anchorMin = trackRt.anchorMax = new Vector2(0f, 0.5f);
        trackRt.pivot     = new Vector2(0f, 0.5f);
        trackRt.sizeDelta = new Vector2(180, 18);
        trackRt.anchoredPosition = new Vector2(218, -20);

        var fillGO = new GameObject("XPFill");
        fillGO.transform.SetParent(trackGO.transform, false);
        var fillImg = fillGO.AddComponent<Image>();
        fillImg.color = Color.white;
        UiKit.Round(fillImg, 3f);
        UiKit.Gradient(fillImg, XpFillTop, XpFillBot);
        fillImg.raycastTarget = false;
        var fillRt = fillImg.rectTransform;
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(Mathf.Clamp01(progress.levelProgress), 1f);
        fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
    }

    void RefreshCurrencyChips()
    {
        var cm = CurrencyManager.Instance;
        if (cm == null) return;
        if (_goldText) _goldText.text = cm.Get(CurrencyType.Gold).ToString();
        if (_gemText)  _gemText.text  = cm.Get(CurrencyType.Gem).ToString();
    }

    void OnCurrencyChangedForTopBar(CurrencyType type, long newBalance)
    {
        if (type == CurrencyType.Gold && _goldText) _goldText.text = newBalance.ToString();
        if (type == CurrencyType.Gem  && _gemText)  _gemText.text  = newBalance.ToString();
    }

    void OnDestroy()
    {
        if (CurrencyManager.Instance != null)
            CurrencyManager.Instance.OnCurrencyChanged -= OnCurrencyChangedForTopBar;
        if (AvatarManager.Instance != null)
            AvatarManager.Instance.OnAvatarChanged -= OnAvatarChangedForTopBar;
        if (CostumeManager.Instance != null)
            CostumeManager.Instance.OnCostumeEquipped -= OnCostumeEquippedForTopBar;
    }

    /// <summary>Avatar seçici içindeyken bile üst bardaki daireyi canlı günceller — panel yeniden
    /// kurulmadan (menü sahnesi reload olmadan) seçim anında yansır.</summary>
    void OnAvatarChangedForTopBar(AvatarDefinition def) => ApplyAvatarVisuals(def, PlayerIdentity.Get());

    /// <summary>Gardıropta kostüm kuşanılınca üst bardaki avatar anında yenilenir.</summary>
    void OnCostumeEquippedForTopBar(CostumeDefinition _)
    {
        ApplyAvatarVisuals(AvatarManager.Instance?.GetSelected(), PlayerIdentity.Get());
        RefreshHero();
    }

    void ApplyAvatarVisuals(AvatarDefinition def, string fallbackName)
    {
        if (_avatarImg == null || _avatarInitialTxt == null) return;

        // Avatar ikonu yoksa kusanili kostumun onizlemesi kullanilir: tasarim 04'te profil
        // plakasinda gercek bir portre var, harf rozeti oranin en zayif noktasiydi.
        var sprite = def != null && def.icon != null ? def.icon : EquippedCostumeSprite();
        bool hasIcon = sprite != null;
        if (hasIcon)
        {
            _avatarImg.sprite = sprite;
            _avatarImg.type   = Image.Type.Simple;
            _avatarImg.preserveAspect = true;
            _avatarImg.color  = Color.white;
        }
        else
        {
            _avatarImg.sprite = UiKit.RoundedSprite;
            _avatarImg.type   = Image.Type.Sliced;
            _avatarImg.pixelsPerUnitMultiplier = 1.6f;
            _avatarImg.color  = def != null ? def.placeholderColor : AccBlue;
        }

        string letter = def != null && !string.IsNullOrEmpty(def.displayName)
            ? def.displayName.Substring(0, 1).ToUpperInvariant()
            : (!string.IsNullOrEmpty(fallbackName) ? fallbackName.Substring(0, 1).ToUpperInvariant() : "?");
        _avatarInitialTxt.text = hasIcon ? "" : letter;
    }

    /// <summary>Preview sprite of the equipped character costume (null when there is none).</summary>
    Sprite EquippedCostumeSprite() => EquippedCostume(c => c.previewSprite != null)?.previewSprite;

    /// <summary>Equipped character costume that passes the check, else the first owned one that does.</summary>
    static CostumeDefinition EquippedCostume(System.Predicate<CostumeDefinition> usable)
    {
        var cm = CostumeManager.Instance;
        if (cm == null) return null;
        var equipped = cm.GetEquipped(CostumeType.Character);
        if (equipped != null && usable(equipped)) return equipped;

        var db = Resources.Load<CostumeDatabase>("Economy/CostumeDatabase");
        if (db == null) return null;
        foreach (var def in db.allCostumes)
            if (def != null && usable(def) && cm.IsOwned(def.costumeId)) return def;
        return null;
    }

    /// <summary>
    /// Brawl Stars ray düzeni (ekran görüntülerinden birebir):
    /// - Sol kolon (koleksiyon tarafı): MARKET (sarı, DÜKKAN karşılığı) + BAŞARIMLAR (koyu).
    /// - Alt-sol: GÖREVLER (BS'nin quest slotu).
    /// - Sağ kolon (sosyal taraf): SIRALAMA + YEREL MAÇ (koyu plakalar).
    /// Ayarlar üst-sağdaki ☰ menüde; ÇIKIŞ butonu yok.
    /// Tüm plakalar: koyu füme + solda renkli ikon rozeti + beyaz konturlu yazı.
    /// </summary>
    void BuildLeftRail()
    {
        var size = new Vector2(RailW, RailH);

        MakeRailTile("btn_wardrobe", Loc.T("WARDROBE"), 0, size, PlateDark, PlateEdge, AccPurple,
            RailGlyph.Wardrobe, () => { Click(); WardrobePanelUI.Instance?.Show(); });
        MakeRailTile("btn_shop", Loc.T("SHOP"), 1, size, BrawlYellow, YellowEdge, PlateInk,
            RailGlyph.Shop, () => { Click(); ShopPanelUI.Instance?.Show(); });
        MakeRailTile("btn_social", Loc.T("SOCIAL"), 2, size, PlateDark, PlateEdge, AccCyan,
            RailGlyph.Social, () => { Click(); SocialPanelUI.Instance?.Show(); });
        _questsTile = MakeRailTile("btn_quests", Loc.T("QUESTS"), 3, size, PlateDark, PlateEdge, AccGreen,
            RailGlyph.Quests, () => { Click(); QuestsPanelUI.Instance?.Show(); });

        RefreshQuestBadge();

        // Sag tarafta kalici buton yok - ikincil her sey menu cekmecesinde.
    }

    enum RailGlyph { Wardrobe, Shop, Social, Quests }

    GameObject _questsTile;

    /// <summary>
    /// Tasarim 04'teki sol kolon kutusu: ust yarida ikon, alt yarida etiket. Onceki hali
    /// genis yatik pill + solda harf rozetiydi, tasarimda kare kutu ve gercek ikon var.
    /// </summary>
    GameObject MakeRailTile(string name, string label, int index, Vector2 size,
                            Color plateColor, Color edgeColor, Color glyphColor,
                            RailGlyph glyph, UnityEngine.Events.UnityAction callback)
    {
        var go = new GameObject(name);
        go.transform.SetParent(_mainSafe.transform, false);
        var edgeImg = go.AddComponent<Image>();
        edgeImg.color = edgeColor;
        UiKit.Round(edgeImg, 1.2f);
        UiKit.Shadow(go, 5f, 0.45f);
        var rt = edgeImg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot     = new Vector2(0f, 1f);
        rt.sizeDelta = size;
        rt.anchoredPosition = new Vector2(RailInset, -(RailTop + index * (size.y + RailGap)));

        var faceGO = new GameObject("Face");
        faceGO.transform.SetParent(go.transform, false);
        var faceImg = faceGO.AddComponent<Image>();
        faceImg.color = plateColor;
        UiKit.Round(faceImg, 1.2f);
        var frt = faceImg.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(0, 12);   // tasarim: 6px alt kenar
        frt.offsetMax = Vector2.zero;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = faceImg;
        btn.colors = UiKit.ButtonColors(plateColor);
        btn.onClick.AddListener(callback);
        UiKit.Press(go);
        UiKit.Hover(go);

        MakeRailGlyph(faceGO, glyph, glyphColor, new Vector2(0, 22), 44f);

        var txt = MakeTxt(faceGO, "Label", label, 29, FontStyles.Normal,
            plateColor == BrawlYellow ? PlateInk : TextPrimary,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(size.x - 12, 36),
            new Vector2(0, -28));
        UiKit.BrawlText(txt);
        txt.overflowMode  = TextOverflowModes.Ellipsis;
        txt.raycastTarget = false;
        return go;
    }

    /// <summary>Menu ikonlari - ikon art'i yok, her biri birkac yuvarlak dikdortgen/daireden.</summary>
    void MakeRailGlyph(GameObject parent, RailGlyph glyph, Color color, Vector2 pos, float size)
    {
        var root = new GameObject("Glyph");
        root.transform.SetParent(parent.transform, false);
        var rootRt = root.AddComponent<RectTransform>();
        rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
        rootRt.sizeDelta = new Vector2(size, size);
        rootRt.anchoredPosition = pos;

        switch (glyph)
        {
            case RailGlyph.Wardrobe:  // tisort: govde + iki kol
                AddShape(root, "Body",    UiKit.RoundedSprite, color, new Vector2(size * 0.46f, size * 0.60f), new Vector2(0, -size * 0.08f));
                AddShape(root, "SleeveL", UiKit.RoundedSprite, color, new Vector2(size * 0.20f, size * 0.30f), new Vector2(-size * 0.30f, size * 0.14f));
                AddShape(root, "SleeveR", UiKit.RoundedSprite, color, new Vector2(size * 0.20f, size * 0.30f), new Vector2( size * 0.30f, size * 0.14f));
                break;
            case RailGlyph.Shop:      // sepet: govde + sap + iki teker
                AddShape(root, "Basket", UiKit.RoundedSprite, color, new Vector2(size * 0.62f, size * 0.34f), new Vector2(size * 0.04f, 0f));
                AddShape(root, "Handle", UiKit.RoundedSprite, color, new Vector2(size * 0.26f, size * 0.08f), new Vector2(-size * 0.30f, size * 0.24f));
                AddShape(root, "WheelL", UiKit.CircleSprite,  color, new Vector2(size * 0.14f, size * 0.14f), new Vector2(-size * 0.14f, -size * 0.28f));
                AddShape(root, "WheelR", UiKit.CircleSprite,  color, new Vector2(size * 0.14f, size * 0.14f), new Vector2( size * 0.20f, -size * 0.28f));
                break;
            case RailGlyph.Social:    // iki kisi: iki bas + iki omuz
                AddShape(root, "HeadL", UiKit.CircleSprite,  color, new Vector2(size * 0.26f, size * 0.26f), new Vector2(-size * 0.18f, size * 0.20f));
                AddShape(root, "HeadR", UiKit.CircleSprite,  color, new Vector2(size * 0.26f, size * 0.26f), new Vector2( size * 0.18f, size * 0.20f));
                AddShape(root, "BodyL", UiKit.RoundedSprite, color, new Vector2(size * 0.36f, size * 0.24f), new Vector2(-size * 0.18f, -size * 0.16f));
                AddShape(root, "BodyR", UiKit.RoundedSprite, color, new Vector2(size * 0.36f, size * 0.24f), new Vector2( size * 0.18f, -size * 0.16f));
                break;
            case RailGlyph.Quests:    // pano: kagit + uc satir
                AddShape(root, "Sheet", UiKit.RoundedSprite, color,     new Vector2(size * 0.56f, size * 0.70f), Vector2.zero);
                AddShape(root, "Line1", UiKit.RoundedSprite, PlateDark, new Vector2(size * 0.32f, size * 0.07f), new Vector2(0,  size * 0.16f));
                AddShape(root, "Line2", UiKit.RoundedSprite, PlateDark, new Vector2(size * 0.32f, size * 0.07f), Vector2.zero);
                AddShape(root, "Line3", UiKit.RoundedSprite, PlateDark, new Vector2(size * 0.32f, size * 0.07f), new Vector2(0, -size * 0.16f));
                break;
        }
    }

    /// <summary>Acik (henuz tamamlanmamis) gunluk+haftalik+aylik gorev sayisi.</summary>
    int CountOpenQuests()
    {
        var qm = QuestManager.Instance;
        if (qm == null) return 0;

        int open = 0;
        foreach (var q in qm.GetActiveDailyQuests())  if (q != null && !qm.IsCompleted(q.questId)) open++;
        foreach (var q in qm.GetActiveWeeklyQuests()) if (q != null && !qm.IsCompleted(q.questId)) open++;
        var monthly = qm.GetActiveMonthlyQuest();
        if (monthly != null && !qm.IsCompleted(monthly.questId)) open++;
        return open;
    }

    /// <summary>Tasarimdaki yesil sayac rozeti - acik gorev yoksa hic olusturulmaz.</summary>
    void RefreshQuestBadge()
    {
        if (_questsTile == null) return;

        int open = CountOpenQuests();
        var existing  = _questsTile.transform.Find("Badge");
        if (open <= 0)
        {
            if (existing != null) Destroy(existing.gameObject);
            return;
        }

        GameObject badge;
        if (existing != null) badge = existing.gameObject;
        else
        {
            badge = new GameObject("Badge");
            badge.transform.SetParent(_questsTile.transform, false);
            var img = badge.AddComponent<Image>();
            img.sprite        = UiKit.CircleSprite;
            img.color         = AccGreen;
            img.raycastTarget = false;
            var brt = img.rectTransform;
            brt.anchorMin = brt.anchorMax = new Vector2(1f, 1f);
            brt.sizeDelta = new Vector2(48, 48);
            brt.anchoredPosition = new Vector2(-6, 8);
            var lbl = MakeTxt(badge, "Lbl", "", 24, FontStyles.Normal, Color.white,
                TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(48, 48), Vector2.zero);
            UiKit.BrawlText(lbl);
            lbl.raycastTarget = false;
        }
        var text = badge.GetComponentInChildren<TextMeshProUGUI>();
        if (text != null) text.text = open.ToString();
    }

    // ── ☰ Çekmece (Brawl Stars'ın sağdan açılan menüsü) ──────────────────────
    GameObject    _drawerRoot;
    RectTransform _drawerCol;
    Coroutine     _drawerAnim;

    const float DrawerW    = 480f;
    const float DrawerX    = -44f;   // the close button overhangs the card, so the card stops short of the edge
    const float DrawerItem = 106f;
    const float DrawerHead = 92f;
    const float DrawerFoot = 52f;

    /// <summary>
    /// Sağdan kayarak açılan ikincil menü: AYARLAR / SIRALAMA / YEREL MAÇ / HESAP.
    /// ☰ butonu açar-kapar; dışına tıklamak kapatır (BS ekran görüntüsündeki çekmecenin karşılığı).
    /// </summary>
    void BuildDrawer()
    {
        _drawerRoot = new GameObject("Drawer");
        _drawerRoot.transform.SetParent(_mainPanel.transform, false);
        var rootRt = _drawerRoot.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;

        // Dışına tıklayınca kapat — hafif karartma
        var dimGO = new GameObject("Dim");
        dimGO.transform.SetParent(_drawerRoot.transform, false);
        var dimImg = dimGO.AddComponent<Image>();
        dimImg.color = new Color(0f, 0f, 0f, 0.60f);
        var dimRt = dimImg.rectTransform;
        dimRt.anchorMin = Vector2.zero; dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = dimRt.offsetMax = Vector2.zero;
        var dimBtn = dimGO.AddComponent<Button>();
        dimBtn.targetGraphic = dimImg;
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(() => SetDrawer(false));

        // Sag kolon — tasarim 05'te cekmece bir kart: "MENU" basligi, kose X'i ve altta
        // surum satiri. Onceden basliksiz/kartsiz serbest bir plaka kolonuydu ve kolon
        // yuksekligi ogeleri tasidigi icin en alttaki satirlar PLAY kumesinin uzerine
        // biniyordu.
        // Karartma tum ekrani kaplar (gezinme cubugunun altini da), kolon ise guvenli alanda
        // durur: X butonu kartin disina tastigi icin cubuga denk gelince yarisi kayboluyordu.
        var safeGO = new GameObject("SafeArea", typeof(RectTransform));
        safeGO.transform.SetParent(_drawerRoot.transform, false);
        var safeRt = (RectTransform)safeGO.transform;
        safeRt.anchorMin = Vector2.zero; safeRt.anchorMax = Vector2.one;
        safeRt.offsetMin = safeRt.offsetMax = Vector2.zero;
        safeGO.AddComponent<SafeArea>();

        var colGO = new GameObject("Column");
        colGO.transform.SetParent(safeGO.transform, false);
        var colImg = colGO.AddComponent<Image>();
        colImg.color = BgCard;
        UiKit.Round(colImg);
        UiKit.Shadow(colGO, 8f, 0.55f);
        UiKit.Stroke(colGO, UiTheme.Stroke);
        _drawerCol = colImg.rectTransform;
        _drawerCol.anchorMin = _drawerCol.anchorMax = new Vector2(1f, 0.5f);
        _drawerCol.pivot = new Vector2(1f, 0.5f);
        _drawerCol.sizeDelta = new Vector2(DrawerW, 4 * DrawerItem);
        // Kose X'i kartin disina tastigi icin cekmece sag kenardan 60 birim iceride durur;
        // -16'da kapatma butonunun yarisi ekranin disinda kaliyordu.
        _drawerCol.anchoredPosition = new Vector2(DrawerX, 0);

        var drawerTitle = MakeTxt(colGO, "Title", Loc.T("MENU"), 38, FontStyles.Normal, AccGold,
            TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(320, 50), new Vector2(0, -46));
        UiKit.BrawlText(drawerTitle);
        drawerTitle.raycastTarget = false;

        UiKit.CloseButton(colGO, () => SetDrawer(false), 84f);

        MakeTxt(colGO, "Version", $"{VERSION}  •  © 2025 CosmicRumble", 20, FontStyles.Normal,
            UiTheme.TextMuted, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f), new Vector2(440, 28), new Vector2(0, 28));

        var size = new Vector2(DrawerW - 56f, DrawerItem - 12f);
        int itemCount = 0;
        void Item(string nm, string label, Color icon, string letter, UnityEngine.Events.UnityAction act)
        {
            int i = itemCount++;
            MakeBrawlBtn(colGO, nm, label, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28, -DrawerHead - i * DrawerItem), size, 28, PlateDark, PlateEdge, icon, letter,
                () => { Click(); SetDrawer(false); act(); });
        }
        Item("dw_settings",     Loc.T("SETTINGS"),     new Color(0.55f, 0.58f, 0.66f, 1f), "S",
            () => OpenSettingsPanel());
        Item("dw_leaderboard",  Loc.T("LEADERBOARD"),  AccCyan, "L",
            () => LeaderboardPanelUI.Instance?.Show());
        Item("dw_achievements", Loc.T("ACHIEVEMENTS"), AccPurple, "A",
            () => AchievementsPanelUI.Instance?.Show());
        Item("dw_account",      Loc.T("ACCOUNT"),      AccGreen, "@",
            () => OpenSettingsPanel(_accountTab));
        Item("dw_training",     Loc.T("TRAINING"),     AccGold, "T",
            StartTrainingMatch);
        Item("dw_party",        Loc.T("PARTY"),         new Color(0.95f, 0.45f, 0.65f, 1f), "P",
            () => PartyLobbyPanelUI.Instance?.ShowModeSelect());
        // Yerel/bot maçı menüden kaldırılmıştı (arkadaş davetli özel lobi yerini almıştı),
        // ardından geri eklendi. Tamamen çevrimdışı bir mod (LobbyPanelUI netcode'a hiç
        // dokunmaz, doğrudan Game sahnesini yükler) — geliştirici kısayolu değil, oyuncuya
        // açık bir mod, o yüzden etiketinde artık (DEV) yok.
        Item("dw_botmatch",     Loc.T("BOT MATCH"), AccBlue, "B",
            () => LobbyPanelUI.Instance?.Show());
        // baslik (70) + ogeler + surum satiri (48)
        _drawerCol.sizeDelta = new Vector2(DrawerW, DrawerHead + itemCount * DrawerItem + DrawerFoot);

        _drawerRoot.SetActive(false);
    }

    /// <summary>
    /// Antrenman modu: 2 pasif bot (asla hareket/ateş etmez — sadece nişan tahtası; bkz.
    /// LobbyData.IsTraining + GameInitializer + TurnManager.isTrainingMode) ile doğrudan
    /// Game sahnesini açar. Lobi ekranı yok — pratik amaçlı, tek tıkla başlar.
    /// </summary>
    void StartTrainingMatch()
    {
        LobbyData.IsTraining  = true;
        LobbyData.BotCount    = 2;
        LobbyData.MapName     = "CosmicArena";
        LobbyData.SelectedMode = CosmicRumble.Data.GameModeType.Duel1v1;

        GameConfig.Instance?.Save();

        if (SceneFader.Instance != null) SceneFader.Instance.FadeToScene(SceneNames.Game);
        else                             SceneManager.LoadScene(SceneNames.Game);
    }

    void SetDrawer(bool open)
    {
        if (_drawerRoot == null) return;
        if (open == _drawerRoot.activeSelf) { if (!open) return; }
        if (_drawerAnim != null) StopCoroutine(_drawerAnim);
        if (open)
        {
            _drawerRoot.SetActive(true);
            _drawerAnim = StartCoroutine(SlideDrawer(DrawerW, DrawerX, deactivateAfter: false));
        }
        else if (_drawerRoot.activeSelf)
        {
            _drawerAnim = StartCoroutine(SlideDrawer(DrawerX, DrawerW, deactivateAfter: true));
        }
    }

    System.Collections.IEnumerator SlideDrawer(float fromX, float toX, bool deactivateAfter)
    {
        const float dur = 0.14f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            k = 1f - (1f - k) * (1f - k); // ease-out
            _drawerCol.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, k), _drawerCol.anchoredPosition.y);
            yield return null;
        }
        _drawerCol.anchoredPosition = new Vector2(toX, _drawerCol.anchoredPosition.y);
        if (deactivateAfter) _drawerRoot.SetActive(false);
        _drawerAnim = null;
    }

    /// <summary>
    /// Alt bölge, Brawl Stars düzeni: alt-orta = mod/harita plakası (koyu, bilgi),
    /// alt-sağ = BÜYÜK SARI OYNA (beyaz konturlu yazı + içinde küçük alt satır).
    /// </summary>
    void BuildPlayCluster()
    {
        // ── Mod cipi: PLAY'in hemen ustunde, onunla ayni sag kenara hizali (tasarim 04).
        // Onceden alt-ortadaydi; orada acilan panellerin alt buton satiriyla cakisiyordu.
        var mode = MakePlate(_mainSafe, "ModePlate", new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-PlayInset, PlayBottom + PlayH + 24), new Vector2(440, 108),
            () => { Click(); OnlineLobbyPanelUI.Instance?.Show(); });
        var modeTitle = MakeTxt(mode, "Title", Loc.T("QUICK MATCH"), 32, FontStyles.Normal, AccGold,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(400, 40), new Vector2(0, 18));
        UiKit.BrawlText(modeTitle);
        modeTitle.raycastTarget = false;
        var modeSub = MakeTxt(mode, "Sub", Loc.T("Ranked  •  Win +30 Trophies"), 25, FontStyles.Normal,
            TextDim, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(400, 32), new Vector2(0, -22));
        modeSub.raycastTarget = false;

        // ── Alt-sağ: BÜYÜK SARI OYNA ─────────────────────────────────────
        var go = new GameObject("btn_play_big");
        go.transform.SetParent(_mainSafe.transform, false);
        var edgeImg = go.AddComponent<Image>();
        edgeImg.color = YellowEdge;
        UiKit.Round(edgeImg);
        UiKit.Skew(edgeImg, 0.07f);
        UiKit.Shadow(go, 6f, 0.50f);
        var rt = edgeImg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.sizeDelta = new Vector2(PlayW, PlayH);
        rt.anchoredPosition = new Vector2(-PlayInset, PlayBottom);

        var faceGO = new GameObject("Face");
        faceGO.transform.SetParent(go.transform, false);
        var faceImg = faceGO.AddComponent<Image>();
        faceImg.color = Color.white;
        UiKit.Round(faceImg);
        UiKit.Skew(faceImg, 0.07f);
        UiKit.Gradient(faceImg, new Color(1.00f, 0.86f, 0.22f, 1f), new Color(0.96f, 0.70f, 0.05f, 1f));
        var frt = faceImg.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(0, 22);   // tasarim: 11px alt kenar
        frt.offsetMax = Vector2.zero;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = faceImg;
        btn.colors = UiKit.ButtonColors(Color.white);
        // Mod plakasından farklı olarak burada paneli açmakla yetinmiyoruz — hızlı eşleşmeyi
        // direkt başlatıyoruz (oyuncu ortadaki plakadan modu inceleyebilir, ama OYNA'ya basınca
        // ekstra bir "OYNA" tıklaması daha istemiyoruz).
        btn.onClick.AddListener(() => { Click(); OnlineLobbyPanelUI.Instance?.ShowAndStartQuickMatch(); });
        UiKit.Pulse(go); // tek birincil eylem: sürekli çok hafif nefes (Press ile çakışmasın diye Press yok)
        UiKit.Hover(go);

        // The mode plate above already names the mode, so the one primary button says only PLAY.
        // Tasarimda etiket sari zemin uzerinde KOYU yaziyor (beyaz konturlu beyaz yazi
        // sari plakada okunmuyordu).
        var mainLbl = MakeTxt(faceGO, "Label", Loc.T("PLAY"), 104, FontStyles.Normal, PlateInk,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(560, 130), Vector2.zero);
        UiKit.BrawlText(mainLbl);
        mainLbl.raycastTarget = false;
    }

    /// <summary>
    /// Brawl Stars ray butonu: koyu (veya sarı) eğik plaka + koyu alt kenar + solda renkli
    /// ikon rozeti + beyaz konturlu yazı.
    /// </summary>
    void MakeBrawlBtn(GameObject parent, string name, string label,
                      Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize,
                      Color plateColor, Color edgeColor, Color iconColor, string iconLetter,
                      UnityEngine.Events.UnityAction callback)
    {
        // Kök = alt kenar (alt 5px görünür)
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var edgeImg = go.AddComponent<Image>();
        edgeImg.color = edgeColor;
        UiKit.Round(edgeImg, 1.2f);
        UiKit.Skew(edgeImg, 0.07f);
        UiKit.Shadow(go, 4f, 0.5f);
        var rt = edgeImg.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        // Yüz plakası
        var faceGO = new GameObject("Face");
        faceGO.transform.SetParent(go.transform, false);
        var faceImg = faceGO.AddComponent<Image>();
        faceImg.color = plateColor;
        UiKit.Round(faceImg, 1.2f);
        UiKit.Skew(faceImg, 0.07f);
        var frt = faceImg.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(0, 5);
        frt.offsetMax = Vector2.zero;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = faceImg;
        btn.colors = UiKit.ButtonColors(plateColor);
        btn.onClick.AddListener(callback);
        UiKit.Press(go);
        UiKit.Hover(go);

        // İkon rozeti
        if (!string.IsNullOrEmpty(iconLetter))
        {
            var picture = Resources.Load<Sprite>("UI/Icons/" + name);
            if (picture != null) MakeIconPicture(faceGO, picture, new Vector2(52, 0), 62f);
            else                 MakeIconCircle(faceGO, iconColor, iconLetter, new Vector2(52, 0), 54f);
        }

        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(faceGO.transform, false);
        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.text      = label;
        txt.fontSize  = fontSize;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color     = TextPrimary;
        UiKit.BrawlText(txt);
        txt.overflowMode = TextOverflowModes.Ellipsis;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(string.IsNullOrEmpty(iconLetter) ? 8 : 88, 0);
        trt.offsetMax = new Vector2(-8, 0);
    }

    // ────────────────────────────────────────────────────────────────────────
    //  SETTINGS PANEL
    // ────────────────────────────────────────────────────────────────────────

    // BS ayarlar ekranı paleti (2. referans görüntü): parlak mavi zemin + mavi plakalar
    static readonly Color SettingsBg    = UiTheme.SettingsTop;
    static readonly Color SettingsBgBot = UiTheme.SettingsBot;
    static readonly Color SettingsBtn   = UiTheme.BlueEdge;
    static readonly Color SettingsCard  = UiTheme.SettingsCard;
    static readonly Color SliderTrack   = UiTheme.SliderTrack;

    void BuildSettingsPanel()
    {
        // Tam ekran parlak mavi zemin (Brawl Stars ayarlar ekranı gibi) + soluk desen
        var backdropGO  = new GameObject("SettingsCard");
        backdropGO.transform.SetParent(_settingsPanel.transform, false);
        var backdropImg = backdropGO.AddComponent<Image>();
        backdropImg.color = Color.white;
        UiKit.Gradient(backdropImg, SettingsBg, SettingsBgBot);
        var backdropRt  = backdropImg.rectTransform;
        backdropRt.anchorMin = Vector2.zero;
        backdropRt.anchorMax = Vector2.one;
        backdropRt.offsetMin = backdropRt.offsetMax = Vector2.zero;
        BuildPattern(backdropGO, 26);

        // Baslik satiri (tasarim 06): solda "← Back" plakasi + sola yasli SETTINGS,
        // sagda sekme satiri. Onceden baslik ortadaydi, sekmeler ortada, BACK/OK altta.
        MakeSettingsButton(_settingsPanel, "btn_back", "\u2190 " + Loc.T("BACK"),
            SettingsBtn, new Vector2(SetInset + 100, -SetTop), () => { Click(); ShowPanel(_mainPanel); },
            new Vector2(200, SettingsCtlH), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f));

        var hdr = MakeTxt(_settingsPanel, "hdr_settings", Loc.T("SETTINGS"), 46, FontStyles.Normal, Color.white,
            TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(420, 60),
            new Vector2(SetInset + 440, -SetTop));
        UiKit.BrawlText(hdr);

        // Sürüm — alt köşe (footer kaldırıldı, buraya taşındı)
        MakeTxt(_settingsPanel, "Version", $"{VERSION}  •  © 2025 CosmicRumble", 18, FontStyles.Normal,
            new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f), new Vector2(460, 26), new Vector2(0, 18));

        // Yasal link — tüm sekmelerde görünür (tab içeriği değil, panel geneli footer)
        MakeLinkText(_settingsPanel, "lbl_privacy", Loc.T("Privacy Policy"), new Vector2(0, 68),
            () => Application.OpenURL(LegalLinks.PrivacyPolicyUrl));

        // ── Sekme satiri — sag ust, aktif sekme altin plaka ─────────────────
        // Mobilde tuş ataması yok (klavye ve Esc yok, "Press a key…" durumu çıkmaz sokak):
        // CONTROLS sekmesi hiç kurulmaz, kalan üç sekme sağa kayar.
#if UNITY_ANDROID || UNITY_IOS
        _tabAudio    = MakeTabBtn("tab_audio",    Loc.T("AUDIO"),    -(SetInset + 2 * SetTabStep), -SetTop, () => ShowSettingsTab(_audioTab));
        _tabGraphics = MakeTabBtn("tab_graphics", Loc.T("GRAPHICS"), -(SetInset + SetTabStep), -SetTop, () => ShowSettingsTab(_graphicsTab));
        _tabAccount  = MakeTabBtn("tab_account",  Loc.T("ACCOUNT"),  -SetInset, -SetTop, () => ShowSettingsTab(_accountTab));
#else
        _tabAudio    = MakeTabBtn("tab_audio",    Loc.T("AUDIO"),    -(SetInset + 3 * SetTabStep), -SetTop, () => ShowSettingsTab(_audioTab));
        _tabGraphics = MakeTabBtn("tab_graphics", Loc.T("GRAPHICS"), -(SetInset + 2 * SetTabStep), -SetTop, () => ShowSettingsTab(_graphicsTab));
        _tabControls = MakeTabBtn("tab_controls", Loc.T("CONTROLS"), -(SetInset + SetTabStep), -SetTop, () => ShowSettingsTab(_controlsTab));
        _tabAccount  = MakeTabBtn("tab_account",  Loc.T("ACCOUNT"),  -SetInset, -SetTop, () => ShowSettingsTab(_accountTab));
#endif

        // Sekme icerigi tasarimdaki koyu lacivert bolum kartinin uzerinde durur.
        var card = new GameObject("ContentCard");
        card.transform.SetParent(_settingsPanel.transform, false);
        var cardImg = card.AddComponent<Image>();
        cardImg.color = SettingsCard;
        UiKit.Round(cardImg, 1.1f);
        cardImg.raycastTarget = false;
        var cardRt = cardImg.rectTransform;
        cardRt.anchorMin = new Vector2(0f, 0f);
        cardRt.anchorMax = new Vector2(1f, 1f);
        cardRt.offsetMin = new Vector2(SetInset, 108);
        cardRt.offsetMax = new Vector2(-SetInset, -(SetTop + 62));
        UiKit.Stroke(card, UiTheme.Stroke, 1.1f);

        // ── Tab content containers ──────────────────────────────────────────
        _audioTab    = MakePanel(_settingsPanel, "AudioTab");
        _graphicsTab = MakePanel(_settingsPanel, "GraphicsTab");
        _controlsTab = MakePanel(_settingsPanel, "ControlsTab");
        _accountTab  = MakePanel(_settingsPanel, "AccountTab");

        BuildAudioTab(_audioTab);
        BuildGraphicsTab(_graphicsTab);
#if !UNITY_ANDROID && !UNITY_IOS
        BuildControlsTab(_controlsTab);
#endif
        BuildAccountTab(_accountTab);

        // Back/OK butonları — yan yana, sekmelerin dışında, her zaman görünür. BACK hiçbir
        // pending değişikliği uygulamadan kapatır (zaten hiçbir kontrol cfg/dile doğrudan
        // yazmıyor); OK == ApplyPendingSettings, tüm bekleyen değişiklikleri tek seferde uygular.
        MakeSettingsButton(_settingsPanel, "btn_ok", Loc.T("APPLY"),
            AccGold, new Vector2(-(SetInset + 140), 52), ApplyPendingSettings,
            new Vector2(280, SettingsCtlH), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f));

        // Rows are laid out around the centre; one scale makes every tab readable on a phone.
        foreach (var tab in new[] { _audioTab, _graphicsTab, _controlsTab, _accountTab })
            tab.transform.localScale = Vector3.one * SetTabScale;

        ShowSettingsTab(_audioTab);
    }

    const float SetTabScale = 1.25f;

    /// <summary>Ayarlar panelini açar ve tüm kontrolleri (slider/toggle/cycler/dil) güncel
    /// GameConfig/LocalizationManager değerinden yeniden tohumlar — önceki bir açılışta BACK
    /// ile bırakılmış yarım değişiklikler burada silinir.</summary>
    void OpenSettingsPanel(GameObject tab = null)
    {
        ShowPanel(_settingsPanel);
        LoadSettingsValues();
        ShowSettingsTab(tab != null ? tab : _audioTab);
    }

    /// <summary>Panel "OK" ile onaylandığında tüm bekleyen ayarları tek seferde uygular.
    /// Dil DEĞİŞİKLİĞİ en sona bırakılır çünkü LocalizationManager.SetLanguage sahneyi yeniden
    /// yüklüyor — ondan önceki adımların (Save/ApplyGraphics/ApplyVolumes) diske/motöre işlenmiş
    /// olması gerekiyor, yoksa reload'da kaybolurlar.</summary>
    void ApplyPendingSettings()
    {
        Click();

        var cfg = GameConfig.Instance;
        if (cfg != null)
        {
            cfg.MasterVolume    = _pendingMaster;
            cfg.MusicVolume     = _pendingMusic;
            cfg.SfxVolume       = _pendingSfx;
            cfg.Fullscreen      = _pendingFullscreen;
            if (_resolutionCycler != null) cfg.ResolutionIndex = _pendingResolutionIndex;
            cfg.QualityLevel    = _pendingQualityIndex;
            cfg.VSync           = _pendingVSync;
            cfg.MoveLeftKey     = _pendingMoveLeftKey;
            cfg.MoveRightKey    = _pendingMoveRightKey;
            cfg.JumpKey         = _pendingJumpKey;
            cfg.Save();
            cfg.ApplyGraphics();
            Screen.fullScreen = cfg.Fullscreen;
        }
        AudioManager.Instance?.ApplyVolumes();
        RefreshControlsLabels();

        if (LocalizationManager.Instance != null && _pendingLanguage != LocalizationManager.Instance.CurrentLanguage)
        {
            LocalizationManager.Instance.SetLanguage(_pendingLanguage); // sahne reload — buradan sonrası çalışmaz
            return;
        }

        ShowPanel(_mainPanel);
    }

    // ────────────────────────────────────────────────────────────────────────
    //  SETTINGS TABS
    // ────────────────────────────────────────────────────────────────────────

    void ShowSettingsTab(GameObject tab)
    {
        _audioTab.SetActive(tab == _audioTab);
        _graphicsTab.SetActive(tab == _graphicsTab);
        _controlsTab.SetActive(tab == _controlsTab);
        _accountTab.SetActive(tab == _accountTab);

        PaintTab(_tabAudio,    tab == _audioTab);
        PaintTab(_tabGraphics, tab == _graphicsTab);
        PaintTab(_tabControls, tab == _controlsTab);
        PaintTab(_tabAccount,  tab == _accountTab);

        if (tab == _accountTab)  RefreshAccountTab();
        if (tab == _controlsTab) RefreshControlsLabels();
    }

    void BuildAudioTab(GameObject parent)
    {
        MakeSectionTitle(parent, Loc.T("AUDIO"), 235);

        _masterSlider = MakeSliderRow(parent, Loc.T("Master Volume"), 130);
        _musicSlider  = MakeSliderRow(parent, Loc.T("Music"),          20);
        _sfxSlider    = MakeSliderRow(parent, Loc.T("Effects"),       -90);

        MakeTxt(parent, "lbl_audio_note", Loc.T("Mute switch and system volume still take priority."),
            18, FontStyles.Normal, UiTheme.LinkHover, TextAlignmentOptions.Left,
            new Vector2(0.5f, 0.5f), new Vector2(620, 28), new Vector2(0, -190));

        // Tam ekran anahtari grafik sekmesine tasindi - tasarimda ses kartinda yok
        // (ve mobilde zaten anlamsiz).
        _fsToggle = MakeToggle(parent, -400);
        _fsToggle.gameObject.SetActive(false);

        // OK'a basılana kadar sadece pending alanları güncellenir — ne cfg ne Screen ne AudioManager
        // burada dokunulur (bkz. ApplyPendingSettings).
        _masterSlider.onValueChanged.AddListener(v => _pendingMaster = v);
        _musicSlider.onValueChanged.AddListener(v  => _pendingMusic  = v);
        _sfxSlider.onValueChanged.AddListener(v    => _pendingSfx    = v);
        _fsToggle.onValueChanged.AddListener(v     => _pendingFullscreen = v);
    }

    /// <summary>Kart icindeki altin bolum basligi (tasarim 06: AUDIO / GRAPHICS ...).</summary>
    void MakeSectionTitle(GameObject parent, string label, float y)
    {
        var t = MakeTxt(parent, "sec_" + label, label, 26, FontStyles.Normal, AccGold,
            TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f), new Vector2(620, 32), new Vector2(0, y));
        UiKit.BrawlText(t);
        t.raycastTarget = false;
    }

    void BuildGraphicsTab(GameObject parent)
    {
        MakeSectionTitle(parent, Loc.T("GRAPHICS"), 235);

        var cfg = GameConfig.Instance;

        // Çözünürlük satırı yalnızca masaüstünde: mobilde pencere yok, tek seçenek cihazın
        // portre ölçüsü ve onu uygulamak yatay oyunun çerçevesini bozuyor.
#if !UNITY_ANDROID && !UNITY_IOS
        MakeTxt(parent, "lbl_res", Loc.T("Resolution"), 24, FontStyles.Normal, TextPrimary,
            TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f), new Vector2(300, 34), new Vector2(SetLabelX, 130));

        var resolutions = Screen.resolutions;
        var resOptions  = new string[resolutions.Length];
        for (int i = 0; i < resolutions.Length; i++)
            resOptions[i] = $"{resolutions[i].width} x {resolutions[i].height}";
        if (resOptions.Length == 0) resOptions = new[] { $"{Screen.width} x {Screen.height}" };

        int startRes = cfg != null
            ? Mathf.Clamp(cfg.ResolutionIndex, 0, resOptions.Length - 1)
            : Mathf.Max(0, resOptions.Length - 1);
        _resolutionCycler = MakeCycler(parent, "res", 130, resOptions, startRes,
            idx => _pendingResolutionIndex = idx);

        const float QualityRowY = 30f;
#else
        const float QualityRowY = 130f; // çözünürlük satırı yokken boşluk kalmasın
#endif

        MakeTxt(parent, "lbl_quality", Loc.T("Quality"), 24, FontStyles.Normal, TextPrimary,
            TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f), new Vector2(300, 34), new Vector2(SetLabelX, QualityRowY));

        var qualityOptions = QualitySettings.names;
        int startQuality = cfg != null
            ? Mathf.Clamp(cfg.QualityLevel, 0, Mathf.Max(0, qualityOptions.Length - 1))
            : QualitySettings.GetQualityLevel();
        _qualityCycler = MakeCycler(parent, "quality", QualityRowY, qualityOptions, startQuality,
            idx => _pendingQualityIndex = idx);

        MakeTxt(parent, "lbl_vsync", "VSync", 24, FontStyles.Normal, TextPrimary,
            TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f), new Vector2(300, 34), new Vector2(SetLabelX, QualityRowY - 100f));
        _vsyncToggle = MakeToggle(parent, QualityRowY - 100f);
        _vsyncToggle.isOn = cfg == null || cfg.VSync;
        _vsyncToggle.onValueChanged.AddListener(v => _pendingVSync = v);

        // Ayrı "APPLY" kaldırıldı — panel altındaki tek "OK" butonu (ApplyPendingSettings)
        // Resolution/Quality/VSync dahil tüm sekmelerin bekleyen değişikliklerini uygular.
    }

    void BuildControlsTab(GameObject parent)
    {
        MakeTxt(parent, "lbl_move_left", Loc.T("Move Left"), 24, FontStyles.Normal, TextPrimary,
            TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f), new Vector2(300, 34), new Vector2(SetLabelX, 150));
        _btnMoveLeftLabel = MakeRebindBtn(parent, "btn_move_left", new Vector2(CyclerValueX, 150), () => BeginRebind("MoveLeft"));

        MakeTxt(parent, "lbl_move_right", Loc.T("Move Right"), 24, FontStyles.Normal, TextPrimary,
            TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f), new Vector2(300, 34), new Vector2(SetLabelX, 50));
        _btnMoveRightLabel = MakeRebindBtn(parent, "btn_move_right", new Vector2(CyclerValueX, 50), () => BeginRebind("MoveRight"));

        MakeTxt(parent, "lbl_jump", Loc.T("Jump"), 24, FontStyles.Normal, TextPrimary,
            TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f), new Vector2(300, 34), new Vector2(SetLabelX, -50));
        _btnJumpLabel = MakeRebindBtn(parent, "btn_jump", new Vector2(CyclerValueX, -50), () => BeginRebind("Jump"));

        MakeTxt(parent, "lbl_hint", Loc.T("Tap a button, then press a new key (Esc to cancel)"), 20, FontStyles.Italic, TextDim,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(800, 32), new Vector2(0, -150));

        RefreshControlsLabels();
    }

    void BuildAccountTab(GameObject parent)
    {
        _accountStatusText = MakeTxt(parent, "lbl_account_status", "—", 24, FontStyles.Bold, TextPrimary,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(860, 80), new Vector2(0, 215));

        // Bağlı sağlayıcılar listesi — Platform + Cosmic ID modeli
#if UNITY_ANDROID
        (_googleStatusText, _googleLinkBtn) = MakeProviderRow(parent, "row_google", "GOOGLE",
            new Vector2(0, ProviderRowTop), OnGoogleLinkClicked);
#endif
        (_cosmicStatusText, _cosmicLinkBtn) = MakeProviderRow(parent, "row_cosmic", "COSMIC ID",
            new Vector2(0, ProviderRowBot), OnCosmicLinkClicked);

        _logoutBtn = MakeSettingsButton(parent, "btn_logout", Loc.T("LOG OUT"), AccRed,
            new Vector2(-AccountBtnX, LogoutY), OnLogoutClicked, new Vector2(300, SettingsCtlH));
        // Guests too: an anonymous player also has cloud data.
        _deleteAccountBtn = MakeSettingsButton(parent, "btn_delete_account", Loc.T("DELETE ACCOUNT"), SettingsBtn,
            new Vector2(AccountBtnX, LogoutY), () => { Click(); AccountDeletionUI.Open(); }, new Vector2(300, SettingsCtlH));

        BuildLanguageRow(parent);

        RefreshAccountTab();
    }

    static readonly Language[] AllLanguages = (Language[])System.Enum.GetValues(typeof(Language));

    /// <summary>Dil seçici — Kaynak/Kalite cycler'ıyla aynı ok-ile-gez kalıbı. Sadece _pendingLanguage'ı
    /// günceller; gerçek LocalizationManager.SetLanguage (sahne reload'u) panel "OK" ile onaylanana
    /// kadar tetiklenmez (bkz. ApplyPendingSettings) — aksi halde tek tıkla anında sahneyi yeniden
    /// yükleyip ayarlar panelinden dışarı atardı.</summary>
    void BuildLanguageRow(GameObject parent)
    {
        MakeTxt(parent, "lbl_lang", Loc.T("Language"), 24, FontStyles.Normal, TextPrimary,
            TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f), new Vector2(300, 34), new Vector2(SetLabelX, -240));

        var langOptions = new string[AllLanguages.Length];
        for (int i = 0; i < AllLanguages.Length; i++)
            langOptions[i] = LocalizationManager.DisplayName(AllLanguages[i]);

        int startIdx = 0;
        if (LocalizationManager.Instance != null)
            startIdx = System.Array.IndexOf(AllLanguages, LocalizationManager.Instance.CurrentLanguage);

        _languageCycler = MakeCycler(parent, "lang", -240, langOptions, Mathf.Max(0, startIdx),
            idx => _pendingLanguage = AllLanguages[idx]);
    }

    // ────────────────────────────────────────────────────────────────────────
    //  CONTROLS TAB — rebinding
    // ────────────────────────────────────────────────────────────────────────

    void BeginRebind(string action)
    {
        _awaitingRebindFor = action;
        RefreshControlsLabels();
    }

    /// <summary>Etiketler pending tuş alanlarını gösterir (cfg'yi değil) — OK'a basılana kadar
    /// gerçek GameConfig tuşları değişmez, ama kullanıcı seçtiği tuşu burada görebilir.</summary>
    void RefreshControlsLabels()
    {
        string waiting = Loc.T("Press a key…");
        if (_btnMoveLeftLabel)  _btnMoveLeftLabel.text  = _awaitingRebindFor == "MoveLeft"  ? waiting : _pendingMoveLeftKey.ToString();
        if (_btnMoveRightLabel) _btnMoveRightLabel.text = _awaitingRebindFor == "MoveRight" ? waiting : _pendingMoveRightKey.ToString();
        if (_btnJumpLabel)      _btnJumpLabel.text       = _awaitingRebindFor == "Jump"      ? waiting : _pendingJumpKey.ToString();
    }

    // ── Back / ESC ────────────────────────────────────────────────
    // Android'de donanım Back tuşu ana menüde hiçbir şey yapmıyordu. Sıra: açık panel (kendi
    // EscapeListener'ı, daha yüksek öncelik) → çekmece → "çıkmak için tekrar bas".
    const float ExitConfirmWindow = 2f;
    float _exitArmedUntil;

    void OnEnable()  => BackButtonRouter.Register(HandleBack, BackButtonRouter.PriorityScreen);
    void OnDisable() => BackButtonRouter.Unregister(HandleBack);

    bool HandleBack()
    {
        if (_awaitingRebindFor != null) return false;

        if (_drawerRoot != null && _drawerRoot.activeSelf)
        {
            SetDrawer(false);
            return true;
        }

        if (Time.unscaledTime <= _exitArmedUntil)
        {
            Application.Quit();
            return true;
        }

        _exitArmedUntil = Time.unscaledTime + ExitConfirmWindow;
        UiToast.Show(Loc.T("Press back again to exit"));
        return true;
    }

    void Update()
    {
        if (_awaitingRebindFor == null) return;
        if (!TryGetAnyKeyDown(out var pressed)) return;

        if (pressed != KeyCode.Escape)
        {
            switch (_awaitingRebindFor)
            {
                case "MoveLeft":  _pendingMoveLeftKey  = pressed; break;
                case "MoveRight": _pendingMoveRightKey = pressed; break;
                case "Jump":      _pendingJumpKey       = pressed; break;
            }
        }

        _awaitingRebindFor = null;
        RefreshControlsLabels();
    }

    static readonly KeyCode[] AllKeyCodes = (KeyCode[])System.Enum.GetValues(typeof(KeyCode));

    static bool TryGetAnyKeyDown(out KeyCode pressed)
    {
        foreach (var kc in AllKeyCodes)
        {
            if (kc == KeyCode.None) continue;
            if (Input.GetKeyDown(kc)) { pressed = kc; return true; }
        }
        pressed = KeyCode.None;
        return false;
    }

    // ────────────────────────────────────────────────────────────────────────
    //  ACCOUNT TAB
    // ────────────────────────────────────────────────────────────────────────

    /// <summary>Sağlayıcı satırı: solda ad, ortada bağlılık durumu, sağda BAĞLA butonu.</summary>
    (TextMeshProUGUI status, GameObject linkBtn) MakeProviderRow(GameObject parent, string name,
        string providerLabel, Vector2 pos, UnityEngine.Events.UnityAction onLink)
    {
        var row = new GameObject(name);
        row.transform.SetParent(parent.transform, false);
        var img = row.AddComponent<Image>();
        img.color = BgCardDark;
        UiKit.Round(img, 1.2f);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(820, ProviderRowH);
        rt.anchoredPosition = pos;

        var nameTxt = MakeTxt(row, "Provider", providerLabel, 25, FontStyles.Bold, TextPrimary,
            TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(220, 36), new Vector2(140, 0));
        UiKit.BrawlText(nameTxt);

        var statusTxt = MakeTxt(row, "Status", "", 21, FontStyles.Normal, TextDim,
            TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(330, 60), new Vector2(430, 0));

        var btnGO = MakeSettingsButton(row, "btn_link", Loc.T("LINK"), AccBlue, Vector2.zero, onLink,
            new Vector2(180, SettingsCtlH));
        var btnRt = btnGO.GetComponent<RectTransform>();
        btnRt.anchorMin = btnRt.anchorMax = new Vector2(1f, 0.5f);
        btnRt.pivot = new Vector2(1f, 0.5f);
        btnRt.anchoredPosition = new Vector2(-12, 0);

        return (statusTxt, btnGO);
    }

    GameObject MakeSettingsButton(GameObject parent, string name, string label, Color color,
        Vector2 pos, UnityEngine.Events.UnityAction onClick, Vector2? size = null,
        Vector2? anchor = null, Vector2? pivot = null)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        UiKit.Round(img);
        UiKit.Shadow(go, 3f, 0.35f);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(color);
        btn.onClick.AddListener(onClick);
        UiKit.Press(go);
        UiKit.Hover(go);

        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor ?? new Vector2(0.5f, 0.5f);
        rt.pivot     = pivot  ?? new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size ?? new Vector2(BTN_W, BTN_H);
        rt.anchoredPosition = pos;

        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.text      = label;
        txt.fontSize  = 28;
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 18;
        txt.fontSizeMax = 28;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        // Altin plakada koyu, koyu plakada acik yazi (tasarim: APPLY altin + koyu ink).
        txt.color     = color == AccGold ? PlateInk : TextPrimary;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;

        return go;
    }

    async void OnGoogleLinkClicked()
    {
        Click();
        if (AuthManager.Instance == null) return;
        if (_googleStatusText != null) _googleStatusText.text = Loc.T("Connecting...");

        var (ok, error) = await AuthManager.Instance.SignInWithPlatformAsync(
            CosmicRumble.Auth.GooglePlayAuthProvider.Shared, silent: false);

        if (!ok && _googleStatusText != null)
            _googleStatusText.text = error ?? Loc.T("Connection failed.");
        RefreshAccountTab();
        // Not: hesap değişimi gerektiyse (AccountAlreadyLinked) sahne zaten yeniden yüklenir.
    }

    void OnCosmicLinkClicked()
    {
        Click();
        ShowPanel(_mainPanel);
        LoginPanelUI.Instance?.Show(dismissable: true);
    }

    void OnLogoutClicked()
    {
        Click();
        AuthManager.Instance?.Logout(); // sahneyi yeniden yükler → giriş ekranı yeniden görünür
    }

    void RefreshAccountTab()
    {
        var auth = AuthManager.Instance;
        bool named = auth != null && auth.HasNamedAccount;

        if (_accountStatusText != null)
        {
            _accountStatusText.text = named
                ? string.Format(Loc.T("Account: {0}"), auth.CurrentUsername)
                : string.Format(Loc.T("{0} — no account linked.\nLink an account to protect your progress."), PlayerIdentity.Get());
        }

        bool googleLinked = auth != null && auth.HasProvider(AuthManager.ProviderGooglePlayGames);
        bool cosmicLinked = auth != null && auth.HasProvider(AuthManager.ProviderUsernamePassword);

        if (_googleStatusText != null)
        {
            _googleStatusText.text = googleLinked ? string.Format(Loc.T("Linked ({0})"), auth.CurrentUsername) : Loc.T("Not linked");
            _googleLinkBtn?.SetActive(!googleLinked);
        }
        if (_cosmicStatusText != null)
        {
            _cosmicStatusText.text = cosmicLinked ? string.Format(Loc.T("Linked ({0})"), auth.CurrentUsername) : Loc.T("Not linked");
            _cosmicLinkBtn?.SetActive(!cosmicLinked);
        }

        _logoutBtn?.SetActive(named);
        if (_deleteAccountBtn != null)   // centred when it is alone in its row
            _deleteAccountBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(named ? AccountBtnX : 0f, LogoutY);
    }

    // ────────────────────────────────────────────────────────────────────────
    //  SMALL BUILDERS SHARED BY THE SETTINGS TABS
    // ────────────────────────────────────────────────────────────────────────

    GameObject MakeTabBtn(string name, string label, float xOffset, float yOffset, UnityEngine.Events.UnityAction cb)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(_settingsPanel.transform, false);
        var img = go.AddComponent<Image>();
        img.color = SettingsBtn;
        UiKit.Round(img, 1.6f);
        UiKit.Shadow(go, 3f, 0.35f);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(SettingsBtn);
        btn.onClick.AddListener(() => { Click(); cb(); });
        UiKit.Press(go);
        UiKit.Hover(go);

        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot     = new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(220, SettingsCtlH);
        rt.anchoredPosition = new Vector2(xOffset, yOffset);

        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.text      = label;
        txt.fontSize  = 28;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color     = TextPrimary;
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 18;
        txt.fontSizeMax = 28;
        UiKit.BrawlText(txt);
        txt.overflowMode = TextOverflowModes.Ellipsis;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
        return go;
    }

    const float SetTabStep = 232f;
    GameObject _tabAudio, _tabGraphics, _tabControls, _tabAccount;

    /// <summary>Aktif sekme altin plaka + koyu yazi, digerleri mavi (tasarim 06).</summary>
    void PaintTab(GameObject tab, bool active)
    {
        if (tab == null) return;
        var img = tab.GetComponent<Image>();
        if (img != null)
        {
            img.color = active ? AccGold : SettingsBtn;
            var btn = tab.GetComponent<Button>();
            if (btn != null) btn.colors = UiKit.ButtonColors(img.color);
        }
        var lbl = tab.GetComponentInChildren<TextMeshProUGUI>();
        if (lbl != null) lbl.color = active ? PlateInk : TextPrimary;
    }

    // Settings rows are touch sized on every platform (UiTheme.MinTouchSize).
    static readonly Vector2 CyclerArrowSize = new Vector2(UiTheme.MinTouchSize, UiTheme.MinTouchSize);
    const float CyclerPrevX  =  10f;
    const float CyclerNextX  = 370f;
    const float CyclerValueX = 190f;
    const float SetLabelX    = -240f;                    // row labels, left aligned
    static readonly Vector2 SettingsToggleSize = new Vector2(130f, UiTheme.MinTouchSize);
    const float SettingsCtlH   = 76f;                    // tabs, BACK, APPLY, LINK, privacy
    const float ProviderRowH   = 96f;
    const float ProviderRowTop = 90f;
    const float ProviderRowBot = -20f;
    const float LogoutY        = -130f;
    const float AccountBtnX    = 170f;                   // LOG OUT left, DELETE ACCOUNT right

    CyclerControl MakeCycler(GameObject parent, string name, float yOffset, string[] options, int startIndex, System.Action<int> onChanged)
    {
        var labelGO = new GameObject(name + "_Value");
        labelGO.transform.SetParent(parent.transform, false);
        var label = labelGO.AddComponent<TextMeshProUGUI>();
        label.fontSize  = 24;
        label.alignment = TextAlignmentOptions.Center;
        label.color     = TextPrimary;
        var lrt = label.rectTransform;
        lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(280, 34);
        lrt.anchoredPosition = new Vector2(CyclerValueX, yOffset);

        var cycler = new CyclerControl { Options = options, Label = label, OnChanged = onChanged };

        // "<" ">" — ◀▶ glifleri ne Titan One'da ne LiberationSans'ta var (□ görünüyordu)
        MakeArrowBtn(parent, name + "_Prev", "<", new Vector2(CyclerPrevX, yOffset), () => cycler.Step(-1));
        MakeArrowBtn(parent, name + "_Next", ">", new Vector2(CyclerNextX, yOffset), () => cycler.Step(1));

        cycler.Set(startIndex);
        return cycler;
    }

    void MakeArrowBtn(GameObject parent, string name, string glyph, Vector2 pos, UnityEngine.Events.UnityAction cb)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = UiTheme.Plate;
        UiKit.Round(img, UiTheme.CornerPlate);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(UiTheme.Plate);
        btn.onClick.AddListener(() => { Click(); cb(); });
        UiKit.Hover(go);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = CyclerArrowSize;
        rt.anchoredPosition = pos;

        var txtGO = new GameObject("Glyph");
        txtGO.transform.SetParent(go.transform, false);
        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.text      = glyph;
        txt.fontSize  = CyclerArrowSize.y * 0.55f;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color     = TextPrimary;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
    }

    TextMeshProUGUI MakeRebindBtn(GameObject parent, string name, Vector2 pos, UnityEngine.Events.UnityAction cb)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = BgCard;
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(BgCard);
        UiKit.Round(img, 1.4f);
        btn.onClick.AddListener(() => { Click(); cb(); });
        UiKit.Hover(go);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(300, UiTheme.MinTouchSize);
        rt.anchoredPosition = pos;

        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.fontSize  = 24;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color     = TextPrimary;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;

        return txt;
    }

    // ────────────────────────────────────────────────────────────────────────
    //  STARFIELD + NEBULA
    // ────────────────────────────────────────────────────────────────────────

    void BuildStarfield(GameObject parent, int count)
    {
        var root = new GameObject("Starfield");
        root.transform.SetParent(parent.transform, false);
        root.transform.SetSiblingIndex(1);                   // just above background
        var rootRt = root.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;

        var rng = new System.Random(1337);
        for (int i = 0; i < count; i++)
        {
            float x     = (float)rng.NextDouble();
            float y     = (float)rng.NextDouble();
            float size  = (float)(rng.NextDouble() * 2.8f + 0.8f);
            float alpha = (float)(rng.NextDouble() * 0.55f + 0.25f);

            var starGO  = new GameObject($"Star_{i}");
            starGO.transform.SetParent(root.transform, false);
            var img     = starGO.AddComponent<Image>();
            img.color   = new Color(1f, 1f, 1f, alpha);
            var rt      = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(x, y);
            rt.sizeDelta        = new Vector2(size, size);
            rt.anchoredPosition = Vector2.zero;
        }
    }

    void BuildNebulaGlow(GameObject parent)
    {
        // Kit'in zemini derin bir uzay radyali: merkezde mor (#3A1F7A), kenarlarda gece
        // mavisi. Eski parlak pembe/mavi lekeler plakaları yıkayıp kontrastı düşürüyordu;
        // alfalar tasarımın seviyesine indirildi.
        AddGlow(parent, new Color(UiTheme.BgSpaceTop.r, UiTheme.BgSpaceTop.g, UiTheme.BgSpaceTop.b, 0.45f),
                new Vector2(0.50f, 0.92f), new Vector2(1900, 1300));
        AddGlow(parent, new Color(0.12f, 0.30f, 0.85f, 0.16f), new Vector2(0.12f, 0.55f), new Vector2(1500, 1300));
        AddGlow(parent, new Color(0.72f, 0.16f, 0.42f, 0.14f), new Vector2(0.90f, 0.50f), new Vector2(1400, 1250));
        AddGlow(parent, new Color(UiTheme.BgDeep.r, UiTheme.BgDeep.g, UiTheme.BgDeep.b, 0.55f),
                new Vector2(0.50f, 0.02f), new Vector2(2400, 900));
    }

    /// <summary>Zeminde soluk desen dokusu (Brawl Stars'ın kurukafa deseni karşılığı) —
    /// düşük alfa, döndürülmüş yuvarlatık karolar.</summary>
    void BuildPattern(GameObject parent, int count)
    {
        var root = new GameObject("Pattern");
        root.transform.SetParent(parent.transform, false);
        root.transform.SetSiblingIndex(3); // glow'ların üstünde, UI'ın altında
        var rootRt = root.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;

        var rng = new System.Random(4242);
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject($"P_{i}");
            go.transform.SetParent(root.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = UiKit.RoundedSprite;
            img.color = new Color(1f, 1f, 1f, 0.022f);
            img.raycastTarget = false;
            float size = 40f + (float)rng.NextDouble() * 50f;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble());
            rt.sizeDelta = new Vector2(size, size);
            rt.localRotation = Quaternion.Euler(0, 0, 45f + (float)rng.NextDouble() * 20f - 10f);
        }
    }

    void AddGlow(GameObject parent, Color color, Vector2 anchor, Vector2 size)
    {
        var go  = new GameObject("Glow");
        go.transform.SetParent(parent.transform, false);
        go.transform.SetSiblingIndex(2);
        var img = go.AddComponent<Image>();
        img.sprite = UiKit.GlowSprite; // radyal solan leke — düz Image dikdörtgen gibi görünüyordu
        img.color = color;
        img.raycastTarget = false;
        var rt  = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta        = size;
        rt.anchoredPosition = Vector2.zero;
    }

    // ────────────────────────────────────────────────────────────────────────
    //  FOOTER
    // ────────────────────────────────────────────────────────────────────────

    // ════════════════════════════════════════════════════════════════════════
    //  CALLBACKS
    // ════════════════════════════════════════════════════════════════════════

    void ShowPanel(GameObject panel)
    {
        _mainPanel.SetActive(panel == _mainPanel);
        _settingsPanel.SetActive(panel == _settingsPanel);
    }

    /// <summary>Ayarlar paneli her açıldığında (OpenSettingsPanel) çağrılır — tüm kontrolleri VE
    /// pending alanlarını güncel cfg/dil durumundan yeniden tohumlar, böylece önceki bir açılışta
    /// BACK ile terk edilmiş yarım değişiklikler bir sonraki açılışa asla taşınmaz.</summary>
    void LoadSettingsValues()
    {
        var cfg = GameConfig.Instance;
        if (cfg == null) return;

        if (_masterSlider) _masterSlider.value = cfg.MasterVolume;
        if (_musicSlider)  _musicSlider.value  = cfg.MusicVolume;
        if (_sfxSlider)    _sfxSlider.value    = cfg.SfxVolume;
        if (_fsToggle)     _fsToggle.isOn      = cfg.Fullscreen;
        if (_vsyncToggle)  _vsyncToggle.isOn   = cfg.VSync;

        // Slider/Toggle setter'ı yalnızca değer gerçekten farklıysa onValueChanged'i tetikler —
        // eşit kaldığı durumları da kapsamak için pending alanları burada ayrıca doğrudan eşitliyoruz.
        _pendingMaster       = cfg.MasterVolume;
        _pendingMusic        = cfg.MusicVolume;
        _pendingSfx          = cfg.SfxVolume;
        _pendingFullscreen   = cfg.Fullscreen;
        _pendingVSync        = cfg.VSync;
        _pendingMoveLeftKey  = cfg.MoveLeftKey;
        _pendingMoveRightKey = cfg.MoveRightKey;
        _pendingJumpKey      = cfg.JumpKey;

        if (_resolutionCycler != null && _resolutionCycler.Options.Length > 0)
            _resolutionCycler.Set(Mathf.Clamp(cfg.ResolutionIndex, 0, _resolutionCycler.Options.Length - 1));
        if (_qualityCycler != null && _qualityCycler.Options.Length > 0)
            _qualityCycler.Set(Mathf.Clamp(cfg.QualityLevel, 0, _qualityCycler.Options.Length - 1));
        if (_languageCycler != null && LocalizationManager.Instance != null)
            _languageCycler.Set(Mathf.Max(0, System.Array.IndexOf(AllLanguages, LocalizationManager.Instance.CurrentLanguage)));

        RefreshControlsLabels();
    }

    static void Click() => AudioManager.Instance?.PlayClick();

    // ════════════════════════════════════════════════════════════════════════
    //  UI HELPERS
    // ════════════════════════════════════════════════════════════════════════

    void EnsureEventSystem()
    {
        if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
    }

    Image MakeStretch(GameObject parent, string name, Color color)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        var rt  = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return img;
    }

    GameObject MakePanel(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go;
    }

    // Primary button
    void MakeBtn(GameObject parent, string name, string label, float yOffset,
                 Color normal, Color hover,
                 UnityEngine.Events.UnityAction callback)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = normal;
        UiKit.Round(img);
        UiKit.Shadow(go, 4f, 0.40f);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = UiKit.ButtonColors(normal);
        btn.onClick.AddListener(callback);
        UiKit.Hover(go);

        var rt = img.rectTransform;
        rt.anchorMin        = new Vector2(0.5f, 0.5f);
        rt.anchorMax        = new Vector2(0.5f, 0.5f);
        rt.sizeDelta        = new Vector2(BTN_W, BTN_H);
        rt.anchoredPosition = new Vector2(0, yOffset);

        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.text      = label;
        txt.fontSize  = 21;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color     = TextPrimary;
        UiKit.BrawlText(txt);
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
    }

    // Text helper — anchor + offset
    TextMeshProUGUI MakeTxt(GameObject parent, string name, string content,
                             int size, FontStyles style, Color color,
                             TextAlignmentOptions align,
                             Vector2 anchor, Vector2 sizeDelta, Vector2 pos)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.text      = content;
        txt.fontSize  = size;
        txt.fontStyle = style;
        txt.alignment = align;
        txt.color     = color;
        var rt = txt.rectTransform;
        rt.anchorMin        = rt.anchorMax = anchor;
        rt.sizeDelta        = sizeDelta;
        rt.anchoredPosition = pos;
        return txt;
    }

    /// <summary>Altı çizili, tıklanabilir küçük metin — gizlilik politikası/kullanım koşulları gibi
    /// tam bir buton plakası hak etmeyen yasal linkler için.</summary>
    TextMeshProUGUI MakeLinkText(GameObject parent, string name, string content, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        // Yazı 12 punto kalır ama dokunma kutusu asgari hedefe çıkar — 170x20'lik bir bağlantı
        // parmakla ıskalanıyordu.
        var txt = MakeTxt(parent, name, content, 22, FontStyles.Underline,
            new Color(1f, 1f, 1f, 0.65f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f), new Vector2(300, SettingsCtlH), pos);

        var btn = txt.gameObject.AddComponent<Button>();
        btn.targetGraphic = txt;
        btn.colors = UiKit.ButtonColors(new Color(1f, 1f, 1f, 0.65f));
        btn.onClick.AddListener(onClick);
        UiKit.Hover(txt.gameObject);
        return txt;
    }

    void MakeSeparator(GameObject parent, Vector2 pos)
    {
        var go  = new GameObject("Sep");
        go.transform.SetParent(parent.transform, false);
        var img = go.AddComponent<Image>();
        img.color = Separator;
        var rt  = img.rectTransform;
        rt.anchorMin        = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta        = new Vector2(380, 1);
        rt.anchoredPosition = pos;
    }

    /// <summary>
    /// Tasarim 06'daki ses satiri: ustte solda etiket / sagda yuzde, altta tam genislikte
    /// altin dolgulu ray. Onceki hali "etiket | kisa slider" seklinde tek satirdi ve yuzde
    /// hic gosterilmiyordu.
    /// </summary>
    Slider MakeSliderRow(GameObject parent, string label, float yOffset)
    {
        const float rowW = 620f;

        var name = MakeTxt(parent, "lbl_" + label, label, 22, FontStyles.Bold, TextPrimary,
            TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f), new Vector2(rowW * 0.6f, 28),
            new Vector2(-rowW * 0.2f, yOffset + 34));
        name.raycastTarget = false;

        var pct = MakeTxt(parent, "pct_" + label, "", 22, FontStyles.Bold, UiTheme.LinkHover,
            TextAlignmentOptions.Right, new Vector2(0.5f, 0.5f), new Vector2(rowW * 0.35f, 28),
            new Vector2(rowW * 0.325f, yOffset + 34));
        pct.raycastTarget = false;

        var slider = MakeSlider(parent, "sl_" + label, 0f, 1f, 0.7f,
            new Vector2(0.5f, 0.5f), new Vector2(0, yOffset - 8), rowW);
        slider.onValueChanged.AddListener(v => pct.text = Mathf.RoundToInt(v * 100f) + "%");
        pct.text = Mathf.RoundToInt(slider.value * 100f) + "%";
        return slider;
    }

    Slider MakeSlider(GameObject parent, string name, float min, float max, float val,
                      Vector2 anchor, Vector2 pos, float width)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var sl = go.AddComponent<Slider>();
        sl.minValue = min; sl.maxValue = max; sl.value = val;

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin        = rt.anchorMax = anchor;
        rt.sizeDelta        = new Vector2(width, 30);
        rt.anchoredPosition = pos;

        // Bg
        var bgGO  = new GameObject("Background"); bgGO.transform.SetParent(go.transform, false);
        var bgImg = bgGO.AddComponent<Image>(); bgImg.color = SliderTrack;
        UiKit.Round(bgImg, 2.6f);
        var bgRt  = bgImg.rectTransform;
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;

        // Fill
        var fillArea = new GameObject("Fill Area"); fillArea.transform.SetParent(go.transform, false);
        var faRt     = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0, 0.25f); faRt.anchorMax = new Vector2(1, 0.75f);
        faRt.offsetMin = new Vector2(5, 0); faRt.offsetMax = new Vector2(-5, 0);
        var fillGO  = new GameObject("Fill"); fillGO.transform.SetParent(fillArea.transform, false);
        var fillImg = fillGO.AddComponent<Image>(); fillImg.color = AccGold;
        UiKit.Round(fillImg, 2.6f);
        var fillRt  = fillImg.rectTransform;
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(1, 1);
        fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;

        // Handle
        var handleArea = new GameObject("Handle Slide Area"); handleArea.transform.SetParent(go.transform, false);
        var haRt       = handleArea.AddComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(8, 0); haRt.offsetMax = new Vector2(-8, 0);
        var handleGO  = new GameObject("Handle"); handleGO.transform.SetParent(handleArea.transform, false);
        var handleImg = handleGO.AddComponent<Image>();
        handleImg.sprite = UiKit.CircleSprite;
        handleImg.color  = Color.white;
        var handleRt  = handleImg.rectTransform; handleRt.sizeDelta = new Vector2(44, 14);   // stretched vertically: 30 + 14

        sl.fillRect      = fillRt;
        sl.handleRect    = handleRt;
        sl.targetGraphic = handleImg;
        return sl;
    }

    Toggle MakeToggle(GameObject parent, float yOffset)
    {
        var go     = new GameObject("Toggle_FS");
        go.transform.SetParent(parent.transform, false);
        var toggle = go.AddComponent<Toggle>();
        var rt     = go.GetComponent<RectTransform>();
        rt.anchorMin        = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta        = SettingsToggleSize;
        rt.anchoredPosition = new Vector2(CyclerPrevX + (SettingsToggleSize.x - CyclerArrowSize.x) * 0.5f, yOffset);

        var bgGO  = new GameObject("Bg"); bgGO.transform.SetParent(go.transform, false);
        var bgImg = bgGO.AddComponent<Image>(); bgImg.color = SliderTrack; UiKit.Round(bgImg, 1.2f);
        var bgRt  = bgImg.rectTransform;
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;

        var checkGO  = new GameObject("Checkmark"); checkGO.transform.SetParent(bgGO.transform, false);
        var checkImg = checkGO.AddComponent<Image>(); checkImg.color = AccGreen; UiKit.Round(checkImg, 1.4f);
        var checkRt  = checkImg.rectTransform;
        checkRt.anchorMin = new Vector2(0.06f, 0.06f);
        checkRt.anchorMax = new Vector2(0.94f, 0.94f);
        checkRt.offsetMin = checkRt.offsetMax = Vector2.zero;

        toggle.targetGraphic = bgImg;
        toggle.graphic       = checkImg;
        toggle.isOn          = Screen.fullScreen;
        return toggle;
    }
}
