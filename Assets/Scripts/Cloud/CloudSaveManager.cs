using CosmicRumble.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;

namespace CosmicRumble.Cloud
{
    /// <summary>
    /// UGS Authentication + Cloud Save sarmalayıcısı. Kullanıcı adına bağlı olmayan yerel "oyuncu
    /// ilerlemesi" JSON dosyalarını (currency.json, progress.json, vb. — bkz. SyncedFiles) Cloud
    /// Save'e senkronize eder. `achievements_&lt;username&gt;.json` (veya misafir için
    /// `achievements_guest.json`) da senkronlanır — dosya adı sabit olmadığı için (kullanıcı adına
    /// göre değişiyor) SyncedFiles sözlüğünün dışında, AchievementsKey üzerinden ayrıca ele alınır.
    ///
    /// Unity Cloud Project bağlı değilse veya ağ yoksa her işlem sessizce no-op olur — oyun her
    /// zaman local-only da tam çalışmaya devam eder; bulut senkronu saf bir ek katman.
    /// </summary>
    public class CloudSaveManager : MonoBehaviour
    {
        public static CloudSaveManager Instance { get; private set; }

        public bool IsReady { get; private set; }

        /// <summary>Init/pull zaman aşımına uğradı veya kalıcı olarak başarısız oldu — local-only devam ediliyor.</summary>
        public bool IsUnavailable => _unavailable;

        private bool _unavailable;

        // Cloud Save anahtarı -> yerel dosya adı (sabit isimli dosyalar).
        private static readonly Dictionary<string, string> SyncedFiles = new Dictionary<string, string>
        {
            { "currency", "currency.json" },
            { "progress", "progress.json" },
            { "unlocks",  "unlocks.json"  },
            { "quests",   "quests.json"   },
            { "chests",   "chests.json"   },
            { "streak",   "streak.json"   },
            { "costumes", "costumes.json" },
            { "avatar",   "avatar.json"   },
        };

        /// <summary>Local names of the save files that are not per user.</summary>
        public static IEnumerable<string> SyncedFileNames => SyncedFiles.Values;

        private const string AchievementsKey = "achievements";

        private bool _pushesPaused;
        private int  _pushesInFlight;

        // One upload per save at a time. Two at once can arrive in the wrong order and leave the
        // older one in the cloud; the newest file content waits here instead.
        private readonly Dictionary<string, string> _waiting = new Dictionary<string, string>();
        private readonly HashSet<string> _uploading = new HashSet<string>();

        private CloudSyncState _sync;
        private CloudSyncState Sync => _sync ??= CloudSyncState.Load();

        private int    _pullRun;
        private string _pulledPlayer;

        /// <summary>Stops new uploads and waits (at most 10 s) for the running ones, so that none
        /// of them lands after the cloud data was deleted.</summary>
        public async Task PausePushesAsync()
        {
            _pushesPaused = true;
            _waiting.Clear();
            for (int i = 0; i < 100 && _pushesInFlight > 0; i++) await Task.Delay(100);
        }

        public void ResumePushes()
        {
            _pushesPaused = false;
            _sync = null;   // account deletion clears the stored state
        }

        /// <summary>A manager could not use its local file: let the cloud copy win at the next start.</summary>
        public void ForgetSynced(string key, string localFilePath)
        {
            Sync.Forget(key, Path.GetFileName(localFilePath));
            Sync.Store();
        }

