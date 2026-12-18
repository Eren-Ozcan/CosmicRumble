// Assets/Scripts/Cloud/LeaderboardManager.cs
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Exceptions;
using Unity.Services.Leaderboards.Models;

namespace CosmicRumble.Cloud
{
    /// <summary>
    /// UGS Leaderboards sarmalayıcısı — Clash Royale tarzı KUPA (trophy) sistemi.
    ///
    /// Online maç kazanınca +<see cref="TrophiesPerWin"/>, kaybedince -<see cref="TrophiesPerLoss"/>
    /// kupa (0'ın altına düşmez); beraberlikte değişim yok. Güncel kupa toplamı her maç sonunda
    /// leaderboard'a gönderilir ve sıralama kupa sayısına göredir.
    ///
    /// ── UGS Dashboard kurulumu (kod tarafı hazır, bu adım manuel) ─────────────────────────────
    ///   cloud.unity.com → projeniz (eren-zcan org, Auth/Cloud Save/Relay'in bağlı olduğu proje)
    ///   → Leaderboards → Add leaderboard:
    ///     ID          : cosmic_trophies   (LeaderboardId sabitiyle birebir aynı olmalı)
    ///     Sort order  : High to low
    ///     Update type : Latest submission   (kupa DÜŞEBİLİR — "Keep best" KULLANMAYIN,
    ///                                        mağlubiyet kaybı tabloya hiç yansımaz)
    ///   Leaderboard dashboard'da yokken tüm çağrılar sessizce no-op/boş liste döner — oyun kırılmaz.
    /// ───────────────────────────────────────────────────────────────────────────────────────────
    ///
    /// UGS init/sign-in CloudSaveManager.InitializeAndPull (menü bootstrap'i) tarafından yapılır;
    /// burada yalnızca "hazır mı" kontrol edilir, ikinci bir init başlatılmaz (NetworkBootstrap
    /// ile aynı yaklaşım).
    /// </summary>
    public class LeaderboardManager : MonoBehaviour
    {
        public static LeaderboardManager Instance { get; private set; }

        /// <summary>UGS Dashboard'da oluşturulması gereken leaderboard ID'si.</summary>
        public const string LeaderboardId = "cosmic_trophies";

        public const int TrophiesPerWin  = 30;
        public const int TrophiesPerLoss = 20;

        // Account-scoped: an unscoped key would let a device-local trophy cache from a
        // previously logged-in account leak into whichever account is signed in next.
        private static string AccountSuffix => AuthManager.Instance?.UserFileKey ?? "guest";
        private const string TrophyPrefPrefix    = "leaderboard_trophies_";
        private const string TrophySigPrefPrefix = "leaderboard_trophies_sig_";
        private static string TrophyPrefKey    => TrophyPrefPrefix + AccountSuffix;
        private static string TrophySigPrefKey => TrophySigPrefPrefix + AccountSuffix;

        /// <summary>
        /// Yerelde bilinen güncel kupa sayısı. Değer, cihaza bağlı bir HMAC ile imzalanır
        /// (buluta gitmeyen saf yerel önbellek): PlayerPrefs/regedit'te elle değiştirilen kupa
        /// imzayı tutturamaz ve 0 sayılır — böylece şişirilmiş değer bir sonraki maç sonunda
        /// leaderboard'a da gönderilmez. NOT: bu yalnızca kolay kurcalamaya karşı bir bariyer;
        /// gerçek sunucu-taraflı kupa otoritesi Cloud Code işi (TODO.md madde 22).
        /// </summary>
        public int Trophies
        {
            get
            {
                int value = PlayerPrefs.GetInt(TrophyPrefKey, 0);
                if (value == 0) return 0;

                string sig = PlayerPrefs.GetString(TrophySigPrefKey, "");
                if (sig == CosmicRumble.Utilities.SaveIntegrity.SignDeviceBound("trophies:" + value))
                    return value;

                // Geçiş: bu güncellemeden önce yazılmış (hiç imzalanmamış) değer bir kez kabul
                // edilip imzalanır — mevcut oyuncuların kupası silinmesin.
                if (!PlayerPrefs.HasKey(TrophySigPrefKey))
                {
                    StoreTrophies(value);
                    return value;
                }
                return 0;
            }
        }

        // Results of ranked matches the server did not get yet. Without a known total there is only
        // the sum of the changes, so the total has to be asked first.
        private const string PendingPrefPrefix = "leaderboard_trophies_pending_";
        private const string UnsentPrefPrefix  = "leaderboard_trophies_unsent_";

