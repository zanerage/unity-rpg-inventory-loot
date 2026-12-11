using System.Collections.Generic;
using NUnit.Framework;

namespace RpgInventory.Tests
{
    public sealed class LootTableTests
    {
        #region Fixture

        private TestWorld world;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            world.Dispose();
        }

        private LootRoller Roller(int seed)
        {
            SeededRandomSource random = new SeededRandomSource(seed);
            return new LootRoller(new ItemGenerator(world.Database, random), random);
        }

        private static Dictionary<ItemDefinition, int> Tally(List<ItemInstance> items)
        {
            Dictionary<ItemDefinition, int> totals = new Dictionary<ItemDefinition, int>();

            for (int i = 0; i < items.Count; i++)
            {
                totals.TryGetValue(items[i].Definition, out int current);
                totals[items[i].Definition] = current + items[i].Count;
            }

            return totals;
        }

        #endregion

        #region Weighted Rolls

        [Test]
        public void Distribution_MatchesWeightsWithinTolerance()
        {
            LootTable table = world.NewTable(1, 1, 0f, new LootEntry(world.Ore, 70f), new LootEntry(world.Ingot, 20f), new LootEntry(world.Potion, 10f));
            LootRoller roller = Roller(42);
            List<ItemInstance> drops = new List<ItemInstance>();
            const int rolls = 20000;

            for (int i = 0; i < rolls; i++)
            {
                roller.Roll(table, new LootContext(1, 0f), drops);
            }

            Dictionary<ItemDefinition, int> totals = Tally(drops);
            Assert.AreEqual(rolls, drops.Count);
            Assert.AreEqual(0.70f, totals[world.Ore] / (float)rolls, 0.015f);
            Assert.AreEqual(0.20f, totals[world.Ingot] / (float)rolls, 0.015f);
            Assert.AreEqual(0.10f, totals[world.Potion] / (float)rolls, 0.015f);
        }

        [Test]
        public void NothingWeight_LeavesSomeRollsEmpty()
        {
            LootTable table = world.NewTable(1, 1, 75f, new LootEntry(world.Ore, 25f));
            LootRoller roller = Roller(8);
            List<ItemInstance> drops = new List<ItemInstance>();
            const int rolls = 10000;

            for (int i = 0; i < rolls; i++)
            {
                roller.Roll(table, new LootContext(1, 0f), drops);
            }

            Assert.AreEqual(0.25f, drops.Count / (float)rolls, 0.015f);
        }

        [Test]
        public void RollCount_StaysInsideTheConfiguredRange()
        {
            LootTable table = world.NewTable(2, 4, 0f, new LootEntry(world.Sword, 1f));
            LootRoller roller = Roller(15);
            HashSet<int> seen = new HashSet<int>();

            for (int i = 0; i < 300; i++)
            {
                int count = roller.Roll(table, new LootContext(1, 0f)).Count;
                Assert.GreaterOrEqual(count, 2);
                Assert.LessOrEqual(count, 4);
                seen.Add(count);
            }

            Assert.AreEqual(3, seen.Count);
        }

        [Test]
        public void EmptyTable_DropsNothing()
        {
            LootTable table = world.NewTable(3, 3, 0f);
            Assert.AreEqual(0, Roller(1).Roll(table, new LootContext(1, 0f)).Count);
            Assert.AreEqual(0, Roller(1).Roll(null, new LootContext(1, 0f)).Count);
        }

        #endregion

        #region Guaranteed And Nested

        [Test]
        public void GuaranteedEntries_AlwaysDrop()
        {
            LootTable table = world.NewTable(1, 1, 1000f, new LootEntry(world.Ore, 1f));
            table.guaranteed.Add(new LootEntry(world.Sword, 0f));
            table.guaranteed.Add(new LootEntry(world.Potion, 0f, 2, 2));
            LootRoller roller = Roller(4);

            for (int i = 0; i < 100; i++)
            {
                Dictionary<ItemDefinition, int> totals = Tally(roller.Roll(table, new LootContext(1, 0f)));
                Assert.AreEqual(1, totals[world.Sword]);
                Assert.AreEqual(2, totals[world.Potion]);
            }
        }

        [Test]
        public void NestedTables_AreResolvedToItems()
        {
            LootTable gear = world.NewTable(1, 1, 0f, new LootEntry(world.Sword, 1f), new LootEntry(world.Shield, 1f));
            LootTable materials = world.NewTable(1, 1, 0f, new LootEntry(world.Ore, 1f, 2, 5));
            LootTable chest = world.NewTable(0, 0, 0f);
            chest.guaranteed.Add(new LootEntry(gear, 0f, 2, 2));
            chest.guaranteed.Add(new LootEntry(materials, 0f));
            LootRoller roller = Roller(6);

            for (int i = 0; i < 100; i++)
            {
                List<ItemInstance> drops = roller.Roll(chest, new LootContext(1, 0f));
                Dictionary<ItemDefinition, int> totals = Tally(drops);
                totals.TryGetValue(world.Sword, out int swords);
                totals.TryGetValue(world.Shield, out int shields);
                Assert.AreEqual(2, swords + shields);
                Assert.GreaterOrEqual(totals[world.Ore], 2);
                Assert.LessOrEqual(totals[world.Ore], 5);
            }
        }

