using System;
using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory
{
    public enum CraftResult
    {
        Success,
        MissingIngredients,
        NotEnoughGold,
        NoSpace,
        Invalid
    }

    public sealed class CraftingService
    {
        #region State

        private readonly ItemGenerator generator;

        #endregion

        #region Events

        public event Action<CraftingRecipe, ItemInstance> Crafted;

        #endregion

        #region Public API

        public CraftingService(ItemGenerator generator)
        {
            this.generator = generator;
        }

        public CraftResult CanCraft(CraftingRecipe recipe, GridInventory bag, Wallet wallet)
        {
            if (recipe == null || recipe.Output == null)
            {
                return CraftResult.Invalid;
            }

            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                if (CountNeeded(recipe, recipe.Ingredients[i].item) > bag.CountOf(recipe.Ingredients[i].item))
                {
                    return CraftResult.MissingIngredients;
                }
            }

            return wallet.CanAfford(recipe.GoldCost) ? CraftResult.Success : CraftResult.NotEnoughGold;
        }

        public CraftResult Craft(CraftingRecipe recipe, GridInventory bag, Wallet wallet, float magicFind, out ItemInstance result)
        {
            result = null;
            CraftResult check = CanCraft(recipe, bag, wallet);

            if (check != CraftResult.Success)
            {
                return check;
            }

            GridSnapshot snapshot = bag.Capture();

            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                bag.Consume(recipe.Ingredients[i].item, recipe.Ingredients[i].count);
            }

            ItemInstance crafted = recipe.Output.IsStackable
                ? generator.CreateStack(recipe.Output, recipe.OutputCount)
                : generator.Create(recipe.Output, recipe.OutputItemLevel, magicFind, null, recipe.MinimumRarity);

            ItemInstance survivor = FindMergeTarget(bag, crafted);

            if (!bag.TryAdd(crafted))
            {
                bag.Restore(snapshot);
                return CraftResult.NoSpace;
            }

            wallet.TrySpend(recipe.GoldCost);
            result = crafted.Count > 0 ? crafted : survivor;
            Crafted?.Invoke(recipe, result);
            return CraftResult.Success;
        }

        #endregion

        #region Private Methods

        private static int CountNeeded(CraftingRecipe recipe, ItemDefinition item)
        {
            int total = 0;

            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                if (recipe.Ingredients[i].item == item)
                {
                    total += recipe.Ingredients[i].count;
                }
            }

            return total;
        }

        private static ItemInstance FindMergeTarget(GridInventory bag, ItemInstance crafted)
        {
            for (int i = 0; i < bag.Items.Count; i++)
            {
                if (bag.Items[i].CanStackWith(crafted) && bag.Items[i].Count < bag.Items[i].Definition.MaxStack)
                {
                    return bag.Items[i];
                }
            }

            return null;
        }

        #endregion
    }
}
