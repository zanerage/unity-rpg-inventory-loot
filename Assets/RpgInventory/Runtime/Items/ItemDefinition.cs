using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory
{
    [CreateAssetMenu(menuName = "RPG Inventory/Item Definition", fileName = "Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        #region Inspector

        [Header("Identity")]
        [SerializeField, Tooltip("Unique id written to save files. Never change it after release.")]
        internal string id = "item";

        [SerializeField, Tooltip("Name shown in tooltips and used as the base of generated names.")]
        internal string displayName = "Item";

        [SerializeField, TextArea, Tooltip("Flavor text shown at the bottom of the tooltip.")]
        internal string description;

        [SerializeField, Tooltip("Category used by affix pools and filters.")]
        internal ItemCategory category = ItemCategory.Material;

        [Header("Icon")]
        [SerializeField, Tooltip("Vector shape drawn as the item icon.")]
        internal IconShape icon = IconShape.Ore;

        [SerializeField, Tooltip("Main color of the icon and the ground model.")]
        internal Color iconColor = Color.white;

        [Header("Grid")]
        [SerializeField, Min(1), Tooltip("Cells the item covers horizontally.")]
        internal int width = 1;

        [SerializeField, Min(1), Tooltip("Cells the item covers vertically.")]
        internal int height = 1;

        [SerializeField, Min(1), Tooltip("Largest stack size. One means the item does not stack.")]
        internal int maxStack = 1;

        [Header("Equipment")]
        [SerializeField, Tooltip("Slot type the item goes in. None means it cannot be equipped.")]
        internal EquipSlotType equipSlot = EquipSlotType.None;

        [SerializeField, Tooltip("Two-handed weapons also block the off hand.")]
        internal bool twoHanded;

        [SerializeField, Tooltip("Stats granted while equipped, before rarity scaling and affixes.")]
        internal List<StatValue> baseStats = new List<StatValue>();

        [Header("Use")]
        [SerializeField, Min(0f), Tooltip("Health restored when a consumable is used.")]
        internal float restoreHealth;

        [Header("Economy")]
        [SerializeField, Min(0), Tooltip("Gold value of one unit at common rarity.")]
        internal int baseValue = 1;

        #endregion

        #region Properties

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public ItemCategory Category => category;
        public IconShape Icon => icon;
        public Color IconColor => iconColor;
        public int Width => width;
        public int Height => height;
        public int MaxStack => maxStack;
        public EquipSlotType SlotType => equipSlot;
        public bool TwoHanded => twoHanded;
        public IReadOnlyList<StatValue> BaseStats => baseStats;
        public float RestoreHealth => restoreHealth;
        public int BaseValue => baseValue;
        public bool IsStackable => maxStack > 1;
        public bool IsEquippable => equipSlot != EquipSlotType.None;
        public bool IsConsumable => category == ItemCategory.Consumable;

        #endregion
    }
}
