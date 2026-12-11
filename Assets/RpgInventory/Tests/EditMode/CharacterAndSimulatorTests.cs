using System.Collections.Generic;
using NUnit.Framework;

namespace RpgInventory.Tests
{
    public sealed class CharacterAndSimulatorTests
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

        #endregion

        #region Character Sheet

        [Test]
        public void CharacterSheet_AddsEquipmentOnTopOfBaseStats()
        {
            Equipment equipment = new Equipment();
            CharacterSheet sheet = new CharacterSheet(new[] { new StatValue(world.Damage, 5f), new StatValue(world.Health, 100f) }, equipment);
            int changes = 0;
            sheet.Changed += () => changes++;

            Assert.AreEqual(5f, sheet.Get(world.Damage));
            equipment.Equip(world.Item(world.Sword, world.Magic), EquipSlot.MainHand, null);

            Assert.AreEqual(20f, sheet.Get(world.Damage));
            Assert.AreEqual(100f, sheet.Get(world.Health));
            Assert.AreEqual(0f, sheet.Get(world.Armor));
            Assert.AreEqual(5f, sheet.GetBase(world.Damage));
            Assert.AreEqual(1, changes);

            equipment.Unequip(EquipSlot.MainHand);
            Assert.AreEqual(5f, sheet.Get(world.Damage));
            Assert.AreEqual(2, changes);
        }

        #endregion

        #region Simulator

        [Test]
        public void Simulator_IsDeterministicForASeed()
        {
            LootTable table = world.NewTable(1, 3, 5f, new LootEntry(world.Sword, 3f), new LootEntry(world.Ore, 6f, 1, 4));
            LootSimulationResult first = LootSimulator.Run(table, world.Database, 500, new LootContext(5, 0.5f), 123);
            LootSimulationResult second = LootSimulator.Run(table, world.Database, 500, new LootContext(5, 0.5f), 123);

            Assert.AreEqual(first.EquipmentDrops, second.EquipmentDrops);
            Assert.AreEqual(first.ItemQuantities[world.Ore], second.ItemQuantities[world.Ore]);
            Assert.AreEqual(first.RarityShare(world.Magic), second.RarityShare(world.Magic));
        }

        [Test]
        public void Simulator_TracksQuantitiesRaritiesAndGold()
        {
            LootTable table = world.NewTable(1, 1, 0f, new LootEntry(world.Sword, 1f), new LootEntry(world.Ore, 1f, 2, 2));
            table.minGold = 10;
            table.maxGold = 10;
            LootSimulationResult result = LootSimulator.Run(table, world.Database, 4000, new LootContext(5, 0f), 9);
            Dictionary<ItemDefinition, float> expected = LootMath.ExpectedQuantities(table);
            float shares = 0f;

            for (int i = 0; i < world.Database.Rarities.Count; i++)
            {
                shares += result.RarityShare(world.Database.Rarities[i]);
            }

            Assert.AreEqual(40000, result.TotalGold);
            Assert.AreEqual(result.ItemQuantities[world.Sword], result.EquipmentDrops);
            Assert.AreEqual(expected[world.Sword], result.AveragePerRoll(world.Sword), 0.03f);
            Assert.AreEqual(expected[world.Ore], result.AveragePerRoll(world.Ore), 0.06f);
            Assert.AreEqual(1f, shares, 0.0001f);
            Assert.AreEqual(0.7f, result.RarityShare(world.Common), 0.04f);
            Assert.AreEqual(0f, result.AveragePerRoll(world.Ring));
        }

        #endregion
    }
}
