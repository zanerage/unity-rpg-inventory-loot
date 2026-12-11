using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RpgInventory.Demo
{
    public sealed class ItemTooltip
    {
        #region State

        private readonly VisualElement root;
        private readonly VisualElement bounds;
        private readonly Dictionary<StatDefinition, float> itemStats = new Dictionary<StatDefinition, float>();
        private readonly Dictionary<StatDefinition, float> otherStats = new Dictionary<StatDefinition, float>();
        private readonly List<StatDefinition> statOrder = new List<StatDefinition>();
        private Rect anchor;

        #endregion

        #region Properties

        public ItemInstance Item { get; private set; }
        public bool IsVisible => Item != null;

        #endregion

        #region Public API

        public ItemTooltip(VisualElement root, VisualElement bounds)
        {
            this.root = root;
            this.bounds = bounds;
            root.pickingMode = PickingMode.Ignore;
            root.style.display = DisplayStyle.None;
            root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        public void Show(ItemInstance item, Rect anchorRect, ItemInstance equipped, bool isEquipped, string priceLine, string hint)
        {
            Item = item;
            anchor = anchorRect;
            root.Clear();
            Color rarity = item.Rarity.Color;
            root.style.borderTopColor = rarity;
            root.style.borderBottomColor = rarity;
            root.style.borderLeftColor = rarity;
            root.style.borderRightColor = rarity;

            Label title = Line(item.Count > 1 ? $"{item.DisplayName} x{item.Count}" : item.DisplayName, "tooltip-title");
            title.style.color = rarity;
            string kind = item.Definition.IsEquippable
                ? $"{item.Rarity.DisplayName} {Describe(item.Definition)}  ·  Item level {item.ItemLevel}"
                : Describe(item.Definition);
            Line(kind, "tooltip-kind");

            IReadOnlyList<StatValue> baseStats = item.Definition.BaseStats;

            for (int i = 0; i < baseStats.Count; i++)
            {
                if (baseStats[i].stat != null)
                {
                    float value = Mathf.Round(baseStats[i].value * item.Rarity.StatMultiplier);
                    Line($"{baseStats[i].stat.Format(value)} {baseStats[i].stat.DisplayName}", "tooltip-base");
                }
            }

            if (item.Definition.IsConsumable)
            {
                Line($"Restores {item.Definition.RestoreHealth:0} health", "tooltip-base");
            }

            if (item.Affixes.Count > 0)
            {
                Divider();
            }

            for (int i = 0; i < item.Affixes.Count; i++)
            {
                AffixDefinition affix = item.Affixes[i].Definition;

                if (affix != null && affix.Stat != null)
                {
                    Line($"{affix.Stat.FormatSigned(item.Affixes[i].Value)} {affix.Stat.DisplayName}", "tooltip-affix");
                }
            }

            if (item.Definition.IsEquippable && !isEquipped)
            {
                Divider();
                AddComparison(item, equipped);
            }

            if (!string.IsNullOrEmpty(item.Definition.Description))
            {
                Divider();
                Line(item.Definition.Description, "tooltip-flavor");
            }

            Divider();
            Line(priceLine, "tooltip-price");

            if (!string.IsNullOrEmpty(hint))
            {
                Line(hint, "tooltip-hint");
            }

            root.style.display = DisplayStyle.Flex;
            Reposition();
        }

        public void Hide()
        {
            Item = null;
            root.style.display = DisplayStyle.None;
        }

        #endregion

        #region Private Methods

        private static string Describe(ItemDefinition definition)
        {
            if (definition.TwoHanded)
            {
                return "Two-Handed " + definition.Category;
            }

            return definition.Category.ToString();
        }

        private void AddComparison(ItemInstance item, ItemInstance equipped)
        {
            if (equipped == null)
            {
                Line("Nothing equipped in this slot", "tooltip-compare-title");
                return;
            }

            Line($"Compared to {equipped.DisplayName}", "tooltip-compare-title");
            itemStats.Clear();
            otherStats.Clear();
            statOrder.Clear();
            item.CollectStats(itemStats);
            equipped.CollectStats(otherStats);

            foreach (KeyValuePair<StatDefinition, float> pair in itemStats)
            {
                statOrder.Add(pair.Key);
            }

            foreach (KeyValuePair<StatDefinition, float> pair in otherStats)
            {
                if (!itemStats.ContainsKey(pair.Key))
                {
                    statOrder.Add(pair.Key);
                }
            }

            statOrder.Sort((a, b) => a.Order.CompareTo(b.Order));
            bool anyDifference = false;

            for (int i = 0; i < statOrder.Count; i++)
            {
                itemStats.TryGetValue(statOrder[i], out float mine);
                otherStats.TryGetValue(statOrder[i], out float theirs);
                float delta = mine - theirs;

                if (Mathf.Abs(delta) < 0.05f)
                {
                    continue;
                }

                anyDifference = true;
                Line($"{statOrder[i].FormatSigned(delta)} {statOrder[i].DisplayName}", delta > 0f ? "tooltip-better" : "tooltip-worse");
            }

            if (!anyDifference)
            {
                Line("No difference", "tooltip-kind");
            }
        }

        private Label Line(string text, string className)
        {
            Label label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("tooltip-line");
            label.AddToClassList(className);
            root.Add(label);
            return label;
        }

        private void Divider()
        {
            VisualElement divider = new VisualElement { pickingMode = PickingMode.Ignore };
            divider.AddToClassList("tooltip-divider");
            root.Add(divider);
        }

        private void OnGeometryChanged(GeometryChangedEvent geometryEvent)
        {
            Reposition();
        }

        private void Reposition()
        {
            Rect area = bounds.worldBound;
            float width = root.resolvedStyle.width;
            float height = root.resolvedStyle.height;

            if (float.IsNaN(width) || width < 1f)
            {
                width = 290f;
            }

            if (float.IsNaN(height) || height < 1f)
            {
                height = 200f;
            }

            float left = anchor.xMax + 10f;

            if (left + width > area.xMax - 8f)
            {
                left = anchor.xMin - width - 10f;
            }

            float top = Mathf.Clamp(anchor.yMin, area.yMin + 8f, Mathf.Max(area.yMin + 8f, area.yMax - height - 8f));
            root.style.left = Mathf.Max(area.xMin + 8f, left);
            root.style.top = top;
        }

        #endregion
    }
}
