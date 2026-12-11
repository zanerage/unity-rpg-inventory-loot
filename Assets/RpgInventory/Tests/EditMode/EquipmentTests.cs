using System.Collections.Generic;
using NUnit.Framework;

namespace RpgInventory.Tests
{
    public sealed class EquipmentTests
    {
        #region Fixture

        private TestWorld world;
        private Equipment equipment;
        private GridInventory bag;
        private List<ItemInstance> displaced;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            equipment = new Equipment();
            bag = new GridInventory(4, 4);
            displaced = new List<ItemInstance>();
        }

        [TearDown]
        public void TearDown()
        {
            world.Dispose();
        }

        #endregion

        #region Slot Rules

        [Test]
        public void Equip_MatchingSlot_Succeeds()
        {
            ItemInstance sword = world.Item(world.Sword);

            Assert.IsTrue(equipment.Equip(sword, EquipSlot.MainHand, displaced));
            Assert.AreSame(sword, equipment.Get(EquipSlot.MainHand));
            Assert.AreEqual(0, displaced.Count);
        }

        [Test]
        public void Equip_WrongSlot_Fails()
        {
            Assert.IsFalse(equipment.Equip(world.Item(world.Sword), EquipSlot.Head, displaced));
            Assert.IsFalse(equipment.Equip(world.Item(world.Helm), EquipSlot.OffHand, displaced));
            Assert.IsFalse(equipment.Equip(world.Stack(world.Ore, 1), EquipSlot.MainHand, displaced));
            Assert.IsNull(equipment.Get(EquipSlot.Head));
        }

        [Test]
        public void Equip_OccupiedSlot_ReturnsThePreviousItem()
        {
            ItemInstance first = world.Item(world.Sword);
            ItemInstance second = world.Item(world.Sword);
            equipment.Equip(first, EquipSlot.MainHand, displaced);

            Assert.IsTrue(equipment.Equip(second, EquipSlot.MainHand, displaced));
            Assert.AreEqual(1, displaced.Count);
            Assert.AreSame(first, displaced[0]);
        }

        [Test]
        public void TwoHandedWeapon_ClearsTheOffHand()
        {
            ItemInstance sword = world.Item(world.Sword);
            ItemInstance shield = world.Item(world.Shield);
            equipment.Equip(sword, EquipSlot.MainHand, displaced);
            equipment.Equip(shield, EquipSlot.OffHand, displaced);

            Assert.IsTrue(equipment.Equip(world.Item(world.Greataxe), EquipSlot.MainHand, displaced));
            Assert.AreEqual(2, displaced.Count);
            Assert.Contains(sword, displaced);
            Assert.Contains(shield, displaced);
            Assert.IsNull(equipment.Get(EquipSlot.OffHand));
            Assert.IsTrue(equipment.IsBlocked(EquipSlot.OffHand));
        }

        [Test]
        public void OffHandItem_RemovesATwoHandedWeapon()
        {
            ItemInstance axe = world.Item(world.Greataxe);
            equipment.Equip(axe, EquipSlot.MainHand, displaced);

            Assert.IsTrue(equipment.Equip(world.Item(world.Shield), EquipSlot.OffHand, displaced));
            Assert.AreEqual(1, displaced.Count);
            Assert.AreSame(axe, displaced[0]);
            Assert.IsNull(equipment.Get(EquipSlot.MainHand));
            Assert.IsFalse(equipment.IsBlocked(EquipSlot.OffHand));
        }

        [Test]
        public void Rings_FillTheEmptySlotFirst()
        {
            Assert.IsTrue(equipment.TryFindSlot(world.Ring, out EquipSlot first));
            equipment.Equip(world.Item(world.Ring), first, displaced);
            Assert.IsTrue(equipment.TryFindSlot(world.Ring, out EquipSlot second));
            equipment.Equip(world.Item(world.Ring), second, displaced);
            Assert.IsTrue(equipment.TryFindSlot(world.Ring, out EquipSlot third));

            Assert.AreEqual(EquipSlot.RingLeft, first);
            Assert.AreEqual(EquipSlot.RingRight, second);
            Assert.AreEqual(EquipSlot.RingLeft, third);
            Assert.IsFalse(equipment.TryFindSlot(world.Ore, out _));
        }

        #endregion

        #region Stats

        [Test]
        public void Stats_SumScaledBaseStatsAndAffixes()
        {
            ItemInstance sword = world.Item(world.Sword, world.Rare);
            sword.AddAffix(new RolledAffix(world.Sharp, 3f));
            sword.AddAffix(new RolledAffix(world.OfTheBear, 9f));
            ItemInstance shield = world.Item(world.Shield, world.Magic);
            shield.AddAffix(new RolledAffix(world.Sturdy, 2f));
            ItemInstance helm = world.Item(world.Helm);
            equipment.Equip(sword, EquipSlot.MainHand, displaced);
            equipment.Equip(shield, EquipSlot.OffHand, displaced);
            equipment.Equip(helm, EquipSlot.Head, displaced);

            Assert.AreEqual(23f, equipment.GetStat(world.Damage));
            Assert.AreEqual(18f, equipment.GetStat(world.Armor));
            Assert.AreEqual(9f, equipment.GetStat(world.Health));
        }

