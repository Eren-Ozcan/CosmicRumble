using System.Collections.Generic;
using UnityEngine;

namespace CosmicRumble.Achievements
{
    /// <summary>
    /// Listens to AchievementEvents, maintains counters, and drives AchievementManager.
    /// All per-match state resets on match start (FirePlayerCountInMatch with count > 0 used as proxy,
    /// but explicit ResetMatchState() can be called by TurnManager).
    /// </summary>
    public class AchievementTracker : MonoBehaviour
    {
        public static AchievementTracker Instance { get; private set; }

        // ── Per-match state ──
        private int  _matchShotsFired;
        private int  _matchShotsHit;
        private int  _matchDamageTaken;
        private int  _matchTurnCount;
        private int  _matchTeleportUses;
        private int  _matchShieldBlocks;
        private int  _matchPlayerCount;
        private int  _consecutiveShotgunVictims;

        private readonly HashSet<string> _weaponsUsedInMatch   = new HashSet<string>();
        private readonly HashSet<string> _uniqueOpponents      = new HashSet<string>();
        private readonly HashSet<string> _abilitiesUsedInMatch = new HashSet<string>();
        private readonly HashSet<string> _matchDamagedTargets  = new HashSet<string>();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()  => Subscribe();
        private void OnDisable() => Unsubscribe();
        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            AchievementEvents.OnMatchWon            += HandleMatchWon;
            AchievementEvents.OnMatchLost           += HandleMatchLost;
            AchievementEvents.OnRankedMatchCompleted += HandleRankedMatchCompleted;
            AchievementEvents.OnFriendMatchCompleted += HandleFriendMatchCompleted;
            AchievementEvents.OnMenteeTutorialCompleted += HandleMenteeTutorialCompleted;
            AchievementEvents.OnLeaderboardRankKnown += HandleLeaderboardRankKnown;
            AchievementEvents.OnDamageDealt         += HandleDamageDealt;
            AchievementEvents.OnDamageTaken         += HandleDamageTaken;
            AchievementEvents.OnWeaponUsed          += HandleWeaponUsed;
            AchievementEvents.OnAbilityUsed         += HandleAbilityUsed;
            AchievementEvents.OnHeadshotLanded      += HandleHeadshot;
            AchievementEvents.OnMatchCompleted      += HandleMatchCompleted;
            AchievementEvents.OnPlanetDestroyed     += HandlePlanetDestroyed;
            AchievementEvents.OnShotFired           += HandleShotFired;
            AchievementEvents.OnTurnCompleted       += HandleTurnCompleted;
            AchievementEvents.OnPlayerCountInMatch  += HandlePlayerCount;
            AchievementEvents.OnPlayerDefeated      += HandlePlayerDefeated;
            AchievementEvents.OnDamagedTarget       += HandleDamagedTarget;
            AchievementEvents.OnDefeatedBy           += HandleDefeatedBy;
            AchievementEvents.OnBlackHolePulled     += HandleBlackHolePulled;
            AchievementEvents.OnRpgMultiHit         += HandleRpgMultiHit;
            AchievementEvents.OnGrenadeMultiHit     += HandleGrenadeMultiHit;
            AchievementEvents.OnShotgunPelletHit    += HandleShotgunPelletHit;
            AchievementEvents.OnBatHammerKnockOff   += HandleBatHammerKnockOff;
            AchievementEvents.OnBatHammerChain      += HandleBatHammerChain;
            AchievementEvents.OnSuperJumpEnemyLand  += HandleSuperJumpEnemyLand;
            AchievementEvents.OnPlanetChangedViaJump+= HandlePlanetChangedViaJump;
            AchievementEvents.OnTeleportKill        += HandleTeleportKill;
            AchievementEvents.OnShieldBlocked       += HandleShieldBlocked;
            AchievementEvents.OnPistolHit           += HandlePistolHit;
            AchievementEvents.OnBombHitPlanet       += HandleBombHitPlanet;
            AchievementEvents.OnWonAtLastBreath     += HandleLastBreath;
            AchievementEvents.OnWonAsUnderdog       += HandleUnderdog;
        }

