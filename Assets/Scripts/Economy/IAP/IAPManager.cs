using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Security;

namespace CosmicRumble.Economy.IAP
{
    /// <summary>
    /// Unity IAP v5 (StoreController API) sarmalayıcısı. Gem'i gerçek parayla satın alınabilir
    /// kılar (consumable ürünler — her satın alma o anki bakiyeye eklenir, kalıcı bir "sahip olma"
    /// durumu değil).
    ///
    /// Placeholder ürün kataloğu (<see cref="GemPacks"/>): gerçek mağaza ürünleri Play Console /
    /// App Store Connect'te oluşturulana kadar bu id'ler gerçek bir SKU'ya bağlı değil — Editor'de
    /// ve mağaza bağlantısı olmayan build'lerde Unity IAP otomatik olarak FakeStore'a düşer, satın
    /// alma akışını test etmeyi sağlar. Gerçek fiyat her zaman mağazadan gelir
    /// (<see cref="GetLocalizedPrice"/>), burada hiçbir fiyat sabitlenmez.
    /// </summary>
    public class IAPManager : MonoBehaviour
    {
        public static IAPManager Instance { get; private set; }

        public bool IsInitialized { get; private set; }

        /// <summary>
        /// Every pack the game can grant. The two largest are off sale (owner decision, 2026-12-23):
        /// there is not enough to spend that many gems on yet. See docs/store/iap-pricing.md.
        /// </summary>
        public static readonly GemPackDefinition[] GemPacks =
        {
            new GemPackDefinition("gem_pack_100",  100,  "Small Gem Pack"),
            new GemPackDefinition("gem_pack_550",  550,  "Medium Gem Pack"),
            new GemPackDefinition("gem_pack_1200", 1200, "Large Gem Pack"),
            new GemPackDefinition("gem_pack_2500", 2500, "Mega Gem Pack",     onSale: false),
            new GemPackDefinition("gem_pack_6000", 6000, "Ultimate Gem Pack", onSale: false),
        };

        /// <summary>The packs the shop shows and the store is asked for.</summary>
        public static readonly GemPackDefinition[] PacksOnSale = Array.FindAll(GemPacks, p => p.onSale);

        /// <summary>Bir satın alma başarıyla tamamlandığında productId ile tetiklenir.</summary>
        public event Action<string> OnPurchaseSucceeded;
        /// <summary>Bir satın alma başarısız olduğunda (productId, sebep) ile tetiklenir.</summary>
        public event Action<string, string> OnPurchaseFailedEvent;

        /// <summary>
        /// The <see cref="OnPurchaseFailedEvent"/> reason when the store took the order but its
        /// receipt did not validate: the player may have been charged and got no Gem. ShopPanelUI
        /// shows PurchaseNoticeUI for it. Store failures carry the store's own reason instead.
        /// </summary>
        public const string ReceiptValidationFailedReason = "ReceiptValidationFailed";

        /// <summary>What a pending order led to (see <see cref="HandlePending"/>).</summary>
        public enum PendingOutcome
        {
            /// <summary>Not one of <see cref="GemPacks"/>.</summary>
            UnknownProduct,
            /// <summary>The receipt did not validate: nothing granted, the player is told.</summary>
            Rejected,
            /// <summary>A valid receipt for an order already granted (redelivered): silent.</summary>
            Replay,
            /// <summary>Gem granted.</summary>
            Granted,
        }

        private StoreController _storeController;
        private bool _purchaseInFlight;

#if IAP_RECEIPT_VALIDATION && UNITY_ANDROID && !UNITY_EDITOR
        private CrossPlatformValidator _validator;
#endif

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

#if IAP_RECEIPT_VALIDATION && UNITY_ANDROID && !UNITY_EDITOR
            // Google Play only. The Editor compiles the package's stub validator, whose constructor
            // always throws, and on iOS StoreKit 2 already verifies the transaction on the device
            // (the package's Validate returns an empty array there, which would grant nothing).
            try
            {
                _validator = new CrossPlatformValidator(GooglePlayTangle.Data(), Application.identifier);
            }
            catch (Exception e)
            {
                Debug.LogError($"[IAPManager] CrossPlatformValidator init failed: {e.Message}");
                _validator = null;
            }
#endif

            _ = InitializePurchasingAsync();
        }

