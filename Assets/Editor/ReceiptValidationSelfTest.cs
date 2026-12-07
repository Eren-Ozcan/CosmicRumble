// Assets/Editor/ReceiptValidationSelfTest.cs
using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Purchasing;
using UnityEngine;
using UnityEngine.Purchasing.Security;
using CosmicRumble.Economy.IAP;

namespace CosmicRumble.EditorTools
{
    /// <summary>
    /// Checks the receipt validation pieces that can run without a store, a device or the real Play
    /// licence key: the build gate's decisions, the tangle decoder against the package's own
    /// obfuscator, and which validated receipts grant a gem pack.
    ///
    /// Menu: Tools > IAP > Run Receipt Validation Self-Test
    /// Headless:
    ///   Unity.exe -batchmode -quit -projectPath &lt;project&gt; \
    ///     -executeMethod CosmicRumble.EditorTools.ReceiptValidationSelfTest.RunBatch
    /// Exits with 1 on a failure.
    ///
    /// Out of scope: signature checking of a real Google Play receipt. That needs the owner's key and
    /// a purchase on the closed track (docs/store/iap-receipt-validation.md, last step).
    /// </summary>
    public static class ReceiptValidationSelfTest
    {
        [MenuItem("Tools/IAP/Run Receipt Validation Self-Test")]
        public static void RunFromMenu()
        {
            int failures = RunAll(out string report);
            if (failures == 0) Debug.Log(report);
            else Debug.LogError(report);
        }

        public static void RunBatch()
        {
            int failures = RunAll(out string report);
            Debug.Log(report);
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        static int RunAll(out string report)
        {
            var sb = new StringBuilder("[ReceiptValidationSelfTest]\n");
            int failures = 0;
            void Check(bool ok, string what)
            {
                sb.Append(ok ? "  ok   " : "  FAIL ").Append(what).Append('\n');
                if (!ok) failures++;
            }

            // A stand-in shaped like a Play licence key (DER SubjectPublicKeyInfo, rsaEncryption).
            // Not a real key: the bytes after the header are a fixed pattern.
            byte[] fakeKey = FakeSubjectPublicKeyInfo(294);
            byte[] noOid   = Enumerable.Repeat((byte)0x30, 294).ToArray();

            // Build gate
            var off = ReceiptValidationBuildCheck.Evaluate(false, null, false, false);
            Check(off.error == null && off.warning != null, "define off: build goes on with a warning");
            Check(ReceiptValidationBuildCheck.Evaluate(true, null, false, false).error != null,
                  "define on, no GooglePlayTangle: build fails");
            Check(ReceiptValidationBuildCheck.Evaluate(true, null, true, false).error != null,
                  "define on, empty GooglePlayTangle (invalid key pasted): build fails");
            Check(ReceiptValidationBuildCheck.Evaluate(true, noOid, true, true).error != null,
                  "define on, tangle bytes that are not an RSA key: build fails");
            Check(ReceiptValidationBuildCheck.Evaluate(true, fakeKey.Take(100).ToArray(), true, true).error != null,
                  "define on, truncated key: build fails");
            var on = ReceiptValidationBuildCheck.Evaluate(true, fakeKey, true, true);
            Check(on.error == null && on.warning == null, "define on, tangle with an RSA key: build goes on");

            // Decoder against the package's obfuscator (the code that writes GooglePlayTangle.cs)
            // 294 = RSA-2048 (what Play issues), 162 = RSA-1024, 422 = RSA-3072. A length that is a
            // multiple of 20 is not tested: the package's own DeObfuscate reads past the end for it
            // (5.4.0), which ReadTangle turns into a failed build rather than a crash on a device.
            foreach (int len in new[] { 294, 162, 422 })
            {
                byte[] key = FakeSubjectPublicKeyInfo(len);
                var order = new int[key.Length / 20 + 1];
                byte[] tangled = TangleObfuscator.Obfuscate(key, order, out int xor);
                byte[] back = ReceiptValidationBuildCheck.DeObfuscate(tangled, order, xor);
                Check(back.SequenceEqual(key), "decoder reverses TangleObfuscator.Obfuscate (" + len + " bytes)");
            }

            // Which validated receipts grant a pack
            var t = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc);
            var bought    = new GooglePlayReceipt("gem_pack_550", "GPA.1", "com.yilkgames.cosmicrumble", "tok", t, GooglePurchaseState.Purchased);
            var cancelled = new GooglePlayReceipt("gem_pack_550", "GPA.2", "com.yilkgames.cosmicrumble", "tok", t, GooglePurchaseState.Cancelled);
            var refunded  = new GooglePlayReceipt("gem_pack_550", "GPA.3", "com.yilkgames.cosmicrumble", "tok", t, GooglePurchaseState.Refunded);
            Check(IAPManager.ReceiptsCoverProduct(new IPurchaseReceipt[] { bought }, "gem_pack_550"),
                  "a purchased receipt for the pack grants it");
            Check(!IAPManager.ReceiptsCoverProduct(new IPurchaseReceipt[] { bought }, "gem_pack_6000"),
                  "a valid receipt for a cheaper pack does not grant a bigger one");
            Check(!IAPManager.ReceiptsCoverProduct(new IPurchaseReceipt[] { cancelled }, "gem_pack_550"),
                  "a cancelled purchase grants nothing");
            Check(!IAPManager.ReceiptsCoverProduct(new IPurchaseReceipt[] { refunded }, "gem_pack_550"),
                  "a refunded purchase grants nothing");
            Check(!IAPManager.ReceiptsCoverProduct(new IPurchaseReceipt[0], "gem_pack_550"),
                  "no receipts grant nothing (e.g. StoreKit 2's empty array)");
            Check(!IAPManager.ReceiptsCoverProduct(null, "gem_pack_550"), "a null result grants nothing");

            // Where this project stands (information, not a failure)
            string defines = PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.Android);
            bool defineSet = defines.Split(';').Select(d => d.Trim()).Contains(ReceiptValidationBuildCheck.Define);
            bool tangle = AppDomain.CurrentDomain.GetAssemblies()
                .Any(a => a.GetType("UnityEngine.Purchasing.Security.GooglePlayTangle", false) != null);
            sb.Append("  info Android defines: \"").Append(defines).Append("\"; ")
              .Append(ReceiptValidationBuildCheck.Define).Append(defineSet ? " set" : " not set")
              .Append("; GooglePlayTangle ").Append(tangle ? "exists" : "does not exist").Append('\n');

            sb.Append("FAILURES: ").Append(failures);
            report = sb.ToString();
            return failures;
        }

        static byte[] FakeSubjectPublicKeyInfo(int length)
        {
            byte[] header = { 0x30, 0x82, 0x01, 0x22, 0x30, 0x0D, 0x06, 0x09, 0x2A, 0x86, 0x48, 0x86, 0xF7, 0x0D, 0x01, 0x01, 0x01, 0x05, 0x00 };
            var key = new byte[length];
            for (int i = 0; i < length; i++) key[i] = (byte)(i * 37 + 11);
            Array.Copy(header, key, Math.Min(header.Length, length));
            return key;
        }
    }
}