        private void Unsubscribe()
        {
            AchievementEvents.OnMatchWon            -= HandleMatchWon;
            AchievementEvents.OnMatchLost           -= HandleMatchLost;
            AchievementEvents.OnRankedMatchCompleted -= HandleRankedMatchCompleted;
            AchievementEvents.OnFriendMatchCompleted -= HandleFriendMatchCompleted;
            AchievementEvents.OnMenteeTutorialCompleted -= HandleMenteeTutorialCompleted;
            AchievementEvents.OnLeaderboardRankKnown -= HandleLeaderboardRankKnown;
            AchievementEvents.OnDamageDealt         -= HandleDamageDealt;
            AchievementEvents.OnDamageTaken         -= HandleDamageTaken;
            AchievementEvents.OnWeaponUsed          -= HandleWeaponUsed;
            AchievementEvents.OnAbilityUsed         -= HandleAbilityUsed;
            AchievementEvents.OnHeadshotLanded      -= HandleHeadshot;
            AchievementEvents.OnMatchCompleted      -= HandleMatchCompleted;
            AchievementEvents.OnPlanetDestroyed     -= HandlePlanetDestroyed;
            AchievementEvents.OnShotFired           -= HandleShotFired;
            AchievementEvents.OnTurnCompleted       -= HandleTurnCompleted;
            AchievementEvents.OnPlayerCountInMatch  -= HandlePlayerCount;
            AchievementEvents.OnPlayerDefeated      -= HandlePlayerDefeated;
            AchievementEvents.OnDamagedTarget       -= HandleDamagedTarget;
            AchievementEvents.OnDefeatedBy           -= HandleDefeatedBy;
            AchievementEvents.OnBlackHolePulled     -= HandleBlackHolePulled;
            AchievementEvents.OnRpgMultiHit         -= HandleRpgMultiHit;
            AchievementEvents.OnGrenadeMultiHit     -= HandleGrenadeMultiHit;
            AchievementEvents.OnShotgunPelletHit    -= HandleShotgunPelletHit;
            AchievementEvents.OnBatHammerKnockOff   -= HandleBatHammerKnockOff;
            AchievementEvents.OnBatHammerChain      -= HandleBatHammerChain;
            AchievementEvents.OnSuperJumpEnemyLand  -= HandleSuperJumpEnemyLand;
            AchievementEvents.OnPlanetChangedViaJump-= HandlePlanetChangedViaJump;
            AchievementEvents.OnTeleportKill        -= HandleTeleportKill;
            AchievementEvents.OnShieldBlocked       -= HandleShieldBlocked;
            AchievementEvents.OnPistolHit           -= HandlePistolHit;
            AchievementEvents.OnBombHitPlanet       -= HandleBombHitPlanet;
            AchievementEvents.OnWonAtLastBreath     -= HandleLastBreath;
            AchievementEvents.OnWonAsUnderdog       -= HandleUnderdog;
        }

        // ── Public reset called by TurnManager at match start ────────────────
        public void ResetMatchState()
        {
            _matchShotsFired          = 0;
            _matchShotsHit            = 0;
            _matchDamageTaken         = 0;
            _matchTurnCount           = 0;
            _matchTeleportUses        = 0;
            _matchShieldBlocks        = 0;
            _matchPlayerCount         = 0;
            PlayerCredit.ChangedPlanet = false;
            _consecutiveShotgunVictims = 0;
            _weaponsUsedInMatch.Clear();
            _abilitiesUsedInMatch.Clear();
            _matchDamagedTargets.Clear();
        }

        // ── Handlers ─────────────────────────────────────────────────────────

