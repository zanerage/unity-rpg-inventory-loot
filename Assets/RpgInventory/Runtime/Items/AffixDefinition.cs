using System;
using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory
{
    [Serializable]
    public struct AffixTier
    {
        #region Inspector

        [Min(1), Tooltip("Lowest item level that can roll this tier.")]
        public int minItemLevel;

        [Tooltip("Lowest value the tier can roll.")]
        public float minValue;

        [Tooltip("Highest value the tier can roll.")]
        public float maxValue;

        #endregion

        #region Public API

        public AffixTier(int minItemLevel, float minValue, float maxValue)
        {
            this.minItemLevel = minItemLevel;
            this.minValue = minValue;
            this.maxValue = maxValue;
        }

        #endregion
    }

    [CreateAssetMenu(menuName = "RPG Inventory/Affix Definition", fileName = "Affix")]
    public sealed class AffixDefinition : ScriptableObject
    {
        #region Inspector

        [Header("Identity")]
        [SerializeField, Tooltip("Unique id written to save files.")]
        internal string id = "affix";

        [SerializeField, Tooltip("Prefixes go before the item name, suffixes after it.")]
        internal AffixKind kind = AffixKind.Prefix;

        [SerializeField, Tooltip("Text added to the item name, for example Blazing or of the Bear.")]
        internal string label = "Affix";

        [Header("Effect")]
        [SerializeField, Tooltip("Stat the affix adds to.")]
        internal StatDefinition stat;

        [SerializeField, Tooltip("Round rolled values to whole numbers.")]
        internal bool wholeNumbers = true;

        [SerializeField, Tooltip("Value ranges by item level. The highest tier the item level allows is used.")]
        internal List<AffixTier> tiers = new List<AffixTier>();

        [Header("Rolls")]
        [SerializeField, Min(0f), Tooltip("Relative chance to be picked among eligible affixes.")]
        internal float weight = 1f;

        [SerializeField, Tooltip("Item categories that can roll this affix. Empty allows every category.")]
        internal List<ItemCategory> allowedCategories = new List<ItemCategory>();

        #endregion

        #region Properties

        public string Id => id;
        public AffixKind Kind => kind;
        public string Label => label;
        public StatDefinition Stat => stat;
        public bool WholeNumbers => wholeNumbers;
        public IReadOnlyList<AffixTier> Tiers => tiers;
        public float Weight => weight;
        public IReadOnlyList<ItemCategory> AllowedCategories => allowedCategories;

        #endregion

        #region Public API

        public bool Allows(ItemCategory category)
        {
            return allowedCategories.Count == 0 || allowedCategories.Contains(category);
        }

        public bool TryGetTier(int itemLevel, out AffixTier tier)
        {
            tier = default;
            bool found = false;

            for (int i = 0; i < tiers.Count; i++)
            {
                if (tiers[i].minItemLevel > itemLevel)
                {
                    continue;
                }

                if (!found || tiers[i].minItemLevel > tier.minItemLevel)
                {
                    tier = tiers[i];
                    found = true;
                }
            }

            return found;
        }

        public float Roll(AffixTier tier, IRandomSource random)
        {
            float value = Mathf.Lerp(tier.minValue, tier.maxValue, random.NextFloat());
            return wholeNumbers ? Mathf.Round(value) : Mathf.Round(value * 10f) / 10f;
        }

        #endregion
    }
}
