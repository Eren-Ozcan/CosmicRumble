// Assets/Editor/ReceiptValidationBuildCheck.cs
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CosmicRumble.EditorTools
{
    /// <summary>
    /// Guards the Android build against the two ways IAP receipt validation can go wrong
    /// (see IAPManager.IsReceiptValid and docs/store/iap-receipt-validation.md):
    ///
    ///  - IAP_RECEIPT_VALIDATION is set but GooglePlayTangle is missing, or was generated without a
    ///    usable Play licence key. The obfuscator writes an empty GooglePlayTangle when the pasted key
    ///    is invalid; on a device the validator then rejects every receipt, so every purchase would
    ///    take the player's money and grant nothing. The build fails.
    ///  - IAP_RECEIPT_VALIDATION is not set: purchases are granted without validation. The build
    ///    goes on with a warning, because that is the state until the owner supplies the key.
    ///
    /// The Editor only compiles the package's stub Obfuscator (it throws), so the tangle is decoded
    /// here with the same algorithm as Runtime/Security/Obfuscator.cs in com.unity.purchasing 5.4.0.
    /// </summary>
    public class ReceiptValidationBuildCheck : IPreprocessBuildWithReport
    {
        public const string Define = "IAP_RECEIPT_VALIDATION";
        const string TangleTypeName = "UnityEngine.Purchasing.Security.GooglePlayTangle";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;

            var result = Evaluate(DefineIsSet(), ReadTangle(out bool tangleExists, out bool populated), tangleExists, populated);
            if (result.error != null) throw new BuildFailedException(result.error);
            if (result.warning != null) Debug.LogWarning(result.warning);
            else Debug.Log("[ReceiptValidation] Google Play receipt validation is on for this build.");
        }

        public struct Result
        {
            public string error;
            public string warning;
        }

        /// <summary>Pure decision, so the self-test can cover every case without a build.</summary>
        public static Result Evaluate(bool defineSet, byte[] publicKey, bool tangleExists, bool populated)
        {
            if (!defineSet)
                return new Result
                {
                    warning = "[ReceiptValidation] " + Define + " is not set for Android: gem purchases are " +
                              "granted WITHOUT receipt validation. See docs/store/iap-receipt-validation.md " +
                              "before real money flows.",
                };
            if (!tangleExists)
                return new Result
                {
                    error = "[ReceiptValidation] " + Define + " is set but GooglePlayTangle.cs does not exist. " +
                            "Generate it in Project Settings > Services > In-App Purchasing > Google Play > " +
                            "Receipt Obfuscator (docs/store/iap-receipt-validation.md), or remove the define.",
                };
            if (!populated || !LooksLikeRsaPublicKey(publicKey))
                return new Result
                {
                    error = "[ReceiptValidation] " + Define + " is set but GooglePlayTangle holds no usable " +
                            "Play licence key (the obfuscator writes an empty one when the pasted key is " +
                            "invalid). Every purchase would charge the player and grant nothing. Paste the " +
                            "Base64 RSA public key from Play Console again.",
                };
            return new Result();
        }

        /// <summary>
        /// A Play licence key is a DER X.509 SubjectPublicKeyInfo: it starts with a SEQUENCE (0x30)
        /// and names the rsaEncryption OID (1.2.840.113549.1.1.1). RSA-1024 is the smallest at 162
        /// bytes; Play issues RSA-2048 (294 bytes).
        /// </summary>
        public static bool LooksLikeRsaPublicKey(byte[] key)
        {
            if (key == null || key.Length < 162 || key[0] != 0x30) return false;
            byte[] oid = { 0x06, 0x09, 0x2A, 0x86, 0x48, 0x86, 0xF7, 0x0D, 0x01, 0x01, 0x01 };
            for (int i = 0; i + oid.Length <= key.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < oid.Length && match; j++) match = key[i + j] == oid[j];
                if (match) return true;
            }
            return false;
        }

        static bool DefineIsSet()
        {
            string defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android);
            return defines.Split(';').Select(d => d.Trim()).Contains(Define);
        }

        /// <summary>Reads GooglePlayTangle by reflection: it only exists once the owner generates it.</summary>
        static byte[] ReadTangle(out bool exists, out bool populated)
        {
            exists = false;
            populated = false;
            Type type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType(TangleTypeName, false))
                .FirstOrDefault(t => t != null);
            if (type == null) return null;
            exists = true;

            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            populated = type.GetField("IsPopulated", flags)?.GetValue(null) is bool p && p;
            var data  = type.GetField("data",  flags)?.GetValue(null) as byte[];
            var order = type.GetField("order", flags)?.GetValue(null) as int[];
            var key   = type.GetField("key",   flags)?.GetValue(null);
            if (data == null || order == null || !(key is int k)) return null;
            try { return DeObfuscate(data, order, k); }
            catch (Exception) { return null; }
        }

        /// <summary>Same as UnityEngine.Purchasing.Security.Obfuscator.DeObfuscate (5.4.0).</summary>
        public static byte[] DeObfuscate(byte[] data, int[] order, int key)
        {
            var res = new byte[data.Length];
            int slices = data.Length / 20 + 1;
            bool hasRemainder = data.Length % 20 != 0;

            Array.Copy(data, res, data.Length);
            for (int i = order.Length - 1; i >= 0; i--)
            {
                int j = order[i];
                int sliceSize = (hasRemainder && j == slices - 1) ? (data.Length % 20) : 20;
                var tmp = res.Skip(i * 20).Take(sliceSize).ToArray();
                Array.Copy(res, j * 20, res, i * 20, sliceSize);
                Array.Copy(tmp, 0, res, j * 20, sliceSize);
            }
            return res.Select(x => (byte)(x ^ key)).ToArray();
        }

        [MenuItem("Tools/IAP/Check Receipt Validation Setup")]
        static void CheckFromMenu()
        {
            // Judge the tangle as if the define were set, so the owner can check step 2 of
            // docs/store/iap-receipt-validation.md before adding the define in step 3.
            byte[] key = ReadTangle(out bool exists, out bool populated);
            var tangle = Evaluate(true, key, exists, populated);
            bool defineSet = DefineIsSet();
            if (tangle.error != null)
                Debug.LogError(tangle.error + (defineSet ? "" : " (The define is not set yet, so builds still pass.)"));
            else if (!defineSet)
                Debug.LogWarning("[ReceiptValidation] GooglePlayTangle holds an RSA key. Last step: add " + Define +
                                 " to the Android Scripting Define Symbols.");
            else
                Debug.Log("[ReceiptValidation] Setup is complete: define set, GooglePlayTangle holds an RSA key.");
        }
    }
}