        private void HandleMatchWon()
        {
            var am = AchievementManager.Instance;
            if (am == null) return;

            am.UnlockAchievement("FIRST_BLOOD");   // no counter: progress alone never opened it
            am.Advance("VETERAN_10",     1);
            am.Advance("SAVAS_MAKINESI", 1);
            am.Advance("EFSANE",         1);
            am.Advance("COSMIC_100",     1);

            if (_matchDamageTaken == 0)
                am.UnlockAchievement("FLAWLESS");

            if (_matchTurnCount <= 5)
                am.UnlockAchievement("HIZLI_BITIR");

            if (_matchPlayerCount >= 8)
                am.UnlockAchievement("SAMPIYONLAR");

            if (_matchPlayerCount == 2)
                am.Advance("DUELLO_SAMPIYONU", 1);

            if (_weaponsUsedInMatch.Count >= 5)
                am.UnlockAchievement("TAM_CEPHANE");

            if (_matchTeleportUses >= 5)
                am.UnlockAchievement("KUANTUM");

            if (_matchShieldBlocks >= 3)
                am.UnlockAchievement("KALKAN_DUVARI");

            // Accuracy: min 10 shots, >= 80% hit
            if (_matchShotsFired >= 10)
            {
                float acc = (float)_matchShotsHit / _matchShotsFired;
                if (acc >= 0.8f) am.UnlockAchievement("ISABETLI");
            }
        }

        private const string RevengeTargetPrefKey = "cr_intikam_target";
        private const string OpponentsPrefKey     = "cr_opponents";

        private void HandleMatchLost(string winnerName)
        {
            // INTIKAM'ın hedef ataması artık burada değil, HandleDefeatedBy'da — maçın nihai
            // kazananı FFA/takım modlarında "beni öldüren kişi" ile aynı olmayabilir (bkz. o
            // metodun yorumu). 1v1'de ikisi zaten hep aynı kişiye denk gelir, davranış değişmez.
        }

        /// <summary>INTIKAM: "beni kim öldürdü" — CombatEventReporter'ın öldürücü darbe anında
        /// yaydığı gerçek saldırgan kimliği (maç kazananı değil). Yalnızca KENDİ karakterimiz
        /// öldürüldüyse hedefi kaydeder; başka bir oyuncunun ölümü bizi ilgilendirmez.</summary>
        private void HandleDefeatedBy(string victimName, string attackerName)
        {
            if (victimName != PlayerIdentity.Get()) return;
            if (string.IsNullOrEmpty(attackerName) || attackerName == victimName) return; // kendine isabet hedef sayılmaz

            PlayerPrefs.SetString(RevengeTargetPrefKey, attackerName);
            PlayerPrefs.Save();
        }

        private void HandleDamageDealt(int amount)
        {
            var am = AchievementManager.Instance;
            if (am == null) return;
            am.Advance("DAMAGE_1K",   amount);
            am.Advance("DAMAGE_50K",  amount);
            am.Advance("DAMAGE_250K", amount);
        }

        private void HandleDamageTaken(int amount)
        {
            _matchDamageTaken   += amount;
            AchievementManager.Instance?.Advance("SAGLAMDURUG", amount);
        }

        private void HandleWeaponUsed(string weaponId)
        {
            if (PlayerCredit.InTraining) return;
            _weaponsUsedInMatch.Add(weaponId);
            var am = AchievementManager.Instance;
            if (am == null) return;

            if (weaponId == "weapon_rpg")          am.Advance("PATLAMA_UZMANI", 1);
            else if (weaponId == "weapon_grenade") am.Advance("PIM_CEKICI", 1);
        }

        private void HandlePistolHit()     => AchievementManager.Instance?.Advance("TABANCALI", 1);
        private void HandleBombHitPlanet() => AchievementManager.Instance?.UnlockAchievement("BOMBA_IMHA");
        private void HandleLastBreath()    => AchievementManager.Instance?.UnlockAchievement("SON_NEFES");
        private void HandleUnderdog()      => AchievementManager.Instance?.UnlockAchievement("UNDERDOG");

        private void HandleAbilityUsed(string abilityId)
        {
            if (PlayerCredit.InTraining) return;
            _abilitiesUsedInMatch.Add(abilityId);

            if (abilityId == "skill_teleport")
            {
                _matchTeleportUses++;
            }
        }