        /// <summary>
        /// Receipt validation: the fix for the security audit finding "IAP purchases grant Gem with
        /// no receipt validation". It is compiled in only with the IAP_RECEIPT_VALIDATION scripting
        /// define, and only for Android device builds; until then this returns true, the same
        /// "code ready, waiting for the real key" pattern as STEAMWORKS_INSTALLED / GPGS_INSTALLED.
        ///
        /// Steps only the Play Console owner can do (full list: docs/store/iap-receipt-validation.md):
        ///   1. Play Console, CosmicRumble app: Monetise with Play, Monetisation setup, Licensing:
        ///      copy the Base64-encoded RSA public key.
        ///   2. Unity: Edit, Project Settings, Services, In-App Purchasing, Google Play, Receipt
        ///      Obfuscator: paste the key, press "Obfuscate License Keys". This writes
        ///      Assets/Scripts/UnityPurchasing/generated/GooglePlayTangle.cs. (The old "Receipt
        ///      Validation Obfuscator" menu window is compiled out when ENABLE_EDITOR_GAME_SERVICES
        ///      is defined, as it is in this project.)
        ///   3. Player Settings, Android, Scripting Define Symbols: add IAP_RECEIPT_VALIDATION.
        /// ReceiptValidationBuildCheck (Assets/Editor) fails an Android build that has the define but
        /// no GooglePlayTangle, or one generated without a usable key, because either would make
        /// every purchase take the player's money and grant nothing.
        ///
        /// Outside Android device builds this always returns true: in the Editor and FakeStore
        /// there is no real store receipt, and the Editor only has the package's stub validator.
        /// </summary>
        private bool IsReceiptValid(PendingOrder order, string productId)
        {
#if IAP_RECEIPT_VALIDATION && UNITY_ANDROID && !UNITY_EDITOR
            if (_validator == null)
            {
                // Validator kurulamadıysa satın almayı engelleme (para tahsil edilmiş olabilir) ama
                // SESSİZ kalma: doğrulamanın fiilen devre dışı olduğu build loglarından görülebilsin
                // (release'te de — bu satır güvenlik denetimi gereği bilinçli olarak korumasız).
                Debug.LogError("[IAPManager] Receipt validator unavailable — purchases are NOT being validated!");
                return true;
            }
            try
            {
                return ReceiptsCoverProduct(_validator.Validate(order.Info.Receipt), productId);
            }
            catch (IAPSecurityException)
            {
                return false;
            }
#else
            return true;
#endif
        }

        /// <summary>
        /// True when the validated receipts include a completed Google Play purchase of
        /// <paramref name="productId"/>. A correctly signed receipt for a different (cheaper)
        /// product, or for a cancelled or refunded purchase, does not count.
        /// </summary>
        public static bool ReceiptsCoverProduct(IPurchaseReceipt[] receipts, string productId)
        {
            if (receipts == null || string.IsNullOrEmpty(productId)) return false;
            foreach (var receipt in receipts)
            {
                if (receipt is GooglePlayReceipt google &&
                    google.productID == productId &&
                    google.purchaseState == GooglePurchaseState.Purchased)
                    return true;
            }
            return false;
        }

        private async Task InitializePurchasingAsync()
        {
            try
            {
                _storeController = UnityIAPServices.StoreController();

                _storeController.OnPurchasePending    += OnPurchasePending;
                _storeController.OnPurchaseFailed     += OnPurchaseFailed;
                _storeController.OnProductsFetched    += OnProductsFetched;
                _storeController.OnProductsFetchFailed += (failed) =>
                {
#if UNITY_EDITOR
                    Debug.LogError($"[IAPManager] Product fetch failed: {failed.FailureReason}");
#endif
                };
                // Bir satın alma (ör. bazı Google Play ödeme yöntemleri) hemen tamamlanmayıp
                // "beklemede" kalabilir — ConfirmPurchase henüz çağrılmaz, Gem de verilmez;
                // gerçek tamamlanma daha sonra ayrı bir OnPurchasePending/OnPurchaseFailed ile gelir.
                _storeController.OnPurchaseDeferred += (deferred) =>
                {
#if UNITY_EDITOR
                    Debug.Log($"[IAPManager] Purchase deferred (awaiting external confirmation, e.g. parental approval).");
#endif
                };
                _storeController.OnStoreDisconnected += (reason) =>
                {
#if UNITY_EDITOR
                    Debug.LogWarning($"[IAPManager] Store disconnected: {reason}");
#endif
                };
#if UNITY_EDITOR
                _storeController.OnStoreConnected += () => Debug.Log("[IAPManager] Store connected.");
#endif

                await _storeController.Connect();

                var toFetch = new List<ProductDefinition>();
                foreach (var pack in PacksOnSale)
                    toFetch.Add(new ProductDefinition(pack.productId, ProductType.Consumable));

                _storeController.FetchProductsWithNoRetries(toFetch);
            }
            catch (Exception e)
            {
#if UNITY_EDITOR
                Debug.LogError($"[IAPManager] Init failed: {e}");
#endif
            }
        }

        /// <summary>Bir Gem paketinin satın alma akışını başlatır.</summary>
        public void BuyGemPack(string productId)
        {
            if (_purchaseInFlight)
            {
#if UNITY_EDITOR
                Debug.LogWarning("[IAPManager] Purchase already in flight, ignoring.");
#endif
                return;
            }

            if (!IsInitialized || _storeController == null)
            {
#if UNITY_EDITOR
                Debug.LogWarning("[IAPManager] Not initialized yet, cannot purchase.");
#endif
                return;
            }

            var product = _storeController.GetProductById(productId);
            if (product == null || !product.availableToPurchase)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[IAPManager] Product '{productId}' not available to purchase.");
#endif
                return;
            }

