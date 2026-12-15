using System;
using System.IO;
using UnityEngine;
using CosmicRumble.Cloud;
using CosmicRumble.Utilities;

namespace CosmicRumble.Economy
{
    public class CurrencyManager : MonoBehaviour
    {
        public static CurrencyManager Instance { get; private set; }

        public event Action<CurrencyType, long> OnCurrencyChanged;

        [Serializable]
        private class SaveData
        {
            public long xp;
            public long gold;
            public long gem;
        }

        // Diskteki dosya artık {data, hmac} zarfı — currency.json elle (save-editor/hex-editor ile)
        // değiştirilirse Load() bunu tespit edip GÜVENLİ VARSAYILANA döner, sessizce hileli bakiyeyi
        // kabul etmez. NOT — dürüst sınır: anahtar client binary'sinde gömülü olduğu için bu,
        // reverse-engineering yapabilen gelişmiş bir saldırganı DURDURMAZ; amacı save-editor gibi
        // yaygın/kolay araçlarla yapılan kurcalamayı engellemektir, kriptografik bir garanti değildir.
        // Gerçek sunucu-taraflı doğrulama (Cloud Code) olmadan tam koruma mümkün değil (bkz. TODO.md).
        [Serializable]
        private class SaveEnvelope
        {
            public string data;
            public string hmac;
        }

        private SaveData _data = new SaveData();
        private string SavePath => Path.Combine(Application.persistentDataPath, "currency.json");

        /// <summary>A refused save is copied to a file with this start and the time, never dropped: a
        /// wrongly refused balance can be put back by hand.</summary>
        public const string RejectedFilePrefix = "currency.rejected-";

        // Saves from before 2026-07-14 have no signature. Such a file is accepted once per account
        // on a device; from the first signed save on, an unsigned one can only be a hand-made file.
        // Per account, because an old cloud copy of a second account may still be unsigned.
        private const string SignedSeenPrefPrefix = "currency_signed_";
        private static string SignedSeenPrefKey(string userFileKey) => SignedSeenPrefPrefix + (userFileKey ?? "guest");
        private static bool SignedSaveSeen =>
            PlayerPrefs.GetInt(SignedSeenPrefKey(AuthManager.Instance?.UserFileKey), 0) == 1;

        private static void MarkSignedSave()
        {
            if (SignedSaveSeen) return;
            PlayerPrefs.SetInt(SignedSeenPrefKey(AuthManager.Instance?.UserFileKey), 1);
            PlayerPrefs.Save();
        }

        /// <summary>Clears the marker of one account on this device (null: the guest's).</summary>
        public static void ForgetSignedSave(string userFileKey) => PlayerPrefs.DeleteKey(SignedSeenPrefKey(userFileKey));

        // İmza CİHAZDAN BAĞIMSIZ (SaveIntegrity.Sign): bu dosya CloudSaveManager ile buluta itilip
        // başka bir cihaza aynen iniyor — eski, cihaz kimliği karılmış imza yeni cihazda HER ZAMAN
        // tutmuyor ve meşru bulut geri yüklemesi "kurcalama" sanılıp bakiye SIFIRLANIYOR, üstüne
        // sıfırlanmış hali buluta geri yazılıyordu (kalıcı veri kaybı). Cihaz bağlama, buluta giden
        // veriyle tanım gereği bağdaşmaz; kurcalama koruması imzanın kendisiyle devam ediyor.

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        public void Add(CurrencyType type, long amount)
        {
            if (amount <= 0) return;
#if UNITY_EDITOR
            if (type == CurrencyType.Gem)
                Debug.Log($"[CurrencyManager][GEM_AUDIT] Add {amount} Gem — total before: {_data.gem}");
#endif

            SetBalance(type, GetBalance(type) + amount);
        }

        public bool Spend(CurrencyType type, long amount)
        {
            if (amount <= 0) return false;
            long balance = GetBalance(type);
            if (balance < amount) return false;
            SetBalance(type, balance - amount);
            return true;
        }

        public long Get(CurrencyType type) => GetBalance(type);

        private long GetBalance(CurrencyType type)
        {
            return type switch
            {
                CurrencyType.XP   => _data.xp,
                CurrencyType.Gold => _data.gold,
                CurrencyType.Gem  => _data.gem,
                _                 => 0
            };
        }

        private void SetBalance(CurrencyType type, long value)
        {
            switch (type)
            {
                case CurrencyType.XP:   _data.xp   = value; break;
                case CurrencyType.Gold: _data.gold = value; break;
                case CurrencyType.Gem:  _data.gem  = value; break;
            }
            Save();
            OnCurrencyChanged?.Invoke(type, value);
        }

        private void Save()
        {
            string json = JsonUtility.ToJson(_data);
            var envelope = new SaveEnvelope { data = json, hmac = SaveIntegrity.Sign(json) };
            File.WriteAllText(SavePath, JsonUtility.ToJson(envelope, true));
            MarkSignedSave();
            CloudSaveManager.Instance?.QueuePush("currency", SavePath);
        }

        internal enum ReadVerdict { Ok, OldFormat, Refused }

        /// <summary>
        /// Decides whether a save may be used. Touches no file, so the smoke test can try every case.
        /// </summary>
        /// <param name="signedSaveSeen">This account already had a signed save on this device.</param>
        private static ReadVerdict Read(string raw, bool signedSaveSeen, out SaveData data)
        {
            data = new SaveData();
            var envelope = JsonUtility.FromJson<SaveEnvelope>(raw);
            if (envelope != null && !string.IsNullOrEmpty(envelope.hmac))
            {
                // The second signature is the older, device-bound one; it only fits on the device
                // that wrote the file.
                bool current = SaveIntegrity.Sign(envelope.data) == envelope.hmac;
                if (!current && SaveIntegrity.SignDeviceBound(envelope.data) != envelope.hmac)
                    return ReadVerdict.Refused;
                data = JsonUtility.FromJson<SaveData>(envelope.data) ?? new SaveData();
                return current ? ReadVerdict.Ok : ReadVerdict.OldFormat;
            }

            if (signedSaveSeen) return ReadVerdict.Refused;
            data = JsonUtility.FromJson<SaveData>(raw) ?? new SaveData();
            return ReadVerdict.OldFormat;
        }

        /// <summary>For the smoke test: the verdict and the gold it would load.</summary>
        internal static ReadVerdict TryRead(string raw, bool signedSaveSeen, out long gold)
        {
            var verdict = Read(raw, signedSaveSeen, out var data);
            gold = data.gold;
            return verdict;
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(SavePath))
                {
                    _data = new SaveData();
                    return;
                }

                string raw = File.ReadAllText(SavePath);
                var verdict = Read(raw, SignedSaveSeen, out _data);
                if (verdict == ReadVerdict.Refused)
                {
                    string copy = RejectedFilePrefix + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff",
                                      System.Globalization.CultureInfo.InvariantCulture) + ".json";
                    File.Copy(SavePath, Path.Combine(Application.persistentDataPath, copy));
                    Debug.LogWarning("[CurrencyManager] currency.json refused: unsigned or changed by hand. " +
                                     $"Kept as {copy}, starting from the defaults.");
                }
                // Writes the current signature (old formats, refused files) or records that this
                // device has a signed save (files that were fine).
                if (verdict != ReadVerdict.Ok) Save();
                else MarkSignedSave();
            }
            catch (Exception e)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[CurrencyManager] Save load failed, using defaults. {e.Message}");
#endif
                _data = new SaveData();
            }
        }
    }
}
