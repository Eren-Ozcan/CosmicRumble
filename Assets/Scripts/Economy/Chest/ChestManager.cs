using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CosmicRumble.Cloud;
namespace CosmicRumble.Economy
{
    public class ChestManager : MonoBehaviour
    {
        public static ChestManager Instance { get; private set; }

        // type, gold, gem, costumeId (empty string = no costume)
        public event Action<ChestType, long, long, string> OnChestGranted;

        // ─── Save data ────────────────────────────────────────────────────────
        [Serializable]
        private class SaveData
        {
            public int    todaysCount    = 0;
            public string lastResetDate  = "";
        }

        private SaveData  _data = new SaveData();
        [SerializeField] private ChestConfig _cfg;
        private string SavePath => Path.Combine(Application.persistentDataPath, "chests.json");

        // ─── Lifecycle ────────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            var loadedCfg = Resources.Load<ChestConfig>("Economy/ChestConfig");
            if (loadedCfg != null) _cfg = loadedCfg;
            if (_cfg == null)
            {
#if UNITY_EDITOR
                Debug.LogWarning("[ChestManager] ChestConfig not found at Resources/Economy/ChestConfig — assign it in the Inspector as fallback");
#endif
            }

            Load();
        }

        private void Start()
        {
            CheckDailyReset();
        }

        // ─── Public API ───────────────────────────────────────────────────────
        public int GetTodaysChestCount()  => _data.todaysCount;
        public int GetRemainingChests()   => Mathf.Max(0, (_cfg?.dailyChestLimit ?? 3) - _data.todaysCount);

        /// <summary>
        /// Sadece galibiyette çağrılır. Günlük limiti aşıldıysa silent return.
        /// </summary>
        public void TryGrantChest(bool isWinner)
        {
            if (!isWinner) return;

            CheckDailyReset();

            int limit = _cfg != null ? _cfg.dailyChestLimit : 3;
            if (_data.todaysCount >= limit)
            {
#if UNITY_EDITOR
                Debug.Log("[ChestManager] Daily chest limit reached.");
#endif
                return;
            }

            ChestType type = RollChestType();

            _data.todaysCount++;
            Save();

            GrantChestContents(type);
        }

        // ─── Odds disclosure (read by ChestOddsPanelUI) ───────────────────────
        // Every number the odds view shows comes from these methods, and the rolls below use
        // the same methods, so the disclosed odds cannot drift from the real ones.

        /// <summary>True when a ChestConfig is loaded. Without one the odds view shows no
        /// numbers rather than the hard-coded fallbacks the rolls use.</summary>
        public bool HasConfig => _cfg != null;

        /// <summary>Free chests a player can win per day.</summary>
        public int DailyChestLimit => _cfg != null ? _cfg.dailyChestLimit : 3;

        /// <summary>
        /// Chance in percent (0-100) that a chest won by a victory is of this type. Matches
        /// RollChestType exactly: Common and Rare come from the config, clamped so they never
        /// exceed 100 together, and Epic is the remainder (ChestConfig.epicChance is not read).
        /// </summary>
        public float GetWinChestTypeChance(ChestType type)
        {
            float common = Mathf.Clamp(_cfg != null ? _cfg.commonChance : 65f, 0f, 100f);
            float rare   = Mathf.Clamp(_cfg != null ? _cfg.rareChance   : 25f, 0f, 100f - common);
            return type switch
            {
                ChestType.Common => common,
                ChestType.Rare   => rare,
                ChestType.Epic   => 100f - common - rare,
                _                => 0f
            };
        }

        /// <summary>Inclusive Gold range a chest of this type rolls (0-0 without a config).</summary>
        public Vector2Int GetChestGoldRange(ChestType type)
        {
            if (_cfg == null) return Vector2Int.zero;
            return type switch
            {
                ChestType.Common => new Vector2Int(_cfg.commonGoldMin, _cfg.commonGoldMax),
                ChestType.Rare   => new Vector2Int(_cfg.rareGoldMin,   _cfg.rareGoldMax),
                ChestType.Epic   => new Vector2Int(_cfg.epicGoldMin,   _cfg.epicGoldMax),
                _                => Vector2Int.zero
            };
        }