        private static bool TotalKnown(string suffix) => PlayerPrefs.HasKey(TrophyPrefPrefix + suffix);

        /// <summary>What the local total becomes. The server is right unless a result of this device
        /// has not reached it.</summary>
        /// <param name="server">Null when the player has no entry yet.</param>
        public static int Reconcile(bool known, int local, bool unsent, int pending, int? server)
        {
            if (known && unsent) return local;
            return Mathf.Max(0, (server ?? (known ? local : 0)) + pending);
        }

        /// <summary>The same player got another account name: the trophies come along.</summary>
        public static void CarryOver(string oldKey, string newKey)
        {
            string from = oldKey ?? "guest", to = newKey ?? "guest";
            if (from == to || TotalKnown(to)) return;
            foreach (string prefix in new[] { TrophyPrefPrefix, PendingPrefPrefix, UnsentPrefPrefix })
                if (PlayerPrefs.HasKey(prefix + from))
                    PlayerPrefs.SetInt(prefix + to, PlayerPrefs.GetInt(prefix + from));
            if (PlayerPrefs.HasKey(TrophySigPrefPrefix + from))
                PlayerPrefs.SetString(TrophySigPrefPrefix + to, PlayerPrefs.GetString(TrophySigPrefPrefix + from));
            // Moved, not copied: the next guest on this device is somebody else.
            foreach (string prefix in new[] { TrophyPrefPrefix, PendingPrefPrefix, UnsentPrefPrefix, TrophySigPrefPrefix })
                PlayerPrefs.DeleteKey(prefix + from);
            PlayerPrefs.Save();
        }

        private bool _syncing;

        /// <summary>Asks the server for the player's trophies and sends what it did not get. Without it
        /// the first match after a reinstall replaced the total with the result of that one match.</summary>
        public async Task SyncTrophiesAsync()
        {
            var svc = Service;
            if (_syncing || !ServicesReady || svc == null) return;
            _syncing = true;
            try
            {
                string suffix = AccountSuffix, player = AuthenticationService.Instance.PlayerId;
                int? server = null;
                try { server = Mathf.RoundToInt((float)(await svc.GetPlayerScoreAsync(LeaderboardId)).Score); }
                catch (LeaderboardsException e) when (e.Reason == LeaderboardsExceptionReason.EntryNotFound) { }
                if (suffix != AccountSuffix || player != AuthenticationService.Instance.PlayerId) return;

                int  pending = PlayerPrefs.GetInt(PendingPrefPrefix + suffix, 0);
                bool unsent  = PlayerPrefs.GetInt(UnsentPrefPrefix + suffix, 0) == 1;
                int  total   = Reconcile(TotalKnown(suffix), Trophies, unsent, pending, server);
                StoreTrophies(total);
                PlayerPrefs.DeleteKey(PendingPrefPrefix + suffix);
                if (server != total && (server.HasValue || total > 0))
                {
                    PlayerPrefs.SetInt(UnsentPrefPrefix + suffix, 1);
                    await SubmitScoreAsync(total);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LeaderboardManager] Trophy sync failed: {e.GetType().Name}");
            }
            finally { _syncing = false; }
        }

        private static void StoreTrophies(int total)
        {
            PlayerPrefs.SetInt(TrophyPrefKey, total);
            PlayerPrefs.SetString(TrophySigPrefKey,
                CosmicRumble.Utilities.SaveIntegrity.SignDeviceBound("trophies:" + total));
            PlayerPrefs.Save();
        }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private static bool ServicesReady =>
            UnityServices.State == ServicesInitializationState.Initialized &&
            AuthenticationService.Instance.IsSignedIn;

        /// <summary>
        /// Leaderboards servisine güvenilir erişim. Statik LeaderboardsService.Instance'a
        /// GÜVENİLMEZ: core, paketleri instance-tabanlı yolla (IInitializablePackageV2
        /// .InitializeInstanceAsync) başlattığında o static hiç set edilmiyor (bu projede canlı
        /// olarak doğrulandı — servis CoreRegistry'de kayıtlıyken static null kalıp
        /// ServicesInitializationException atıyordu). Resmî erişim yolu paketin
        /// UnityServices.Instance.GetLeaderboardsService() extension'ı; static'e yalnızca
        /// yedek olarak düşülür.
        /// </summary>
        private static ILeaderboardsService Service
        {
            get
            {
                try
                {
                    var svc = UnityServices.Instance?.GetLeaderboardsService();
                    if (svc != null) return svc;
                }
                catch { /* kayıt yoksa aşağıdaki yedeğe düş */ }

                try { return LeaderboardsService.Instance; }
                catch { return null; }
            }
        }

