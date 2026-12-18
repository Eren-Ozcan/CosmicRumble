using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.Core;
using Unity.Services.Authentication;
using CosmicRumble.Achievements;
using CosmicRumble.Auth;
using CosmicRumble.Economy;
using CosmicRumble.Localization;

/// <summary>
/// UGS Authentication sarmalayıcısı — "Platform + Cosmic ID" modeli (Supercell ID benzeri):
/// - Platform girişi: Android'de Google Play Games (sessiz, açılışta) — GPGS auth code'u
///   UGS oturumuna bağlanır (Link) veya o hesaba geçilir (SignIn).
/// - Cosmic ID: mevcut username/password sistemi — cihazlar arası taşıma + Editor testi.
///
/// CloudSaveManager, MenuScene açılışında zaten otomatik bir anonim UGS oturumu kuruyor —
/// Register()/platform Link bu oturuma kimlik bilgisi EKLER, yani misafirken biriken ilerleme
/// kaybolmaz. Login()/platform hesap değişimi ise gerçekten FARKLI bir hesaba geçtiği için
/// (farklı Player ID / bulut verisi) sahne yeniden yüklenir (bkz. ReloadSessionScene).
///
/// Soğuk açılışta kimlik tespiti: UGS session token'ı bağlı hesabı sessizce geri yükler;
/// TrySilentSignInAsync + RefreshFromSessionAsync, PlayerInfo.Identities üzerinden
/// IsGuest/CurrentUsername'i doğru doldurur (eskiden her açılışta giriş kapısı çıkıyordu).
/// </summary>
public class AuthManager : MonoBehaviour
{
    public static AuthManager Instance { get; private set; }

    // UGS kimlik sağlayıcı TypeId'leri (PlayerInfo.Identities)
    public const string ProviderUsernamePassword = "username-password";
    public const string ProviderGooglePlayGames  = "google-play-games";

    const string LastUsernamePrefsKey = "cr_last_username";
    const string GuestChoicePrefsKey  = "cr_guest_choice";
    // Set by an account deletion: a silent Google sign-in at the next start would create a new
    // account at once, without asking. Cleared when the player signs in with Google on purpose.
    const string NoSilentPlatformPrefsKey = "cr_no_silent_platform";

    // Who was signed in last, so that a start without a network knows whose files to use.
    const string LastIdentityPrefsKey = "cr_last_identity";

    [Serializable]
    class SavedIdentity { public string username; public string fileKey; public string provider; }

    void RememberIdentity(string provider)
    {
        PlayerPrefs.SetString(LastIdentityPrefsKey, JsonUtility.ToJson(
            new SavedIdentity { username = CurrentUsername, fileKey = UserFileKey, provider = provider }));
        PlayerPrefs.Save();
    }

    static void ForgetIdentity() => PlayerPrefs.DeleteKey(LastIdentityPrefsKey);

    /// <summary>Uses the remembered account when the server cannot be asked. Only while its session
    /// token is still on the device: signing out removes both.</summary>
    bool RestoreIdentityOffline()
    {
        SavedIdentity saved = null;
        try { saved = JsonUtility.FromJson<SavedIdentity>(PlayerPrefs.GetString(LastIdentityPrefsKey, "")); }
        catch (Exception) { /* unreadable: ask the player to sign in */ }
        if (saved == null || string.IsNullOrEmpty(saved.fileKey)) return false;

        IsLoggedIn      = true;
        IsGuest         = false;
        CurrentUsername = saved.username;
        UserFileKey     = saved.fileKey;
        if (!string.IsNullOrEmpty(saved.provider) && !_linkedProviders.Contains(saved.provider))
            _linkedProviders.Add(saved.provider);
        return true;
    }

    /// <summary>Signs out for good. Works without a network too: then only the stored token goes.</summary>
    static void EndSession()
    {
        ForgetIdentity();
        if (UnityServices.State != ServicesInitializationState.Initialized) return;
        if (AuthenticationService.Instance.IsSignedIn)
            AuthenticationService.Instance.SignOut(clearCredentials: true);
        else if (AuthenticationService.Instance.SessionTokenExists)
            AuthenticationService.Instance.ClearSessionToken();
    }

