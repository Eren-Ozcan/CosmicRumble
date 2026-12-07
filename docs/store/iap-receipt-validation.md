# CosmicRumble — turning on IAP receipt validation

Written 2026-12-10. The code is done; the steps below need the Play Console owner, because they
start from the app's licence key, which only the Console shows. Until they are done, gem purchases
are granted **without** checking the receipt, and every Android build logs a warning saying so.

## What the code does

- `IAPManager.IsReceiptValid` (in `Assets/Scripts/Economy/IAP/`) checks the Google Play signature
  of each purchase with Unity IAP's `CrossPlatformValidator`, then grants the pack only when the
  signed receipt is a completed purchase (`GooglePurchaseState.Purchased`) of that same product.
  A validly signed receipt for a cheaper pack, a cancelled purchase or a refunded one grants nothing.
- A rejected receipt is never silent. The order is still confirmed with the store, because the
  player may have been charged, but no Gem is granted. The release log gets an error line with the
  product and transaction id; it never contains the receipt itself. `OnPurchaseFailedEvent` fires
  with the reason `ReceiptValidationFailed`, and the shop shows the player a notice: the purchase
  could not be verified, no gems were added, and if they were charged they should contact us
  through the game's Google Play page.
- A valid receipt for an order that was already granted is a store redelivery. It stays silent and
  grants nothing a second time.
- It is compiled in only for Android device builds with the `IAP_RECEIPT_VALIDATION` define. In the
  Editor and in FakeStore there is no real receipt, and the Editor only has the package's stub
  validator, which throws. On iOS, StoreKit 2 already checks the transaction on the device.
- `ReceiptValidationBuildCheck` (in `Assets/Editor/`) runs before every Android build:
  - define not set: the build goes on with a warning;
  - define set but `GooglePlayTangle.cs` missing: the build fails;
  - define set but the tangle holds no RSA key: the build fails. The obfuscator writes an empty
    tangle when the pasted key is invalid. On a device, that would make every purchase charge the
    player and grant nothing.
- `Tools > IAP > Run Receipt Validation Self-Test` covers all of this without a store. It can also
  run headless with `-executeMethod CosmicRumble.EditorTools.ReceiptValidationSelfTest.RunBatch`.

## Owner steps

1. **Get the key.** In Play Console (studio account), open the Cosmic Rumble app, then go to
   **Monetize with Play** (older consoles: **Monetize**) **> Monetization setup > Licensing**. Copy the **Base64-encoded RSA public
   key**. The app must already exist in the Console (`play-console-setup.md`, step 1); the key
   belongs to that app.
2. **Make the tangle.** Open the project in the Unity Editor, then go to **Edit > Project Settings >
   Services > In-App Purchasing**. **Services > In-App Purchasing > Configure...** opens the same
   page. In the **Google Play** block, under **Receipt Obfuscator**, paste the key into the
   **-Enter Key-** field and press **Obfuscate License Keys**.
   - The page should then say "GooglePlayTangle.cs has been generated and exists in your project".
     The file is `Assets/Scripts/UnityPurchasing/generated/GooglePlayTangle.cs`.
   - The older menu window, **Receipt Validation Obfuscator...**, does not exist in this project.
     It is compiled out when `ENABLE_EDITOR_GAME_SERVICES` is defined, and the Editor defines it here.
3. **Check it.** Run **Tools > IAP > Check Receipt Validation Setup**. It should say that the tangle
   holds an RSA key and that only the define is left. If it reports an empty tangle, the pasted text
   was not the whole key. Copy it again from step 1.
4. **Turn it on.** Go to **Player Settings > Android > Other Settings > Scripting Define Symbols**
   and add `IAP_RECEIPT_VALIDATION`. Keep `GPGS_INSTALLED`; the field reads
   `GPGS_INSTALLED;IAP_RECEIPT_VALIDATION`. Add it for Android only.
5. **Commit** `GooglePlayTangle.cs` (and its `.meta`) with the `ProjectSettings.asset` change.
   - The tangle is the *public* licence key, obfuscated, so it is not a secret.
   - If gitleaks flags its base64 line, add that finding's fingerprint to `.gitleaksignore`.
     Don't edit the generated file, and never use `--no-verify`.
6. **Prove it on a device.**
   - Build with **Tools > Android > Build Signed AAB**. The build log should contain
     `[ReceiptValidation] Google Play receipt validation is on for this build.`
   - Upload the build to the closed track. Note the Gem balance, then buy the smallest gem pack
     (100 gems) with a licence-tester account.
   - **The test passes only if the Gem balance rises by exactly the pack amount.**
   - The device log (`adb logcat -s Unity`) must not show `Receipt validation FAILED`,
     `Receipt validator unavailable` or `CrossPlatformValidator init failed`.
   - **If a real test purchase shows the "PURCHASE NOT VERIFIED" notice, that build must not
     ship.** Remove the define, or fix the key, and test again.

## What this does not cover

Validation runs on the player's own device, so a modified client can still skip it. Stopping that
needs a server check (Cloud Code calling the Play Developer API); see the security notes in
`TODO.md`.
