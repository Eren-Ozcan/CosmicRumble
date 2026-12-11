using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.Authentication;
using Unity.Services.Friends;
using Unity.Services.Friends.Exceptions;
using Unity.Services.Friends.Models;
using Unity.Services.Friends.Notifications;
using CosmicRumble.Localization;

namespace CosmicRumble.Social
{
    /// <summary>Presence "activity" yükü — arkadaşlar listesinde durum + kupa gösterimi için.</summary>
    [Serializable]
    public class PresenceActivity
    {
        public string status;   // "in_menu" / "in_match" — dile bağımsız protokol değeri, SocialPanelUI görüntüde çevirir
        public int    trophies;
    }

    /// <summary>MessageAsync ile arkadaşa gönderilen maç daveti (session kodu taşır).</summary>
    [Serializable]
    public class MatchInviteMessage
    {
        public string type = "match_invite";
        public string code;
        public string fromName;
    }

    /// <summary>Öğrencinin eğitimi tamamladığını mentoruna bildiren kredi mesajı
    /// (bkz. <see cref="MentorLink"/> — OGRETMEN başarımı).</summary>
    [Serializable]
    public class MentorCreditMessage
    {
        public string type = "mentor_credit";
        public string fromName;
    }

    /// <summary>
    /// UGS Friends servisi sarmalayıcısı. Kurallar:
    /// - InitializeAsync yalnızca oturum açıldıktan SONRA çağrılabilir; hesap değişiminde
    ///   (farklı PlayerId) yeniden init gerekir — _initializedForPlayerId guard'ı bunu yönetir.
    ///   Tek giriş noktası MainMenuUI.BootstrapSequence (hesap değişimi zaten sahneyi yeniliyor).
    /// - Başarısızlıkta IsAvailable=false kalır; SOSYAL panel "şu an kullanılamıyor" gösterir,
    ///   oyun etkilenmez.
    /// - MessageAsync yalnızca ONLINE kullanıcılara ulaşır (offline kutusu yok) — davet butonu
    ///   UI'da presence ile kilitlenir, gönderim fire-and-forget'tir.
    /// Arkadaş kodu = UGS PlayerName ("Nova731#1234") — bootstrap SyncPlayerNameAsync'i erken çağırır.
    /// </summary>
    public class FriendsManager : MonoBehaviour
    {
        public static FriendsManager Instance { get; private set; }

        /// <summary>Friends servisi bu oturum için kullanılabilir mi.</summary>
        public bool IsAvailable { get; private set; }

        string _initializedForPlayerId;
        bool   _eventsSubscribed;
        Task   _initTask;

        /// <summary>Arkadaş listesi veya istekler değişti (ekleme/silme/kabul).</summary>
        public event Action OnRelationshipsChanged;
        /// <summary>Bir arkadaşın çevrimiçi durumu/aktivitesi değişti.</summary>
        public event Action OnPresenceUpdated;
        /// <summary>Maç daveti geldi (mesaj, gönderenin PlayerId'si).</summary>
        public event Action<MatchInviteMessage, string> OnMatchInvite;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        // ── Init / lifecycle ─────────────────────────────────────────────

        /// <summary>Oturum açıldıktan sonra çağrılır; aynı PlayerId için tekrar çağrılması no-op.
        /// Hesap değişiminde (yeni PlayerId) yeniden init eder.</summary>
        public Task EnsureInitializedAsync()
        {
            if (!AuthenticationService.Instance.IsSignedIn)
                return Task.CompletedTask;

            string playerId = AuthenticationService.Instance.PlayerId;
            if (_initializedForPlayerId == playerId && IsAvailable)
                return Task.CompletedTask;
            if (_initTask != null && !_initTask.IsCompleted)
                return _initTask;

            _initTask = InitializeAsync(playerId);
            return _initTask;
        }

