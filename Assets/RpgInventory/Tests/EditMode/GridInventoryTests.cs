using NUnit.Framework;

namespace RpgInventory.Tests
{
    public sealed class GridInventoryTests
    {
        #region Fixture

        private TestWorld world;
        private GridInventory grid;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            grid = new GridInventory(4, 4);
        }

        [TearDown]
        public void TearDown()
        {
            world.Dispose();
        }

        #endregion

        #region Placement

        [Test]
        public void Place_InsideBounds_OccupiesEveryCoveredCell()
        {
            ItemInstance sword = world.Item(world.Sword);

            Assert.IsTrue(grid.Place(sword, 1, 0, false));
            Assert.AreSame(sword, grid.GetAt(1, 0));
            Assert.AreSame(sword, grid.GetAt(1, 2));
            Assert.IsNull(grid.GetAt(1, 3));
            Assert.IsNull(grid.GetAt(0, 0));
            Assert.AreEqual(13, grid.FreeCells);
        }

        [Test]
        public void Place_OutOfBounds_Fails()
        {
            ItemInstance sword = world.Item(world.Sword);

            Assert.IsFalse(grid.Place(sword, 0, 2, false));
            Assert.IsFalse(grid.Place(sword, -1, 0, false));
            Assert.IsFalse(grid.Place(sword, 4, 0, false));
            Assert.AreEqual(0, grid.Items.Count);
        }

        [Test]
        public void Place_Overlapping_Fails()
        {
            grid.Place(world.Item(world.Shield), 0, 0, false);
            ItemInstance sword = world.Item(world.Sword);

            Assert.IsFalse(grid.CanPlace(sword, 1, 1, false));
            Assert.IsFalse(grid.Place(sword, 1, 1, false));
            Assert.IsTrue(grid.Place(sword, 2, 0, false));
        }

        [Test]
        public void Place_Rotated_SwapsFootprint()
        {
            ItemInstance sword = world.Item(world.Sword);

            Assert.IsTrue(grid.Place(sword, 0, 3, true));
            Assert.AreSame(sword, grid.GetAt(2, 3));
            Assert.IsNull(grid.GetAt(3, 3));
            Assert.IsTrue(grid.TryGetPlacement(sword, out GridPlacement placement));
            Assert.AreEqual(3, placement.Width);
            Assert.AreEqual(1, placement.Height);
        }

        [Test]
        public void Place_SameItemTwice_Fails()
        {
            ItemInstance ring = world.Item(world.Ring);
            grid.Place(ring, 0, 0, false);

            Assert.IsFalse(grid.Place(ring, 1, 1, false));
            Assert.AreEqual(1, grid.Items.Count);
        }

        [Test]
        public void Remove_FreesCells()
        {
            ItemInstance shield = world.Item(world.Shield);
            grid.Place(shield, 1, 1, false);

            Assert.IsTrue(grid.Remove(shield));
            Assert.IsFalse(grid.Contains(shield));
            Assert.AreEqual(16, grid.FreeCells);
            Assert.IsFalse(grid.Remove(shield));
        }

        #endregion

        #region Moving

        [Test]
        public void Move_ToFreeCells_UpdatesPlacement()
        {
            ItemInstance shield = world.Item(world.Shield);
            grid.Place(shield, 0, 0, false);

            Assert.IsTrue(grid.Move(shield, 2, 2, false));
            Assert.IsNull(grid.GetAt(0, 0));
            Assert.AreSame(shield, grid.GetAt(3, 3));
        }

        [Test]
        public void Move_OverItsOwnCells_Succeeds()
        {
            ItemInstance sword = world.Item(world.Sword);
            grid.Place(sword, 0, 0, false);

            Assert.IsTrue(grid.Move(sword, 0, 1, false));
            Assert.IsNull(grid.GetAt(0, 0));
            Assert.AreSame(sword, grid.GetAt(0, 3));
        }

        [Test]
        public void Move_Blocked_KeepsOriginalPlacement()
        {
            ItemInstance shield = world.Item(world.Shield);
            ItemInstance helm = world.Item(world.Helm);
            grid.Place(shield, 0, 0, false);
            grid.Place(helm, 2, 0, false);

            Assert.IsFalse(grid.Move(shield, 1, 0, false));
            Assert.AreSame(shield, grid.GetAt(0, 0));
            Assert.AreSame(helm, grid.GetAt(2, 0));
        }

        [Test]
        public void Move_RotatingInPlace_ChangesFootprint()
        {
            ItemInstance sword = world.Item(world.Sword);
            grid.Place(sword, 0, 0, false);

            Assert.IsTrue(grid.Move(sword, 0, 0, true));
            Assert.AreSame(sword, grid.GetAt(2, 0));
            Assert.IsNull(grid.GetAt(0, 2));
        }

        [Test]
        public void Move_RotatingIntoBlocker_Fails()
        {
            ItemInstance sword = world.Item(world.Sword);
            grid.Place(sword, 0, 0, false);
            grid.Place(world.Item(world.Ring), 2, 0, false);

            Assert.IsFalse(grid.Move(sword, 0, 0, true));
            Assert.AreSame(sword, grid.GetAt(0, 2));
        }

