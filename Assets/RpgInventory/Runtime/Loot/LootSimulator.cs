using System.Collections.Generic;

namespace RpgInventory
{
    public sealed class LootSimulationResult
    {
        #region Properties

        public int Rolls { get; internal set; }
        public long TotalGold { get; internal set; }
        public int EquipmentDrops { get; internal set; }
        public Dictionary<ItemDefinition, int> ItemQuantities { get; } = new Dictionary<ItemDefinition, int>();
        public Dictionary<Rarity, int> RarityCounts { get; } = new Dictionary<Rarity, int>();

        #endregion

        #region Public API

        public float AveragePerRoll(ItemDefinition item)
        {
            return Rolls > 0 && ItemQuantities.TryGetValue(item, out int quantity) ? quantity / (float)Rolls : 0f;
        }

        public float RarityShare(Rarity rarity)
        {
            return EquipmentDrops > 0 && RarityCounts.TryGetValue(rarity, out int count) ? count / (float)EquipmentDrops : 0f;
        }

        #endregion
    }

    public static class LootSimulator
    {
        #region Public API

        public static LootSimulationResult Run(LootTable table, ItemDatabase database, int rolls, LootContext context, int seed)
        {
            LootSimulationResult result = new LootSimulationResult { Rolls = rolls };
            SeededRandomSource random = new SeededRandomSource(seed);
            LootRoller roller = new LootRoller(new ItemGenerator(database, random), random);
            List<ItemInstance> drops = new List<ItemInstance>();

            for (int i = 0; i < rolls; i++)
            {
                drops.Clear();
                roller.Roll(table, context, drops);
                result.TotalGold += roller.RollGold(table);

                for (int d = 0; d < drops.Count; d++)
                {
                    ItemInstance item = drops[d];
                    result.ItemQuantities.TryGetValue(item.Definition, out int quantity);
                    result.ItemQuantities[item.Definition] = quantity + item.Count;

                    if (!item.Definition.IsEquippable)
                    {
                        continue;
                    }

                    result.EquipmentDrops++;
                    result.RarityCounts.TryGetValue(item.Rarity, out int count);
                    result.RarityCounts[item.Rarity] = count + 1;
                }
            }

            return result;
        }

        #endregion
    }
}