        async Task InitializeAsync(string playerId)
        {
            try
            {
                ClearFailedCleanup();
                await FriendsService.Instance.InitializeAsync();
                _initializedForPlayerId = playerId;
                IsAvailable = true;
                SubscribeEvents();
                await SetPresenceAsync(Availability.Online, CurrentActivityStatus());
                OnRelationshipsChanged?.Invoke();

                // OGRETMEN: mentor krediyi almadan (o an cevrimdisiydi) kaldiysa burada
                // yeniden denenir — servis ancak simdi hazir oldu.
                MentorLink.TryDeliverCredit();
            }
            catch (Exception e)
            {
                IsAvailable = false;
#if UNITY_EDITOR
                Debug.LogWarning($"[FriendsManager] Initialize failed: {e.Message}");
#endif
            }
        }

        /// <summary>
        /// Works around a bug in com.unity.services.friends: on sign-out it unsubscribes from the
        /// notifications, which fails because the connection is already gone (error 23002). It keeps
        /// that failed task and awaits it in every later InitializeAsync, so after a log-out or an
        /// account switch the friends list stayed dead until the app was restarted. There is no
        /// public way to reset it. If the field is renamed in an update, this does nothing.
        /// </summary>
        static void ClearFailedCleanup()
        {
            var service = FriendsService.Instance;
            var field = service.GetType().GetField("m_CleanupTask",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (field?.GetValue(service) is Task { IsFaulted: true })
                field.SetValue(service, Task.CompletedTask);
        }

        void SubscribeEvents()
        {
            if (_eventsSubscribed) return; // FriendsService kalıcı — çifte abonelik olmasın
            _eventsSubscribed = true;

            FriendsService.Instance.RelationshipAdded   += _ => OnRelationshipsChanged?.Invoke();
            FriendsService.Instance.RelationshipDeleted += _ => OnRelationshipsChanged?.Invoke();
            FriendsService.Instance.PresenceUpdated     += _ => OnPresenceUpdated?.Invoke();
            FriendsService.Instance.MessageReceived     += HandleMessageReceived;
        }

        void HandleMessageReceived(IMessageReceivedEvent e)
        {
            try
            {
                // Mesajın hangi tür olduğu yalnızca gövdesindeki "type" alanından anlaşılıyor;
                // önce davet olarak okunur, tutmazsa mentor kredisi olarak denenir.
                var invite = e.GetAs<MatchInviteMessage>();
                if (invite != null && invite.type == "match_invite" && !string.IsNullOrEmpty(invite.code))
                {
                    OnMatchInvite?.Invoke(invite, e.UserId);
                    return;
                }

                var credit = e.GetAs<MentorCreditMessage>();
                if (credit != null && credit.type == "mentor_credit")
                {
                    // OGRETMEN: davet ettiğimiz yeni oyuncu eğitimi bitirdi.
                    CosmicRumble.Achievements.AchievementEvents.FireMenteeTutorialCompleted();
                }
            }
            catch (Exception ex)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[FriendsManager] Unreadable message ignored: {ex.Message}");
#endif
            }
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!IsAvailable) return;
            _ = SetPresenceAsync(Availability.Online, CurrentActivityStatus());
        }

        void OnApplicationPause(bool paused)
        {
            if (!IsAvailable) return;
            _ = SetPresenceAsync(paused ? Availability.Away : Availability.Online, CurrentActivityStatus());
        }

        static string CurrentActivityStatus() =>
            SceneManager.GetActiveScene().name == SceneNames.Game ? "in_match" : "in_menu";

        // ── Data access ──────────────────────────────────────────────────

        public IReadOnlyList<Relationship> Friends =>
            IsAvailable ? FriendsService.Instance.Friends : System.Array.Empty<Relationship>();

        public IReadOnlyList<Relationship> IncomingRequests =>
            IsAvailable ? FriendsService.Instance.IncomingFriendRequests : System.Array.Empty<Relationship>();

