using System;
using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory
{
    [Serializable]
    public struct LootEntry
    {
        #region Inspector

        [Tooltip("Item this entry drops. Leave empty when the entry points at a nested table.")]
        public ItemDefinition item;

        [Tooltip("Table rolled instead of a single item. Leave empty for an item entry.")]
        public LootTable table;

        [Min(0f), Tooltip("Relative chance to be picked on each roll. Ignored for guaranteed entries.")]
        public float weight;

        [Min(1), Tooltip("Smallest quantity dropped, or fewest rolls on the nested table.")]
        public int minQuantity;

        [Min(1), Tooltip("Largest quantity dropped, or most rolls on the nested table.")]
        public int maxQuantity;

        #endregion

        #region Properties

        public float AverageQuantity => (Mathf.Max(1, minQuantity) + Mathf.Max(minQuantity, maxQuantity)) * 0.5f;

        #endregion

        #region Public API

        public LootEntry(ItemDefinition item, float weight, int minQuantity = 1, int maxQuantity = 1)
        {
            this.item = item;
            this.weight = weight;
            this.minQuantity = minQuantity;
            this.maxQuantity = maxQuantity;
            table = null;
        }

        public LootEntry(LootTable table, float weight, int minQuantity = 1, int maxQuantity = 1)
        {
            this.table = table;
            this.weight = weight;
            this.minQuantity = minQuantity;
            this.maxQuantity = maxQuantity;
            item = null;
        }

        #endregion
    }

    public readonly struct LootContext
    {
        public readonly int ItemLevel;
        public readonly float MagicFind;

        public LootContext(int itemLevel, float magicFind)
        {
            ItemLevel = itemLevel;
            MagicFind = magicFind;
        }
    }

    [CreateAssetMenu(menuName = "RPG Inventory/Loot Table", fileName = "LootTable")]
    public sealed class LootTable : ScriptableObject
    {
        #region Inspector

        [Header("Guaranteed")]
        [SerializeField, Tooltip("Entries that always drop, in addition to the weighted rolls.")]
        internal List<LootEntry> guaranteed = new List<LootEntry>();

        [Header("Weighted Rolls")]
        [SerializeField, Min(0), Tooltip("Fewest weighted rolls per drop.")]
        internal int minRolls = 1;

        [SerializeField, Min(0), Tooltip("Most weighted rolls per drop.")]
        internal int maxRolls = 1;

        [SerializeField, Min(0f), Tooltip("Weight of rolling nothing, compared against the entry weights.")]
        internal float nothingWeight;

        [SerializeField, Tooltip("Entries picked by weight on every roll.")]
        internal List<LootEntry> entries = new List<LootEntry>();

        [Header("Gold")]
        [SerializeField, Min(0), Tooltip("Least gold dropped alongside the items.")]
        internal int minGold;

        [SerializeField, Min(0), Tooltip("Most gold dropped alongside the items.")]
        internal int maxGold;

        #endregion

        #region Properties

        public IReadOnlyList<LootEntry> Guaranteed => guaranteed;
        public IReadOnlyList<LootEntry> Entries => entries;
        public int MinRolls => minRolls;
        public int MaxRolls => Mathf.Max(minRolls, maxRolls);
        public float NothingWeight => nothingWeight;
        public int MinGold => minGold;
        public int MaxGold => Mathf.Max(minGold, maxGold);
        public float AverageRolls => (minRolls + MaxRolls) * 0.5f;

        public float TotalWeight
        {
            get
            {
                float total = nothingWeight;

                for (int i = 0; i < entries.Count; i++)
                {
                    total += Mathf.Max(0f, entries[i].weight);
                }

                return total;
            }
        }

        #endregion
    }
}
