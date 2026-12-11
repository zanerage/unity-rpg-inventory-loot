using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RpgInventory.Demo
{
    public sealed class CraftingPanel
    {
        #region State

        private readonly VisualElement host;
        private readonly GameSession session;
        private readonly Dictionary<CraftingRecipe, Button> buttons = new Dictionary<CraftingRecipe, Button>();

        #endregion

        #region Public API

        public CraftingPanel(VisualElement host, GameSession session)
        {
            this.host = host;
            this.session = session;
        }

        public void Refresh()
        {
            host.Clear();
            buttons.Clear();
            IReadOnlyList<CraftingRecipe> recipes = session.Recipes;

            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i] != null && recipes[i].Output != null)
                {
                    host.Add(CreateRow(recipes[i]));
                }
            }
        }

        public bool TryGetButtonCenter(CraftingRecipe recipe, out Vector2 center)
        {
            if (buttons.TryGetValue(recipe, out Button button))
            {
                center = button.worldBound.center;
                return true;
            }

            center = default;
            return false;
        }

        #endregion

        #region Private Methods

        private VisualElement CreateRow(CraftingRecipe recipe)
        {
            GridInventory bag = session.Profile.Bag;
            CraftResult state = session.Crafting.CanCraft(recipe, bag, session.Profile.Wallet);
            VisualElement row = new VisualElement();
            row.AddToClassList("recipe");
            row.EnableInClassList("recipe--ready", state == CraftResult.Success);

            VisualElement iconBox = new VisualElement();
            iconBox.AddToClassList("recipe-icon");
            ItemIcon icon = new ItemIcon();
            float aspect = recipe.Output.Width / (float)recipe.Output.Height;
            icon.style.width = aspect >= 1f ? 44f : 44f * aspect;
            icon.style.height = aspect >= 1f ? 44f / aspect : 44f;
            icon.Set(recipe.Output, false);
            iconBox.Add(icon);
            row.Add(iconBox);

            VisualElement info = new VisualElement();
            info.AddToClassList("recipe-info");
            string title = recipe.OutputCount > 1 ? $"{recipe.DisplayName} x{recipe.OutputCount}" : recipe.DisplayName;
            Label name = new Label(title);
            name.AddToClassList("recipe-name");

            if (recipe.MinimumRarity != null)
            {
                name.style.color = recipe.MinimumRarity.Color;
            }

            info.Add(name);
            VisualElement costs = new VisualElement();
            costs.AddToClassList("recipe-costs");

            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                RecipeIngredient ingredient = recipe.Ingredients[i];

                if (ingredient.item == null)
                {
                    continue;
                }

                int owned = bag.CountOf(ingredient.item);
                Label cost = new Label($"{ingredient.item.DisplayName} {Mathf.Min(owned, ingredient.count)}/{ingredient.count}");
                cost.AddToClassList("recipe-cost");
                cost.AddToClassList(owned >= ingredient.count ? "recipe-cost--met" : "recipe-cost--missing");
                costs.Add(cost);
            }

            if (recipe.GoldCost > 0)
            {
                Label gold = new Label($"{recipe.GoldCost} gold");
                gold.AddToClassList("recipe-cost");
                gold.AddToClassList(session.Profile.Wallet.CanAfford(recipe.GoldCost) ? "recipe-cost--gold" : "recipe-cost--missing");
                costs.Add(gold);
            }

            info.Add(costs);
            row.Add(info);

            Button craft = new Button(() => session.Craft(recipe)) { text = "Craft" };
            craft.AddToClassList("craft-button");
            craft.SetEnabled(state == CraftResult.Success);
            buttons[recipe] = craft;
            row.Add(craft);
            return row;
        }

        #endregion
    }
}