        // achievements_<userFileKey>.json / achievements_guest.json — AchievementManager.SavePath
        // ile birebir aynı mantık, kullanıcıya göre dosya adı değiştiği için sabit sözlükte
        // tutulamaz. UserFileKey dosya-güvenli (Google görünen adı boşluk/emoji içerebilir).
        private static string CurrentAchievementsFileName =>
            AuthManager.Instance != null && AuthManager.Instance.HasNamedAccount
                ? $"achievements_{AuthManager.Instance.UserFileKey}.json"
                : "achievements_guest.json";

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Tüm bilinen anahtarları buluttan çekip ilgili yerel dosyaların üzerine yazar. Diğer
        /// progress manager'ları (CurrencyManager vb.) oluşturulmadan ÖNCE bir kere çağrılmalı —
        /// böylece onların kendi Awake/Load'u zaten senkronlanmış veriyi okur. timeoutSeconds
        /// içinde bitmezse (ağ yok / UGS yapılandırılmamış) local-only devam eder.
        /// </summary>
        public IEnumerator InitializeAndPull(float timeoutSeconds = 6f)
        {
            int run = ++_pullRun;
            _unavailable = false;   // the network may be back since the last menu visit
            var task = InitializeAndPullAsync(run);
            float elapsed = 0f;
            while (!task.IsCompleted && elapsed < timeoutSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!task.IsCompleted)
            {
#if UNITY_EDITOR
                Debug.LogWarning("[CloudSaveManager] Init/pull timed out — continuing local-only.");
#endif
                _unavailable = true;
                _pullRun++;   // a late answer must not replace files that are in use by then
            }
        }

        // Unity Cloud Project'e yeni bağlanıldığında ya da Editor'ün ilk Play girişinde UGS'nin
        // dahili servis kaydı henüz hazır olmayabiliyor (UnityProjectNotLinkedException, config
        // gerçekte doğruyken bile) — bu geçici bir yarış durumu, kalıcı bir yapılandırma hatası
        // değil. Bir kere yeniden deneme, tüm oturumu gereksiz yere local-only'ye düşürmeyi önler.
        private const int MaxInitAttempts = 2;
        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

        private async Task InitializeAndPullAsync(int run)
        {
            for (int attempt = 1; attempt <= MaxInitAttempts; attempt++)
            {
                try
                {
                    if (UnityServices.State == ServicesInitializationState.Uninitialized)
                        await UnityServices.InitializeAsync();

                    // DevClient çoklu-instance profile ayrımı artık AuthManager'da, ilk sign-in
                    // çağrısından önce yapılıyor (bkz. AuthManager.EnsureDevClientProfile) —
                    // buraya gelindiğinde zaten uygulanmış olur.
                    if (!AuthenticationService.Instance.IsSignedIn)
                        await AuthenticationService.Instance.SignInAnonymouslyAsync();

                    if (run != _pullRun) return;
                    string playerId = AuthenticationService.Instance.PlayerId;

                    // Back in the menu: the managers hold newer data than any file, so nothing is
                    // downloaded over them.
                    bool managersLoaded = Economy.CurrencyManager.Instance != null;
                    if (managersLoaded && _pulledPlayer == playerId)
                    {
                        IsReady = true;
                        return;
                    }

                    var keys = new HashSet<string>(SyncedFiles.Keys) { AchievementsKey };
                    var remote = await CloudSaveService.Instance.Data.Player.LoadAsync(keys);
                    if (run != _pullRun) return;

                    var saves = new List<(string key, string path, string text)>();
                    foreach (var kvp in remote)
                    {
                        string fileName;
                        if (kvp.Key == AchievementsKey)
                            fileName = CurrentAchievementsFileName;
                        else if (!SyncedFiles.TryGetValue(kvp.Key, out fileName))
                            continue;
                        saves.Add((kvp.Key, Path.Combine(Application.persistentDataPath, fileName),
                                   kvp.Value.Value.GetAsString()));
                    }

                    // Asked before UsePlayer forgets what the previous player had uploaded.
                    bool otherPlayer = Sync.BelongsToOther(playerId);
                    var unsent = new HashSet<string>();
                    foreach (var (key, path) in LocalSaves())
                        if (File.Exists(path) && Sync.IsUnsent(key, Path.GetFileName(path), File.ReadAllText(path)))
                            unsent.Add(key);

                    Sync.UsePlayer(playerId);
                    // The game started offline and another device played on meanwhile: the managers
                    // have to go before their files change; the menu builds them again right after.
                    if (managersLoaded && (otherPlayer || saves.Exists(s =>
                            Sync.Apply(s.key, s.path, s.text, false) == CloudSyncState.Choice.TakeCloud)))
                    {
                        AuthManager.DestroyProgressManagers();
                        while (Economy.CurrencyManager.Instance != null) await Task.Yield();
                        if (run != _pullRun) return;
                    }

                    // A new account starts from the beginning, not with the previous player's gems.
                    if (otherPlayer)
                        foreach (var (key, path) in LocalSaves())
                            if (!saves.Exists(s => s.key == key)) SetAside(path, unsent.Contains(key));

                    _pulledPlayer = playerId;
                    foreach (var save in saves)
                        if (Sync.Apply(save.key, save.path, save.text, true, unsent.Contains(save.key))
                            == CloudSyncState.Choice.KeepLocal)
                            QueuePush(save.key, save.path);
                    // Saves the cloud never got, from an offline start or a failed upload.
                    if (!otherPlayer)
                        foreach (var (key, path) in LocalSaves())
                            if (!saves.Exists(s => s.key == key) && File.Exists(path) &&
                                SignedSave.HasValidSignature(File.ReadAllText(path)))
                                QueuePush(key, path);
                    Sync.Store();

                    IsReady = true;
                    return;
                }
                catch (Exception e)
                {
                    if (run != _pullRun) return;
                    bool willRetry = attempt < MaxInitAttempts;
#if UNITY_EDITOR
                    Debug.LogWarning($"[CloudSaveManager] UGS init attempt {attempt}/{MaxInitAttempts} failed" +
                        $"{(willRetry ? ", retrying" : ", continuing local-only")}. {e.Message}");
#endif
                    if (!willRetry)
                    {
                        _unavailable = true;
                        return;
                    }
                    await Task.Delay(RetryDelay);
                }
            }
        }