        // ── Kupa güncelleme ──────────────────────────────────────────────────

        /// <summary>
        /// TurnManager.AnnounceMatchResultClientRpc tarafından her online maç sonunda, her makinede
        /// kendi yerel sonucuyla çağrılır (beraberlikte hiç çağrılmaz — kupa değişimi yok).
        /// </summary>
        public void ReportOnlineMatchResult(bool localPlayerWon)
            => ReportOnlineMatchResult(localPlayerWon, null, null);

        /// <summary>
        /// TurnManager.AnnounceMatchResultClientRpc tarafından her online maç sonunda, her makinede
        /// kendi yerel sonucuyla çağrılır (beraberlikte hiç çağrılmaz — kupa değişimi yok).
        ///
        /// <para><paramref name="matchId"/> ve <paramref name="opponentPlayerId"/> verilirse kupa,
        /// iki tarafın bildirimini karşılaştıran Cloud Code modülüne gönderilir; modül henüz
        /// yayınlanmadıysa (ya da çağrı başarısız olursa) eski doğrudan gönderime düşülür.
        /// Yerel gösterim her hâlükârda hemen güncellenir — oyuncu maç sonu ekranında kupasının
        /// değiştiğini görmeli, ağın durumu bunu beklettirmemeli.</para>
        /// </summary>
        public void ReportOnlineMatchResult(bool localPlayerWon, string matchId, string opponentPlayerId)
        {
            int    delta  = localPlayerWon ? +TrophiesPerWin : -TrophiesPerLoss;
            string suffix = AccountSuffix;
            if (!TotalKnown(suffix))
            {
                PlayerPrefs.SetInt(PendingPrefPrefix + suffix, PlayerPrefs.GetInt(PendingPrefPrefix + suffix, 0) + delta);
                PlayerPrefs.Save();
                _ = AttestThenSyncAsync(suffix, delta, localPlayerWon, matchId, opponentPlayerId);
                return;
            }

            int total = Mathf.Max(0, Trophies + delta);
            PlayerPrefs.SetInt(UnsentPrefPrefix + suffix, 1);
            StoreTrophies(total);

            _ = SubmitResultAsync(total, localPlayerWon, matchId, opponentPlayerId);
        }

        /// <summary>The total is unknown, but the opponent's report still waits for this one.</summary>
        private async Task AttestThenSyncAsync(string suffix, int delta, bool localPlayerWon,
                                               string matchId, string opponentPlayerId)
        {
            string pendingKey = PendingPrefPrefix + suffix;
            if (await MatchAttestation.SubmitAsync(matchId, opponentPlayerId, localPlayerWon) &&
                PlayerPrefs.HasKey(pendingKey))   // the module writes the trophies itself
            {
                PlayerPrefs.SetInt(pendingKey, PlayerPrefs.GetInt(pendingKey) - delta);
                PlayerPrefs.Save();
            }
            await SyncTrophiesAsync();
        }

        /// <summary>Önce çift taraflı doğrulama, olmazsa eski tek taraflı gönderim.</summary>
        private async Task SubmitResultAsync(int trophies, bool localPlayerWon,
                                             string matchId, string opponentPlayerId)
        {
            bool attested = await MatchAttestation.SubmitAsync(matchId, opponentPlayerId, localPlayerWon);
            if (attested)           // modül skoru kendisi yazdı
            {
                PlayerPrefs.DeleteKey(UnsentPrefPrefix + AccountSuffix);
                return;
            }

            await SubmitScoreAsync(trophies);
        }

        private async Task SubmitScoreAsync(int trophies)
        {
            if (!ServicesReady) return;
            var svc = Service;
            if (svc == null) return;
            try
            {
                string suffix = AccountSuffix;
                await svc.AddPlayerScoreAsync(LeaderboardId, trophies);
                // A later result may be on its way with a newer total.
                if (suffix == AccountSuffix && Trophies == trophies)
                {
                    PlayerPrefs.DeleteKey(UnsentPrefPrefix + suffix);
                    PlayerPrefs.Save();
                }
            }
            catch (Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[LeaderboardManager] Score submit failed: {e.Message}");
#endif
                return;
            }

            // BIR_NUMARA/KOZMIK_AVCI: skor gönderildikten sonra güncel sıralamayı öğren — achievement
            // kontrolünün "anında" olması gerekmiyor, maç-sonu ekranı zaten bunu beklemiyor, bu yüzden
            // ayrı bir fire-and-forget adım olarak yeterli (senkron bir API'ye ihtiyaç yoktu).
            try
            {
                var own = await FetchOwnEntryAsync();
                if (own != null) CosmicRumble.Achievements.AchievementEvents.FireLeaderboardRankKnown(own.Rank);
            }
            catch (Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[LeaderboardManager] Rank check failed: {e.Message}");
#endif
            }
        }