        private void HandleHeadshot()
        {
            AchievementManager.Instance?.Advance("KESKIN_NISANCI", 1);
        }

        private void HandleMatchCompleted(int shots)
        {
            // "shots" counts everybody's; the own ones are in _matchShotsFired.
            AchievementManager.Instance?.Advance("GALAKSI_TAMIRCISI", 1);
        }

        private void HandlePlanetDestroyed()
        {
            AchievementManager.Instance?.Advance("GEZEGEN_KATILI", 1);
        }

        private void HandleShotFired(bool isHit)
        {
            _matchShotsFired++;
            if (isHit) _matchShotsHit++;
            var am = AchievementManager.Instance;
            if (am == null) return;
            am.Advance("SHOTS_100", 1);
            am.Advance("SHOTS_1K",  1);
            if (_matchShotsFired > am.GetProgress("TETIKCI")) am.UpdateProgress("TETIKCI", _matchShotsFired);
        }

        private void HandleTurnCompleted(int turnCount)
        {
            _matchTurnCount = turnCount;
        }

        private void HandlePlayerCount(int count)
        {
            ResetMatchState();   // a new match: nothing of the last one counts
            _matchPlayerCount = count;
        }

        private void HandlePlayerDefeated(string playerId)
        {
            if (AchievementManager.Instance != null && !AchievementManager.Instance.IsUnlocked("SOSYAL_KELEBEK"))
            {
                if (_uniqueOpponents.Count == 0)
                    _uniqueOpponents.UnionWith(PlayerPrefs.GetString(OpponentsPrefKey, "").Split('\n'));
                _uniqueOpponents.Remove("");
                if (_uniqueOpponents.Add(playerId))
                {
                    PlayerPrefs.SetString(OpponentsPrefKey, string.Join("\n", _uniqueOpponents));
                    PlayerPrefs.Save();
                }
                AchievementManager.Instance.UpdateProgress("SOSYAL_KELEBEK",
                    Mathf.Max(AchievementManager.Instance.GetProgress("SOSYAL_KELEBEK"), _uniqueOpponents.Count));
            }

            // INTIKAM: az önce yendiğimiz kişi, önceki maçta bizi yenen kişiyle aynıysa tetiklenir.
            if (playerId == PlayerPrefs.GetString(RevengeTargetPrefKey, ""))
            {
                AchievementManager.Instance?.UnlockAchievement("INTIKAM");
                PlayerPrefs.DeleteKey(RevengeTargetPrefKey);
                PlayerPrefs.Save();
            }
        }

        // ── SOSYAL (kalan 6, 2026-07-10) ────────────────────────────────────

        /// <summary>REKABETCI: dereceli (Quick Match) bir maç tamamlandı — 1v1'de kazan/kaybet fark
        /// etmez, her sonuç zaten "top 3" (2 oyuncudan biri) içindedir.</summary>
        private void HandleRankedMatchCompleted()
        {
            AchievementManager.Instance?.UnlockAchievement("REKABETCI");
        }

        private const string FriendMatchCountPrefPrefix = "cr_friend_matches_";

        /// <summary>Clears the counters kept outside the save file, when the account is deleted.</summary>
        public static void ForgetLocalCounters(System.Collections.Generic.IEnumerable<string> friendIds)
        {
            PlayerPrefs.DeleteKey(RevengeTargetPrefKey);
            PlayerPrefs.DeleteKey(OpponentsPrefKey);
            foreach (string id in friendIds) PlayerPrefs.DeleteKey(FriendMatchCountPrefPrefix + id);
        }