    public bool          IsLoggedIn      { get; private set; }
    public bool          IsGuest         { get; private set; }
    public string        CurrentUsername { get; private set; }
    public PlayerProfile CurrentProfile  { get; private set; }

    /// <summary>Adlı (misafir olmayan) bir hesap aktif mi — giriş kapısının tek sorusu.</summary>
    public bool HasNamedAccount => IsLoggedIn && !IsGuest;

    /// <summary>Oyuncu daha önce bilerek "misafir olarak devam" dedi mi — kalıcı tercih.
    /// Misafir oturumu her açılışta session token'dan geri yüklenir ama HasNamedAccount hep
    /// false kaldığı için giriş kapısı her sahne yüklemesinde (her maç dönüşünde) yeniden
    /// çıkıyordu; kapı artık bu tercihe de bakar.</summary>
    public static bool GuestChoiceRemembered => PlayerPrefs.GetInt(GuestChoicePrefsKey, 0) == 1;

    /// <summary>Misafir tercihini kalıcılaştırır ya da (adlı hesaba geçince) siler.</summary>
    static void RememberGuestChoice(bool on)
    {
        if (on) PlayerPrefs.SetInt(GuestChoicePrefsKey, 1);
        else    PlayerPrefs.DeleteKey(GuestChoicePrefsKey);
        PlayerPrefs.Save();
    }

    /// <summary>Yerel dosya adları için güvenli kullanıcı anahtarı (profiles/, achievements_*.json).
    /// Cosmic ID → kullanıcı adı (mevcut dosyalarla geriye uyumlu); platform → "gpg_" + PlayerId
    /// öneki (Google görünen adı boşluk/emoji içerebilir); misafir → null.</summary>
    public string UserFileKey { get; private set; }

    /// <summary>Aktif oturuma bağlı kimlik sağlayıcıları (RefreshFromSessionAsync doldurur).</summary>
    public IReadOnlyList<string> LinkedProviders => _linkedProviders;
    readonly List<string> _linkedProviders = new List<string>();

    /// <summary>Belirtilen kimlik sağlayıcısı bu oturuma bağlı mı.</summary>
    public bool HasProvider(string providerId) => _linkedProviders.Contains(providerId);

    /// <summary>Bir giriş/kayıt/platform bağlama başarıyla tamamlandığında tetiklenir.
    /// (Login() sahneyi yenilediği için o yol event yerine reload ile sonuçlanır.)</summary>
    public event Action OnSignedIn;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // Cok-instance ayrimi YALNIZCA masaustunde anlamli: host migration testi ayni makinede
    // ayni .exe'nin birden cok kopyasini calistiriyor. Android'de tek kopya var ve komut
    // satirinda -logFile de yok, dolayisiyla ayrim process id'ye dusuyordu — her soguk
    // acilis YENI bir profil/takma ad uretiyor, oyuncu her seferinde bastan basliyordu
    // (telefonda "Meteor277" force-stop sonrasi "Roket476" olarak geri geldi).
#if CR_DEV_CLIENT && !UNITY_ANDROID
    /// <summary>Bu process için kararlı, tekrar başlatmalarda AYNI kalan bir Authentication
    /// profile adı üretir — komut satırındaki <c>-logFile</c> argümanını kullanır (bkz.
    /// docs/HOST_MIGRATION_PLAN.md test akışı: hm01_host.log/hm01_client2.log/hm01_client3.log
    /// gibi her pencere için ayrı bir isimle başlatılıyor), yoksa process id'ye düşer.
    /// SwitchProfile yalnızca [a-zA-Z0-9_-]{1,30} kabul ettiği için sanitize edilir.</summary>
    static string DevClientAuthProfile()
    {
        string raw = null;
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-logFile") { raw = System.IO.Path.GetFileNameWithoutExtension(args[i + 1]); break; }
        }
        if (string.IsNullOrEmpty(raw))
            raw = "pid" + System.Diagnostics.Process.GetCurrentProcess().Id;