        /// <summary>Fixed Gem amount a chest of this type gives.</summary>
        public long GetChestGem(ChestType type)
        {
            if (_cfg == null) return 0;
            return type switch
            {
                ChestType.Rare => _cfg.rareGem,
                ChestType.Epic => _cfg.epicGem,
                _              => 0
            };
        }

        /// <summary>The configured costume-drop probability (0-1) of a chest type, before the
        /// "only costumes you don't own" rule (see GetCostumeDropChance).</summary>
        public float GetConfiguredCostumeChance(ChestType type)
        {
            if (_cfg == null) return 0f;
            float prob = type switch
            {
                ChestType.Rare => _cfg.rareCosstumeProbability,
                ChestType.Epic => _cfg.epicCostumeProbability,
                _              => 0f
            };
            return Mathf.Clamp01(prob);
        }

        /// <summary>
        /// The real costume-drop probability (0-1) for this player right now: the configured
        /// chance while at least one chest costume is still unowned, 0 once they own them all
        /// (TryRollCostume then has nothing to give).
        /// </summary>
        public float GetCostumeDropChance(ChestType type) =>
            CountUnownedChestCostumes() > 0 ? GetConfiguredCostumeChance(type) : 0f;

        /// <summary>Chest costumes this player does not own yet (the pool a drop picks from).</summary>
        public int CountUnownedChestCostumes() => UnownedChestCostumes().Count;

        /// <summary>All costumes a chest can drop, owned or not.</summary>
        public int CountChestCostumes()
        {
            var db = Resources.Load<CostumeDatabase>("Economy/CostumeDatabase");
            if (db == null) return 0;
            int n = 0;
            foreach (var c in db.allCostumes)
                if (IsChestCostume(c)) n++;
            return n;
        }

        // ─── Mağaza satın alma (Gold/Gem harcama yolu) ────────────────────────

        /// <summary>Sandığın mağaza Gold fiyatı (0 = Gold ile satılmaz).</summary>
        public long GetChestGoldPrice(ChestType type) =>
            type == ChestType.Rare ? (_cfg != null ? _cfg.rareChestGoldPrice : 800) : 0;

        /// <summary>Sandığın mağaza Gem fiyatı (0 = Gem ile satılmaz).</summary>
        public long GetChestGemPrice(ChestType type) =>
            type == ChestType.Epic ? (_cfg != null ? _cfg.epicChestGemPrice : 25) : 0;

        /// <summary>
        /// Mağazadan sandık satın alma — TryGrantChest'in aksine günlük galibiyet limitine
        /// dahil DEĞİLDİR ve onu saymaz (limit "maç kazanarak bedava sandık" hakkıdır,
        /// satın alma ayrı bir yol). Bedel peşin düşer; bakiye yetmiyorsa hiçbir şey olmaz.
        /// Kostüm mağazası gelene kadar ekonomideki tek Gold/Gem harcama noktası budur.
        /// </summary>
        public bool TryPurchaseChest(ChestType type)
        {
            if (CurrencyManager.Instance == null) return false;

            long goldPrice = GetChestGoldPrice(type);
            long gemPrice  = GetChestGemPrice(type);
            if (goldPrice <= 0 && gemPrice <= 0) return false; // bu tip satılık değil

            // Önce her iki bakiyeyi de doğrula, sonra düş — yarım harcama olmasın
            if (CurrencyManager.Instance.Get(CurrencyType.Gold) < goldPrice) return false;
            if (CurrencyManager.Instance.Get(CurrencyType.Gem)  < gemPrice)  return false;

            if (goldPrice > 0 && !CurrencyManager.Instance.Spend(CurrencyType.Gold, goldPrice)) return false;
            if (gemPrice  > 0 && !CurrencyManager.Instance.Spend(CurrencyType.Gem,  gemPrice))  return false;

            GrantChestContents(type);
            return true;
        }

