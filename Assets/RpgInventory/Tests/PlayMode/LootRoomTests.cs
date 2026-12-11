using System.Collections;
using System.IO;
using NUnit.Framework;
using RpgInventory.Demo;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RpgInventory.Tests
{
    public sealed class LootRoomTests
    {
        #region Fixture

        private GameSession session;
        private PlayerAvatar player;
        private GameUI ui;
        private string saveFolder;

        private IEnumerator LoadRoom()
        {
            yield return SceneManager.LoadSceneAsync("LootRoom");
            yield return null;
            yield return null;
            session = GameSession.Instance;
            player = Object.FindFirstObjectByType<PlayerAvatar>();
            ui = Object.FindFirstObjectByType<GameUI>();
            saveFolder = Path.Combine(Application.temporaryCachePath, "rpg-inventory-playtests");
            session.SavePath = Path.Combine(saveFolder, System.Guid.NewGuid().ToString("N") + ".json");
            session.Reseed(4242);
        }

        private IEnumerator OpenInventory(SidePanel panel)
        {
            ui.Inventory.Open(panel);

            for (int i = 0; i < 4; i++)
            {
                yield return null;
            }
        }

        private ItemInstance FindInBag(string id)
        {
            GridInventory bag = session.Profile.Bag;

            for (int i = 0; i < bag.Items.Count; i++)
            {
                if (bag.Items[i].Definition.Id == id)
                {
                    return bag.Items[i];
                }
            }

            return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(saveFolder) && Directory.Exists(saveFolder))
            {
                Directory.Delete(saveFolder, true);
            }
        }

        #endregion

        #region World

        [UnityTest]
        public IEnumerator OpeningAChest_DropsItemsOnTheGround()
        {
            yield return LoadRoom();
            LootChest golden = null;

            foreach (LootChest chest in Object.FindObjectsByType<LootChest>(FindObjectsSortMode.None))
            {
                if (chest.DisplayName == "Golden Chest")
                {
                    golden = chest;
                }
            }

            Assert.IsNotNull(golden);
            int goldBefore = session.Profile.Wallet.Gold;
            int groundBefore = GroundItem.Active.Count;
            int dropped = golden.Open();
            yield return null;

            Assert.GreaterOrEqual(dropped, 3);
            Assert.AreEqual(groundBefore + dropped, GroundItem.Active.Count);
            Assert.GreaterOrEqual(session.Profile.Wallet.Gold, goldBefore + 60);
            Assert.IsTrue(golden.IsOpen);
            Assert.AreEqual(0, golden.Open());

            foreach (GroundItem ground in GroundItem.Active)
            {
                Assert.LessOrEqual(ground.LandingPosition.z, golden.transform.position.z);
            }
        }

        [UnityTest]
        public IEnumerator WalkingOverLoot_PutsItInTheBag()
        {
            yield return LoadRoom();
            ItemDefinition ruby = session.Database.GetItem("ruby");
            ItemInstance item = session.Generator.CreateStack(ruby, 1);
            Vector3 position = player.transform.position;
            GroundItem ground = session.SpawnGroundItem(item, position + Vector3.up, position + new Vector3(0.5f, 0f, 0f), 0.1f);
            float elapsed = 0f;

            while (elapsed < 3f && session.Profile.Bag.CountOf(ruby) == 0)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            yield return null;
            Assert.AreEqual(1, session.Profile.Bag.CountOf(ruby));
            Assert.IsTrue(session.Profile.Bag.Contains(item));
            Assert.IsTrue(ground == null);
        }

        [UnityTest]
        public IEnumerator HittingTheGoblin_KillsItAndHurtsThePlayer()
        {
            yield return LoadRoom();
            LootGoblin goblin = Object.FindFirstObjectByType<LootGoblin>();
            player.Teleport(goblin.transform.position + new Vector3(-1.6f, 0f, 0f));
            float healthBefore = session.Health;
            float elapsed = 0f;

            while (elapsed < 20f && goblin.Deaths == 0)
            {
                player.TryAttack();
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(1, goblin.Deaths);
            Assert.IsFalse(goblin.IsAlive);
            Assert.Less(session.Health, healthBefore);
            Assert.GreaterOrEqual(session.Health, 1f);
        }

        #endregion

        #region Inventory Screen

        [UnityTest]
        public IEnumerator RightClickingAWeapon_EquipsItAndRaisesDamage()
        {
            yield return LoadRoom();
            yield return OpenInventory(SidePanel.Stash);
            ItemInstance dagger = FindInBag("rusty_dagger");
            float damageBefore = session.Damage;

            Assert.IsNotNull(dagger);
            Assert.IsTrue(ui.Inventory.TryGetItemCenter(dagger, out Vector2 center));
            Assert.Greater(center.x, 0f);
            ui.Inventory.PointerMove(center);
            Assert.AreSame(dagger, ui.Inventory.HoveredItem);
            ui.Inventory.PointerDown(center, 1, false, false);
            yield return null;

            Assert.AreSame(dagger, session.Profile.Equipment.Get(EquipSlot.MainHand));
            Assert.IsFalse(session.Profile.Bag.Contains(dagger));
            Assert.AreEqual(damageBefore + 4f, session.Damage, 0.001f);
        }

        [UnityTest]
        public IEnumerator DraggingAnItem_MovesItBetweenBagAndStash()
        {
            yield return LoadRoom();
            yield return OpenInventory(SidePanel.Stash);
            ItemInstance potions = FindInBag("health_potion");

            Assert.IsTrue(ui.Inventory.TryGetItemCenter(potions, out Vector2 start));
            Vector2 target = ui.Inventory.GetCellCenter(ContainerKind.Stash, 9, 7);
            ui.Inventory.PointerDown(start, 0, false, false);
            Assert.IsTrue(ui.Inventory.IsDragging);
            ui.Inventory.PointerMove(Vector2.Lerp(start, target, 0.5f));
            ui.Inventory.PointerMove(target);
            ui.Inventory.PointerUp(target, 0);
            yield return null;

            Assert.IsFalse(ui.Inventory.IsDragging);
            Assert.IsFalse(session.Profile.Bag.Contains(potions));
            Assert.AreSame(potions, session.Profile.Stash.GetAt(9, 7));
        }

        [UnityTest]
        public IEnumerator DraggingOntoThePaperDoll_EquipsAndDroppingOutsideDiscards()
        {
            yield return LoadRoom();
            yield return OpenInventory(SidePanel.Stash);
            ItemInstance cap = FindInBag("leather_cap");
            ItemInstance ore = FindInBag("iron_ore");
            float armorBefore = session.Armor;

            ui.Inventory.TryGetItemCenter(cap, out Vector2 capCenter);
            Vector2 headSlot = ui.Inventory.GetSlotCenter(EquipSlot.Head);
            ui.Inventory.PointerDown(capCenter, 0, false, false);
            ui.Inventory.PointerMove(headSlot);
            ui.Inventory.PointerUp(headSlot, 0);
            yield return null;

            Assert.AreSame(cap, session.Profile.Equipment.Get(EquipSlot.Head));
            Assert.AreEqual(armorBefore + 3f, session.Armor, 0.001f);

            int groundBefore = GroundItem.Active.Count;
            ui.Inventory.TryGetItemCenter(ore, out Vector2 oreCenter);
            Vector2 outside = ui.Inventory.GetGroundPoint();
            ui.Inventory.PointerDown(oreCenter, 0, false, false);
            ui.Inventory.PointerMove(outside);
            ui.Inventory.PointerUp(outside, 0);
            yield return null;

            Assert.IsFalse(session.Profile.Bag.Contains(ore));
            Assert.AreEqual(groundBefore + 1, GroundItem.Active.Count);
        }

        [UnityTest]
        public IEnumerator ShiftClick_SplitsAStack()
        {
            yield return LoadRoom();
            yield return OpenInventory(SidePanel.Stash);
            ItemInstance ore = FindInBag("iron_ore");
            int stacksBefore = session.Profile.Bag.Items.Count;

            ui.Inventory.TryGetItemCenter(ore, out Vector2 center);
            ui.Inventory.PointerDown(center, 0, true, false);
            yield return null;

            Assert.AreEqual(3, ore.Count);
            Assert.AreEqual(stacksBefore + 1, session.Profile.Bag.Items.Count);
            Assert.AreEqual(6, session.Profile.Bag.CountOf(ore.Definition));
            Assert.IsFalse(ui.Inventory.IsDragging);
        }

        #endregion

        #region Systems

        [UnityTest]
        public IEnumerator Crafting_TurnsOreIntoAnIngot()
        {
            yield return LoadRoom();
            ItemDefinition ore = session.Database.GetItem("iron_ore");
            ItemDefinition ingot = session.Database.GetItem("iron_ingot");
            CraftingRecipe smelt = null;

            foreach (CraftingRecipe recipe in session.Recipes)
            {
                if (recipe.Output == ingot)
                {
                    smelt = recipe;
                }
            }

            Assert.IsNotNull(smelt);
            Assert.AreEqual(CraftResult.Success, session.Craft(smelt));
            Assert.AreEqual(4, session.Profile.Bag.CountOf(ore));
            Assert.AreEqual(1, session.Profile.Bag.CountOf(ingot));
        }

        [UnityTest]
        public IEnumerator BuyingFromTheVendor_CostsGoldAndFillsTheBag()
        {
            yield return LoadRoom();
            yield return OpenInventory(SidePanel.Vendor);
            ItemDefinition potion = session.Database.GetItem("health_potion");
            ItemInstance stock = null;

            foreach (ItemInstance item in session.Vendor.Stock.Items)
            {
                if (item.Definition == potion)
                {
                    stock = item;
                }
            }

            Assert.IsNotNull(stock);
            int price = session.Vendor.BuyPrice(stock);
            int goldBefore = session.Profile.Wallet.Gold;
            int potionsBefore = session.Profile.Bag.CountOf(potion);
            int bought = stock.Count;
            ui.Inventory.TryGetItemCenter(stock, out Vector2 center);
            ui.Inventory.PointerDown(center, 1, false, false);
            yield return null;

            Assert.AreEqual(goldBefore - price, session.Profile.Wallet.Gold);
            Assert.AreEqual(potionsBefore + bought, session.Profile.Bag.CountOf(potion));
            Assert.AreEqual(0, session.Vendor.Stock.CountOf(potion));
        }

        [UnityTest]
        public IEnumerator SaveAndLoad_RestoreInventoryAndEquipment()
        {
            yield return LoadRoom();
            ItemInstance dagger = FindInBag("rusty_dagger");
            EquipmentTransfer.EquipFromGrid(session.Profile.Bag, session.Profile.Equipment, dagger);
            int goldBefore = session.Profile.Wallet.Gold;
            int itemsBefore = session.Profile.Bag.Items.Count;
            string guid = dagger.Guid;

            session.Save();
            Assert.IsTrue(File.Exists(session.SavePath));
            session.Profile.Bag.Clear();
            session.Profile.Equipment.Clear();
            session.Profile.Wallet.Add(500);
            Assert.AreEqual(6f, session.Damage, 0.001f);

            Assert.IsTrue(session.Load());
            yield return null;

            Assert.AreEqual(goldBefore, session.Profile.Wallet.Gold);
            Assert.AreEqual(itemsBefore, session.Profile.Bag.Items.Count);
            Assert.AreEqual(guid, session.Profile.Equipment.Get(EquipSlot.MainHand).Guid);
            Assert.AreEqual(10f, session.Damage, 0.001f);
        }

        #endregion
    }
}