        var sb = new System.Text.StringBuilder(30);
        foreach (char c in raw)
        {
            if (sb.Length >= 30) break;
            sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
        }
        return sb.Length > 0 ? sb.ToString() : "devclient";
    }

    /// <summary>Host migration testi aynı makinede aynı .exe'nin birden çok kopyasını çalıştırıyor.
    /// UGS'nin anonim oturum token'ı Application.persistentDataPath'te önbelleklenir ve bu yol
    /// tüm kopyalar için AYNI — düzeltilmezse hepsi aynı PlayerId ile açılır ("arkadaş ekle" kendi
    /// kendine eklemeye dönüşür, UGS hata 24033, ve Friends'te başka çakışmalar 500 olarak dönebilir).
    /// Bu yüzden İLK sign-in çağrısından ÖNCE (burada, AuthManager'da) her process'e ayrı bir
    /// Authentication "profile" atanır — yalnızca SignedOut durumdayken çağrılabilir.</summary>
    static void EnsureDevClientProfile()
    {
        if (AuthenticationService.Instance.IsSignedIn) return;
        try { AuthenticationService.Instance.SwitchProfile(DevClientAuthProfile()); }
        catch (Exception e)
        {
#if UNITY_EDITOR
            Debug.LogWarning($"[AuthManager] DevClient SwitchProfile skipped: {e.Message}");
#endif
        }
    }
#else
    static void EnsureDevClientProfile() { }
