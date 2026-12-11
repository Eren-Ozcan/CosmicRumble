using System;

namespace CosmicRumble.Economy.IAP
{
    /// <summary>
    /// Bir Gem paketi tanımı. Gerçek fiyat mağazadan gelir (Product.metadata.localizedPriceString) —
    /// burada sadece ürün id'si ve verilecek Gem miktarı sabitlenir.
    ///
    /// Placeholder: productId'ler Play Console / App Store Connect'te henüz oluşturulmadı. Gerçek
    /// mağaza kurulumu yapılırken bu id'lerle BİREBİR aynı ürün ID'leri tanımlanmalı, aksi halde
    /// IAPManager ürünleri bulamaz.
    /// </summary>
    [Serializable]
    public class GemPackDefinition
    {
        public string productId;
        public int gemAmount;
        public string displayName;

        /// <summary>False: not shown in the shop and not requested from the store.</summary>
        public bool onSale;

        public GemPackDefinition(string productId, int gemAmount, string displayName, bool onSale = true)
        {
            this.productId = productId;
            this.gemAmount = gemAmount;
            this.displayName = displayName;
            this.onSale = onSale;
        }
    }
}
