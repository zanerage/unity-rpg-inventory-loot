using UnityEngine;
using UnityEngine.UIElements;

namespace RpgInventory.Demo
{
    public sealed class EquipSlotView
    {
        #region State

        private readonly ItemIcon icon;
        private readonly Label caption;
        private readonly Vector2 size;
        private readonly int cellSize;

        #endregion

        #region Properties

        public EquipSlot Slot { get; }
        public VisualElement Root { get; }
        public Vector2 Center => Root.worldBound.center;

        #endregion

        #region Public API

        public EquipSlotView(VisualElement host, EquipSlot slot, string label, Rect layout, int cellSize)
        {
            Slot = slot;
            size = layout.size;
            this.cellSize = cellSize;
            Root = new VisualElement { pickingMode = PickingMode.Ignore };
            Root.AddToClassList("slot");
            Root.style.left = layout.x;
            Root.style.top = layout.y;
            Root.style.width = layout.width;
            Root.style.height = layout.height;
            caption = new Label(label) { pickingMode = PickingMode.Ignore };
            caption.AddToClassList("slot-caption");
            icon = new ItemIcon();
            icon.AddToClassList("slot-icon");
            Root.Add(caption);
            Root.Add(icon);
            host.Add(Root);
        }

        public bool Contains(Vector2 panelPosition)
        {
            return Root.worldBound.Contains(panelPosition);
        }

        public void Refresh(ItemInstance item, bool blocked, bool dragged)
        {
            Root.EnableInClassList("slot--blocked", blocked);
            Root.EnableInClassList("slot--filled", item != null);
            caption.style.display = item == null ? DisplayStyle.Flex : DisplayStyle.None;
            icon.style.display = item == null ? DisplayStyle.None : DisplayStyle.Flex;
            icon.style.opacity = dragged ? 0.25f : 1f;
            Color border = item != null ? item.Rarity.Color : new Color(1f, 1f, 1f, 0.12f);
            Root.style.borderTopColor = border;
            Root.style.borderBottomColor = border;
            Root.style.borderLeftColor = border;
            Root.style.borderRightColor = border;

            if (item == null)
            {
                Root.style.backgroundColor = new Color(0f, 0f, 0f, 0.28f);
                return;
            }

            Color rarity = item.Rarity.Color;
            Root.style.backgroundColor = new Color(rarity.r * 0.25f, rarity.g * 0.25f, rarity.b * 0.25f, 0.55f);
            float width = item.Definition.Width * cellSize;
            float height = item.Definition.Height * cellSize;
            float scale = Mathf.Min((size.x - 10f) / width, (size.y - 10f) / height, 1.15f);
            icon.style.width = width * scale;
            icon.style.height = height * scale;
            icon.style.left = (size.x - width * scale) * 0.5f - 1f;
            icon.style.top = (size.y - height * scale) * 0.5f - 1f;
            icon.Set(item.Definition, false);
        }

        public void SetAccepting(bool accepting)
        {
            Root.EnableInClassList("slot--accepting", accepting);
        }

        public void SetPreview(bool visible, bool valid)
        {
            Root.EnableInClassList("slot--valid", visible && valid);
            Root.EnableInClassList("slot--invalid", visible && !valid);
        }

        #endregion
    }
}
