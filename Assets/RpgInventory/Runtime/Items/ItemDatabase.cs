using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory
{
    [CreateAssetMenu(menuName = "RPG Inventory/Item Database", fileName = "ItemDatabase")]
    public sealed class ItemDatabase : ScriptableObject
    {
        #region Inspector

        [Header("Content")]
        [SerializeField, Tooltip("Every item that can exist in the game.")]
        internal List<ItemDefinition> items = new List<ItemDefinition>();

        [SerializeField, Tooltip("Every rarity, in any order.")]
        internal List<Rarity> rarities = new List<Rarity>();

        [SerializeField, Tooltip("Every affix that can roll on equipment.")]
        internal List<AffixDefinition> affixes = new List<AffixDefinition>();

        #endregion

        #region State

        private Dictionary<string, ItemDefinition> itemsById;
        private Dictionary<string, Rarity> raritiesById;
        private Dictionary<string, AffixDefinition> affixesById;
        private Rarity defaultRarity;

        #endregion

        #region Properties

        public IReadOnlyList<ItemDefinition> Items => items;
        public IReadOnlyList<Rarity> Rarities => rarities;
        public IReadOnlyList<AffixDefinition> Affixes => affixes;

        public Rarity DefaultRarity
        {
            get
            {
                EnsureLookups();
                return defaultRarity;
            }
        }

        #endregion

        #region Unity Callbacks

        private void OnEnable()
        {
            Invalidate();
        }

        #endregion

        #region Public API

        public ItemDefinition GetItem(string id)
        {
            EnsureLookups();
            return id != null && itemsById.TryGetValue(id, out ItemDefinition item) ? item : null;
        }

        public Rarity GetRarity(string id)
        {
            EnsureLookups();
            return id != null && raritiesById.TryGetValue(id, out Rarity rarity) ? rarity : null;
        }

        public AffixDefinition GetAffix(string id)
        {
            EnsureLookups();
            return id != null && affixesById.TryGetValue(id, out AffixDefinition affix) ? affix : null;
        }

        public bool Resolve(ItemInstance item)
        {
            if (item == null)
            {
                return false;
            }

            ItemDefinition definition = GetItem(item.DefinitionId);
            Rarity rarity = GetRarity(item.RarityId) ?? DefaultRarity;

            if (definition == null || rarity == null || item.Count <= 0)
            {
                return false;
            }

            item.Bind(definition, rarity);

            for (int i = 0; i < item.Affixes.Count; i++)
            {
                item.Affixes[i].Bind(GetAffix(item.Affixes[i].AffixId));
            }

            return true;
        }

        public void Invalidate()
        {
            itemsById = null;
            raritiesById = null;
            affixesById = null;
            defaultRarity = null;
        }

        #endregion

        #region Private Methods

        private void EnsureLookups()
        {
            if (itemsById != null)
            {
                return;
            }

            itemsById = new Dictionary<string, ItemDefinition>();
            raritiesById = new Dictionary<string, Rarity>();
            affixesById = new Dictionary<string, AffixDefinition>();

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && !string.IsNullOrEmpty(items[i].Id))
                {
                    itemsById[items[i].Id] = items[i];
                }
            }

            for (int i = 0; i < rarities.Count; i++)
            {
                Rarity rarity = rarities[i];

                if (rarity == null)
                {
                    continue;
                }

                raritiesById[rarity.Id] = rarity;

                if (defaultRarity == null || rarity.Tier < defaultRarity.Tier)
                {
                    defaultRarity = rarity;
                }
            }

            for (int i = 0; i < affixes.Count; i++)
            {
                if (affixes[i] != null)
                {
                    affixesById[affixes[i].Id] = affixes[i];
                }
            }
        }

        #endregion
    }

    public static class ItemDatabaseValidator
    {
        #region Public API

        public static List<string> Validate(ItemDatabase database, int bagWidth, int bagHeight)
        {
            List<string> issues = new List<string>();
            HashSet<string> seen = new HashSet<string>();

            for (int i = 0; i < database.Items.Count; i++)
            {
                ItemDefinition item = database.Items[i];

                if (item == null)
                {
                    issues.Add($"Item slot {i} is empty.");
                    continue;
                }

                Validate(item, bagWidth, bagHeight, issues);

                if (!string.IsNullOrEmpty(item.Id) && !seen.Add(item.Id))
                {
                    issues.Add($"{item.name}: id '{item.Id}' is used by more than one item.");
                }
            }

            if (database.Rarities.Count == 0)
            {
                issues.Add("The database has no rarities.");
            }

            return issues;
        }

        public static void Validate(ItemDefinition item, int bagWidth, int bagHeight, List<string> issues)
        {
            if (string.IsNullOrWhiteSpace(item.Id))
            {
                issues.Add($"{item.name}: id is empty.");
            }

            bool fitsUpright = item.Width <= bagWidth && item.Height <= bagHeight;
            bool fitsRotated = item.Height <= bagWidth && item.Width <= bagHeight;

            if (!fitsUpright && !fitsRotated)
            {
                issues.Add($"{item.name}: size {item.Width}x{item.Height} cannot fit a {bagWidth}x{bagHeight} bag.");
            }

            if (item.IsStackable && item.IsEquippable)
            {
                issues.Add($"{item.name}: equippable items cannot stack.");
            }

            if (item.TwoHanded && item.SlotType != EquipSlotType.MainHand)
            {
                issues.Add($"{item.name}: only main hand items can be two-handed.");
            }

            if (item.IsConsumable && item.RestoreHealth <= 0f)
            {
                issues.Add($"{item.name}: consumable has no effect.");
            }
        }

        #endregion
    }
}