        private static IEnumerable<(string key, string path)> LocalSaves()
        {
            foreach (var file in SyncedFiles)
                yield return (file.Key, Path.Combine(Application.persistentDataPath, file.Value));
            yield return (AchievementsKey, Path.Combine(Application.persistentDataPath, CurrentAchievementsFileName));
        }

        /// <summary>Takes another player's save out of use. Progress the cloud does not have is copied
        /// first, and without that copy the file stays.</summary>
        private static void SetAside(string path, bool keepCopy)
        {
            if (!File.Exists(path) || (keepCopy && !SignedSave.KeepCopy(path))) return;
            File.Delete(path);
        }

        /// <summary>
        /// Yerel bir save dosyasının güncel içeriğini buluta gönderir (fire-and-forget, hata
        /// sessizce yutulur). fileKey, SyncedFiles içindeki bilinen anahtarlardan biri olmalı.
        /// </summary>
        public void QueuePush(string fileKey, string localFilePath)
        {
            if (_unavailable || _pushesPaused) return;
            if (UnityServices.State != ServicesInitializationState.Initialized) return;
            if (!AuthenticationService.Instance.IsSignedIn) return;
            // Not before the download: the files may still be the previous player's.
            if (_pulledPlayer != AuthenticationService.Instance.PlayerId) return;

            _waiting[fileKey] = localFilePath;
            if (_uploading.Add(fileKey)) _ = PushAsync(fileKey, AuthenticationService.Instance.PlayerId);
        }

        private async Task PushAsync(string fileKey, string playerId)
        {
            _pushesInFlight++;
            try
            {
                while (!_pushesPaused && _waiting.Remove(fileKey, out string localFilePath))
                {
                    // The player changed: this file is the previous one's.
                    if (AuthenticationService.Instance.PlayerId != playerId) return;
                    if (!File.Exists(localFilePath)) continue;

                    string content = File.ReadAllText(localFilePath);
                    Sync.UsePlayer(playerId);
                    Sync.MarkSending(fileKey, Path.GetFileName(localFilePath), content);
                    Sync.Store();
                    var data = new Dictionary<string, object> { { fileKey, content } };
                    await CloudSaveService.Instance.Data.Player.SaveAsync(data);

                    if (_pushesPaused || AuthenticationService.Instance.PlayerId != playerId) return;
                    Sync.Remember(fileKey, Path.GetFileName(localFilePath), content);
                    Sync.Store();
                }
            }
            catch (Exception e)
            {
                // The next start sees the difference and uploads the local save then.
                Debug.LogWarning($"[CloudSaveManager] Push failed for '{fileKey}': {e.GetType().Name}");
            }
            finally
            {
                _pushesInFlight--;
                _uploading.Remove(fileKey);
            }
        }
    }
}