            _purchaseInFlight = true;
            _storeController.PurchaseProduct(productId);
        }

        /// <summary>Mağazadan gelen yerelleştirilmiş fiyat metni (örn. "$4.99"). Henüz hazır değilse "--".</summary>
        public string GetLocalizedPrice(string productId)
        {
            var product = _storeController?.GetProductById(productId);
            return product != null ? product.metadata.localizedPriceString : "--";
        }

        // ── Callbacks ─────────────────────────────────────────────────────

        private void OnProductsFetched(List<Product> products)
        {
            IsInitialized = true;
#if UNITY_EDITOR
            Debug.Log($"[IAPManager] Initialized OK, fetched {products.Count} product(s).");
#endif
        }

        // Redelivered pending orders (app killed/network dropped before ConfirmPurchase went
        // through) must not grant Gem twice for the same transaction — see finding below.
        internal const string ProcessedOrdersKey = "iap_processed_transaction_ids";

        private static bool TryMarkOrderProcessed(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId)) return true; // can't dedupe, allow through

            string stored = PlayerPrefs.GetString(ProcessedOrdersKey, "");
            var ids = new List<string>(stored.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
            if (ids.Contains(transactionId)) return false;

            ids.Add(transactionId);
            if (ids.Count > 200) ids.RemoveRange(0, ids.Count - 200); // bounded history
            PlayerPrefs.SetString(ProcessedOrdersKey, string.Join("|", ids));
            PlayerPrefs.Save();
            return true;
        }

        private void OnPurchasePending(PendingOrder pendingOrder)
        {
            // Nowhere to put the gems yet: leave the order pending, the store delivers it again.
            if (CurrencyManager.Instance == null) { _purchaseInFlight = false; return; }

            var items = pendingOrder.CartOrdered.Items();
            string productId = items.Count > 0 ? items[0].Product.definition.id : null;
            bool known = FindPack(productId) != null;

            // Validity is decided before the dedupe list is touched, so a rejected receipt never
            // marks its transaction as processed.
            HandlePending(productId, known && IsReceiptValid(pendingOrder, productId), pendingOrder.Info.TransactionID);

            // Confirmed in every case, a rejected receipt included: the store may already have
            // charged the player, and an unconfirmed order stays pending and comes back on every
            // launch.
            _storeController.ConfirmPurchase(pendingOrder);
            _purchaseInFlight = false;
        }

        private static GemPackDefinition FindPack(string productId) =>
            productId != null ? Array.Find(GemPacks, p => p.productId == productId) : null;

        /// <summary>
        /// Everything a pending order does apart from talking to the store, so the smoke run can
        /// drive it without a store. A rejected receipt raises <see cref="OnPurchaseFailedEvent"/>
        /// and is logged in release builds too (product and transaction id only, never the receipt);
        /// a replay of an order already granted stays silent.
        /// </summary>
        internal PendingOutcome HandlePending(string productId, bool receiptValid, string transactionId)
        {
            GemPackDefinition pack = FindPack(productId);
            if (pack == null)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[IAPManager] Purchase pending for unknown product '{productId}'.");
#endif
                return PendingOutcome.UnknownProduct;
            }

            if (!receiptValid)
            {
                Debug.LogError($"[IAPManager] Receipt validation FAILED for '{productId}' " +
                               $"(transaction '{transactionId}'): Gem NOT granted.");
                OnPurchaseFailedEvent?.Invoke(productId, ReceiptValidationFailedReason);
                return PendingOutcome.Rejected;
            }

            if (!TryMarkOrderProcessed(transactionId))
            {
#if UNITY_EDITOR
                Debug.Log($"[IAPManager] Transaction '{transactionId}' was already granted; ignoring the redelivery.");
#endif
                return PendingOutcome.Replay;
            }

            CurrencyManager.Instance?.Add(CurrencyType.Gem, pack.gemAmount);
            OnPurchaseSucceeded?.Invoke(productId);
#if UNITY_EDITOR
            Debug.Log($"[IAPManager] Purchased {productId} -> +{pack.gemAmount} Gem");
#endif
            return PendingOutcome.Granted;
        }

        private void OnPurchaseFailed(FailedOrder failedOrder)
        {
            _purchaseInFlight = false;

            var items = failedOrder.CartOrdered.Items();
            string productId = items.Count > 0 ? items[0].Product.definition.id : null;

            OnPurchaseFailedEvent?.Invoke(productId, failedOrder.FailureReason.ToString());
#if UNITY_EDITOR
            Debug.LogWarning($"[IAPManager] Purchase failed: {productId} - {failedOrder.FailureReason}: {failedOrder.Details}");
#endif
        }
    }
}