        #endregion

        #region Auto Placement

        [Test]
        public void TryAdd_UsesFirstFreeSpaceScanningRows()
        {
            ItemInstance shield = world.Item(world.Shield);
            ItemInstance ring = world.Item(world.Ring);
            grid.TryAdd(shield);
            grid.TryAdd(ring);

            grid.TryGetPlacement(shield, out GridPlacement shieldPlacement);
            grid.TryGetPlacement(ring, out GridPlacement ringPlacement);
            Assert.AreEqual(0, shieldPlacement.X);
            Assert.AreEqual(0, shieldPlacement.Y);
            Assert.AreEqual(2, ringPlacement.X);
            Assert.AreEqual(0, ringPlacement.Y);
        }

        [Test]
        public void TryAdd_RotatesWhenOnlyTheRotatedFootprintFits()
        {
            GridInventory wide = new GridInventory(4, 1);
            ItemInstance sword = world.Item(world.Sword);

            Assert.IsTrue(wide.TryAdd(sword));
            Assert.IsTrue(wide.TryGetPlacement(sword, out GridPlacement placement));
            Assert.IsTrue(placement.Rotated);
        }

        [Test]
        public void TryAdd_WhenFull_FailsAndLeavesGridUntouched()
        {
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(grid.TryAdd(world.Item(world.Shield)));
            }

