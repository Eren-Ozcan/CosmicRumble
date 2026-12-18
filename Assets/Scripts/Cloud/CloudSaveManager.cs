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

        /// <summary>Stops new uploads and waits (at most 10 s) for the running ones, so that none
        /// of them lands after the cloud data was deleted.</summary>
        public async Task PausePushesAsync()
        {
            _pushesPaused = true;
            for (int i = 0; i < 100 && _pushesInFlight > 0; i++) await Task.Delay(100);
        }

        public void ResumePushes() => _pushesPaused = false;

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
            var task = InitializeAndPullAsync();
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
            }
        }

        // Unity Cloud Project'e yeni bağlanıldığında ya da Editor'ün ilk Play girişinde UGS'nin
        // dahili servis kaydı henüz hazır olmayabiliyor (UnityProjectNotLinkedException, config
        // gerçekte doğruyken bile) — bu geçici bir yarış durumu, kalıcı bir yapılandırma hatası
        // değil. Bir kere yeniden deneme, tüm oturumu gereksiz yere local-only'ye düşürmeyi önler.
        private const int MaxInitAttempts = 2;
        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

        private async Task InitializeAndPullAsync()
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

                    var keys = new HashSet<string>(SyncedFiles.Keys) { AchievementsKey };
                    var remote = await CloudSaveService.Instance.Data.Player.LoadAsync(keys);

                    foreach (var kvp in remote)
                    {
                        string fileName;
                        if (kvp.Key == AchievementsKey)
                            fileName = CurrentAchievementsFileName;
                        else if (!SyncedFiles.TryGetValue(kvp.Key, out fileName))
                            continue;

                        string localPath = Path.Combine(Application.persistentDataPath, fileName);
                        CosmicRumble.Utilities.SignedSave.WriteFromCloud(localPath, kvp.Value.Value.GetAsString());
                    }

                    IsReady = true;
                    return;
                }
                catch (Exception e)
                {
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

        /// <summary>
        /// Yerel bir save dosyasının güncel içeriğini buluta gönderir (fire-and-forget, hata
        /// sessizce yutulur). fileKey, SyncedFiles içindeki bilinen anahtarlardan biri olmalı.
        /// </summary>
        public void QueuePush(string fileKey, string localFilePath)
        {
            if (_unavailable || _pushesPaused) return;
            _ = PushAsync(fileKey, localFilePath);
        }

        private async Task PushAsync(string fileKey, string localFilePath)
        {
            _pushesInFlight++;
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) return;
                if (!AuthenticationService.Instance.IsSignedIn) return;
                if (!File.Exists(localFilePath)) return;

                string content = File.ReadAllText(localFilePath);
                var data = new Dictionary<string, object> { { fileKey, content } };
                await CloudSaveService.Instance.Data.Player.SaveAsync(data);
            }
            catch (Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[CloudSaveManager] Push failed for '{fileKey}': {e.Message}");
#endif
            }
            finally { _pushesInFlight--; }
        }
    }
}
