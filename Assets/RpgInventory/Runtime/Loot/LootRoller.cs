using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory
{
    public sealed class LootRoller
    {
        #region Constants

        public const int MaxDepth = 8;

        #endregion

        #region State

        private readonly ItemGenerator generator;
        private readonly IRandomSource random;

        #endregion

        #region Public API

        public LootRoller(ItemGenerator generator, IRandomSource random)
        {
            this.generator = generator;
            this.random = random;
        }

        public List<ItemInstance> Roll(LootTable table, LootContext context)
        {
            List<ItemInstance> results = new List<ItemInstance>();
            Roll(table, context, results);
            return results;
        }

        public void Roll(LootTable table, LootContext context, List<ItemInstance> results)
        {
            Roll(table, context, results, 0);
        }

        public int RollGold(LootTable table)
        {
            return table == null ? 0 : random.NextInt(table.MinGold, table.MaxGold);
        }

        #endregion

        #region Private Methods

        private void Roll(LootTable table, LootContext context, List<ItemInstance> results, int depth)
        {
            if (table == null || depth > MaxDepth)
            {
                return;
            }

            IReadOnlyList<LootEntry> guaranteed = table.Guaranteed;

            for (int i = 0; i < guaranteed.Count; i++)
            {
                Resolve(guaranteed[i], context, results, depth);
            }

            IReadOnlyList<LootEntry> entries = table.Entries;
            float total = table.TotalWeight;

            if (entries.Count == 0 || total <= 0f)
            {
                return;
            }

            int rolls = random.NextInt(table.MinRolls, table.MaxRolls);

            for (int n = 0; n < rolls; n++)
            {
                float roll = random.NextFloat() * total - table.NothingWeight;

                if (roll < 0f)
                {
                    continue;
                }

                for (int i = 0; i < entries.Count; i++)
                {
                    float weight = Mathf.Max(0f, entries[i].weight);

                    if (weight <= 0f)
                    {
                        continue;
                    }

                    roll -= weight;

                    if (roll < 0f)
                    {
                        Resolve(entries[i], context, results, depth);
                        break;
                    }
                }
            }
        }

        private void Resolve(LootEntry entry, LootContext context, List<ItemInstance> results, int depth)
        {
            int quantity = random.NextInt(Mathf.Max(1, entry.minQuantity), Mathf.Max(entry.minQuantity, entry.maxQuantity));

            if (entry.table != null)
            {
                for (int i = 0; i < quantity; i++)
                {
                    Roll(entry.table, context, results, depth + 1);
                }

                return;
            }

            if (entry.item == null)
            {
                return;
            }

            if (!entry.item.IsStackable)
            {
                for (int i = 0; i < quantity; i++)
                {
                    results.Add(generator.Create(entry.item, context.ItemLevel, context.MagicFind));
                }

                return;
            }

            while (quantity > 0)
            {
                int stack = Mathf.Min(quantity, entry.item.MaxStack);
                results.Add(generator.CreateStack(entry.item, stack));
                quantity -= stack;
            }
        }

        #endregion
    }

    public static class LootMath
    {
        #region Public API

        public static Dictionary<ItemDefinition, float> ExpectedQuantities(LootTable table)
        {
            Dictionary<ItemDefinition, float> expected = new Dictionary<ItemDefinition, float>();
            Accumulate(table, 1f, expected, 0);
            return expected;
        }

        #endregion

        #region Private Methods

        private static void Accumulate(LootTable table, float multiplier, Dictionary<ItemDefinition, float> expected, int depth)
        {
            if (table == null || depth > LootRoller.MaxDepth)
            {
                return;
            }

            IReadOnlyList<LootEntry> guaranteed = table.Guaranteed;

            for (int i = 0; i < guaranteed.Count; i++)
            {
                Accumulate(guaranteed[i], multiplier, expected, depth);
            }

            float total = table.TotalWeight;

            if (total <= 0f)
            {
                return;
            }

            IReadOnlyList<LootEntry> entries = table.Entries;

            for (int i = 0; i < entries.Count; i++)
            {
                float chance = Mathf.Max(0f, entries[i].weight) / total;
                Accumulate(entries[i], multiplier * table.AverageRolls * chance, expected, depth);
            }
        }

        private static void Accumulate(LootEntry entry, float multiplier, Dictionary<ItemDefinition, float> expected, int depth)
        {
            float amount = multiplier * entry.AverageQuantity;

            if (entry.table != null)
            {
                Accumulate(entry.table, amount, expected, depth + 1);
                return;
            }

            if (entry.item == null)
            {
                return;
            }

            expected.TryGetValue(entry.item, out float current);
            expected[entry.item] = current + amount;
        }

        #endregion
    }
}