        /// <summary>KOZMIK_EKIP: "aynı 3 kişiyle 5 maç" — bu proje her zaman 1v1 olduğu için "aynı
        /// arkadaşla 5 maç" olarak ölçeklendirildi. Her arkadaş için ayrı sayaç tutulur, ilerleme o
        /// arkadaşın sayacına göre güncellenir (başka bir arkadaşla oynamak ilerlemeyi düşürmez).</summary>
        private void HandleFriendMatchCompleted(string friendId)
        {
            if (string.IsNullOrEmpty(friendId)) return;
            string key = FriendMatchCountPrefPrefix + friendId;
            int count = PlayerPrefs.GetInt(key, 0) + 1;
            PlayerPrefs.SetInt(key, count);
            PlayerPrefs.Save();

            var am = AchievementManager.Instance;
            if (am == null) return;
            int best = Mathf.Max(am.GetProgress("KOZMIK_EKIP"), count);
            am.UpdateProgress("KOZMIK_EKIP", best);
        }

        /// <summary>OGRETMEN: davet ettigimiz yeni oyuncu egitimi tamamladi. Kosul KARSI cihazda
        /// gerceklesir; buraya FriendsManager'in aldigi kredi mesajiyla ulasir
        /// (bkz. CosmicRumble.Social.MentorLink).</summary>
        private void HandleMenteeTutorialCompleted()
        {
            AchievementManager.Instance?.UnlockAchievement("OGRETMEN");
        }

        /// <summary>BIR_NUMARA/KOZMIK_AVCI: dereceli maç sonrası öğrenilen 0-tabanlı leaderboard
        /// sıralaması (bkz. LeaderboardManager.ReportOnlineMatchResult → FetchOwnEntryAsync).</summary>
        private void HandleLeaderboardRankKnown(int rank)
        {
            var am = AchievementManager.Instance;
            if (am == null) return;
            if (rank == 0)      am.UnlockAchievement("BIR_NUMARA");
            if (rank < 10)      am.UnlockAchievement("KOZMIK_AVCI");
        }

        private void HandleDamagedTarget(string targetId)
        {
            _matchDamagedTargets.Add(targetId);
            if (_matchDamagedTargets.Count >= 7)
                AchievementManager.Instance?.UnlockAchievement("HERKESE_MEYDAN");
        }

        private void HandleBlackHolePulled(int count)
        {
            var am = AchievementManager.Instance;
            if (am == null) return;
            am.Advance("OLAY_UFKU", count);
            if (count >= 3)
                am.UnlockAchievement("KARA_DELIK_USTASI");
        }

        private void HandleRpgMultiHit(int count)
        {
            if (count >= 3)
                AchievementManager.Instance?.UnlockAchievement("ROKETCI");
        }

        private void HandleGrenadeMultiHit(int count)
        {
            if (count >= 2)
                AchievementManager.Instance?.UnlockAchievement("EL_BOMBACI");
        }

        private void HandleShotgunPelletHit(bool allHit)
        {
            if (allHit)
                AchievementManager.Instance?.UnlockAchievement("SACMA_YAGMURU");

            if (allHit)
            {
                _consecutiveShotgunVictims++;
                if (_consecutiveShotgunVictims >= 5)
                    AchievementManager.Instance?.UnlockAchievement("POMPACI");
            }
            else
            {
                _consecutiveShotgunVictims = 0;
            }
        }

        private void HandleBatHammerKnockOff()
        {
            AchievementManager.Instance?.UnlockAchievement("CEKIC_ZAMANI");
        }

        private void HandleBatHammerChain()
        {
            AchievementManager.Instance?.UnlockAchievement("HOME_RUN");
        }

        private void HandleSuperJumpEnemyLand()
        {
            AchievementManager.Instance?.UnlockAchievement("SUPER_KAHRAMAN");
        }

        private void HandlePlanetChangedViaJump()
        {
            AchievementManager.Instance?.UnlockAchievement("YORUNGE");
        }

        private void HandleTeleportKill()
        {
            AchievementManager.Instance?.UnlockAchievement("ISINLANAN");
        }

        private void HandleShieldBlocked(int amount)
        {
            _matchShieldBlocks++;
            AchievementManager.Instance?.Advance("DOKUNULMAZ", amount);
        }
    }
}
