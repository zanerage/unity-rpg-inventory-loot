using NUnit.Framework;

namespace RpgInventory.Tests
{
    public sealed class EconomyTests
    {
        #region Fixture

        private TestWorld world;
        private GridInventory bag;
        private Wallet wallet;
        private CraftingService crafting;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            bag = new GridInventory(4, 4);
            wallet = new Wallet(100);
            crafting = new CraftingService(world.Generator(5));
        }

        [TearDown]
        public void TearDown()
        {
            world.Dispose();
        }

        #endregion

        #region Crafting

        [Test]
        public void Craft_WithIngredients_ConsumesThemAndAddsTheOutput()
        {
            CraftingRecipe recipe = world.NewRecipe(world.Ingot, 1, 10, new RecipeIngredient(world.Ore, 2));
            bag.TryAdd(world.Stack(world.Ore, 5));
            int crafted = 0;
            crafting.Crafted += (r, item) => crafted++;

            Assert.AreEqual(CraftResult.Success, crafting.Craft(recipe, bag, wallet, 0f, out ItemInstance result));
            Assert.AreEqual(3, bag.CountOf(world.Ore));
            Assert.AreEqual(1, bag.CountOf(world.Ingot));
            Assert.AreEqual(90, wallet.Gold);
            Assert.AreSame(world.Ingot, result.Definition);
            Assert.AreEqual(1, crafted);
        }

        [Test]
        public void Craft_MissingIngredients_ChangesNothing()
        {
            CraftingRecipe recipe = world.NewRecipe(world.Sword, 1, 0, new RecipeIngredient(world.Ingot, 3), new RecipeIngredient(world.Plank, 1));
            bag.TryAdd(world.Stack(world.Ingot, 3));

            Assert.AreEqual(CraftResult.MissingIngredients, crafting.Craft(recipe, bag, wallet, 0f, out ItemInstance result));
            Assert.IsNull(result);
            Assert.AreEqual(3, bag.CountOf(world.Ingot));
            Assert.AreEqual(100, wallet.Gold);
        }

        [Test]
        public void Craft_NotEnoughGold_ChangesNothing()
        {
            CraftingRecipe recipe = world.NewRecipe(world.Ingot, 1, 500, new RecipeIngredient(world.Ore, 2));
            bag.TryAdd(world.Stack(world.Ore, 2));

            Assert.AreEqual(CraftResult.NotEnoughGold, crafting.CanCraft(recipe, bag, wallet));
            Assert.AreEqual(CraftResult.NotEnoughGold, crafting.Craft(recipe, bag, wallet, 0f, out _));
            Assert.AreEqual(2, bag.CountOf(world.Ore));
            Assert.AreEqual(100, wallet.Gold);
        }

        [Test]
        public void Craft_WithoutSpaceForTheOutput_RollsBack()
        {
            GridInventory small = new GridInventory(2, 2);
            CraftingRecipe recipe = world.NewRecipe(world.Greataxe, 1, 10, new RecipeIngredient(world.Ingot, 2));
            ItemInstance ingots = world.Stack(world.Ingot, 4);
            small.Place(ingots, 1, 1, false);

            Assert.AreEqual(CraftResult.NoSpace, crafting.Craft(recipe, small, wallet, 0f, out ItemInstance result));
            Assert.IsNull(result);
            Assert.AreEqual(4, ingots.Count);
            Assert.AreSame(ingots, small.GetAt(1, 1));
            Assert.AreEqual(100, wallet.Gold);
        }

        [Test]
        public void Craft_UsesTheSpaceFreedByItsIngredients()
        {
            GridInventory small = new GridInventory(1, 1);
            CraftingRecipe recipe = world.NewRecipe(world.Ingot, 1, 0, new RecipeIngredient(world.Ore, 2));
            small.TryAdd(world.Stack(world.Ore, 2));

            Assert.AreEqual(CraftResult.Success, crafting.Craft(recipe, small, wallet, 0f, out _));
            Assert.AreEqual(1, small.CountOf(world.Ingot));
            Assert.AreEqual(0, small.CountOf(world.Ore));
        }

        [Test]
        public void Craft_StackableOutput_MergesIntoAnExistingStack()
        {
            CraftingRecipe recipe = world.NewRecipe(world.Ingot, 2, 0, new RecipeIngredient(world.Ore, 1));
            ItemInstance existing = world.Stack(world.Ingot, 3);
            bag.TryAdd(existing);
            bag.TryAdd(world.Stack(world.Ore, 1));

            Assert.AreEqual(CraftResult.Success, crafting.Craft(recipe, bag, wallet, 0f, out ItemInstance result));
            Assert.AreEqual(5, existing.Count);
            Assert.AreSame(existing, result);
            Assert.AreEqual(1, bag.Items.Count);
        }

