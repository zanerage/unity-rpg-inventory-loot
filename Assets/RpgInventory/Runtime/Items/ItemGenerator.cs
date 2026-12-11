using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory
{
    public sealed class ItemGenerator
    {
        #region Constants

        public const int MaxPrefixes = 3;
        public const int MaxSuffixes = 3;

        #endregion

        #region State

        private readonly ItemDatabase database;
        private readonly IRandomSource random;
        private readonly List<AffixDefinition> candidates = new List<AffixDefinition>();
        private readonly List<float> weights = new List<float>();

        #endregion

        #region Properties

        public ItemDatabase Database => database;

        #endregion

        #region Public API

        public ItemGenerator(ItemDatabase database, IRandomSource random)
        {
            this.database = database;
            this.random = random;
        }

        public ItemInstance Create(ItemDefinition definition, int itemLevel, float magicFind = 0f, Rarity forcedRarity = null, Rarity minimumRarity = null)
        {
            if (!definition.IsEquippable)
            {
                return new ItemInstance(definition, database.DefaultRarity, itemLevel);
            }

            int minimumTier = minimumRarity != null ? minimumRarity.Tier : 0;
            Rarity rarity = forcedRarity != null ? forcedRarity : RarityRoller.Roll(database.Rarities, magicFind, random, minimumTier);

            if (rarity == null)
            {
                rarity = database.DefaultRarity;
            }
            ItemInstance item = new ItemInstance(definition, rarity, itemLevel);
            RollAffixes(item);
            return item;
        }

        public ItemInstance CreateStack(ItemDefinition definition, int count)
        {
            return new ItemInstance(definition, database.DefaultRarity, 1, Mathf.Clamp(count, 1, definition.MaxStack));
        }

        #endregion

        #region Private Methods

        private void RollAffixes(ItemInstance item)
        {
            int target = random.NextInt(item.Rarity.MinAffixes, item.Rarity.MaxAffixes);
            int prefixes = 0;
            int suffixes = 0;

            for (int n = 0; n < target; n++)
            {
                CollectCandidates(item, prefixes < MaxPrefixes, suffixes < MaxSuffixes);
                int index = WeightedPicker.Pick(weights, random);

                if (index < 0)
                {
                    return;
                }

                AffixDefinition affix = candidates[index];
                affix.TryGetTier(item.ItemLevel, out AffixTier tier);
                item.AddAffix(new RolledAffix(affix, affix.Roll(tier, random)));

                if (affix.Kind == AffixKind.Prefix)
                {
                    prefixes++;
                }
                else
                {
                    suffixes++;
                }
            }
        }

        private void CollectCandidates(ItemInstance item, bool allowPrefix, bool allowSuffix)
        {
            candidates.Clear();
            weights.Clear();
            IReadOnlyList<AffixDefinition> pool = database.Affixes;

            for (int i = 0; i < pool.Count; i++)
            {
                AffixDefinition affix = pool[i];

                if (affix == null || !affix.Allows(item.Definition.Category) || !affix.TryGetTier(item.ItemLevel, out _))
                {
                    continue;
                }

                if (affix.Kind == AffixKind.Prefix ? !allowPrefix : !allowSuffix)
                {
                    continue;
                }

                if (HasAffix(item, affix))
                {
                    continue;
                }

                candidates.Add(affix);
                weights.Add(affix.Weight);
            }
        }

        private static bool HasAffix(ItemInstance item, AffixDefinition affix)
        {
            for (int i = 0; i < item.Affixes.Count; i++)
            {
                if (item.Affixes[i].Definition == affix)
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
