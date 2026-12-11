using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RpgInventory.EditorTools
{
    public static partial class DemoBuilder
    {
        #region Types

        private sealed class DataSet
        {
            public ItemDatabase Database;
            public StatDefinition Damage;
            public StatDefinition Armor;
            public StatDefinition Health;
            public StatDefinition Crit;
            public StatDefinition AttackSpeed;
            public StatDefinition MoveSpeed;
            public StatDefinition MagicFind;
            public Rarity Common;
            public Rarity Magic;
            public Rarity Rare;
            public Rarity Epic;
            public Rarity Legendary;
            public LootTable WoodenChest;
            public LootTable IronChest;
            public LootTable GoldenChest;
            public LootTable Goblin;
            public readonly Dictionary<string, ItemDefinition> Items = new Dictionary<string, ItemDefinition>();
            public readonly List<CraftingRecipe> Recipes = new List<CraftingRecipe>();
        }

        #endregion

        #region Constants

        private static readonly ItemCategory[] Weapons = { ItemCategory.Weapon };
        private static readonly ItemCategory[] Armors = { ItemCategory.Shield, ItemCategory.Helmet, ItemCategory.Chest, ItemCategory.Gloves, ItemCategory.Boots };
        private static readonly ItemCategory[] AnyEquipment = new ItemCategory[0];

        #endregion

        #region Data

        private static DataSet BuildData()
        {
            DataSet data = new DataSet { Database = Asset<ItemDatabase>("Data", "ItemDatabase") };
            data.Database.items.Clear();
            data.Database.rarities.Clear();
            data.Database.affixes.Clear();
            BuildStats(data);
            BuildRarities(data);
            BuildItems(data);
            BuildAffixes(data);
            BuildLootTables(data);
            BuildRecipes(data);
            data.Database.Invalidate();
            EditorUtility.SetDirty(data.Database);
            return data;
        }

        private static void BuildStats(DataSet data)
        {
            data.Damage = NewStat("Damage", false, 0);
            data.Armor = NewStat("Armor", false, 1);
            data.Health = NewStat("Health", false, 2);
            data.Crit = NewStat("Crit Chance", true, 3);
            data.AttackSpeed = NewStat("Attack Speed", true, 4);
            data.MoveSpeed = NewStat("Move Speed", true, 5);
            data.MagicFind = NewStat("Magic Find", true, 6);
        }

        private static void BuildRarities(DataSet data)
        {
            data.Common = NewRarity(data, "common", "Common", new Color(0.86f, 0.86f, 0.84f), 0, 60f, 0, 0, 1f, 1f);
            data.Magic = NewRarity(data, "magic", "Magic", new Color(0.4f, 0.62f, 1f), 1, 28f, 1, 2, 1.1f, 2f);
            data.Rare = NewRarity(data, "rare", "Rare", new Color(1f, 0.86f, 0.3f), 2, 9f, 3, 4, 1.25f, 4f);
            data.Epic = NewRarity(data, "epic", "Epic", new Color(0.76f, 0.45f, 1f), 3, 2.5f, 4, 5, 1.4f, 8f);
            data.Legendary = NewRarity(data, "legendary", "Legendary", new Color(1f, 0.56f, 0.16f), 4, 0.5f, 5, 6, 1.6f, 16f);
        }

        private static void BuildItems(DataSet data)
        {
            Color steel = new Color(0.78f, 0.8f, 0.86f);
            Color leather = new Color(0.62f, 0.43f, 0.26f);
            Color iron = new Color(0.66f, 0.68f, 0.74f);

            NewItem(data, "rusty_dagger", "Rusty Dagger", ItemCategory.Weapon, IconShape.Dagger, new Color(0.66f, 0.58f, 0.52f), 1, 2, 1, EquipSlotType.MainHand, false, 8, "Better than bare hands. Barely.", new StatValue(data.Damage, 4f));
            NewItem(data, "longsword", "Longsword", ItemCategory.Weapon, IconShape.Sword, steel, 1, 3, 1, EquipSlotType.MainHand, false, 30, "A soldier's blade, balanced for one hand.", new StatValue(data.Damage, 9f));
            NewItem(data, "battle_axe", "Battle Axe", ItemCategory.Weapon, IconShape.Axe, iron, 2, 3, 1, EquipSlotType.MainHand, true, 48, "Needs both hands and a wide stance.", new StatValue(data.Damage, 16f));
            NewItem(data, "oak_staff", "Oak Staff", ItemCategory.Weapon, IconShape.Staff, new Color(0.45f, 0.72f, 0.98f), 1, 4, 1, EquipSlotType.MainHand, true, 44, "The crystal hums when danger is near.", new StatValue(data.Damage, 12f), new StatValue(data.Crit, 5f));
            NewItem(data, "hunting_bow", "Hunting Bow", ItemCategory.Weapon, IconShape.Bow, new Color(0.66f, 0.46f, 0.26f), 2, 3, 1, EquipSlotType.MainHand, true, 42, "Light, quick and quiet.", new StatValue(data.Damage, 11f), new StatValue(data.AttackSpeed, 15f));
            NewItem(data, "steel_greatsword", "Steel Greatsword", ItemCategory.Weapon, IconShape.Sword, new Color(0.88f, 0.92f, 1f), 2, 4, 1, EquipSlotType.MainHand, true, 120, "Only a smith can make one. Only the strong can swing one.", new StatValue(data.Damage, 24f));
            NewItem(data, "round_shield", "Round Shield", ItemCategory.Shield, IconShape.Shield, new Color(0.58f, 0.36f, 0.2f), 2, 2, 1, EquipSlotType.OffHand, false, 26, "Oak planks behind an iron boss.", new StatValue(data.Armor, 8f));
            NewItem(data, "leather_cap", "Leather Cap", ItemCategory.Helmet, IconShape.Helmet, leather, 2, 2, 1, EquipSlotType.Head, false, 12, string.Empty, new StatValue(data.Armor, 3f));
            NewItem(data, "iron_helm", "Iron Helm", ItemCategory.Helmet, IconShape.Helmet, iron, 2, 2, 1, EquipSlotType.Head, false, 28, string.Empty, new StatValue(data.Armor, 6f));
            NewItem(data, "leather_jerkin", "Leather Jerkin", ItemCategory.Chest, IconShape.Armor, leather, 2, 3, 1, EquipSlotType.Chest, false, 24, string.Empty, new StatValue(data.Armor, 6f));
            NewItem(data, "chainmail", "Chainmail", ItemCategory.Chest, IconShape.Armor, iron, 2, 3, 1, EquipSlotType.Chest, false, 55, "Thousands of riveted rings.", new StatValue(data.Armor, 12f));
            NewItem(data, "leather_gloves", "Leather Gloves", ItemCategory.Gloves, IconShape.Gloves, leather, 2, 2, 1, EquipSlotType.Hands, false, 10, string.Empty, new StatValue(data.Armor, 2f));
            NewItem(data, "leather_boots", "Leather Boots", ItemCategory.Boots, IconShape.Boots, leather, 2, 2, 1, EquipSlotType.Feet, false, 14, string.Empty, new StatValue(data.Armor, 2f), new StatValue(data.MoveSpeed, 5f));
            NewItem(data, "copper_ring", "Copper Ring", ItemCategory.Ring, IconShape.Ring, new Color(0.88f, 0.52f, 0.32f), 1, 1, 1, EquipSlotType.Ring, false, 20, string.Empty, new StatValue(data.Health, 5f));
            NewItem(data, "gold_ring", "Gold Ring", ItemCategory.Ring, IconShape.Ring, new Color(1f, 0.82f, 0.32f), 1, 1, 1, EquipSlotType.Ring, false, 60, "Fortune favors the well dressed.", new StatValue(data.MagicFind, 10f));
            NewItem(data, "bone_amulet", "Bone Amulet", ItemCategory.Amulet, IconShape.Amulet, new Color(0.92f, 0.88f, 0.76f), 1, 1, 1, EquipSlotType.Amulet, false, 40, string.Empty, new StatValue(data.Health, 12f));

            NewItem(data, "health_potion", "Health Potion", ItemCategory.Consumable, IconShape.Potion, new Color(0.88f, 0.2f, 0.24f), 1, 1, 10, EquipSlotType.None, false, 8, "Tastes of cherries and copper.").restoreHealth = 40f;
            NewItem(data, "greater_health_potion", "Greater Health Potion", ItemCategory.Consumable, IconShape.Potion, new Color(1f, 0.4f, 0.62f), 1, 1, 5, EquipSlotType.None, false, 25, "A ruby dissolved in every bottle.").restoreHealth = 100f;

            NewItem(data, "iron_ore", "Iron Ore", ItemCategory.Material, IconShape.Ore, new Color(0.8f, 0.5f, 0.34f), 1, 1, 20, EquipSlotType.None, false, 2, "Smelt two into an ingot.");
            NewItem(data, "iron_ingot", "Iron Ingot", ItemCategory.Material, IconShape.Ingot, new Color(0.7f, 0.73f, 0.8f), 1, 1, 20, EquipSlotType.None, false, 6, string.Empty);
            NewItem(data, "leather_scrap", "Leather Scrap", ItemCategory.Material, IconShape.Leather, leather, 1, 1, 20, EquipSlotType.None, false, 2, string.Empty);
            NewItem(data, "oak_wood", "Oak Wood", ItemCategory.Material, IconShape.Wood, new Color(0.58f, 0.4f, 0.22f), 1, 2, 10, EquipSlotType.None, false, 3, string.Empty);
            NewItem(data, "healing_herb", "Healing Herb", ItemCategory.Material, IconShape.Herb, new Color(0.42f, 0.78f, 0.36f), 1, 1, 20, EquipSlotType.None, false, 2, "Brew two into a potion.");
            NewItem(data, "ruby", "Ruby", ItemCategory.Material, IconShape.Gem, new Color(0.92f, 0.16f, 0.28f), 1, 1, 5, EquipSlotType.None, false, 50, "Rare, and worth every coin.");
        }

        private static void BuildAffixes(DataSet data)
        {
            NewAffix(data, "sharp", AffixKind.Prefix, "Sharp", data.Damage, 1f, new[] { 1f, 2f, 3f, 5f, 6f, 9f }, Weapons);
            NewAffix(data, "blazing", AffixKind.Prefix, "Blazing", data.Damage, 0.5f, new[] { 2f, 4f, 5f, 8f, 10f, 14f }, Weapons);
            NewAffix(data, "sturdy", AffixKind.Prefix, "Sturdy", data.Armor, 1f, new[] { 1f, 3f, 4f, 6f, 7f, 10f }, Armors);
            NewAffix(data, "stalwart", AffixKind.Prefix, "Stalwart", data.Health, 1f, new[] { 5f, 10f, 12f, 20f, 22f, 35f }, ItemCategory.Shield, ItemCategory.Helmet, ItemCategory.Chest, ItemCategory.Gloves, ItemCategory.Boots, ItemCategory.Amulet);
            NewAffix(data, "swift", AffixKind.Prefix, "Swift", data.MoveSpeed, 0.8f, new[] { 3f, 5f, 6f, 9f, 10f, 14f }, ItemCategory.Boots, ItemCategory.Amulet);
            NewAffix(data, "lucky", AffixKind.Prefix, "Lucky", data.MagicFind, 0.6f, new[] { 5f, 10f, 12f, 18f, 20f, 30f }, ItemCategory.Ring, ItemCategory.Amulet, ItemCategory.Helmet, ItemCategory.Gloves);
            NewAffix(data, "keen", AffixKind.Prefix, "Keen", data.Crit, 0.8f, new[] { 2f, 4f, 5f, 7f, 8f, 12f }, ItemCategory.Weapon, ItemCategory.Gloves, ItemCategory.Ring);
            NewAffix(data, "of_the_bear", AffixKind.Suffix, "of the Bear", data.Health, 1f, new[] { 5f, 10f, 12f, 20f, 22f, 35f }, AnyEquipment);
            NewAffix(data, "of_the_wolf", AffixKind.Suffix, "of the Wolf", data.Damage, 0.8f, new[] { 1f, 2f, 2f, 4f, 4f, 7f }, ItemCategory.Weapon, ItemCategory.Ring, ItemCategory.Gloves, ItemCategory.Amulet);
            NewAffix(data, "of_the_tortoise", AffixKind.Suffix, "of the Tortoise", data.Armor, 1f, new[] { 1f, 3f, 3f, 5f, 6f, 9f }, Armors);
            NewAffix(data, "of_haste", AffixKind.Suffix, "of Haste", data.AttackSpeed, 0.7f, new[] { 4f, 7f, 8f, 12f, 14f, 20f }, ItemCategory.Weapon, ItemCategory.Gloves);
            NewAffix(data, "of_fortune", AffixKind.Suffix, "of Fortune", data.MagicFind, 0.5f, new[] { 5f, 10f, 12f, 18f, 20f, 30f }, AnyEquipment);
            NewAffix(data, "of_the_hawk", AffixKind.Suffix, "of the Hawk", data.Crit, 0.7f, new[] { 2f, 4f, 5f, 7f, 8f, 12f }, ItemCategory.Weapon, ItemCategory.Helmet, ItemCategory.Amulet, ItemCategory.Ring);
            NewAffix(data, "of_the_wind", AffixKind.Suffix, "of the Wind", data.MoveSpeed, 0.6f, new[] { 3f, 5f, 6f, 9f, 10f, 14f }, ItemCategory.Boots, ItemCategory.Amulet, ItemCategory.Ring);
        }

        private static void BuildLootTables(DataSet data)
        {
            Dictionary<string, ItemDefinition> items = data.Items;

            LootTable materials = NewTable("Materials", 1, 1, 0f, 0, 0, null,
                new LootEntry(items["iron_ore"], 30f, 2, 4),
                new LootEntry(items["leather_scrap"], 25f, 1, 3),
                new LootEntry(items["oak_wood"], 20f, 1, 2),
                new LootEntry(items["healing_herb"], 22f, 1, 3),
                new LootEntry(items["ruby"], 3f));

            LootTable potions = NewTable("Potions", 1, 1, 0f, 0, 0, null,
                new LootEntry(items["health_potion"], 80f, 1, 2),
                new LootEntry(items["greater_health_potion"], 20f));

            LootTable weapons = NewTable("Weapons", 1, 1, 0f, 0, 0, null,
                new LootEntry(items["rusty_dagger"], 30f),
                new LootEntry(items["longsword"], 26f),
                new LootEntry(items["battle_axe"], 14f),
                new LootEntry(items["oak_staff"], 14f),
                new LootEntry(items["hunting_bow"], 16f));

            LootTable armor = NewTable("Armor", 1, 1, 0f, 0, 0, null,
                new LootEntry(items["leather_cap"], 18f),
                new LootEntry(items["iron_helm"], 14f),
                new LootEntry(items["leather_jerkin"], 16f),
                new LootEntry(items["chainmail"], 10f),
                new LootEntry(items["leather_gloves"], 16f),
                new LootEntry(items["leather_boots"], 16f),
                new LootEntry(items["round_shield"], 14f));

            LootTable jewelry = NewTable("Jewelry", 1, 1, 0f, 0, 0, null,
                new LootEntry(items["copper_ring"], 50f),
                new LootEntry(items["gold_ring"], 22f),
                new LootEntry(items["bone_amulet"], 28f));

            LootTable gear = NewTable("Gear", 1, 1, 0f, 0, 0, null,
                new LootEntry(weapons, 40f),
                new LootEntry(armor, 45f),
                new LootEntry(jewelry, 15f));

            data.WoodenChest = NewTable("WoodenChest", 2, 3, 10f, 5, 18,
                new[] { new LootEntry(materials, 0f, 2, 2) },
                new LootEntry(materials, 35f),
                new LootEntry(potions, 25f),
                new LootEntry(gear, 30f));

            data.IronChest = NewTable("IronChest", 2, 4, 5f, 20, 45,
                new[] { new LootEntry(gear, 0f), new LootEntry(materials, 0f) },
                new LootEntry(gear, 45f),
                new LootEntry(materials, 30f),
                new LootEntry(potions, 25f));

            data.GoldenChest = NewTable("GoldenChest", 3, 4, 0f, 60, 120,
                new[] { new LootEntry(gear, 0f, 2, 2), new LootEntry(items["ruby"], 0f) },
                new LootEntry(gear, 60f),
                new LootEntry(potions, 20f),
                new LootEntry(materials, 20f));

            data.Goblin = NewTable("LootGoblin", 1, 2, 15f, 3, 12, null,
                new LootEntry(materials, 45f),
                new LootEntry(potions, 20f),
                new LootEntry(gear, 25f));
        }

        private static void BuildRecipes(DataSet data)
        {
            Dictionary<string, ItemDefinition> items = data.Items;
            NewRecipe(data, "Smelt Iron Ingot", items["iron_ingot"], 1, 0, 1, null, new RecipeIngredient(items["iron_ore"], 2));
            NewRecipe(data, "Brew Health Potion", items["health_potion"], 1, 0, 1, null, new RecipeIngredient(items["healing_herb"], 2));
            NewRecipe(data, "Brew Greater Health Potion", items["greater_health_potion"], 1, 0, 1, null, new RecipeIngredient(items["health_potion"], 2), new RecipeIngredient(items["ruby"], 1));
            NewRecipe(data, "Forge Longsword", items["longsword"], 1, 0, 8, data.Magic, new RecipeIngredient(items["iron_ingot"], 3), new RecipeIngredient(items["oak_wood"], 1));
            NewRecipe(data, "Forge Round Shield", items["round_shield"], 1, 0, 8, null, new RecipeIngredient(items["iron_ingot"], 2), new RecipeIngredient(items["oak_wood"], 2));
            NewRecipe(data, "Stitch Leather Boots", items["leather_boots"], 1, 0, 8, null, new RecipeIngredient(items["leather_scrap"], 4));
            NewRecipe(data, "Forge Steel Greatsword", items["steel_greatsword"], 1, 40, 16, data.Rare, new RecipeIngredient(items["iron_ingot"], 6), new RecipeIngredient(items["oak_wood"], 2), new RecipeIngredient(items["ruby"], 1));
        }

        #endregion

        #region Factories

        private static StatDefinition NewStat(string name, bool percent, int order)
        {
            StatDefinition stat = Asset<StatDefinition>("Data/Stats", name.Replace(" ", string.Empty));
            stat.displayName = name;
            stat.isPercent = percent;
            stat.order = order;
            return stat;
        }

        private static Rarity NewRarity(DataSet data, string id, string name, Color color, int tier, float weight, int minAffixes, int maxAffixes, float statMultiplier, float valueMultiplier)
        {
            Rarity rarity = Asset<Rarity>("Data/Rarities", name);
            rarity.id = id;
            rarity.displayName = name;
            rarity.color = color;
            rarity.tier = tier;
            rarity.weight = weight;
            rarity.minAffixes = minAffixes;
            rarity.maxAffixes = maxAffixes;
            rarity.statMultiplier = statMultiplier;
            rarity.valueMultiplier = valueMultiplier;
            data.Database.rarities.Add(rarity);
            return rarity;
        }

        private static ItemDefinition NewItem(DataSet data, string id, string name, ItemCategory category, IconShape icon, Color color, int width, int height, int maxStack, EquipSlotType slot, bool twoHanded, int value, string description, params StatValue[] stats)
        {
            ItemDefinition item = Asset<ItemDefinition>("Data/Items", name.Replace(" ", string.Empty));
            item.id = id;
            item.displayName = name;
            item.description = description;
            item.category = category;
            item.icon = icon;
            item.iconColor = color;
            item.width = width;
            item.height = height;
            item.maxStack = maxStack;
            item.equipSlot = slot;
            item.twoHanded = twoHanded;
            item.baseValue = value;
            item.restoreHealth = 0f;
            item.baseStats.Clear();
            item.baseStats.AddRange(stats);
            data.Items[id] = item;
            data.Database.items.Add(item);
            return item;
        }

        private static AffixDefinition NewAffix(DataSet data, string id, AffixKind kind, string label, StatDefinition stat, float weight, float[] ranges, params ItemCategory[] categories)
        {
            string fileName = (kind == AffixKind.Prefix ? "Prefix" : "Suffix") + label.Replace(" ", string.Empty);
            AffixDefinition affix = Asset<AffixDefinition>("Data/Affixes", fileName);
            affix.id = id;
            affix.kind = kind;
            affix.label = label;
            affix.stat = stat;
            affix.weight = weight;
            affix.wholeNumbers = true;
            affix.tiers.Clear();
            affix.tiers.Add(new AffixTier(1, ranges[0], ranges[1]));
            affix.tiers.Add(new AffixTier(8, ranges[2], ranges[3]));
            affix.tiers.Add(new AffixTier(16, ranges[4], ranges[5]));
            affix.allowedCategories.Clear();
            affix.allowedCategories.AddRange(categories);
            data.Database.affixes.Add(affix);
            return affix;
        }

        private static LootTable NewTable(string name, int minRolls, int maxRolls, float nothingWeight, int minGold, int maxGold, LootEntry[] guaranteed, params LootEntry[] entries)
        {
            LootTable table = Asset<LootTable>("Data/LootTables", name);
            table.minRolls = minRolls;
            table.maxRolls = maxRolls;
            table.nothingWeight = nothingWeight;
            table.minGold = minGold;
            table.maxGold = maxGold;
            table.guaranteed.Clear();
            table.entries.Clear();

            if (guaranteed != null)
            {
                table.guaranteed.AddRange(guaranteed);
            }

            table.entries.AddRange(entries);
            return table;
        }

        private static CraftingRecipe NewRecipe(DataSet data, string name, ItemDefinition output, int outputCount, int goldCost, int itemLevel, Rarity minimumRarity, params RecipeIngredient[] ingredients)
        {
            CraftingRecipe recipe = Asset<CraftingRecipe>("Data/Recipes", name.Replace(" ", string.Empty));
            recipe.displayName = name;
            recipe.output = output;
            recipe.outputCount = outputCount;
            recipe.goldCost = goldCost;
            recipe.outputItemLevel = itemLevel;
            recipe.minimumRarity = minimumRarity;
            recipe.ingredients.Clear();
            recipe.ingredients.AddRange(ingredients);
            data.Recipes.Add(recipe);
            return recipe;
        }

        #endregion
    }
}
