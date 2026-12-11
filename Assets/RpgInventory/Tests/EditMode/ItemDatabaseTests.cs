using System.Collections.Generic;
using NUnit.Framework;

namespace RpgInventory.Tests
{
    public sealed class ItemDatabaseTests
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

        #region Tests

        [Test]
        public void Lookups_FindContentById()
        {
            Assert.AreSame(world.Sword, world.Database.GetItem("sword"));
            Assert.AreSame(world.Rare, world.Database.GetRarity("rare"));
            Assert.AreSame(world.Sharp, world.Database.GetAffix("sharp"));
            Assert.IsNull(world.Database.GetItem("missing"));
            Assert.IsNull(world.Database.GetItem(null));
            Assert.AreSame(world.Common, world.Database.DefaultRarity);
        }

        [Test]
        public void Validate_CleanDatabase_HasNoIssues()
        {
            Assert.AreEqual(0, ItemDatabaseValidator.Validate(world.Database, 10, 6).Count);
        }

        [Test]
        public void Validate_FlagsDuplicateIds()
        {
            world.NewItem("sword", "Copycat", ItemCategory.Weapon, 1, 3, 1, EquipSlotType.MainHand, false, 5);

            List<string> issues = ItemDatabaseValidator.Validate(world.Database, 10, 6);

            Assert.AreEqual(1, issues.Count);
            StringAssert.Contains("more than one item", issues[0]);
        }

        [Test]
        public void Validate_FlagsItemsThatCannotFitTheBag()
        {
            world.NewItem("pike", "Pike", ItemCategory.Weapon, 1, 7, 1, EquipSlotType.MainHand, true, 5);
            world.NewItem("banner", "Banner", ItemCategory.Material, 5, 5, 1, EquipSlotType.None, false, 5);

            List<string> issues = ItemDatabaseValidator.Validate(world.Database, 6, 4);

            Assert.AreEqual(2, issues.Count);
            StringAssert.Contains("cannot fit", issues[0]);
            StringAssert.Contains("cannot fit", issues[1]);
            Assert.AreEqual(1, ItemDatabaseValidator.Validate(world.Database, 7, 4).Count);
        }

        [Test]
        public void Validate_FlagsBrokenDefinitions()
        {
            world.NewItem(string.Empty, "Nameless", ItemCategory.Material, 1, 1, 1, EquipSlotType.None, false, 5);
            world.NewItem("stacked_helm", "Stacked Helm", ItemCategory.Helmet, 2, 2, 5, EquipSlotType.Head, false, 5);
            world.NewItem("big_shield", "Big Shield", ItemCategory.Shield, 2, 2, 1, EquipSlotType.OffHand, true, 5);
            world.NewItem("water", "Water", ItemCategory.Consumable, 1, 1, 5, EquipSlotType.None, false, 5);

            Assert.AreEqual(4, ItemDatabaseValidator.Validate(world.Database, 10, 6).Count);
        }

        #endregion
    }
}
