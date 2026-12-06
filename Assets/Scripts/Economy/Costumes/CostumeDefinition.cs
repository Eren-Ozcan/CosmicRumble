using UnityEngine;

namespace CosmicRumble.Economy
{
    [CreateAssetMenu(menuName = "CosmicRumble/Economy/CostumeDefinition", fileName = "CostumeDefinition")]
    public class CostumeDefinition : ScriptableObject
    {
        public string        costumeId;
        public string        displayName;
        /// <summary>
        /// Hangi karaktere ait (1-5). 2026-07-16 yeniden tasarımı: 150 serbest kostüm yerine
        /// 5 karakter × 3 kostüm — karakter isimleri şimdilik jenerik ("Character N"),
        /// gerçek isim/tema kostüm sanatı tasarlanırken verilecek (yalnız veri değişir).
        /// </summary>
        public int           characterId;
        public Sprite        previewSprite;       // null-safe: UI shows placeholder

        /// <summary>
        /// The character's body sprite in a match (CharacterCostumeView). Must be a full-body,
        /// side-view sprite framed like the default body (player_15: about 1 x 1.1 world units at
        /// 100 PPU, pivot centre), because it replaces SpriteRenderer.sprite as is: no scaling,
        /// and the capsule collider does not change. Null until that art exists; the character
        /// then keeps the prefab's default sprite. previewSprite is a round wardrobe portrait and
        /// is never used here.
        /// </summary>
        [Tooltip("Full-body side-view in-match sprite, framed like player_15. Leave empty to keep the default body.")]
        public Sprite        matchSprite;
        public CostumeType   costumeType;
        public CostumeRarity rarity;
        public CostumeTheme  theme;
        public CostumeUnlock unlockMethod;

        public int    requiredLevel;
        public long   goldCost;
        public long   gemCost;
        public string requiredAchievementId;
        public string unlockDescription;
    }
}
