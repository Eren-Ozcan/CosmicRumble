using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using CosmicRumble.Utilities;

namespace CosmicRumble.Cloud
{
    /// <summary>
    /// Remembers what this device and the cloud last had in common, one hash per save. With it a start
    /// can tell "the local save has progress the cloud never got" (keep it) from "another device
    /// played on" (take the cloud copy). Without it the older cloud copy replaced everything that was
    /// earned offline.
    /// </summary>
    [Serializable]
    public class CloudSyncState
    {
        private const string PrefKey = "cloud_sync_state";

        public enum Choice { Same, TakeCloud, KeepLocal }

        [Serializable]
        private class Entry
        {
            public string key;
            public string file;
            public string hash;
            // Uploads without an answer. The server may have any of them.
            public List<string> sent = new List<string>();

            public bool Has(string h) => hash == h || (sent != null && sent.Contains(h));
        }

        private const int MaxUnanswered = 16;

        [SerializeField] private string player = "";
        [SerializeField] private List<Entry> entries = new List<Entry>();

        public static CloudSyncState Load()
        {
            try
            {
                return JsonUtility.FromJson<CloudSyncState>(PlayerPrefs.GetString(PrefKey, "")) ?? new CloudSyncState();
            }
            catch (Exception) { return new CloudSyncState(); }
        }

        public void Store()
        {
            PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static void ForgetAll() => PlayerPrefs.DeleteKey(PrefKey);

        /// <summary>True when the saves on this device were last synced by somebody else.</summary>
        public bool BelongsToOther(string playerId) => !string.IsNullOrEmpty(player) && player != playerId;

        /// <summary>True unless the server has confirmed exactly this local save.</summary>
        public bool IsUnsent(string key, string fileName, string local)
        {
            var known = entries.Find(e => e.key == key && e.file == fileName);
            return known == null || known.hash != Hash(local);
        }

        /// <summary>Called before an upload: its answer may get lost although the server stored it.</summary>
        public void MarkSending(string key, string fileName, string text)
        {
            var known = entries.Find(e => e.key == key && e.file == fileName);
            if (known == null)
            {
                // The account got a new name and with it a new file; the cloud still has the old text.
                var before = entries.Find(e => e.key == key);
                entries.RemoveAll(e => e.key == key);
                known = new Entry { key = key, file = fileName, hash = before?.hash ?? "", sent = before?.sent };
                entries.Add(known);
            }
            known.sent ??= new List<string>();
            known.sent.Remove(Hash(text));
            known.sent.Add(Hash(text));
            if (known.sent.Count > MaxUnanswered) known.sent.RemoveAt(0);
        }

        /// <summary>Another player's hashes say nothing about this one.</summary>
        public void UsePlayer(string playerId)
        {
            if (player == playerId) return;
            player = playerId;
            entries.Clear();
        }

        public void Remember(string key, string fileName, string text)
        {
            entries.RemoveAll(e => e.key == key);
            entries.Add(new Entry { key = key, file = fileName, hash = Hash(text) });
        }

        /// <summary>After a save was lost on this device: the cloud copy is the better one.</summary>
        public void Forget(string key, string fileName) => entries.RemoveAll(e => e.key == key && e.file == fileName);

        /// <param name="local">Text of the local file, null when there is none.</param>
        public Choice Decide(string key, string fileName, string local, string cloud)
        {
            if (local == null) return Choice.TakeCloud;
            if (local == cloud) return Choice.Same;
            var common = entries.Find(e => e.key == key && e.file == fileName);
            bool cloudUnchanged = common != null && common.Has(Hash(cloud));
            return cloudUnchanged && SignedSave.HasValidSignature(local) ? Choice.KeepLocal : Choice.TakeCloud;
        }

        /// <summary>Applies one downloaded save. Returns what was done; KeepLocal needs an upload.</summary>
        /// <param name="mayWrite">False while the managers hold their data in memory: then the file on
        /// disk must not change under them.</param>
        /// <param name="keepCopy">Copy the local save aside before the cloud one replaces it.</param>
        public Choice Apply(string key, string path, string cloud, bool mayWrite, bool keepCopy = false)
        {
            string name  = Path.GetFileName(path);
            string local = File.Exists(path) ? File.ReadAllText(path) : null;
            var choice = Decide(key, name, local, cloud);
            if (choice == Choice.KeepLocal) return choice;
            if (choice == Choice.TakeCloud)
            {
                if (!mayWrite) return choice;
                if (keepCopy && local != null) SignedSave.KeepCopy(path);
                SignedSave.WriteFromCloud(path, cloud);
            }
            Remember(key, name, cloud);
            return choice;
        }

        private static string Hash(string text)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }
    }
}