        [Test]
        public void SelfReferencingTable_StopsAtTheDepthLimit()
        {
            LootTable loop = world.NewTable(0, 0, 0f);
            loop.guaranteed.Add(new LootEntry(world.Ring, 0f));
            loop.guaranteed.Add(new LootEntry(loop, 0f));

            List<ItemInstance> drops = Roller(2).Roll(loop, new LootContext(1, 0f));

            Assert.AreEqual(LootRoller.MaxDepth + 1, drops.Count);
        }

        [Test]
        public void StackableQuantities_AreSplitIntoLegalStacks()
        {
            LootTable table = world.NewTable(0, 0, 0f);
            table.guaranteed.Add(new LootEntry(world.Potion, 0f, 12, 12));

            List<ItemInstance> drops = Roller(3).Roll(table, new LootContext(1, 0f));

            Assert.AreEqual(3, drops.Count);
            Assert.AreEqual(5, drops[0].Count);
            Assert.AreEqual(5, drops[1].Count);
            Assert.AreEqual(2, drops[2].Count);
        }

        [Test]
        public void EquipmentQuantity_CreatesSeparatelyRolledItems()
        {
            LootTable table = world.NewTable(0, 0, 0f);
            table.guaranteed.Add(new LootEntry(world.Sword, 0f, 3, 3));

            List<ItemInstance> drops = Roller(3).Roll(table, new LootContext(12, 0f));

            Assert.AreEqual(3, drops.Count);
            Assert.AreNotEqual(drops[0].Guid, drops[1].Guid);
            Assert.AreEqual(12, drops[0].ItemLevel);
        }

        #endregion

        #region Magic Find

        [Test]
        public void MagicFind_ShiftsRarityTowardHigherTiers()
        {
            LootTable table = world.NewTable(1, 1, 0f, new LootEntry(world.Sword, 1f));
            float plain = UpgradedShare(table, 0f, 31);
            float boosted = UpgradedShare(table, 2f, 31);

            Assert.AreEqual(0.30f, plain, 0.03f);
            Assert.AreEqual(100f / 170f, boosted, 0.03f);
            Assert.Greater(boosted, plain + 0.2f);
        }

        [Test]
        public void RarityChances_SumToOneAndFollowTheFormula()
        {
            float total = 0f;

            for (int i = 0; i < world.Database.Rarities.Count; i++)
            {
                total += RarityRoller.GetChance(world.Database.Rarities, world.Database.Rarities[i], 1.5f);
            }

            Assert.AreEqual(1f, total, 0.0001f);
            Assert.AreEqual(5f / 100f, RarityRoller.GetChance(world.Database.Rarities, world.Rare, 0f), 0.0001f);
            Assert.AreEqual(25f / 170f, RarityRoller.GetChance(world.Database.Rarities, world.Rare, 2f), 0.0001f);
        }

        private float UpgradedShare(LootTable table, float magicFind, int seed)
        {
            LootRoller roller = Roller(seed);
            List<ItemInstance> drops = new List<ItemInstance>();
            const int rolls = 6000;

            for (int i = 0; i < rolls; i++)
            {
                roller.Roll(table, new LootContext(5, magicFind), drops);
            }

            int upgraded = 0;

            for (int i = 0; i < drops.Count; i++)
            {
                if (drops[i].Rarity.Tier > 0)
                {
                    upgraded++;
                }
            }

            return upgraded / (float)drops.Count;
        }

        #endregion

        #region Expected Values And Gold

        [Test]
        public void ExpectedQuantities_MatchASimulation()
        {
            LootTable materials = world.NewTable(1, 3, 10f, new LootEntry(world.Ore, 60f, 1, 3), new LootEntry(world.Ingot, 30f));
            LootTable chest = world.NewTable(2, 2, 0f, new LootEntry(materials, 3f), new LootEntry(world.Ring, 1f));
            chest.guaranteed.Add(new LootEntry(world.Potion, 0f, 1, 2));
            Dictionary<ItemDefinition, float> expected = LootMath.ExpectedQuantities(chest);
            LootRoller roller = Roller(77);
            List<ItemInstance> drops = new List<ItemInstance>();
            const int rolls = 20000;

            for (int i = 0; i < rolls; i++)
            {
                roller.Roll(chest, new LootContext(1, 0f), drops);
            }

            Dictionary<ItemDefinition, int> totals = Tally(drops);
            Assert.AreEqual(1.5f, expected[world.Potion], 0.0001f);
            Assert.AreEqual(0.5f, expected[world.Ring], 0.0001f);
            Assert.AreEqual(3.6f, expected[world.Ore], 0.0001f);
            Assert.AreEqual(0.9f, expected[world.Ingot], 0.0001f);

            foreach (KeyValuePair<ItemDefinition, float> pair in expected)
            {
                Assert.AreEqual(pair.Value, totals[pair.Key] / (float)rolls, pair.Value * 0.05f, pair.Key.DisplayName);
            }
        }

        [Test]
        public void Gold_StaysInsideTheTableRange()
        {
            LootTable table = world.NewTable(0, 0, 0f);
            table.minGold = 5;
            table.maxGold = 9;
            LootRoller roller = Roller(19);

            for (int i = 0; i < 200; i++)
            {
                int gold = roller.RollGold(table);
                Assert.GreaterOrEqual(gold, 5);
                Assert.LessOrEqual(gold, 9);
            }

            Assert.AreEqual(0, roller.RollGold(null));
        }

        #endregion
    }
}
