using System;
using UnityEngine;
using Unity.Services.Analytics;
using Unity.Services.Core;

namespace CosmicRumble.Analytics
{
    /// <summary>
    /// Unity Analytics (ücretsiz katman) sarmalayıcısı. UGS Core init/sign-in tamamlandıktan sonra
    /// (CloudSaveManager.InitializeAndPull sonrası, MainMenuUI.BootstrapSequence'ta) <see cref="EnsureStarted"/>
    /// çağrılmalı. SDK'nın kendi dokümantasyonu StartDataCollection'ı "kullanıcıdan onay alındığını
    /// veya gerekmediğini teyit eder" olarak tanımlıyor — gizlilik politikası (yol haritası madde 7)
    /// canlıya alınmadan gerçek son kullanıcı build'lerine dağıtılmamalı, Editor/iç test için sorun değil.
    ///
    /// Otomatik toplanan (dashboard'da şema gerektirmeyen) session/engagement event'leri dışında,
    /// custom event'ler (ör. match_completed) yalnızca UGS Dashboard'da aynı isimle bir şema
    /// TANIMLANMIŞSA kaydedilir — kod hazır, dashboard adımı ayrı (bkz. TODO.md).
    /// </summary>
    public class AnalyticsManager : MonoBehaviour
    {
        public static AnalyticsManager Instance { get; private set; }

        // Per-install markers, kept on the device only. Days are UTC day numbers, like the other
        // daily systems (chests, quests, login streak).
        const string InstallDayKey    = "cr_analytics_install_day";
        const string LastReturnDayKey = "cr_analytics_last_return_day";
        const string FirstMatchKey    = "cr_analytics_first_match";

        bool _started;

        static int TodayUtc => (int)(DateTime.UtcNow.Ticks / TimeSpan.TicksPerDay);

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (!PlayerPrefs.HasKey(InstallDayKey))
            {
                PlayerPrefs.SetInt(InstallDayKey, TodayUtc);
                PlayerPrefs.Save();
            }
        }

        // A phone can keep the app in memory overnight, so coming back is not always a new launch.
        void OnApplicationPause(bool paused)
        {
            if (!paused) RecordReturnIfNewDay();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void EnsureStarted()
        {
            if (_started) return;
            if (UnityServices.State != ServicesInitializationState.Initialized) return;
            try
            {
                AnalyticsService.Instance.StartDataCollection();
                _started = true;
            }
            catch (System.Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[AnalyticsManager] StartDataCollection failed: {e.Message}");
#endif
            }
            RecordReturnIfNewDay();
        }

        /// <summary>
        /// Asks Unity Analytics to delete this device's events (the SDK retries when offline) and
        /// stops collecting until the next app start.
        /// </summary>
        public void RequestDataDeletion()
        {
            if (!_started) return;
            try { AnalyticsService.Instance.RequestDataDeletion(); }
            catch (System.Exception e) { Debug.LogWarning($"[AnalyticsManager] Data deletion request failed: {e.Message}"); }
        }

        /// <summary>Maç sonu — UGS Dashboard'da "match_completed" şeması tanımlanınca aktifleşir.</summary>
        public void RecordMatchCompleted(bool won, bool ranked)
        {
            RecordFirstMatchOnce();
            if (!_started) return;
            try
            {
                var evt = new CustomEvent("match_completed")
                {
                    { "won", won },
                    { "ranked", ranked },
                };
                AnalyticsService.Instance.RecordEvent(evt);
            }
            catch (System.Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[AnalyticsManager] RecordEvent failed: {e.Message}");
#endif
            }
        }

        /// <summary>The tutorial ended: by the player's own aimed shot, or by the close button.</summary>
        public void RecordTutorialFinished(bool skipped)
        {
            if (!_started) return;
            TryRecord(() => new CustomEvent("tutorial_finished") { { "skipped", skipped } });
        }

        /// <summary>
        /// Once per install. The marker is set even when analytics is not running, so a later match
        /// is never reported as the first one.
        /// </summary>
        void RecordFirstMatchOnce()
        {
            if (PlayerPrefs.GetInt(FirstMatchKey, 0) == 1) return;
            PlayerPrefs.SetInt(FirstMatchKey, 1);
            PlayerPrefs.Save();

            if (!_started) return;
            TryRecord(() => new CustomEvent("first_match_completed"));
        }

        /// <summary>At most once per UTC day, and never on the install day.</summary>
        void RecordReturnIfNewDay()
        {
            if (!_started) return;

            int today      = TodayUtc;
            int installDay = PlayerPrefs.GetInt(InstallDayKey, today);
            if (today <= installDay || today <= PlayerPrefs.GetInt(LastReturnDayKey, 0)) return;

            if (!TryRecord(() => new CustomEvent("player_returned") { { "days_since_install", today - installDay } }))
                return;
            PlayerPrefs.SetInt(LastReturnDayKey, today);
            PlayerPrefs.Save();
        }

        static bool TryRecord(Func<CustomEvent> build)
        {
            try
            {
                AnalyticsService.Instance.RecordEvent(build());
                return true;
            }
            catch (System.Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[AnalyticsManager] RecordEvent failed: {e.Message}");
#endif
                return false;
            }
        }
    }
}