        /// <summary>Sandık içeriğini üretip verir ve OnChestGranted'ı ateşler (limitten bağımsız).</summary>
        private void GrantChestContents(ChestType type)
        {
            long gold      = RollGold(type);
            long gem       = GetGem(type);
            string costume = TryRollCostume(type);

            if (CurrencyManager.Instance != null)
            {
                if (gold > 0) CurrencyManager.Instance.Add(CurrencyType.Gold, gold);
                if (gem  > 0) CurrencyManager.Instance.Add(CurrencyType.Gem,  gem);
            }

            if (!string.IsNullOrEmpty(costume) && CostumeManager.Instance != null)
                CostumeManager.Instance.GrantCostumeById(costume);

            OnChestGranted?.Invoke(type, gold, gem, costume ?? "");
#if UNITY_EDITOR
            Debug.Log($"[ChestManager] Chest granted: {type} — Gold:{gold} Gem:{gem} Costume:{costume ?? "none"}");
#endif
        }

        // ─── Internal helpers ─────────────────────────────────────────────────
        private ChestType RollChestType()
        {
            // Same numbers the odds view discloses (GetWinChestTypeChance); epic is the remainder.
            float common = GetWinChestTypeChance(ChestType.Common);
            float rare   = GetWinChestTypeChance(ChestType.Rare);

            float roll = UnityEngine.Random.Range(0f, 100f);
            if (roll < common) return ChestType.Common;
            if (roll < common + rare) return ChestType.Rare;
            return ChestType.Epic;
        }

        private long RollGold(ChestType type)
        {
            if (_cfg == null) return 0;
            var range = GetChestGoldRange(type);
            return UnityEngine.Random.Range(range.x, range.y + 1);
        }

        private long GetGem(ChestType type) => GetChestGem(type);

        private string TryRollCostume(ChestType type)
        {
            if (_cfg == null) return null;

            float prob = GetConfiguredCostumeChance(type);
            if (prob <= 0f || UnityEngine.Random.value > prob) return null;

            return PickUnownedCostume(type);
        }

        private string PickUnownedCostume(ChestType chestType)
        {
            var candidates = UnownedChestCostumes();
            if (candidates.Count == 0) return null;
            return candidates[UnityEngine.Random.Range(0, candidates.Count)].costumeId;
        }

        /// <summary>Sadece ByChest unlock yöntemi + Common/Uncommon rarity: a chest can drop it.</summary>
        private static bool IsChestCostume(CostumeDefinition c) =>
            c != null && c.unlockMethod == CostumeUnlock.ByChest
            && (c.rarity == CostumeRarity.Common || c.rarity == CostumeRarity.Uncommon);

        /// <summary>Chest costumes the player does not own yet (empty without a CostumeManager).</summary>
        private static List<CostumeDefinition> UnownedChestCostumes()
        {
            var candidates = new List<CostumeDefinition>();
            var db = Resources.Load<CostumeDatabase>("Economy/CostumeDatabase");
            if (db == null || CostumeManager.Instance == null) return candidates;

            foreach (var c in db.allCostumes)
                if (IsChestCostume(c) && !CostumeManager.Instance.IsOwned(c.costumeId))
                    candidates.Add(c);
            return candidates;
        }

        private void CheckDailyReset()
        {
            string today = DateTime.UtcNow.Date.ToString("o");
            if (_data.lastResetDate != today)
            {
                _data.todaysCount   = 0;
                _data.lastResetDate = today;
                Save();
            }
        }

        // ─── Save/Load ────────────────────────────────────────────────────────
        private void Save()
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(_data, true));
            CloudSaveManager.Instance?.QueuePush("chests", SavePath);
        }

        private void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                    _data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                else
                    _data = new SaveData();
            }
            catch (Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[ChestManager] Save load failed, using defaults. {e.Message}");
#endif
                _data = new SaveData();
            }
        }
    }
}