        [Test]
        public void Stats_DropWhenAnItemIsRemoved()
        {
            equipment.Equip(world.Item(world.Sword), EquipSlot.MainHand, displaced);
            int changes = 0;
            equipment.Changed += () => changes++;

            Assert.AreEqual(10f, equipment.GetStat(world.Damage));
            Assert.IsNotNull(equipment.Unequip(EquipSlot.MainHand));
            Assert.AreEqual(0f, equipment.GetStat(world.Damage));
            Assert.AreEqual(1, changes);
            Assert.IsNull(equipment.Unequip(EquipSlot.MainHand));
            Assert.AreEqual(1, changes);
        }

        #endregion

        #region Grid Integration

        [Test]
        public void EquipFromGrid_PutsThePreviousItemWhereTheNewOneWas()
        {
            ItemInstance worn = world.Item(world.Sword);
            ItemInstance fresh = world.Item(world.Sword, world.Rare);
            equipment.Equip(worn, EquipSlot.MainHand, displaced);
            bag.Place(fresh, 2, 1, false);

            Assert.IsTrue(EquipmentTransfer.EquipFromGrid(bag, equipment, fresh));
            Assert.AreSame(fresh, equipment.Get(EquipSlot.MainHand));
            Assert.IsFalse(bag.Contains(fresh));
            Assert.AreSame(worn, bag.GetAt(2, 1));
            Assert.AreSame(worn, bag.GetAt(2, 3));
        }

        [Test]
        public void EquipFromGrid_WithoutRoomForDisplacedItems_ChangesNothing()
        {
            GridInventory small = new GridInventory(2, 3);
            ItemInstance sword = world.Item(world.Sword);
            ItemInstance shield = world.Item(world.Shield);
            ItemInstance axe = world.Item(world.Greataxe);
            equipment.Equip(sword, EquipSlot.MainHand, displaced);
            equipment.Equip(shield, EquipSlot.OffHand, displaced);
            small.Place(axe, 0, 0, false);

            Assert.IsFalse(EquipmentTransfer.CanEquipFromGrid(small, equipment, axe, EquipSlot.MainHand));
            Assert.IsFalse(EquipmentTransfer.EquipFromGrid(small, equipment, axe, EquipSlot.MainHand));
            Assert.AreSame(axe, small.GetAt(1, 2));
            Assert.AreEqual(1, small.Items.Count);
            Assert.AreSame(sword, equipment.Get(EquipSlot.MainHand));
            Assert.AreSame(shield, equipment.Get(EquipSlot.OffHand));
        }

        [Test]
        public void EquipFromGrid_TwoHander_MovesBothHandsIntoTheBag()
        {
            ItemInstance sword = world.Item(world.Sword);
            ItemInstance shield = world.Item(world.Shield);
            ItemInstance axe = world.Item(world.Greataxe);
            equipment.Equip(sword, EquipSlot.MainHand, displaced);
            equipment.Equip(shield, EquipSlot.OffHand, displaced);
            bag.Place(axe, 0, 0, false);

            Assert.IsTrue(EquipmentTransfer.CanEquipFromGrid(bag, equipment, axe, EquipSlot.MainHand));
            Assert.IsTrue(EquipmentTransfer.EquipFromGrid(bag, equipment, axe, EquipSlot.MainHand));
            Assert.AreSame(axe, equipment.Get(EquipSlot.MainHand));
            Assert.IsNull(equipment.Get(EquipSlot.OffHand));
            Assert.IsTrue(bag.Contains(sword));
            Assert.IsTrue(bag.Contains(shield));
        }

        [Test]
        public void EquipFromGrid_RejectsItemsThatAreNotInTheGrid()
        {
            Assert.IsFalse(EquipmentTransfer.EquipFromGrid(bag, equipment, world.Item(world.Sword)));
            Assert.IsNull(equipment.Get(EquipSlot.MainHand));
        }

        [Test]
        public void UnequipToGrid_NeedsFreeSpace()
        {
            GridInventory small = new GridInventory(2, 2);
            ItemInstance helm = world.Item(world.Helm);
            equipment.Equip(helm, EquipSlot.Head, displaced);
            small.Place(world.Item(world.Ring), 0, 0, false);

            Assert.IsFalse(EquipmentTransfer.UnequipToGrid(equipment, EquipSlot.Head, small));
            Assert.AreSame(helm, equipment.Get(EquipSlot.Head));

            small.Clear();
            Assert.IsTrue(EquipmentTransfer.UnequipToGrid(equipment, EquipSlot.Head, small, 0, 0, false));
            Assert.IsNull(equipment.Get(EquipSlot.Head));
            Assert.AreSame(helm, small.GetAt(1, 1));
        }

        #endregion
    }
}