            ItemInstance ring = world.Item(world.Ring);
            Assert.AreEqual(0, grid.FreeCells);
            Assert.IsFalse(grid.CanAdd(ring));
            Assert.IsFalse(grid.TryAdd(ring));
            Assert.AreEqual(4, grid.Items.Count);
        }

        [Test]
        public void TryAdd_NoRoomForLargeItem_FailsEvenWithFreeCells()
        {
            grid.Place(world.Item(world.Ring), 1, 1, false);
            grid.Place(world.Item(world.Ring), 2, 2, false);
            grid.Place(world.Item(world.Ring), 1, 3, false);
            grid.Place(world.Item(world.Ring), 3, 0, false);

            Assert.IsFalse(grid.TryAdd(world.Item(world.Greataxe)));
            Assert.AreEqual(12, grid.FreeCells);
        }

        #endregion

        #region Stacking

        [Test]
        public void TryAdd_MergesIntoExistingStack()
        {
            ItemInstance first = world.Stack(world.Ore, 5);
            ItemInstance second = world.Stack(world.Ore, 7);
            grid.TryAdd(first);

            Assert.IsTrue(grid.TryAdd(second));
            Assert.AreEqual(12, first.Count);
            Assert.AreEqual(0, second.Count);
            Assert.AreEqual(1, grid.Items.Count);
        }

        [Test]
        public void TryAdd_OverflowingStack_SpillsIntoANewCell()
        {
            ItemInstance first = world.Stack(world.Ore, 15);
            ItemInstance second = world.Stack(world.Ore, 10);
            grid.TryAdd(first);

            Assert.IsTrue(grid.TryAdd(second));
            Assert.AreEqual(20, first.Count);
            Assert.AreEqual(5, second.Count);
            Assert.AreEqual(2, grid.Items.Count);
            Assert.AreEqual(25, grid.CountOf(world.Ore));
        }

        [Test]
        public void CanAdd_FullGridWithStackRoom_IsTrue()
        {
            GridInventory tiny = new GridInventory(1, 1);
            tiny.TryAdd(world.Stack(world.Ore, 10));

            Assert.IsTrue(tiny.CanAdd(world.Stack(world.Ore, 10)));
            Assert.IsFalse(tiny.CanAdd(world.Stack(world.Ore, 11)));
            Assert.IsFalse(tiny.CanAdd(world.Stack(world.Ingot, 1)));
        }

        [Test]
        public void Merge_PartiallyFillsTarget()
        {
            ItemInstance target = world.Stack(world.Potion, 4);
            ItemInstance source = world.Stack(world.Potion, 3);
            grid.Place(target, 0, 0, false);
            grid.Place(source, 1, 0, false);

            Assert.AreEqual(1, grid.Merge(target, source));
            Assert.AreEqual(5, target.Count);
            Assert.AreEqual(2, source.Count);
            Assert.IsTrue(grid.Contains(source));
        }

        [Test]
        public void Merge_EmptiedSource_IsRemoved()
        {
            ItemInstance target = world.Stack(world.Potion, 2);
            ItemInstance source = world.Stack(world.Potion, 3);
            grid.Place(target, 0, 0, false);
            grid.Place(source, 1, 0, false);

            Assert.AreEqual(3, grid.Merge(target, source));
            Assert.IsFalse(grid.Contains(source));
            Assert.IsNull(grid.GetAt(1, 0));
        }

        [Test]
        public void Merge_DifferentItems_DoesNothing()
        {
            ItemInstance ore = world.Stack(world.Ore, 2);
            ItemInstance ingot = world.Stack(world.Ingot, 2);
            grid.Place(ore, 0, 0, false);
            grid.Place(ingot, 1, 0, false);

            Assert.AreEqual(0, grid.Merge(ore, ingot));
            Assert.AreEqual(2, ore.Count);
            Assert.AreEqual(2, ingot.Count);
        }

        [Test]
        public void Split_CreatesSecondStackInFreeSpace()
        {
            ItemInstance stack = world.Stack(world.Ore, 9);
            grid.Place(stack, 0, 0, false);

            ItemInstance part = grid.Split(stack, 4);

            Assert.IsNotNull(part);
            Assert.AreEqual(5, stack.Count);
            Assert.AreEqual(4, part.Count);
            Assert.IsTrue(grid.Contains(part));
            Assert.AreNotEqual(stack.Guid, part.Guid);
        }

        [Test]
        public void Split_WithoutFreeSpace_RestoresTheCount()
        {
            GridInventory tiny = new GridInventory(1, 1);
            ItemInstance stack = world.Stack(world.Ore, 9);
            tiny.Place(stack, 0, 0, false);

            Assert.IsNull(tiny.Split(stack, 4));
            Assert.AreEqual(9, stack.Count);
            Assert.AreEqual(1, tiny.Items.Count);
        }

        [Test]
        public void Split_InvalidAmounts_ReturnNull()
        {
            ItemInstance stack = world.Stack(world.Ore, 3);
            grid.Place(stack, 0, 0, false);

            Assert.IsNull(grid.Split(stack, 0));
            Assert.IsNull(grid.Split(stack, 3));
            Assert.IsNull(grid.Split(stack, 8));
            Assert.AreEqual(3, stack.Count);
        }

        [Test]
        public void Take_RemovesUnitsFromOneStack()
        {
            ItemInstance first = world.Stack(world.Potion, 3);
            ItemInstance second = world.Stack(world.Potion, 2);
            grid.Place(first, 0, 0, false);
            grid.Place(second, 1, 0, false);

            Assert.IsTrue(grid.Take(second, 1));
            Assert.AreEqual(1, second.Count);
            Assert.AreEqual(3, first.Count);
            Assert.IsFalse(grid.Take(second, 2));
            Assert.IsTrue(grid.Take(second, 1));
            Assert.IsFalse(grid.Contains(second));
            Assert.IsFalse(grid.Take(second, 1));
        }

        [Test]
        public void Consume_TakesFromSeveralStacks()
        {
            ItemInstance first = world.Stack(world.Ore, 20);
            ItemInstance second = world.Stack(world.Ore, 6);
            grid.Place(first, 0, 0, false);
            grid.Place(second, 1, 0, false);

            Assert.IsTrue(grid.Consume(world.Ore, 10));
            Assert.AreEqual(16, grid.CountOf(world.Ore));
            Assert.IsFalse(grid.Contains(second));
            Assert.IsFalse(grid.Consume(world.Ore, 17));
            Assert.AreEqual(16, grid.CountOf(world.Ore));
        }

        #endregion

        #region Events And Sorting

        [Test]
        public void Changed_FiresOncePerCommand()
        {
            int changes = 0;
            grid.Changed += () => changes++;
            ItemInstance stack = world.Stack(world.Ore, 15);

            grid.TryAdd(stack);
            Assert.AreEqual(1, changes);

            grid.TryAdd(world.Stack(world.Ore, 10));
            Assert.AreEqual(2, changes);

            grid.Move(stack, 3, 3, false);
            Assert.AreEqual(3, changes);

            grid.Place(world.Item(world.Greataxe), 3, 3, false);
            Assert.AreEqual(3, changes);
        }

        [Test]
        public void Sort_PacksLargeItemsFirstAndKeepsEverything()
        {
            ItemInstance ring = world.Item(world.Ring);
            ItemInstance shield = world.Item(world.Shield);
            ItemInstance sword = world.Item(world.Sword);
            grid.Place(ring, 3, 3, false);
            grid.Place(shield, 2, 0, false);
            grid.Place(sword, 0, 1, false);

            grid.Sort();

            Assert.AreEqual(3, grid.Items.Count);
            Assert.AreSame(shield, grid.GetAt(0, 0));
            Assert.AreSame(sword, grid.GetAt(2, 0));
            Assert.AreSame(ring, grid.GetAt(3, 0));
        }

        [Test]
        public void Restore_BringsBackPlacementsAndCounts()
        {
            ItemInstance stack = world.Stack(world.Ore, 12);
            ItemInstance sword = world.Item(world.Sword);
            grid.Place(stack, 0, 0, false);
            grid.Place(sword, 3, 0, false);
            GridSnapshot snapshot = grid.Capture();

            grid.Consume(world.Ore, 12);
            grid.Move(sword, 0, 3, true);
            grid.Restore(snapshot);

            Assert.AreEqual(12, stack.Count);
            Assert.AreSame(stack, grid.GetAt(0, 0));
            Assert.AreSame(sword, grid.GetAt(3, 2));
        }

        #endregion
    }
}