        /// <summary>Kendi arkadaş kodun ("Nova731#1234"). Bootstrap player name'i erken eşitler;
        /// yine de boşsa sunucudan çeker.</summary>
        public async Task<string> GetOwnFriendCodeAsync()
        {
            try
            {
                string name = AuthenticationService.Instance.PlayerName;
                if (string.IsNullOrEmpty(name))
                    name = await AuthenticationService.Instance.GetPlayerNameAsync();
                return name;
            }
            catch { return null; }
        }

        // ── Actions ──────────────────────────────────────────────────────

        /// <summary>"Nova731#1234" koduyla (veya '#' içermiyorsa ham PlayerId ile) arkadaşlık
        /// isteği gönderir.</summary>
        public async Task<(bool success, string error)> AddFriendByCodeAsync(string code)
        {
            if (!IsAvailable) return (false, Loc.T("Friends system is currently unavailable."));
            code = code?.Trim();
            if (string.IsNullOrEmpty(code)) return (false, Loc.T("Enter an ID."));

            try
            {
                if (code.Contains("#")) await FriendsService.Instance.AddFriendByNameAsync(code);
                else                    await FriendsService.Instance.AddFriendAsync(code);
                OnRelationshipsChanged?.Invoke();
                return (true, null);
            }
            catch (Exception e) { return (false, FriendlyError(e)); }
        }

        public async Task<(bool success, string error)> AcceptRequestAsync(string memberId)
        {
            if (!IsAvailable) return (false, Loc.T("Friends system is currently unavailable."));
            try
            {
                // Gelen isteği kabul = karşı tarafı arkadaş eklemek
                await FriendsService.Instance.AddFriendAsync(memberId);
                OnRelationshipsChanged?.Invoke();
                return (true, null);
            }
            catch (Exception e) { return (false, FriendlyError(e)); }
        }

        public async Task<(bool success, string error)> DeclineRequestAsync(string memberId)
        {
            if (!IsAvailable) return (false, Loc.T("Friends system is currently unavailable."));
            try
            {
                await FriendsService.Instance.DeleteIncomingFriendRequestAsync(memberId);
                OnRelationshipsChanged?.Invoke();
                return (true, null);
            }
            catch (Exception e) { return (false, FriendlyError(e)); }
        }

        public async Task<(bool success, string error)> RemoveFriendAsync(string memberId)
        {
            if (!IsAvailable) return (false, Loc.T("Friends system is currently unavailable."));
            try
            {
                await FriendsService.Instance.DeleteFriendAsync(memberId);
                OnRelationshipsChanged?.Invoke();
                return (true, null);
            }
            catch (Exception e) { return (false, FriendlyError(e)); }
        }

        /// <summary>Arkadaşa maç daveti yollar (yalnızca ONLINE arkadaşlara ulaşır).</summary>
        public async Task<(bool success, string error)> SendMatchInviteAsync(string memberId, string sessionCode)
        {
            if (!IsAvailable) return (false, Loc.T("Friends system is currently unavailable."));
            try
            {
                var msg = new MatchInviteMessage
                {
                    code     = sessionCode,
                    fromName = PlayerIdentity.Get(),
                };
                await FriendsService.Instance.MessageAsync(memberId, msg);
                return (true, null);
            }
            catch (Exception e) { return (false, FriendlyError(e)); }
        }

        /// <summary>Mentora "davet ettiğin oyuncu eğitimi bitirdi" kredisini yollar.
        /// Yalnızca ONLINE mentora ulaşır; ulaşmazsa MentorLink sonraki açılışta yeniden dener.</summary>
        public async Task<bool> SendMentorCreditAsync(string mentorId)
        {
            if (!IsAvailable || string.IsNullOrEmpty(mentorId)) return false;
            try
            {
                await FriendsService.Instance.MessageAsync(mentorId,
                    new MentorCreditMessage { fromName = PlayerIdentity.Get() });
                return true;
            }
            catch { return false; }
        }

