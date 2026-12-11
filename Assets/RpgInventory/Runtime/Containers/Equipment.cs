using System;
using System.Collections.Generic;

namespace RpgInventory
{
    public sealed class Equipment
    {
        #region Constants

        public static readonly EquipSlot[] AllSlots = (EquipSlot[])Enum.GetValues(typeof(EquipSlot));

        #endregion

        #region State

        private readonly ItemInstance[] slots = new ItemInstance[AllSlots.Length];
        private readonly Dictionary<StatDefinition, float> statCache = new Dictionary<StatDefinition, float>();

        #endregion

        #region Events

        public event Action Changed;

        #endregion

        #region Queries

        public static EquipSlotType TypeOf(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.MainHand: return EquipSlotType.MainHand;
                case EquipSlot.OffHand: return EquipSlotType.OffHand;
                case EquipSlot.Head: return EquipSlotType.Head;
                case EquipSlot.Chest: return EquipSlotType.Chest;
                case EquipSlot.Hands: return EquipSlotType.Hands;
                case EquipSlot.Feet: return EquipSlotType.Feet;
                case EquipSlot.Amulet: return EquipSlotType.Amulet;
                default: return EquipSlotType.Ring;
            }
        }

        public static bool Accepts(EquipSlot slot, ItemDefinition definition)
        {
            return definition != null && definition.SlotType != EquipSlotType.None && definition.SlotType == TypeOf(slot);
        }

        public ItemInstance Get(EquipSlot slot)
        {
            return slots[(int)slot];
        }

        public bool IsBlocked(EquipSlot slot)
        {
            ItemInstance mainHand = slots[(int)EquipSlot.MainHand];
            return slot == EquipSlot.OffHand && mainHand != null && mainHand.Definition.TwoHanded;
        }

        public bool TryGetSlot(ItemInstance item, out EquipSlot slot)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (item != null && slots[i] == item)
                {
                    slot = AllSlots[i];
                    return true;
                }
            }

            slot = default;
            return false;
        }

        public bool TryFindSlot(ItemDefinition definition, out EquipSlot slot)
        {
            bool found = false;
            slot = default;

            for (int i = 0; i < AllSlots.Length; i++)
            {
                if (!Accepts(AllSlots[i], definition))
                {
                    continue;
                }

                if (slots[i] == null)
                {
                    slot = AllSlots[i];
                    return true;
                }

                if (!found)
                {
                    slot = AllSlots[i];
                    found = true;
                }
            }

            return found;
        }

        public ItemInstance GetComparable(ItemDefinition definition)
        {
            for (int i = 0; i < AllSlots.Length; i++)
            {
                if (slots[i] != null && Accepts(AllSlots[i], definition))
                {
                    return slots[i];
                }
            }

            return null;
        }

        public void GetDisplaced(ItemInstance item, EquipSlot slot, List<ItemInstance> displaced)
        {
            displaced.Clear();
            ItemInstance current = slots[(int)slot];
            ItemInstance mainHand = slots[(int)EquipSlot.MainHand];
            ItemInstance offHand = slots[(int)EquipSlot.OffHand];

            if (current != null)
            {
                displaced.Add(current);
            }

            if (slot == EquipSlot.MainHand && item.Definition.TwoHanded && offHand != null)
            {
                displaced.Add(offHand);
            }

            if (slot == EquipSlot.OffHand && mainHand != null && mainHand.Definition.TwoHanded)
            {
                displaced.Add(mainHand);
            }
        }

        public void CollectStats(Dictionary<StatDefinition, float> totals)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                {
                    slots[i].CollectStats(totals);
                }
            }
        }

        public float GetStat(StatDefinition stat)
        {
            statCache.Clear();
            CollectStats(statCache);
            return statCache.TryGetValue(stat, out float value) ? value : 0f;
        }

        #endregion

        #region Commands

        public bool Equip(ItemInstance item, EquipSlot slot, List<ItemInstance> displaced)
        {
            if (item == null || !Accepts(slot, item.Definition) || TryGetSlot(item, out _))
            {
                displaced?.Clear();
                return false;
            }

            List<ItemInstance> removed = displaced ?? new List<ItemInstance>();
            GetDisplaced(item, slot, removed);

            for (int i = 0; i < removed.Count; i++)
            {
                TryGetSlot(removed[i], out EquipSlot occupied);
                slots[(int)occupied] = null;
            }

            slots[(int)slot] = item;
            Changed?.Invoke();
            return true;
        }

        public ItemInstance Unequip(EquipSlot slot)
        {
            ItemInstance item = slots[(int)slot];

            if (item == null)
            {
                return null;
            }

            slots[(int)slot] = null;
            Changed?.Invoke();
            return item;
        }

        public void Clear()
        {
            Array.Clear(slots, 0, slots.Length);
            Changed?.Invoke();
        }

        #endregion
    }

    public static class EquipmentTransfer
    {
        #region State

        private static readonly List<ItemInstance> displaced = new List<ItemInstance>();

        #endregion

        #region Public API

        public static bool CanEquipFromGrid(GridInventory grid, Equipment equipment, ItemInstance item, EquipSlot slot)
        {
            if (item == null || !grid.Contains(item) || !Equipment.Accepts(slot, item.Definition))
            {
                return false;
            }

            grid.BeginSilent();
            GridSnapshot snapshot = grid.Capture();
            equipment.GetDisplaced(item, slot, displaced);
            bool fits = StoreDisplaced(grid, item);
            grid.Restore(snapshot);
            grid.EndSilent();
            return fits;
        }

        public static bool EquipFromGrid(GridInventory grid, Equipment equipment, ItemInstance item, EquipSlot slot)
        {
            if (item == null || !grid.Contains(item) || !Equipment.Accepts(slot, item.Definition))
            {
                return false;
            }

            GridSnapshot snapshot = grid.Capture();
            equipment.GetDisplaced(item, slot, displaced);

            if (!StoreDisplaced(grid, item))
            {
                grid.Restore(snapshot);
                return false;
            }

            return equipment.Equip(item, slot, null);
        }

        public static bool EquipFromGrid(GridInventory grid, Equipment equipment, ItemInstance item)
        {
            return item != null && equipment.TryFindSlot(item.Definition, out EquipSlot slot) && EquipFromGrid(grid, equipment, item, slot);
        }

        public static bool UnequipToGrid(Equipment equipment, EquipSlot slot, GridInventory grid)
        {
            ItemInstance item = equipment.Get(slot);

            if (item == null || !grid.CanAdd(item))
            {
                return false;
            }

            equipment.Unequip(slot);
            return grid.TryAdd(item);
        }

        public static bool UnequipToGrid(Equipment equipment, EquipSlot slot, GridInventory grid, int x, int y, bool rotated)
        {
            ItemInstance item = equipment.Get(slot);

            if (item == null || !grid.CanPlace(item, x, y, rotated))
            {
                return false;
            }

            equipment.Unequip(slot);
            return grid.Place(item, x, y, rotated);
        }

        #endregion

        #region Private Methods

        private static bool StoreDisplaced(GridInventory grid, ItemInstance item)
        {
            grid.TryGetPlacement(item, out GridPlacement origin);
            grid.Remove(item);

            for (int i = 0; i < displaced.Count; i++)
            {
                bool stored = i == 0 && (grid.Place(displaced[i], origin.X, origin.Y, false) || grid.Place(displaced[i], origin.X, origin.Y, true));

                if (!stored && !grid.TryAdd(displaced[i]))
                {
                    return false;
                }
            }

            return true;
        }

        #endregion
    }
}
