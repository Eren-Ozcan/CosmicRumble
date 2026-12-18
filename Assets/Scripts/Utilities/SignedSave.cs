using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CosmicRumble.Utilities
{
    /// <summary>
    /// Reads and writes the signed player saves. The file is a {data, hmac} envelope, so a save that
    /// was edited by hand is noticed. The key ships in the app: this stops casual editing only.
    ///
    /// A save is never thrown away: a refused or unreadable file is copied next to the original
    /// before the defaults replace it.
    /// </summary>
    public static class SignedSave
    {
        public enum Verdict { Ok, OldFormat, Refused, Unreadable }

        [Serializable]
        private class Envelope
        {
            public string data;
            public string hmac;
        }

        /// <summary>Part of the name of every kept copy: name.rejected-time.json</summary>
        public const string RejectedMark = ".rejected-";

        private const string SeenPrefPrefix = "signed_save_";

        // Files the cloud sync wrote and nobody has read yet. The player cannot edit the cloud copy
        // with a file editor, so an unsigned one is only old, not forged.
        private static readonly HashSet<string> FromCloud = new HashSet<string>();

        private static string SeenPrefKey(string path) => SeenPrefPrefix + Path.GetFileName(path);

        /// <summary>Clears the "has had a signed save" marker of one file (account deletion).</summary>
        public static void Forget(string fileName) => PlayerPrefs.DeleteKey(SeenPrefKey(fileName));

        /// <summary>Writes a downloaded save as it is.</summary>
        public static void WriteFromCloud(string path, string text)
        {
            WriteText(path, text);
            FromCloud.Add(path);
        }

        /// <summary>True when the text carries a valid signature that works on any device.</summary>
        public static bool HasValidSignature(string text)
        {
            try { return Read(text, true, out _) == Verdict.Ok; }
            catch (Exception) { return false; }
        }

        /// <summary>Decides whether a save may be used. Touches no file.</summary>
        /// <param name="signedSeen">This file already had a signature on this device, so an unsigned
        /// one can only be hand-made.</param>
        public static Verdict Read(string text, bool signedSeen, out string body)
        {
            body = null;
            var envelope = JsonUtility.FromJson<Envelope>(text);
            if (envelope != null && !string.IsNullOrEmpty(envelope.hmac))
            {
                bool current = SaveIntegrity.Sign(envelope.data) == envelope.hmac;
                // The older, device-bound signature only fits on the device that wrote the file.
                if (!current && SaveIntegrity.SignDeviceBound(envelope.data) != envelope.hmac)
                    return Verdict.Refused;
                body = envelope.data;
                return current ? Verdict.Ok : Verdict.OldFormat;
            }

            if (signedSeen) return Verdict.Refused;
            body = text;
            return Verdict.OldFormat;
        }

        /// <summary>
        /// Loads a save, or the defaults when there is none. An old format is signed on the spot; it is
        /// not uploaded from here, because the file may belong to another account than the signed-in one.
        /// </summary>
        /// <param name="lost">True when a file existed but could not be used.</param>
        public static T Load<T>(string path, out bool lost) where T : class, new()
        {
            lost = false;
            if (!File.Exists(path)) return new T();

            var verdict = Verdict.Unreadable;
            T data = null;
            try
            {
                string text = File.ReadAllText(path);
                bool trusted = FromCloud.Remove(path);
                bool seen = !trusted && PlayerPrefs.GetInt(SeenPrefKey(path), 0) == 1;
                verdict = Read(text, seen, out string body);
                if (verdict != Verdict.Refused) data = JsonUtility.FromJson<T>(body);
                if (data == null && verdict != Verdict.Refused) verdict = Verdict.Unreadable;
            }
            catch (Exception e)
            {
                verdict = Verdict.Unreadable;
                Debug.LogWarning($"[SignedSave] {Path.GetFileName(path)} could not be read: {e.GetType().Name}");
            }

            if (data == null)
            {
                lost = true;
                data = new T();
                // Without a copy the original has to stay: writing the defaults would destroy it.
                if (!KeepCopy(path, verdict)) return data;
            }

            if (verdict == Verdict.Ok) MarkSeen(path);
            else Write(path, data);
            return data;
        }

        /// <summary>Signs and writes a save. A failed write keeps the previous file.</summary>
        public static bool Write<T>(string path, T data) where T : class
        {
            try
            {
                string body = JsonUtility.ToJson(data);
                WriteText(path, JsonUtility.ToJson(
                    new Envelope { data = body, hmac = SaveIntegrity.Sign(body) }, true));
                FromCloud.Remove(path);
                MarkSeen(path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SignedSave] {Path.GetFileName(path)} could not be written: {e.GetType().Name}");
                return false;
            }
        }

        private static void MarkSeen(string path)
        {
            string key = SeenPrefKey(path);
            if (PlayerPrefs.GetInt(key, 0) == 1) return;
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Copies a save aside before another one takes its place. False when that failed.</summary>
        public static bool KeepCopy(string path) => KeepCopy(path, Verdict.Ok);

        private static bool KeepCopy(string path, Verdict verdict)
        {
            string copy = Path.GetFileNameWithoutExtension(path) + RejectedMark +
                          DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".json";
            try
            {
                File.Copy(path, Path.Combine(Path.GetDirectoryName(path), copy));
                Debug.LogWarning($"[SignedSave] {Path.GetFileName(path)} not used ({verdict}). Kept as {copy}.");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SignedSave] No copy of {Path.GetFileName(path)}: {e.GetType().Name}");
                return false;
            }
        }

        // Through a second file, so that a crash or a full disk in the middle leaves the old save whole.
        private static void WriteText(string path, string text)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, text);
            if (!File.Exists(path)) { File.Move(temp, path); return; }
            try { File.Replace(temp, path, null); }
            catch (Exception)
            {
                // Not every file system can swap two files.
                File.Copy(temp, path, true);
                File.Delete(temp);
            }
        }
    }
}
