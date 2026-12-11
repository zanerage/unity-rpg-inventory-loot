using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory.Tests
{
    internal sealed class TestWorld
    {
        #region State

        private readonly List<Object> created = new List<Object>();

        #endregion

        #region Content

        public readonly ItemDatabase Database;
        public readonly StatDefinition Damage;
        public readonly StatDefinition Armor;
        public readonly StatDefinition Health;
        public readonly Rarity Common;
        public readonly Rarity Magic;
        public readonly Rarity Rare;
        public readonly ItemDefinition Sword;
        public readonly ItemDefinition Greataxe;
        public readonly ItemDefinition Shield;
        public readonly ItemDefinition Helm;
        public readonly ItemDefinition Ring;
        public readonly ItemDefinition Ore;
        public readonly ItemDefinition Ingot;
        public readonly ItemDefinition Potion;
        public readonly ItemDefinition Plank;
        public readonly AffixDefinition Sharp;
        public readonly AffixDefinition Sturdy;
        public readonly AffixDefinition OfTheBear;
        public readonly AffixDefinition OfTheWolf;

        #endregion

        #region Public API

        public TestWorld()
        {
            Database = Make<ItemDatabase>();
            Damage = NewStat("Damage");
            Armor = NewStat("Armor");
            Health = NewStat("Health");
            Common = NewRarity("common", 0, 70f, 0, 0, 1f, 1f);
            Magic = NewRarity("magic", 1, 25f, 1, 2, 1.5f, 2f);
            Rare = NewRarity("rare", 2, 5f, 3, 4, 2f, 4f);
            Sword = NewItem("sword", "Longsword", ItemCategory.Weapon, 1, 3, 1, EquipSlotType.MainHand, false, 20);
            Sword.baseStats.Add(new StatValue(Damage, 10f));
            Greataxe = NewItem("greataxe", "Greataxe", ItemCategory.Weapon, 2, 3, 1, EquipSlotType.MainHand, true, 40);
            Greataxe.baseStats.Add(new StatValue(Damage, 18f));
            Shield = NewItem("shield", "Shield", ItemCategory.Shield, 2, 2, 1, EquipSlotType.OffHand, false, 15);
            Shield.baseStats.Add(new StatValue(Armor, 8f));
            Helm = NewItem("helm", "Helm", ItemCategory.Helmet, 2, 2, 1, EquipSlotType.Head, false, 12);
            Helm.baseStats.Add(new StatValue(Armor, 4f));
            Ring = NewItem("ring", "Ring", ItemCategory.Ring, 1, 1, 1, EquipSlotType.Ring, false, 30);
            Ore = NewItem("ore", "Iron Ore", ItemCategory.Material, 1, 1, 20, EquipSlotType.None, false, 2);
            Ingot = NewItem("ingot", "Iron Ingot", ItemCategory.Material, 1, 1, 20, EquipSlotType.None, false, 6);
            Potion = NewItem("potion", "Potion", ItemCategory.Consumable, 1, 1, 5, EquipSlotType.None, false, 10);
            Potion.restoreHealth = 40f;
            Plank = NewItem("plank", "Plank", ItemCategory.Material, 1, 2, 10, EquipSlotType.None, false, 3);
            Sharp = NewAffix("sharp", AffixKind.Prefix, "Sharp", Damage, ItemCategory.Weapon);
            Sharp.tiers.Add(new AffixTier(1, 1f, 3f));
            Sharp.tiers.Add(new AffixTier(10, 5f, 8f));
            Sturdy = NewAffix("sturdy", AffixKind.Prefix, "Sturdy", Armor, ItemCategory.Shield, ItemCategory.Helmet);
            Sturdy.tiers.Add(new AffixTier(1, 1f, 4f));
            OfTheBear = NewAffix("bear", AffixKind.Suffix, "of the Bear", Health);
            OfTheBear.tiers.Add(new AffixTier(1, 5f, 10f));
            OfTheWolf = NewAffix("wolf", AffixKind.Suffix, "of the Wolf", Damage, ItemCategory.Weapon, ItemCategory.Ring);
            OfTheWolf.tiers.Add(new AffixTier(1, 1f, 2f));
            Database.Invalidate();
        }

        public T Make<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            created.Add(asset);
            return asset;
        }

        public StatDefinition NewStat(string displayName)
        {
            StatDefinition stat = Make<StatDefinition>();
            stat.name = displayName;
            stat.displayName = displayName;
            return stat;
        }

        public Rarity NewRarity(string id, int tier, float weight, int minAffixes, int maxAffixes, float statMultiplier, float valueMultiplier)
        {
            Rarity rarity = Make<Rarity>();
            rarity.name = id;
            rarity.id = id;
            rarity.displayName = id;
            rarity.tier = tier;
            rarity.weight = weight;
            rarity.minAffixes = minAffixes;
            rarity.maxAffixes = maxAffixes;
            rarity.statMultiplier = statMultiplier;
            rarity.valueMultiplier = valueMultiplier;
            Database.rarities.Add(rarity);
            Database.Invalidate();
            return rarity;
        }

        public ItemDefinition NewItem(string id, string displayName, ItemCategory category, int width, int height, int maxStack, EquipSlotType slot, bool twoHanded, int value)
        {
            ItemDefinition item = Make<ItemDefinition>();
            item.name = displayName;
            item.id = id;
            item.displayName = displayName;
            item.category = category;
            item.width = width;
            item.height = height;
            item.maxStack = maxStack;
            item.equipSlot = slot;
            item.twoHanded = twoHanded;
            item.baseValue = value;
            Database.items.Add(item);
            Database.Invalidate();
            return item;
        }

        public AffixDefinition NewAffix(string id, AffixKind kind, string label, StatDefinition stat, params ItemCategory[] categories)
        {
            AffixDefinition affix = Make<AffixDefinition>();
            affix.name = id;
            affix.id = id;
            affix.kind = kind;
            affix.label = label;
            affix.stat = stat;
            affix.allowedCategories.AddRange(categories);
            Database.affixes.Add(affix);
            Database.Invalidate();
            return affix;
        }

        public LootTable NewTable(int minRolls, int maxRolls, float nothingWeight, params LootEntry[] entries)
        {
            LootTable table = Make<LootTable>();
            table.minRolls = minRolls;
            table.maxRolls = maxRolls;
            table.nothingWeight = nothingWeight;
            table.entries.AddRange(entries);
            return table;
        }

        public CraftingRecipe NewRecipe(ItemDefinition output, int outputCount, int goldCost, params RecipeIngredient[] ingredients)
        {
            CraftingRecipe recipe = Make<CraftingRecipe>();
            recipe.output = output;
            recipe.outputCount = outputCount;
            recipe.goldCost = goldCost;
            recipe.ingredients.AddRange(ingredients);
            return recipe;
        }

        public ItemInstance Item(ItemDefinition definition, Rarity rarity = null, int itemLevel = 1)
        {
            return new ItemInstance(definition, rarity != null ? rarity : Common, itemLevel);
        }

        public ItemInstance Stack(ItemDefinition definition, int count)
        {
            return new ItemInstance(definition, Common, 1, count);
        }

        public ItemGenerator Generator(int seed)
        {
            return new ItemGenerator(Database, new SeededRandomSource(seed));
        }

        public void Dispose()
        {
            for (int i = 0; i < created.Count; i++)
            {
                Object.DestroyImmediate(created[i]);
            }

            created.Clear();
        }

        #endregion
    }
}
