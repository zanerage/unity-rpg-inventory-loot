using NUnit.Framework;

namespace RpgInventory.Tests
{
    public sealed class GridTransferTests
    {
        #region Fixture

        private TestWorld world;
        private GridInventory bag;
        private GridInventory stash;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            bag = new GridInventory(4, 4);
            stash = new GridInventory(4, 4);
        }

        [TearDown]
        public void TearDown()
        {
            world.Dispose();
        }

        #endregion

        #region Tests

        [Test]
        public void Move_AcrossGrids_TransfersOwnership()
        {
            ItemInstance sword = world.Item(world.Sword);
            bag.Place(sword, 0, 0, false);

            Assert.AreEqual(TransferResult.Moved, GridTransfer.Move(bag, stash, sword, 2, 1, false));
            Assert.IsFalse(bag.Contains(sword));
            Assert.AreSame(sword, stash.GetAt(2, 3));
        }

        [Test]
        public void Move_OntoMatchingStack_Merges()
        {
            ItemInstance source = world.Stack(world.Ore, 8);
            ItemInstance target = world.Stack(world.Ore, 15);
            bag.Place(source, 0, 0, false);
            stash.Place(target, 1, 1, false);

            Assert.AreEqual(TransferResult.Merged, GridTransfer.Move(bag, stash, source, 1, 1, false));
            Assert.AreEqual(20, target.Count);
            Assert.AreEqual(3, source.Count);
            Assert.IsTrue(bag.Contains(source));
        }

        [Test]
        public void Move_OntoSingleBlocker_SwapsWithinOneGrid()
        {
            ItemInstance shield = world.Item(world.Shield);
            ItemInstance helm = world.Item(world.Helm);
            bag.Place(shield, 0, 0, false);
            bag.Place(helm, 2, 2, false);

            Assert.AreEqual(TransferResult.Swapped, GridTransfer.Move(bag, bag, shield, 2, 2, false));
            Assert.AreSame(shield, bag.GetAt(2, 2));
            Assert.AreSame(helm, bag.GetAt(0, 0));
        }

        [Test]
        public void Move_OntoSingleBlocker_SwapsAcrossGrids()
        {
            ItemInstance sword = world.Item(world.Sword);
            ItemInstance shield = world.Item(world.Shield);
            bag.Place(sword, 0, 0, false);
            stash.Place(shield, 0, 0, false);

            Assert.AreEqual(TransferResult.Swapped, GridTransfer.Move(bag, stash, sword, 0, 0, false));
            Assert.IsTrue(stash.Contains(sword));
            Assert.IsTrue(bag.Contains(shield));
            Assert.IsFalse(stash.Contains(shield));
        }

        [Test]
        public void Move_OntoTwoBlockers_FailsWithoutChanges()
        {
            ItemInstance axe = world.Item(world.Greataxe);
            ItemInstance ringA = world.Item(world.Ring);
            ItemInstance ringB = world.Item(world.Ring);
            bag.Place(axe, 0, 0, false);
            stash.Place(ringA, 0, 0, false);
            stash.Place(ringB, 1, 2, false);

            Assert.AreEqual(TransferResult.Failed, GridTransfer.Move(bag, stash, axe, 0, 0, false));
            Assert.AreSame(axe, bag.GetAt(0, 0));
            Assert.AreSame(ringA, stash.GetAt(0, 0));
            Assert.AreSame(ringB, stash.GetAt(1, 2));
        }

        [Test]
        public void Move_SwapWithoutRoomForDisplacedItem_Fails()
        {
            GridInventory small = new GridInventory(1, 1);
            ItemInstance ring = world.Item(world.Ring);
            ItemInstance shield = world.Item(world.Shield);
            small.Place(ring, 0, 0, false);
            stash.Place(shield, 0, 0, false);

            Assert.AreEqual(TransferResult.Failed, GridTransfer.Move(small, stash, ring, 0, 0, false));
            Assert.IsTrue(small.Contains(ring));
            Assert.AreSame(shield, stash.GetAt(1, 1));
        }

        [Test]
        public void Preview_DoesNotMutateOrRaiseEvents()
        {
            ItemInstance shield = world.Item(world.Shield);
            ItemInstance helm = world.Item(world.Helm);
            bag.Place(shield, 0, 0, false);
            stash.Place(helm, 1, 1, false);
            int changes = 0;
            bag.Changed += () => changes++;
            stash.Changed += () => changes++;

            Assert.AreEqual(TransferResult.Swapped, GridTransfer.Preview(bag, stash, shield, 1, 1, false));
            Assert.AreEqual(TransferResult.Failed, GridTransfer.Preview(bag, stash, shield, 0, 3, true));
            Assert.AreEqual(0, changes);
            Assert.AreSame(shield, bag.GetAt(0, 0));
            Assert.AreSame(helm, stash.GetAt(1, 1));
        }

        [Test]
        public void Preview_OutOfBounds_Fails()
        {
            ItemInstance sword = world.Item(world.Sword);
            bag.Place(sword, 0, 0, false);

            Assert.AreEqual(TransferResult.Failed, GridTransfer.Preview(bag, stash, sword, 3, 2, false));
            Assert.AreEqual(TransferResult.Moved, GridTransfer.Preview(bag, stash, sword, 1, 3, true));
        }

        [Test]
        public void MoveAnywhere_UsesFirstFreeSpaceAndMergesStacks()
        {
            ItemInstance ore = world.Stack(world.Ore, 5);
            bag.Place(ore, 2, 2, false);
            ItemInstance existing = world.Stack(world.Ore, 5);
            stash.Place(existing, 3, 3, false);

            Assert.IsTrue(GridTransfer.MoveAnywhere(bag, stash, ore));
            Assert.AreEqual(10, existing.Count);
            Assert.AreEqual(0, bag.Items.Count);
            Assert.AreEqual(1, stash.Items.Count);
        }

        #endregion
    }
}