        public async Task SetPresenceAsync(Availability availability, string status)
        {
            if (!IsAvailable) return;
            try
            {
                var activity = new PresenceActivity
                {
                    status   = status,
                    trophies = Cloud.LeaderboardManager.Instance != null
                        ? Cloud.LeaderboardManager.Instance.Trophies : 0,
                };
                await FriendsService.Instance.SetPresenceAsync(availability, activity);
            }
            catch (Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[FriendsManager] SetPresence failed: {e.Message}");
#endif
            }
        }

        /// <summary>
        /// Deletes every relationship of the player (friends, requests both ways, blocks) before the
        /// account is deleted; the service does not do it by itself. Throws when it cannot finish.
        /// </summary>
        public async Task DeleteAllRelationshipsAsync()
        {
            await EnsureInitializedAsync();
            // The usual start also opens the notification connection, and fails when that does
            // (error 23002). Deleting needs no notifications, so start without them. Throws if the
            // service itself cannot be reached.
            if (!IsAvailable)
            {
                ClearFailedCleanup();
                await FriendsService.Instance.InitializeAsync(new Unity.Services.Friends.Options.InitializeOptions().WithEvents(false));
            }

            foreach (var relationship in new List<Relationship>(FriendsService.Instance.Relationships))
                await FriendsService.Instance.DeleteRelationshipAsync(relationship.Id);
            await SetPresenceAsync(Availability.Offline, "");
        }

        /// <summary>The signed-in player is gone; the next sign-in starts the service again.</summary>
        public void ForgetSession()
        {
            IsAvailable = false;
            _initializedForPlayerId = null;
        }

        /// <summary>
        /// UGS hatasını oyuncuya gösterilebilir bir cümleye çevirir. Ham SDK metni (ve kodu)
        /// yalnızca log'a gider: ekranda "Action failed: RelationshipAlreadyExists (24012)"
        /// gibi bir satır görmek oyuncuya hiçbir şey anlatmıyordu. Tanınmayan her durum tek bir
        /// genel mesaja düşer.
        /// </summary>
        static string FriendlyError(Exception e)
        {
            // UNITY_EDITOR dışında (standalone -logFile) da görünsün diye şartsız log.
            Debug.LogWarning($"[FriendsManager] Action failed: {e.GetType().Name}: {e.Message}" +
                              (e is FriendsServiceException fse ? $" | code={fse.ErrorCode} ({(int)fse.ErrorCode}) status={(int)fse.StatusCode}" : "") +
                              (e.InnerException != null ? $" | inner={e.InnerException.GetType().Name}: {e.InnerException.Message}" : ""));

            if (e is RelationshipNotFoundException)
                return Loc.T("No player found with this ID.");

            if (e is FriendsServiceException ex)
            {
                switch (ex.ErrorCode)
                {
                    case FriendsErrorCode.RelationshipAlreadyExists:
                    case FriendsErrorCode.FriendshipAlreadyExists:
                        return Loc.T("This player is already your friend or a request was already sent.");

                    case FriendsErrorCode.UserTargetingSelf:
                    case FriendsErrorCode.InvalidCreateTarget:
                        return Loc.T("You can't add yourself.");

                    case FriendsErrorCode.ActionUnauthorizedWhenBlocked:
                        return Loc.T("This player is blocked.");

                    case FriendsErrorCode.FriendshipDoesNotExist:
                    case FriendsErrorCode.RelationshipNotFound:
                        return Loc.T("No player found with this ID.");

                    case FriendsErrorCode.GetTargetUserFormat:
                    case FriendsErrorCode.BadRequest:
                    case FriendsErrorCode.SwaggerValidation:
                        return Loc.T("That ID doesn't look right.");

                    case FriendsErrorCode.NetworkError:
                    case FriendsErrorCode.NotificationConnectionError:
                        return Loc.T("No connection — check your internet.");

                    case FriendsErrorCode.ProjectNotEnabled:
                        return Loc.T("Friends system is currently unavailable.");
                }

                if (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
                    return Loc.T("No player found with this ID.");
            }

            return Loc.T("Couldn't complete that — please try again.");
        }
    }
}
