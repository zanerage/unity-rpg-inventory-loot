using System;
using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory
{
    [Serializable]
    public struct RecipeIngredient
    {
        #region Inspector

        [Tooltip("Item consumed by the recipe.")]
        public ItemDefinition item;

        [Min(1), Tooltip("How many units are consumed.")]
        public int count;

        #endregion

        #region Public API

        public RecipeIngredient(ItemDefinition item, int count)
        {
            this.item = item;
            this.count = count;
        }

        #endregion
    }

    [CreateAssetMenu(menuName = "RPG Inventory/Crafting Recipe", fileName = "Recipe")]
    public sealed class CraftingRecipe : ScriptableObject
    {
        #region Inspector

        [Header("Identity")]
        [SerializeField, Tooltip("Name shown in the crafting panel.")]
        internal string displayName = "Recipe";

        [Header("Cost")]
        [SerializeField, Tooltip("Items consumed from the bag.")]
        internal List<RecipeIngredient> ingredients = new List<RecipeIngredient>();

        [SerializeField, Min(0), Tooltip("Gold spent on every craft.")]
        internal int goldCost;

        [Header("Result")]
        [SerializeField, Tooltip("Item produced by the recipe.")]
        internal ItemDefinition output;

        [SerializeField, Min(1), Tooltip("Units produced. Only used for stackable outputs.")]
        internal int outputCount = 1;

        [SerializeField, Min(1), Tooltip("Item level used when rolling affixes on crafted equipment.")]
        internal int outputItemLevel = 1;

        [SerializeField, Tooltip("Lowest rarity crafted equipment can roll. Empty allows any rarity.")]
        internal Rarity minimumRarity;

        #endregion

        #region Properties

        public string DisplayName => displayName;
        public IReadOnlyList<RecipeIngredient> Ingredients => ingredients;
        public int GoldCost => goldCost;
        public ItemDefinition Output => output;
        public int OutputCount => outputCount;
        public int OutputItemLevel => outputItemLevel;
        public Rarity MinimumRarity => minimumRarity;

        #endregion
    }
}
