using UnityEngine;

namespace CosmicRumble.Achievements
{
    public enum Credit : byte
    {
        Damage, DamageTaken, ShieldBlocked, Headshot, PistolHit, DamagedTarget, Defeated, DefeatedBy,
        Shot, Volley, RpgTargets, GrenadeTargets, BlackHole, PlanetDestroyed, BombOnPlanet,
        KnockOff, KnockChain, TeleportHit, LastBreath, Underdog
    }

    /// <summary>
    /// Hands an achievement or quest signal to the player who earned it. Hits are decided on the
    /// server (or offline), so without this the host was paid for every player's shots, clients got
    /// nothing, and offline the bots' shots counted for the human.
    /// </summary>
    public static class PlayerCredit
    {
        /// <summary>Set on the owner's machine: landed on another planet with a super jump and has not
        /// fired since.</summary>
        public static bool ChangedPlanet;

        /// <summary>Training pays nothing: no achievement, quest or counter moves there.</summary>
        public static bool InTraining => TurnManager.Instance != null && TurnManager.Instance.isTrainingMode;

        /// <summary>To the character that fired last. Only the machine that decides hits may call it;
        /// anywhere else it does nothing.</summary>
        public static void GiveShooter(Credit kind, int amount = 0, string id = null)
        {
            var tm = TurnManager.Instance;
            if (tm == null || (tm.IsSpawned && !tm.IsServer)) return;
            Give(tm.LastShooter, kind, amount, id);
        }

        public static void Give(GravityBody who, Credit kind, int amount = 0, string id = null)
        {
            if (who == null || who.HasNoPlayer || InTraining) return;
            if (!who.IsSpawned || who.IsOwner) { Apply(kind, amount, id); return; }
            if (who.IsServer) TurnManager.Instance?.SendCredit(who.OwnerClientId, kind, amount, id);
        }

        /// <summary>On the machine of the player who earned it.</summary>
        public static void Apply(Credit kind, int amount, string id)
        {
            switch (kind)
            {
                case Credit.Damage:          AchievementEvents.FireDamageDealt(amount); break;
                case Credit.DamageTaken:     AchievementEvents.FireDamageTaken(amount); break;
                case Credit.ShieldBlocked:   AchievementEvents.FireShieldBlocked(amount); break;
                case Credit.Headshot:        AchievementEvents.FireHeadshotLanded(); break;
                case Credit.PistolHit:       AchievementEvents.FirePistolHit(); break;
                case Credit.DamagedTarget:   AchievementEvents.FireDamagedTarget(id); break;
                case Credit.Defeated:        AchievementEvents.FirePlayerDefeated(id); break;
                case Credit.DefeatedBy:      AchievementEvents.FireDefeatedBy(PlayerIdentity.Get(), id); break;
                case Credit.Volley:          AchievementEvents.FireShotgunPelletHit(amount > 0); break;
                case Credit.RpgTargets:      AchievementEvents.FireRpgMultiHit(amount); break;
                case Credit.GrenadeTargets:  AchievementEvents.FireGrenadeMultiHit(amount); break;
                case Credit.BlackHole:       AchievementEvents.FireBlackHolePulled(amount); break;
                case Credit.PlanetDestroyed: AchievementEvents.FirePlanetDestroyed(); break;
                case Credit.BombOnPlanet:    AchievementEvents.FireBombHitPlanet(); break;
                case Credit.KnockOff:        AchievementEvents.FireBatHammerKnockOff(); break;
                case Credit.KnockChain:      AchievementEvents.FireBatHammerChain(); break;
                case Credit.TeleportHit:     AchievementEvents.FireTeleportKill(); break;
                case Credit.LastBreath:      AchievementEvents.FireWonAtLastBreath(); break;
                case Credit.Underdog:        AchievementEvents.FireWonAsUnderdog(); break;
                case Credit.Shot:
                    AchievementEvents.FireShotFired(amount > 0);
                    if (ChangedPlanet) AchievementEvents.FirePlanetChangedViaJump();
                    ChangedPlanet = false;
                    break;
            }
        }
    }
}
