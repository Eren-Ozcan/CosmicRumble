using UnityEngine;

namespace CosmicRumble.Achievements
{
    /// <summary>
    /// Projectile/ability script'lerinin hasar+headshot event'lerini tek, tutarlı yerden
    /// raporlamasını sağlar — her çarpışma noktasında AchievementEvents'i ayrı ayrı çağırmak yerine.
    /// </summary>
    public static class CombatEventReporter
    {
        private static string _weapon = "";
        private static int    _pelletsLeft, _pelletsHit, _pellets;
        private static float  _damageRest;
        private static readonly System.Collections.Generic.HashSet<CharacterHealth> _targets =
            new System.Collections.Generic.HashSet<CharacterHealth>();
        // Who this attack killed: a second pellet hits the body as well.
        private static readonly System.Collections.Generic.HashSet<CharacterHealth> _killed =
            new System.Collections.Generic.HashSet<CharacterHealth>();
        private static GravityBody _teleported;

        /// <summary>A weapon was fired: the hits from here on belong to it.</summary>
        public static void BeginAttack(string weaponId)
        {
            _weapon = weaponId ?? "";
            _targets.Clear();
            _killed.Clear();
            _pellets = _pelletsLeft = _pelletsHit = 0;
        }

        /// <summary>The attack is one shotgun blast of this many pellets: one shot, not many.</summary>
        public static void BeginVolley(int pellets)
        {
            _pellets = _pelletsLeft = pellets;
            _pelletsHit = 0;
        }

        /// <summary>The character teleported: its next attack counts as the follow-up.</summary>
        public static void NoteTeleport(GravityBody who) => _teleported = who;

        /// <summary>A projectile is gone. The copies on clients report too and are ignored.</summary>
        public static void ReportShot(bool hit)
        {
            if (_pelletsLeft > 0)
            {
                if (hit) _pelletsHit++;
                if (--_pelletsLeft > 0) return;
                hit = _pelletsHit > 0;
                PlayerCredit.GiveShooter(Credit.Volley, _pelletsHit == _pellets ? 1 : 0);
            }
            if (_weapon == "weapon_rpg")     PlayerCredit.GiveShooter(Credit.RpgTargets, _targets.Count);
            if (_weapon == "weapon_grenade") PlayerCredit.GiveShooter(Credit.GrenadeTargets, _targets.Count);
            PlayerCredit.GiveShooter(Credit.Shot, hit ? 1 : 0);
            _targets.Clear();
            var tm = TurnManager.Instance;
            if (tm != null && _teleported == tm.LastShooter) _teleported = null;
        }

        /// <summary>
        /// Ayrık bir isabeti (hasar + varsa headshot + hedef kimliği + varsa öldürme) raporlar.
        /// impactPoint dünya koordinatında olmalı. Çağrı sırası önemli: her çağıran zaten
        /// target.TakeDamage(amount)'ı BUNDAN ÖNCE çağırıyor, bu yüzden GetCurrentHealth() burada
        /// isabet SONRASI değeri yansıtır — "öldürücü darbe miydi" kontrolü buradan güvenilir.
        /// </summary>
        public static void ReportHit(IDamageable target, float amount, Vector2 impactPoint)
        {
            if (!(target is CharacterHealth ch)) return;

            var shooter  = TurnManager.Instance != null ? TurnManager.Instance.LastShooter : null;
            var victim   = ch.GetComponent<GravityBody>();
            bool friendly = shooter != null && victim != null && shooter.teamId.Value == victim.teamId.Value;
            bool dead     = ch.GetCurrentHealth() <= 0f;

            // Takım arkadaşına ya da kendine isabet "rakip" sayan başarımları şişirmemeli.
            if (!friendly)
            {
                PlayerCredit.GiveShooter(Credit.Damage, Mathf.Max(0, Mathf.RoundToInt(amount)));
                if (IsHeadshot(ch.transform, impactPoint)) PlayerCredit.GiveShooter(Credit.Headshot);
                if (_weapon == "weapon_pistol") PlayerCredit.GiveShooter(Credit.PistolHit);
                if (shooter != null && _teleported == shooter) PlayerCredit.GiveShooter(Credit.TeleportHit);
                PlayerCredit.GiveShooter(Credit.DamagedTarget, 0, ch.gameObject.name);
                if (dead && _killed.Add(ch)) PlayerCredit.GiveShooter(Credit.Defeated, 0, ch.gameObject.name);
                _targets.Add(ch);
            }

            // INTIKAM: "beni kim öldürdü" — maçın nihai kazananı DEĞİL, öldürücü darbeyi vuran kişi.
            if (dead && shooter != null && shooter != victim)
                PlayerCredit.Give(victim, Credit.DefeatedBy, 0, shooter.gameObject.name);
        }

        /// <summary>Sürekli hasar (DoT) için. Adım başına birden az hasar düşer: biriktirilir.</summary>
        /// <param name="shooter">Whose effect it is: somebody else may have fired since.</param>
        public static void ReportDamage(IDamageable target, float amount, GravityBody shooter)
        {
            if (shooter == null || !(target is CharacterHealth ch)) return;
            var victim = ch.GetComponent<GravityBody>();
            if (victim == null || victim.teamId.Value == shooter.teamId.Value) return;
            if (ch.GetCurrentHealth() <= 0f && _killed.Add(ch))
            {
                PlayerCredit.Give(shooter, Credit.Defeated, 0, ch.gameObject.name);
                PlayerCredit.Give(victim, Credit.DefeatedBy, 0, shooter.gameObject.name);
            }
            _damageRest += Mathf.Max(0f, amount);
            int whole = Mathf.FloorToInt(_damageRest);
            if (whole == 0) return;
            _damageRest -= whole;
            PlayerCredit.Give(shooter, Credit.Damage, whole);
        }

        // "Head" = karakterin transform.up ekseninde üst yarısı. GravityBody, transform.up'ı her zaman
        // gezegen yüzeyinden dışa dönük tutar (bkz. GravityBody.cs), bu yüzden karakter gezegenin
        // neresinde olursa olsun "yukarısı" doğru hesaplanır.
        private static bool IsHeadshot(Transform target, Vector2 worldImpactPoint)
        {
            var col = target.GetComponent<Collider2D>();
            if (col == null) return false;

            Vector2 local = target.InverseTransformPoint(worldImpactPoint);

            // halfHeight must stay in the same local space as `local` — col.bounds is a
            // world-space AABB and mixing it with a local-space y produced wrong results for
            // any rotated character with a non-capsule collider (GravityBody rotates characters
            // to arbitrary angles around the planet, so this is the common case, not an edge one).
            float halfHeight;
            if (col is CapsuleCollider2D capsule) halfHeight = capsule.size.y * 0.5f;
            else if (col is BoxCollider2D box) halfHeight = box.size.y * 0.5f;
            else halfHeight = col.bounds.extents.y; // best-effort fallback for other collider types

            if (halfHeight <= 0f) return false;

            return local.y > halfHeight * 0.5f;
        }
    }
}