#endif

    // ── Public API ───────────────────────────────────────────────────────

    /// <summary>
    /// Açılışta sessiz oturum kurtarma: UGS init → session token varsa oturumu geri yükle →
    /// (Android) sessiz GPGS bağlama denemesi → kimlikleri PlayerInfo'dan doldur.
    /// Hiçbir UI göstermez; başarısızlık sessizce misafir durumunda bırakır.
    /// </summary>
    public async Task TrySilentSignInAsync()
    {
        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();

            EnsureDevClientProfile();

            if (!AuthenticationService.Instance.IsSignedIn &&
                AuthenticationService.Instance.SessionTokenExists)
            {
                // Cached token adlı hesabı da geri yükler (anonim çağrı sadece token'ı kullanır)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }
        catch (Exception e)
        {
#if UNITY_EDITOR
            Debug.LogWarning($"[AuthManager] Silent sign-in failed: {e.Message}");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // Google'a henüz bağlı değilse sessizce bağlamayı dene (ilk kurulumda tek dokunuşsuz giriş)
        try
        {
            await RefreshFromSessionAsync();
            var google = GooglePlayAuthProvider.Shared;
            if (PlayerPrefs.GetInt(NoSilentPlatformPrefsKey, 0) == 0 &&
                google.IsAvailable && !_linkedProviders.Contains(ProviderGooglePlayGames))
                await SignInWithPlatformAsync(google, silent: true);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[AuthManager] Silent GPGS attempt failed: {e.Message}");
        }
#endif

        await RefreshFromSessionAsync();
    }

    /// <summary>Bellekteki kimlik durumunu (IsGuest/CurrentUsername/LinkedProviders) aktif UGS
    /// oturumundan yeniden türetir. Sessiz restore sonrası ve her kimlik değişiminde çağrılır.</summary>
    public async Task RefreshFromSessionAsync()
    {
        string previousKey = UserFileKey;
        bool   samePlayer  = false;
        _linkedProviders.Clear();

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            // No network at the start: the session token is still there, so this is the same player.
            if (AuthenticationService.Instance.SessionTokenExists && RestoreIdentityOffline())
            {
                LoadProfile();
                AchievementManager.Instance?.LoadForUser(UserFileKey);
                return;
            }
            IsLoggedIn = false;
            IsGuest    = false;
            CurrentUsername = null;
            UserFileKey     = null;
            CurrentProfile  = null;
            return;
        }

        samePlayer = _knownPlayerId == AuthenticationService.Instance.PlayerId;
        _knownPlayerId = AuthenticationService.Instance.PlayerId;
        IsLoggedIn = true;

        try
        {
            var info = await AuthenticationService.Instance.GetPlayerInfoAsync();
            if (info?.Identities != null)
                foreach (var identity in info.Identities)
                    _linkedProviders.Add(identity.TypeId);

            if (_linkedProviders.Contains(ProviderUsernamePassword))
            {
                IsGuest = false;
                string username = info.Username;
                if (string.IsNullOrEmpty(username))
                    username = PlayerPrefs.GetString(LastUsernamePrefsKey, null);
                CurrentUsername = string.IsNullOrEmpty(username) ? "Oyuncu" : username;
                UserFileKey     = SanitizeFileKey(CurrentUsername);
            }
            else if (_linkedProviders.Contains(ProviderGooglePlayGames))
            {
                IsGuest = false;
                CurrentUsername = GooglePlayAuthProvider.Shared.GetDisplayName() ?? "Oyuncu";
                UserFileKey     = PlatformFileKey();
            }
            else
            {
                // Kimlik bilgisi eklenmemiş anonim oturum = misafir
                IsGuest = true;
                CurrentUsername = "Guest";
                UserFileKey     = null;
            }
        }
        catch (Exception e)
        {
#if UNITY_EDITOR
            Debug.LogWarning($"[AuthManager] GetPlayerInfo failed: {e.Message}");
#endif
            // The identities could not be read. The last known account stays; without one the
            // sign-in screen asks again.
            if (!RestoreIdentityOffline())
            {
                IsGuest = true;
                CurrentUsername = "Guest";
                UserFileKey     = null;
            }
        }

        if (HasNamedAccount)
        {
            RememberIdentity(_linkedProviders.Contains(ProviderUsernamePassword)
                ? ProviderUsernamePassword : ProviderGooglePlayGames);
            // The same player got a name (Google or a Cosmic ID linked): the files follow it.
            if (samePlayer) CarryProgress(previousKey, UserFileKey);
            // Adlı hesaba geçildiyse misafir tercihi artık geçersiz.
            RememberGuestChoice(false);
            LoadProfile();
            AchievementManager.Instance?.LoadForUser(UserFileKey);
        }
        else
        {
            CurrentProfile = null;
            AchievementManager.Instance?.LoadForUser(null);
        }
    }

    string _knownPlayerId;

    /// <summary>Achievements and trophies are stored under the account name. When the same player
    /// gets a new name they come along, otherwise the player starts at zero and can earn every
    /// reward again.</summary>
    static void CarryProgress(string oldKey, string newKey)
    {
        if (oldKey == newKey) return;
        AchievementManager.CarryOver(oldKey, newKey);
        CosmicRumble.Cloud.LeaderboardManager.CarryOver(oldKey, newKey);
    }

    /// <summary>Platform (Google Play Games vb.) girişi. Anonim oturuma bağlar (ilerleme korunur);
    /// hesap zaten başka bir oyuncuya bağlıysa o hesaba geçer ve sahneyi yeniler.</summary>
    public async Task<(bool success, string error)> SignInWithPlatformAsync(IPlatformAuthProvider provider, bool silent)
    {
        if (provider == null || !provider.IsAvailable)
            return (false, silent ? null : Loc.T("Not available on this platform."));
        // Playing on without a network: signing in here could end in another account.
        if (silent && HasNamedAccount && !AuthenticationService.Instance.IsSignedIn) return (false, null);

        string credential;
        try
        {
            var credTask = provider.GetCredentialAsync(silent);
            if (silent)
            {
                // Sessiz deneme açılışı bloklamasın — 5 sn'de cevap yoksa vazgeç
                var done = await Task.WhenAny(credTask, Task.Delay(5000));
                if (done != credTask) return (false, null);
            }
            else
            {
                // Native callback hiç tetiklenmezse (ör. Play Services bağlantısı düşerse)
                // credTask'in TaskCompletionSource'u sonsuza dek tamamlanmaz — kullanıcıyı
                // sonsuza kadar beklemeye bırakmamak için burada da bir üst sınır var.
                var done = await Task.WhenAny(credTask, Task.Delay(60000));
                if (done != credTask) return (false, Loc.T("Sign-in timed out, try again."));
            }
            credential = await credTask;
        }
        catch (Exception e) { return (false, silent ? null : e.Message); }

        if (string.IsNullOrEmpty(credential))
            return (false, silent ? null : Loc.T("Platform sign-in couldn't be completed."));

        try
        {
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await SignInWithProviderCredentialAsync(provider.ProviderId, credential);
            }
            else if (!_linkedProviders.Contains(provider.ProviderId))
            {
                await LinkWithProviderCredentialAsync(provider.ProviderId, credential);
            }
            if (!silent) PlayerPrefs.DeleteKey(NoSilentPlatformPrefsKey);
            // Zaten bağlıysa yapılacak bir şey yok — durumu tazelemek yeterli

            await RefreshFromSessionAsync();
            OnSignedIn?.Invoke();
            return (true, null);
        }
        catch (AuthenticationException e) when (e.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked ||
                                                e.ErrorCode == AuthenticationErrorCodes.AccountLinkLimitExceeded)
        {
            // A silent attempt must never move the player out of the account they signed in to.
            if (silent) return (false, null);

            // Bu platform hesabı BAŞKA bir oyuncuya bağlı — o hesaba geç (kimlik değişimi).
            // Sign-out geri alınamaz; başarısızlıkta local state "çıkış yapıldı" olur (Login ile aynı).
            try
            {
                EndSession();
                await SignInWithProviderCredentialAsync(provider.ProviderId, credential);
                if (!silent) PlayerPrefs.DeleteKey(NoSilentPlatformPrefsKey);
                await RefreshFromSessionAsync();
                OnSignedIn?.Invoke();
                ReloadSessionScene(); // farklı kimlik = farklı bulut verisi
                return (true, null);
            }
            catch (Exception e2)
            {
                await RefreshFromSessionAsync();
                return (false, silent ? null : string.Format(Loc.T("Couldn't switch accounts: {0}"), e2.Message));
            }
        }
        catch (RequestFailedException e) { return (false, silent ? null : string.Format(Loc.T("Couldn't reach the server: {0}"), e.Message)); }
        catch (Exception e)              { return (false, silent ? null : string.Format(Loc.T("Unexpected error: {0}"), e.Message)); }
    }

    /// <summary>Mevcut (genelde anonim) oturuma username/password kimlik bilgisi ekler —
    /// aynı Player ID/bulut verisi korunur, misafir ilerlemesi kaybolmaz.</summary>
    public async Task<(bool success, string error)> Register(string username, string password)
    {
        string validationError = ValidateCredentials(username, password);
        if (validationError != null) return (false, validationError);

        try
        {
            // The sign-in screen comes before the first session: a new account needs one to join.
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            bool hadSession = AuthenticationService.Instance.IsSignedIn;
            if (!hadSession)
            {
                EnsureDevClientProfile();
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            string previousKey = UserFileKey;
            await AuthenticationService.Instance.AddUsernamePasswordAsync(username, password);
            _knownPlayerId = AuthenticationService.Instance.PlayerId;

            IsLoggedIn      = true;
            IsGuest         = false;
            CurrentUsername = username;
            UserFileKey     = SanitizeFileKey(username);
            if (!_linkedProviders.Contains(ProviderUsernamePassword))
                _linkedProviders.Add(ProviderUsernamePassword);
            PlayerPrefs.SetString(LastUsernamePrefsKey, username);
            RememberIdentity(ProviderUsernamePassword);
            if (hadSession) CarryProgress(previousKey, UserFileKey);
            LoadProfile();
            AchievementManager.Instance?.LoadForUser(UserFileKey);

            // Aynı kimlik korunuyor (sadece kimlik bilgisi eklendi) — progress manager'lar
            // zaten doğru veriyle bellekte, reload gerekmiyor.
            OnSignedIn?.Invoke();
            return (true, null);
        }
        catch (AuthenticationException e) { return (false, e.Message); }
        catch (RequestFailedException e)  { return (false, string.Format(Loc.T("Couldn't reach the server: {0}"), e.Message)); }
        catch (Exception e)               { return (false, string.Format(Loc.T("Unexpected error: {0}"), e.Message)); }
    }

    /// <summary>Var olan farklı bir hesaba (farklı Player ID) giriş yapar.</summary>
    public async Task<(bool success, string error)> Login(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return (false, Loc.T("Username and password required."));

        // Yeni hesaba geçmeden önce eski oturumdan çıkılıyor — bu SignInWithUsernamePasswordAsync
        // başarısız olsa bile geri alınamıyor (credentials zaten temizlendi). Bu yüzden hata
        // durumunda local state'i de "çıkış yapıldı" olarak güncellemek gerekiyor, aksi halde
        // IsLoggedIn artık geçersiz olan eski hesabı göstermeye devam eder.
        bool hadActiveSession = IsLoggedIn;

        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            EndSession();
            await AuthenticationService.Instance.SignInWithUsernamePasswordAsync(username, password);

            IsLoggedIn      = true;
            IsGuest         = false;
            CurrentUsername = username;
            UserFileKey     = SanitizeFileKey(username);
            _linkedProviders.Clear();
            _linkedProviders.Add(ProviderUsernamePassword);
            PlayerPrefs.SetString(LastUsernamePrefsKey, username);
            _knownPlayerId = AuthenticationService.Instance.PlayerId;
            RememberIdentity(ProviderUsernamePassword);
            LoadProfile();
            AchievementManager.Instance?.LoadForUser(UserFileKey);

            OnSignedIn?.Invoke();
            ReloadSessionScene(); // farklı kimlik = farklı bulut verisi, manager'lar taze okumalı
            return (true, null);
        }
        catch (AuthenticationException e) { ResetIfSessionLost(hadActiveSession); return (false, e.Message); }
        catch (RequestFailedException e)  { ResetIfSessionLost(hadActiveSession); return (false, string.Format(Loc.T("Couldn't reach the server: {0}"), e.Message)); }
        catch (Exception e)               { ResetIfSessionLost(hadActiveSession); return (false, string.Format(Loc.T("Unexpected error: {0}"), e.Message)); }
    }

    /// <summary>Hesap açmadan misafir olarak oynar. Zaten anonim bir oturum varsa (normal durum
    /// — CloudSaveManager açılışta kuruyor) onu korur; adlı bir hesaptan geliniyorsa temiz bir
    /// anonim oturuma geçer.</summary>
    public async Task LoginAsGuest()
    {
        bool wasNamedAccount = HasNamedAccount;
        EnsureDevClientProfile();
        try
        {
            if (wasNamedAccount)
            {
                EndSession();
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            else if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }
        catch (Exception e)
        {
#if UNITY_EDITOR
            Debug.LogWarning($"[AuthManager] Guest sign-in failed: {e.Message}");
#endif
        }

        IsLoggedIn      = true;
        IsGuest         = true;
        RememberGuestChoice(true);
        CurrentUsername = "Guest";
        UserFileKey     = null;
        CurrentProfile  = null;
        _linkedProviders.Clear();
        AchievementManager.Instance?.LoadForUser(null);

        if (wasNamedAccount) ReloadSessionScene();
    }

    /// <summary>Oturumu kapatır. Sahne yeniden yüklenince BootstrapSequence temiz bir anonim
    /// oturumla baştan başlar (giriş ekranı yeniden görünür).</summary>
    public void Logout()
    {
        EndSession();
        RememberGuestChoice(false);
        IsLoggedIn      = false;
        IsGuest         = false;
        CurrentUsername = null;
        UserFileKey     = null;
        CurrentProfile  = null;
        _linkedProviders.Clear();

        ReloadSessionScene();
    }

    bool _deletingAccount;

    /// <summary>
    /// Permanently deletes the signed-in player (guest or named) from the servers and this device,
    /// then reloads the scene to the login screen. False: nothing on this device was changed and
    /// the player can try again.
    /// </summary>
    public async Task<bool> DeleteAccountAsync()
    {
        if (_deletingAccount) return false;
        if (UnityServices.State != ServicesInitializationState.Initialized ||
            !AuthenticationService.Instance.IsSignedIn) return false;

        _deletingAccount = true;
        try
        {
            // A lobby left open would keep the deleted player as a member.
            var network = CosmicRumble.Networking.NetworkBootstrap.Instance;
            if (network != null) await network.LeaveSessionAsync();

            string fileKey = UserFileKey;
            var friends    = CosmicRumble.Social.FriendsManager.Instance;
            var friendIds  = new List<string>();
            if (friends != null)
                foreach (var f in friends.Friends) friendIds.Add(f.Member.Id);

            if (!await AccountDeletion.RunServerStepsAsync(AccountDeletion.ServerSteps())) return false;

            // No await from here to the reload: a manager must not save between the wipe and its end.
            friends?.ForgetSession();
            CosmicRumble.Analytics.AnalyticsManager.Instance?.RequestDataDeletion();
            AccountDeletion.WipeLocalFiles(Application.persistentDataPath, fileKey);
            AccountDeletion.WipeLocalPrefs(fileKey, friendIds);
            PlayerPrefs.DeleteKey(LastUsernamePrefsKey);
            PlayerPrefs.SetInt(NoSilentPlatformPrefsKey, 1);
            Logout();
            return true;
        }
        finally { _deletingAccount = false; }
    }

    // ── Internals ────────────────────────────────────────────────────────

    async Task SignInWithProviderCredentialAsync(string providerId, string credential)
    {
        switch (providerId)
        {
            case ProviderGooglePlayGames:
                await AuthenticationService.Instance.SignInWithGooglePlayGamesAsync(credential);
                break;
            default:
                throw new NotSupportedException($"Unknown platform provider: {providerId}");
        }
    }

    async Task LinkWithProviderCredentialAsync(string providerId, string credential)
    {
        switch (providerId)
        {
            case ProviderGooglePlayGames:
                await AuthenticationService.Instance.LinkWithGooglePlayGamesAsync(credential);
                break;
            default:
                throw new NotSupportedException($"Unknown platform provider: {providerId}");
        }
    }

    void LoadProfile()
    {
        string key = UserFileKey ?? "guest";
        CurrentProfile = PlayerProfile.Load(key) ?? new PlayerProfile { username = key };
        CurrentProfile.lastLogin = DateTime.UtcNow.ToString("o");
        CurrentProfile.Save();
    }

    /// <summary>Login() başarısız olduğunda, eğer önceden aktif bir oturum sign-out edilmişse
    /// (artık geri alınamaz), local state'i buna göre "çıkış yapıldı" olarak düzeltir.</summary>
    void ResetIfSessionLost(bool hadActiveSession)
    {
        if (!hadActiveSession) return;
        IsLoggedIn      = false;
        IsGuest         = false;
        CurrentUsername = null;
        UserFileKey     = null;
        CurrentProfile  = null;
        _linkedProviders.Clear();
    }

    string PlatformFileKey()
    {
        string playerId = AuthenticationService.Instance.PlayerId ?? "unknown";
        return "gpg_" + playerId.Substring(0, Mathf.Min(8, playerId.Length));
    }

    /// <summary>Dosya adında güvensiz karakterleri temizler (Google görünen adı vb. için).</summary>
    static string SanitizeFileKey(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        var sb = new System.Text.StringBuilder(raw.Length);
        foreach (char c in raw)
            sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' ? c : '_');
        return sb.ToString();
    }

    /// <summary>
    /// Kimlik gerçekten değişti — mevcut progress manager'ları (eski kimliğin verisini bellekte
    /// tutuyorlar) yok edip sahneyi yeniden yükler. MainMenuUI'nin BootstrapSequence'i,
    /// CloudSaveManager'ın zaten aktif olan yeni kimlikle otomatik pull yapmasını ve
    /// manager'ların taze veriyle yeniden oluşturulmasını sağlar.
    /// </summary>
    void ReloadSessionScene()
    {
        DestroyProgressManagers();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Removes the managers that hold a player's progress in memory. The menu's start
    /// sequence builds them again from the files.</summary>
    public static void DestroyProgressManagers()
    {
        DestroyIfExists(CurrencyManager.Instance?.gameObject);
        DestroyIfExists(PlayerLevelManager.Instance?.gameObject);
        DestroyIfExists(UnlockManager.Instance?.gameObject);
        DestroyIfExists(QuestManager.Instance?.gameObject);
        DestroyIfExists(ChestManager.Instance?.gameObject);
        DestroyIfExists(LoginStreakManager.Instance?.gameObject);
        DestroyIfExists(AchievementManager.Instance?.gameObject);
        DestroyIfExists(AchievementTracker.Instance?.gameObject);
        DestroyIfExists(AvatarManager.Instance?.gameObject);
        DestroyIfExists(CostumeManager.Instance?.gameObject);
    }

    static void DestroyIfExists(GameObject go)
    {
        if (go != null) Destroy(go);
    }

    static string ValidateCredentials(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return Loc.T("Username and password required.");
        if (username.Length < 3 || username.Length > 20)
            return Loc.T("Username must be 3-20 characters.");
        if (password.Length < 8 || password.Length > 30)
            return Loc.T("Password must be 8-30 characters.");
        return null;
    }
}
