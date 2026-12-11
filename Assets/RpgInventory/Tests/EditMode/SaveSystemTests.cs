using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace RpgInventory.Tests
{
    public sealed class SaveSystemTests
    {
        #region Fixture

        private TestWorld world;
        private InventoryProfile profile;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            profile = new InventoryProfile(6, 4, 6, 6, 250);
        }

        [TearDown]
        public void TearDown()
        {
            world.Dispose();
        }

        private InventoryProfile Reload(string json, out LoadReport report)
        {
            InventoryProfile loaded = new InventoryProfile(6, 4, 6, 6);
            report = SaveSystem.FromJson(json, world.Database, loaded);
            return loaded;
        }

        #endregion

        #region Round Trip

        [Test]
        public void RoundTrip_RestoresEveryContainer()
        {
            ItemGenerator generator = world.Generator(99);
            ItemInstance sword = generator.Create(world.Sword, 12, 0f, world.Rare);
            ItemInstance helm = generator.Create(world.Helm, 5, 0f, world.Magic);
            ItemInstance ring = generator.Create(world.Ring, 5, 0f, world.Magic);
            ItemInstance bagSword = generator.Create(world.Sword, 3, 0f, world.Magic);
            ItemInstance ore = world.Stack(world.Ore, 17);
            ItemInstance planks = world.Stack(world.Plank, 4);
            List<ItemInstance> displaced = new List<ItemInstance>();
            profile.Equipment.Equip(sword, EquipSlot.MainHand, displaced);
            profile.Equipment.Equip(helm, EquipSlot.Head, displaced);
            profile.Equipment.Equip(ring, EquipSlot.RingRight, displaced);
            profile.Bag.Place(bagSword, 1, 3, true);
            profile.Bag.Place(ore, 5, 0, false);
            profile.Stash.Place(planks, 2, 2, true);

            string json = SaveSystem.ToJson(profile);
            InventoryProfile loaded = Reload(json, out LoadReport report);

            Assert.IsTrue(report.Success);
            Assert.AreEqual(SaveSystem.CurrentVersion, report.SourceVersion);
            Assert.AreEqual(6, report.Restored);
            Assert.AreEqual(0, report.Relocated);
            Assert.AreEqual(0, report.Dropped);
            Assert.AreEqual(250, loaded.Wallet.Gold);

            ItemInstance loadedSword = loaded.Equipment.Get(EquipSlot.MainHand);
            Assert.AreEqual(sword.Guid, loadedSword.Guid);
            Assert.AreEqual(sword.DisplayName, loadedSword.DisplayName);
            Assert.AreSame(world.Rare, loadedSword.Rarity);
            Assert.AreEqual(12, loadedSword.ItemLevel);
            Assert.AreEqual(sword.Affixes.Count, loadedSword.Affixes.Count);

            for (int i = 0; i < sword.Affixes.Count; i++)
            {
                Assert.AreSame(sword.Affixes[i].Definition, loadedSword.Affixes[i].Definition);
                Assert.AreEqual(sword.Affixes[i].Value, loadedSword.Affixes[i].Value);
            }

            Assert.AreEqual(profile.Equipment.GetStat(world.Damage), loaded.Equipment.GetStat(world.Damage));
            Assert.AreEqual(helm.Guid, loaded.Equipment.Get(EquipSlot.Head).Guid);
            Assert.AreEqual(ring.Guid, loaded.Equipment.Get(EquipSlot.RingRight).Guid);
            Assert.IsNull(loaded.Equipment.Get(EquipSlot.RingLeft));

            ItemInstance loadedBagSword = loaded.Bag.GetAt(3, 3);
            Assert.AreEqual(bagSword.Guid, loadedBagSword.Guid);
            Assert.IsTrue(loaded.Bag.TryGetPlacement(loadedBagSword, out GridPlacement placement));
            Assert.IsTrue(placement.Rotated);
            Assert.AreEqual(1, placement.X);
            Assert.AreEqual(17, loaded.Bag.GetAt(5, 0).Count);
            Assert.AreEqual(4, loaded.Stash.GetAt(3, 2).Count);
            Assert.AreEqual(1, loaded.Stash.Items.Count);
        }

        [Test]
        public void RoundTrip_SecondSaveMatchesTheFirst()
        {
            ItemGenerator generator = world.Generator(5);

            for (int i = 0; i < 4; i++)
            {
                profile.Bag.TryAdd(generator.Create(world.Sword, 8, 1f));
            }

            profile.Stash.TryAdd(world.Stack(world.Potion, 3));
            string first = SaveSystem.ToJson(profile);
            InventoryProfile loaded = Reload(first, out _);

            Assert.AreEqual(first, SaveSystem.ToJson(loaded));
        }

        [Test]
        public void Load_ReplacesExistingContents()
        {
            profile.Bag.TryAdd(world.Stack(world.Ore, 3));
            string json = SaveSystem.ToJson(profile);
            InventoryProfile target = new InventoryProfile(6, 4, 6, 6, 999);
            target.Bag.TryAdd(world.Item(world.Greataxe));
            target.Equipment.Equip(world.Item(world.Helm), EquipSlot.Head, null);

            SaveSystem.FromJson(json, world.Database, target);

            Assert.AreEqual(250, target.Wallet.Gold);
            Assert.AreEqual(1, target.Bag.Items.Count);
            Assert.AreEqual(3, target.Bag.CountOf(world.Ore));
            Assert.IsNull(target.Equipment.Get(EquipSlot.Head));
        }

        #endregion

        #region Migration And Failure

        [Test]
        public void VersionOneSave_IsMigrated()
        {
            const string legacy = "{\"version\":1,\"gold\":75,\"items\":[{\"id\":\"ore\",\"count\":9,\"x\":2,\"y\":1},{\"id\":\"sword\",\"count\":1,\"x\":0,\"y\":0}],\"equipped\":[\"helm\",\"greataxe\"]}";

            InventoryProfile loaded = Reload(legacy, out LoadReport report);

            Assert.IsTrue(report.Success);
            Assert.AreEqual(1, report.SourceVersion);
            Assert.AreEqual(4, report.Restored);
            Assert.AreEqual(75, loaded.Wallet.Gold);
            Assert.AreEqual(9, loaded.Bag.GetAt(2, 1).Count);
            Assert.AreSame(world.Sword, loaded.Bag.GetAt(0, 2).Definition);
            Assert.AreSame(world.Common, loaded.Bag.GetAt(0, 0).Rarity);
            Assert.AreSame(world.Helm, loaded.Equipment.Get(EquipSlot.Head).Definition);
            Assert.AreSame(world.Greataxe, loaded.Equipment.Get(EquipSlot.MainHand).Definition);
            Assert.AreEqual(SaveSystem.CurrentVersion, SaveSystem.Capture(loaded).version);
        }

        [Test]
        public void UnknownVersion_FailsAndKeepsTheProfile()
        {
            profile.Bag.TryAdd(world.Stack(world.Ore, 3));

            LoadReport report = SaveSystem.FromJson("{\"version\":99,\"gold\":1}", world.Database, profile);

            Assert.IsFalse(report.Success);
            Assert.AreEqual(99, report.SourceVersion);
            Assert.AreEqual(250, profile.Wallet.Gold);
            Assert.AreEqual(3, profile.Bag.CountOf(world.Ore));
        }

        [Test]
        public void CorruptJson_Fails()
        {
            Assert.IsFalse(SaveSystem.FromJson("{ not json", world.Database, profile).Success);
            Assert.IsFalse(SaveSystem.FromJson(string.Empty, world.Database, profile).Success);
            Assert.IsFalse(SaveSystem.FromJson(null, world.Database, profile).Success);
            Assert.AreEqual(250, profile.Wallet.Gold);
        }

        [Test]
        public void UnknownItems_AreDroppedAndCounted()
        {
            ItemDefinition removed = world.NewItem("removed", "Removed", ItemCategory.Material, 1, 1, 5, EquipSlotType.None, false, 1);
            profile.Bag.TryAdd(world.Stack(removed, 2));
            profile.Bag.TryAdd(world.Stack(world.Ore, 2));
            string json = SaveSystem.ToJson(profile);
            world.Database.items.Remove(removed);
            world.Database.Invalidate();

            InventoryProfile loaded = Reload(json, out LoadReport report);

            Assert.IsTrue(report.Success);
            Assert.AreEqual(1, report.Restored);
            Assert.AreEqual(1, report.Dropped);
            Assert.AreEqual(1, loaded.Bag.Items.Count);
        }

        [Test]
        public void OverlappingSavedItems_AreRelocated()
        {
            const string json = "{\"version\":1,\"gold\":0,\"items\":[{\"id\":\"sword\",\"count\":1,\"x\":0,\"y\":0},{\"id\":\"helm\",\"count\":1,\"x\":0,\"y\":0}],\"equipped\":[]}";

            InventoryProfile loaded = Reload(json, out LoadReport report);

            Assert.AreEqual(1, report.Restored);
            Assert.AreEqual(1, report.Relocated);
            Assert.AreEqual(2, loaded.Bag.Items.Count);
        }

        [Test]
        public void SavedStacks_AreClampedToTheCurrentMaxStack()
        {
            const string json = "{\"version\":1,\"gold\":0,\"items\":[{\"id\":\"potion\",\"count\":50,\"x\":0,\"y\":0}],\"equipped\":[]}";

            InventoryProfile loaded = Reload(json, out _);

            Assert.AreEqual(5, loaded.Bag.CountOf(world.Potion));
        }

        #endregion

        #region Files

        [Test]
        public void WriteAndReadFile_RoundTrip()
        {
            string path = Path.Combine(Application.temporaryCachePath, "rpg-inventory-tests", System.Guid.NewGuid().ToString("N") + ".json");
            profile.Bag.TryAdd(world.Stack(world.Ore, 3));
            string json = SaveSystem.ToJson(profile);

            try
            {
                Assert.IsFalse(SaveSystem.TryReadFile(path, out _));
                SaveSystem.WriteFile(path, json);
                Assert.IsTrue(SaveSystem.TryReadFile(path, out string loaded));
                Assert.AreEqual(json, loaded);
            }
            finally
            {
                string directory = Path.GetDirectoryName(path);

                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        #endregion
    }
}