        [Test]
        public void Craft_Equipment_HonorsMinimumRarityAndItemLevel()
        {
            CraftingRecipe recipe = world.NewRecipe(world.Sword, 1, 0, new RecipeIngredient(world.Ingot, 1));
            recipe.minimumRarity = world.Rare;
            recipe.outputItemLevel = 12;
            bag.TryAdd(world.Stack(world.Ingot, 1));

            Assert.AreEqual(CraftResult.Success, crafting.Craft(recipe, bag, wallet, 0f, out ItemInstance result));
            Assert.AreSame(world.Rare, result.Rarity);
            Assert.AreEqual(12, result.ItemLevel);
            Assert.AreEqual(3, result.Affixes.Count);
        }

        [Test]
        public void Craft_SameIngredientListedTwice_NeedsTheCombinedAmount()
        {
            CraftingRecipe recipe = world.NewRecipe(world.Ingot, 1, 0, new RecipeIngredient(world.Ore, 2), new RecipeIngredient(world.Ore, 2));
            bag.TryAdd(world.Stack(world.Ore, 3));

            Assert.AreEqual(CraftResult.MissingIngredients, crafting.CanCraft(recipe, bag, wallet));
            Assert.AreEqual(CraftResult.Invalid, crafting.CanCraft(null, bag, wallet));
        }

        #endregion

        #region Wallet And Vendor

        [Test]
        public void Wallet_SpendsOnlyWhatItHas()
        {
            int changes = 0;
            wallet.Changed += () => changes++;

            Assert.IsTrue(wallet.TrySpend(60));
            Assert.IsFalse(wallet.TrySpend(41));
            Assert.IsFalse(wallet.TrySpend(-5));
            wallet.Add(10);
            wallet.Add(0);

            Assert.AreEqual(50, wallet.Gold);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void Vendor_Prices_UseMarkupAndSellRate()
        {
            Vendor vendor = new Vendor(new GridInventory(4, 4), 1.5f, 0.4f);
            ItemInstance sword = world.Item(world.Sword);
            ItemInstance ore = world.Stack(world.Ore, 1);

            Assert.AreEqual(30, vendor.BuyPrice(sword));
            Assert.AreEqual(8, vendor.SellPrice(sword));
            Assert.AreEqual(1, vendor.SellPrice(ore));
        }

        [Test]
        public void Vendor_Buy_MovesTheItemAndTakesGold()
        {
            Vendor vendor = new Vendor(new GridInventory(4, 4));
            ItemInstance sword = world.Item(world.Sword);
            vendor.Stock.TryAdd(sword);

            Assert.AreEqual(TradeResult.Success, vendor.Buy(sword, bag, wallet));
            Assert.IsTrue(bag.Contains(sword));
            Assert.IsFalse(vendor.Stock.Contains(sword));
            Assert.AreEqual(70, wallet.Gold);
        }

        [Test]
        public void Vendor_Buy_FailsWithoutGoldOrSpace()
        {
            Vendor vendor = new Vendor(new GridInventory(4, 4));
            ItemInstance axe = world.Item(world.Greataxe, world.Rare);
            ItemInstance sword = world.Item(world.Sword);
            vendor.Stock.TryAdd(axe);
            vendor.Stock.TryAdd(sword);
            GridInventory small = new GridInventory(1, 1);

            Assert.AreEqual(TradeResult.NotEnoughGold, vendor.Buy(axe, bag, wallet));
            Assert.AreEqual(TradeResult.NoSpace, vendor.Buy(sword, small, wallet));
            Assert.AreEqual(TradeResult.Invalid, vendor.Buy(world.Item(world.Ring), bag, wallet));
            Assert.AreEqual(100, wallet.Gold);
            Assert.AreEqual(2, vendor.Stock.Items.Count);
        }

        [Test]
        public void Vendor_BuyAt_PlacesTheItemOnTheChosenCells()
        {
            Vendor vendor = new Vendor(new GridInventory(4, 4));
            ItemInstance sword = world.Item(world.Sword);
            vendor.Stock.TryAdd(sword);
            bag.Place(world.Item(world.Ring), 0, 0, false);

            Assert.AreEqual(TradeResult.NoSpace, vendor.BuyAt(sword, bag, wallet, 0, 0, false));
            Assert.AreEqual(TradeResult.Success, vendor.BuyAt(sword, bag, wallet, 1, 3, true));
            Assert.AreSame(sword, bag.GetAt(3, 3));
            Assert.AreEqual(70, wallet.Gold);
        }

        [Test]
        public void Vendor_Sell_PaysTheSellPriceAndRestocks()
        {
            Vendor vendor = new Vendor(new GridInventory(4, 4));
            ItemInstance stack = world.Stack(world.Ingot, 10);
            bag.TryAdd(stack);

            Assert.AreEqual(TradeResult.Success, vendor.Sell(stack, bag, wallet));
            Assert.AreEqual(124, wallet.Gold);
            Assert.IsFalse(bag.Contains(stack));
            Assert.AreEqual(10, vendor.Stock.CountOf(world.Ingot));
            Assert.AreEqual(TradeResult.Invalid, vendor.Sell(stack, bag, wallet));
        }

        #endregion
    }
}
