using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CosmicRumble.Economy;
using CosmicRumble.Cloud;
using CosmicRumble.Utilities;

namespace CosmicRumble.Achievements
{
    public class AchievementManager : MonoBehaviour
    {
        public static AchievementManager Instance { get; private set; }

        public event Action<AchievementDefinition> OnAchievementUnlocked;

        [Serializable]
        private class AchievementProgress
        {
            public string achievementId;
            public bool   isUnlocked;
            public int    currentProgress;
        }

        [Serializable]
        private class SaveData
        {
            public List<AchievementProgress> achievements = new List<AchievementProgress>();
        }

        private SaveData          _data = new SaveData();
        [SerializeField] private AchievementDatabase _db;
        private IAchievementProvider _provider;
        private string _currentUsername; // null = misafir
        private string SavePath => PathFor(_currentUsername);

        private static string PathFor(string username) =>
            Path.Combine(Application.persistentDataPath, $"achievements_{username ?? "guest"}.json");

        /// <summary>Copies the progress of one name to another (null: the guest). An existing file of
        /// the new name stays.</summary>
        public static void CarryOver(string oldUsername, string newUsername)
        {
            string from = PathFor(oldUsername), to = PathFor(newUsername);
            if (from == to || !File.Exists(from) || File.Exists(to)) return;
            try { File.Copy(from, to); }
            catch (Exception e) { Debug.LogWarning($"[AchievementManager] Carry over failed: {e.GetType().Name}"); }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            var loadedDb = Resources.Load<AchievementDatabase>("Achievements/AchievementDatabase");
            if (loadedDb != null) _db = loadedDb;
            if (_db == null)
            {
#if UNITY_EDITOR
                Debug.LogError("[AchievementManager] AchievementDatabase not found at Resources/Achievements/AchievementDatabase — assign it in the Inspector as fallback");
#endif
            }

            SelectProvider();
            Load();

            _provider.Initialize(() =>
            {
#if UNITY_EDITOR
                Debug.Log($"[AchievementManager] Provider ready: {_provider.ProviderName}");
#endif
            });
        }

        private void Update() => _provider?.Tick();

        private void OnApplicationQuit() => _provider?.Shutdown();

        private void SelectProvider()
        {
#if UNITY_STANDALONE && !UNITY_EDITOR
            _provider = new SteamAchievementProvider();
#elif UNITY_ANDROID
            _provider = new GooglePlayAchievementProvider();
#elif UNITY_IOS
            _provider = new AppStoreAchievementProvider();
#else
            _provider = new LocalAchievementProvider();
#endif
        }

        // ─── Public API ──────────────────────────────────────────────────────

        /// <summary>
        /// Kullanıcı girişi/çıkışında çağrılır.
        /// username == null → misafir modu.
        /// </summary>
        public void LoadForUser(string username)
        {
            _currentUsername = username;
            Load();
#if UNITY_EDITOR
            Debug.Log($"[AchievementManager] Kullanıcı başarımları yüklendi: {username ?? "misafir"}");
#endif
        }

        public void UnlockAchievement(string id)
        {
            if (IsUnlocked(id)) return;

            var def = _db != null ? _db.GetById(id) : null;
            if (def == null)
            {
    #if UNITY_EDITOR
            Debug.LogWarning($"[AchievementManager] Unknown achievement: {id}");
#endif
                return;
            }

            var entry = GetOrCreate(id);
            entry.isUnlocked = true;
            Save();

            _provider?.UnlockAchievement(ResolvePlatformId(def));

            // Grant rewards
            if (CurrencyManager.Instance != null)
            {
                if (def.rewardXP   > 0) CurrencyManager.Instance.Add(CurrencyType.XP,   def.rewardXP);
                if (def.rewardGold > 0) CurrencyManager.Instance.Add(CurrencyType.Gold, def.rewardGold);
                if (def.rewardGem  > 0) CurrencyManager.Instance.Add(CurrencyType.Gem,  def.rewardGem);
            }

            OnAchievementUnlocked?.Invoke(def);
            CheckAllOthers();
#if UNITY_EDITOR
            Debug.Log($"[AchievementManager] Unlocked: {def.displayName}");
#endif
        }

        /// <summary>Adds to the saved progress. The save is the counter: one kept in memory started at
        /// zero with every launch and pulled the progress back.</summary>
        public void Advance(string id, int by)
        {
            if (by > 0 && !IsUnlocked(id)) UpdateProgress(id, (int)Math.Min((long)GetProgress(id) + by, int.MaxValue));
        }

        private const string AllOthersId = "GALAKSININ_EFSANESI";

        private void CheckAllOthers()
        {
            if (_db == null || IsUnlocked(AllOthersId)) return;
            foreach (var def in _db.allAchievements)
                if (def != null && def.achievementId != AllOthersId && !IsUnlocked(def.achievementId)) return;
            UnlockAchievement(AllOthersId);
        }

        public void UpdateProgress(string id, int value)
        {
            if (IsUnlocked(id)) return;

            var def = _db != null ? _db.GetById(id) : null;
            if (def == null) return;

            var entry = GetOrCreate(id);
            entry.currentProgress = value;
            Save();

            _provider?.UpdateProgress(ResolvePlatformId(def), value, def.targetValue);

            if (def.triggerType == AchievementTriggerType.Cumulative && value >= def.targetValue)
                UnlockAchievement(id);
        }

        public bool IsUnlocked(string id)
        {
            foreach (var e in _data.achievements)
                if (e.achievementId == id) return e.isUnlocked;
            return false;
        }

        public int GetProgress(string id)
        {
            foreach (var e in _data.achievements)
                if (e.achievementId == id) return e.currentProgress;
            return 0;
        }

        // ─── Helpers ─────────────────────────────────────────────────────────

        /// <summary>Internal achievementId'yi aktif sağlayıcının platform ID'sine çevirir
        /// (Console/Steamworks/App Store Connect'te oluşturulan opak ID) — doldurulmamışsa
        /// achievementId'ye düşer, bkz. AchievementDefinition.SteamId/GooglePlayId/GameCenterId.</summary>
        private string ResolvePlatformId(AchievementDefinition def)
        {
            switch (_provider?.ProviderName)
            {
                case "Steam":      return def.SteamId;
                case "GooglePlay": return def.GooglePlayId;
                case "AppStore":   return def.GameCenterId;
                default:           return def.achievementId;
            }
        }

        private AchievementProgress GetOrCreate(string id)
        {
            foreach (var e in _data.achievements)
                if (e.achievementId == id) return e;
            var entry = new AchievementProgress { achievementId = id };
            _data.achievements.Add(entry);
            return entry;
        }

        private void Save()
        {
            SignedSave.Write(SavePath, _data);
            CloudSaveManager.Instance?.QueuePush("achievements", SavePath);
        }

        private void Load()
        {
            _data = SignedSave.Load<SaveData>(SavePath, out bool lost);
            if (lost) CloudSaveManager.Instance?.ForgetSynced("achievements", SavePath);
        }
    }
}
