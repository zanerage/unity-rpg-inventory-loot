using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory
{
    [CreateAssetMenu(menuName = "RPG Inventory/Rarity", fileName = "Rarity")]
    public sealed class Rarity : ScriptableObject
    {
        #region Inspector

        [Header("Identity")]
        [SerializeField, Tooltip("Unique id written to save files.")]
        internal string id = "common";

        [SerializeField, Tooltip("Name shown in tooltips.")]
        internal string displayName = "Common";

        [SerializeField, Tooltip("Color of item names, borders and ground beams.")]
        internal Color color = Color.white;

        [SerializeField, Min(0), Tooltip("Rank of the rarity. Zero is the most common. Magic find favors higher tiers.")]
        internal int tier;

        [Header("Rolls")]
        [SerializeField, Min(0f), Tooltip("Relative chance to roll this rarity before magic find.")]
        internal float weight = 1f;

        [SerializeField, Min(0), Tooltip("Fewest affixes an item of this rarity rolls.")]
        internal int minAffixes;

        [SerializeField, Min(0), Tooltip("Most affixes an item of this rarity rolls.")]
        internal int maxAffixes;

        [Header("Scaling")]
        [SerializeField, Min(0f), Tooltip("Multiplier applied to the item's base stats.")]
        internal float statMultiplier = 1f;

        [SerializeField, Min(0f), Tooltip("Multiplier applied to the item's gold value.")]
        internal float valueMultiplier = 1f;

        #endregion

        #region Properties

        public string Id => id;
        public string DisplayName => displayName;
        public Color Color => color;
        public int Tier => tier;
        public float Weight => weight;
        public int MinAffixes => minAffixes;
        public int MaxAffixes => maxAffixes;
        public float StatMultiplier => statMultiplier;
        public float ValueMultiplier => valueMultiplier;

        #endregion
    }

    public static class RarityRoller
    {
        #region State

        private static readonly List<float> weights = new List<float>();

        #endregion

        #region Public API

        public static float GetWeight(Rarity rarity, float magicFind)
        {
            return rarity.Weight * (1f + Mathf.Max(0f, magicFind) * rarity.Tier);
        }

        public static float GetChance(IReadOnlyList<Rarity> rarities, Rarity rarity, float magicFind)
        {
            float total = 0f;

            for (int i = 0; i < rarities.Count; i++)
            {
                total += GetWeight(rarities[i], magicFind);
            }

            return total > 0f ? GetWeight(rarity, magicFind) / total : 0f;
        }

        public static Rarity Roll(IReadOnlyList<Rarity> rarities, float magicFind, IRandomSource random, int minimumTier = 0)
        {
            weights.Clear();

            for (int i = 0; i < rarities.Count; i++)
            {
                weights.Add(rarities[i].Tier >= minimumTier ? GetWeight(rarities[i], magicFind) : 0f);
            }

            int index = WeightedPicker.Pick(weights, random);
            return index >= 0 ? rarities[index] : null;
        }

        #endregion
    }
}