        // ── Okuma (panel için) ───────────────────────────────────────────────

        /// <summary>İlk <paramref name="limit"/> girişi döner; hata/servis yoksa boş liste.</summary>
        public async Task<List<LeaderboardEntry>> FetchTopAsync(int limit = 50)
        {
            var svc = Service;
            if (!ServicesReady || svc == null)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[LeaderboardManager] Fetch skipped — ready={ServicesReady} service={(svc != null)}");
#endif
                return new List<LeaderboardEntry>();
            }
            try
            {
                var page = await svc.GetScoresAsync(
                    LeaderboardId, new GetScoresOptions { Offset = 0, Limit = limit });
                return page.Results ?? new List<LeaderboardEntry>();
            }
            catch (Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[LeaderboardManager] Fetch failed: {e.Message}");
#endif
                return new List<LeaderboardEntry>();
            }
        }

        /// <summary>Yerel oyuncunun kendi girişini döner; skoru hiç yoksa/hata olursa null.</summary>
        public async Task<LeaderboardEntry> FetchOwnEntryAsync()
        {
            var svc = Service;
            if (!ServicesReady || svc == null) return null;
            try
            {
                return await svc.GetPlayerScoreAsync(LeaderboardId);
            }
            catch
            {
                return null; // skor yok (henüz hiç online maç oynanmamış) — normal durum
            }
        }

        /// <summary>
        /// Leaderboard'da anonim "Player#1234" yerine oyuncunun görünen adının çıkması için UGS
        /// player name'i eşitler. Bağlı hesapta kullanıcı adı, değilse PlayerIdentity'nin ürettiği
        /// kalıcı takma ad gönderilir ("Misafir/Guest" hiçbir zaman görünmez).
        /// </summary>
        public async Task SyncPlayerNameAsync()
        {
            if (!ServicesReady) return;

            string name = PlayerIdentity.Get();
            if (string.IsNullOrWhiteSpace(name)) return;

            // UGS player name kuralları: boşluk yok, max 50 karakter.
            name = name.Replace(" ", "_");
            if (name.Length > 50) name = name.Substring(0, 50);

            try
            {
                await AuthenticationService.Instance.UpdatePlayerNameAsync(name);
            }
            catch (Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[LeaderboardManager] Player name sync failed: {e.Message}");
#endif
            }
        }

        // ── Account deletion ─────────────────────────────────────────────────

        /// <summary>
        /// Takes the player out of the ranking before the account is deleted. The client API has no
        /// call that deletes a score (only the admin API has), so the entry is renamed and set to 0.
        /// Throws on a network or service error; a player without an entry is not an error.
        /// </summary>
        public async Task AnonymiseOwnEntryAsync()
        {
            var svc = Service;
            if (!ServicesReady || svc == null) throw new InvalidOperationException("Leaderboards not ready");

            try { await svc.GetPlayerScoreAsync(LeaderboardId); }
            catch (LeaderboardsException e) when (e.Reason == LeaderboardsExceptionReason.EntryNotFound ||
                                                  e.Reason == LeaderboardsExceptionReason.LeaderboardNotFound)
            {
                return;
            }

            await AuthenticationService.Instance.UpdatePlayerNameAsync(AccountDeletion.AnonymousName);
            await svc.AddPlayerScoreAsync(LeaderboardId, 0);
        }

        /// <summary>Clears the trophy count cached on this device (null: the guest's).</summary>
        public static void ForgetLocalTrophies(string userFileKey)
        {
            string suffix = userFileKey ?? "guest";
            PlayerPrefs.DeleteKey(TrophyPrefPrefix + suffix);
            PlayerPrefs.DeleteKey(TrophySigPrefPrefix + suffix);
            PlayerPrefs.DeleteKey(PendingPrefPrefix + suffix);
            PlayerPrefs.DeleteKey(UnsentPrefPrefix + suffix);
        }

        // ── Lig/Arena (Clash Royale arena karşılığı, kupa aralığına göre) ────

        public static string GetLeagueName(int trophies) => trophies switch
        {
            < 300  => "Asteroid League",
            < 600  => "Moon League",
            < 1000 => "Planet League",
            < 1500 => "Star League",
            < 2200 => "Nebula League",
            _      => "Galaxy League"
        };
    }
}
