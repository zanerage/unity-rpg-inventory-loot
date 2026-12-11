using System;
using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory
{
    public readonly struct GridPlacement
    {
        public readonly ItemInstance Item;
        public readonly int X;
        public readonly int Y;
        public readonly bool Rotated;

        public int Width => Rotated ? Item.Definition.Height : Item.Definition.Width;
        public int Height => Rotated ? Item.Definition.Width : Item.Definition.Height;

        public GridPlacement(ItemInstance item, int x, int y, bool rotated)
        {
            Item = item;
            X = x;
            Y = y;
            Rotated = rotated;
        }
    }

    public sealed class GridSnapshot
    {
        internal readonly List<GridPlacement> Placements = new List<GridPlacement>();
        internal readonly List<int> Counts = new List<int>();
    }

    public sealed class GridInventory
    {
        #region State

        private readonly ItemInstance[,] cells;
        private readonly Dictionary<ItemInstance, GridPlacement> placements = new Dictionary<ItemInstance, GridPlacement>();
        private readonly List<ItemInstance> items = new List<ItemInstance>();
        private int batchDepth;
        private int silentDepth;
        private bool changedInBatch;

        #endregion

        #region Events

        public event Action Changed;

        #endregion

        #region Properties

        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<ItemInstance> Items => items;

        public int FreeCells
        {
            get
            {
                int free = 0;

                for (int y = 0; y < Height; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        if (cells[x, y] == null)
                        {
                            free++;
                        }
                    }
                }

                return free;
            }
        }

        #endregion

        #region Queries

        public GridInventory(int width, int height)
        {
            Width = Mathf.Max(1, width);
            Height = Mathf.Max(1, height);
            cells = new ItemInstance[Width, Height];
        }

        public static void GetSize(ItemInstance item, bool rotated, out int width, out int height)
        {
            width = rotated ? item.Definition.Height : item.Definition.Width;
            height = rotated ? item.Definition.Width : item.Definition.Height;
        }

        public bool Contains(ItemInstance item)
        {
            return item != null && placements.ContainsKey(item);
        }

        public bool TryGetPlacement(ItemInstance item, out GridPlacement placement)
        {
            if (item == null)
            {
                placement = default;
                return false;
            }

            return placements.TryGetValue(item, out placement);
        }

        public ItemInstance GetAt(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height ? cells[x, y] : null;
        }

        public bool IsInside(ItemInstance item, int x, int y, bool rotated)
        {
            GetSize(item, rotated, out int width, out int height);
            return x >= 0 && y >= 0 && x + width <= Width && y + height <= Height;
        }

        public bool CanPlace(ItemInstance item, int x, int y, bool rotated, ItemInstance ignore = null)
        {
            if (item == null || !IsInside(item, x, y, rotated))
            {
                return false;
            }

            GetSize(item, rotated, out int width, out int height);

            for (int cy = y; cy < y + height; cy++)
            {
                for (int cx = x; cx < x + width; cx++)
                {
                    ItemInstance occupant = cells[cx, cy];

                    if (occupant != null && occupant != ignore && occupant != item)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public int GetOverlaps(ItemInstance item, int x, int y, bool rotated, List<ItemInstance> results, ItemInstance ignore = null)
        {
            results.Clear();

            if (item == null || !IsInside(item, x, y, rotated))
            {
                return -1;
            }

            GetSize(item, rotated, out int width, out int height);

            for (int cy = y; cy < y + height; cy++)
            {
                for (int cx = x; cx < x + width; cx++)
                {
                    ItemInstance occupant = cells[cx, cy];

                    if (occupant != null && occupant != ignore && occupant != item && !results.Contains(occupant))
                    {
                        results.Add(occupant);
                    }
                }
            }

            return results.Count;
        }

        public bool TryFindSpace(ItemInstance item, out int x, out int y, out bool rotated)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                rotated = pass == 1;

                if (rotated && item.Definition.Width == item.Definition.Height)
                {
                    break;
                }

                for (int cy = 0; cy < Height; cy++)
                {
                    for (int cx = 0; cx < Width; cx++)
                    {
                        if (CanPlace(item, cx, cy, rotated))
                        {
                            x = cx;
                            y = cy;
                            return true;
                        }
                    }
                }
            }

            x = 0;
            y = 0;
            rotated = false;
            return false;
        }

        public int CountOf(ItemDefinition definition)
        {
            int total = 0;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Definition == definition)
                {
                    total += items[i].Count;
                }
            }

            return total;
        }

        #endregion

        #region Commands

        public bool Place(ItemInstance item, int x, int y, bool rotated)
        {
            if (item == null || placements.ContainsKey(item) || !CanPlace(item, x, y, rotated))
            {
                return false;
            }

            Write(new GridPlacement(item, x, y, rotated), item);
            placements.Add(item, new GridPlacement(item, x, y, rotated));
            items.Add(item);
            NotifyChanged();
            return true;
        }

        public bool Remove(ItemInstance item)
        {
            if (item == null || !placements.TryGetValue(item, out GridPlacement placement))
            {
                return false;
            }

            Write(placement, null);
            placements.Remove(item);
            items.Remove(item);
            NotifyChanged();
            return true;
        }

        public bool Move(ItemInstance item, int x, int y, bool rotated)
        {
            if (item == null || !placements.TryGetValue(item, out GridPlacement placement) || !CanPlace(item, x, y, rotated, item))
            {
                return false;
            }

            Write(placement, null);
            GridPlacement moved = new GridPlacement(item, x, y, rotated);
            Write(moved, item);
            placements[item] = moved;
            NotifyChanged();
            return true;
        }

        public bool TryAdd(ItemInstance item)
        {
            if (item == null || placements.ContainsKey(item))
            {
                return false;
            }

            BeginBatch();
            MergeIntoExisting(item);
            bool placed = item.Count == 0;

            if (!placed && TryFindSpace(item, out int x, out int y, out bool rotated))
            {
                placed = Place(item, x, y, rotated);
            }

            EndBatch();
            return placed;
        }

        public bool CanAdd(ItemInstance item)
        {
            if (item == null)
            {
                return false;
            }

            if (TryFindSpace(item, out _, out _, out _))
            {
                return true;
            }

            int room = 0;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].CanStackWith(item))
                {
                    room += items[i].Definition.MaxStack - items[i].Count;
                }
            }

            return room >= item.Count;
        }

        public int MergeIntoExisting(ItemInstance source)
        {
            int moved = 0;

            for (int i = 0; i < items.Count && source.Count > 0; i++)
            {
                moved += Merge(items[i], source);
            }

            return moved;
        }

        public int Merge(ItemInstance target, ItemInstance source)
        {
            if (target == null || source == null || !target.CanStackWith(source))
            {
                return 0;
            }

            int amount = Mathf.Min(target.Definition.MaxStack - target.Count, source.Count);

            if (amount <= 0)
            {
                return 0;
            }

            target.SetCount(target.Count + amount);
            source.SetCount(source.Count - amount);

            if (source.Count == 0 && placements.ContainsKey(source))
            {
                Remove(source);
            }
            else
            {
                NotifyChanged();
            }

            return amount;
        }

        public ItemInstance Split(ItemInstance item, int amount)
        {
            if (item == null || !placements.ContainsKey(item) || amount <= 0 || amount >= item.Count)
            {
                return null;
            }

            ItemInstance part = item.SplitOff(amount);

            if (TryFindSpace(part, out int x, out int y, out bool rotated))
            {
                Place(part, x, y, rotated);
                return part;
            }

            item.SetCount(item.Count + amount);
            return null;
        }

        public bool Take(ItemInstance item, int amount)
        {
            if (item == null || !placements.ContainsKey(item) || amount <= 0 || amount > item.Count)
            {
                return false;
            }

            item.SetCount(item.Count - amount);

            if (item.Count == 0)
            {
                Remove(item);
            }
            else
            {
                NotifyChanged();
            }

            return true;
        }

        public bool Consume(ItemDefinition definition, int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (CountOf(definition) < amount)
            {
                return false;
            }

            BeginBatch();

            for (int i = items.Count - 1; i >= 0 && amount > 0; i--)
            {
                ItemInstance item = items[i];

                if (item.Definition != definition)
                {
                    continue;
                }

                int taken = Mathf.Min(item.Count, amount);
                amount -= taken;
                item.SetCount(item.Count - taken);

                if (item.Count == 0)
                {
                    Remove(item);
                }
                else
                {
                    NotifyChanged();
                }
            }

            EndBatch();
            return true;
        }

        public void Sort()
        {
            List<ItemInstance> sorted = new List<ItemInstance>(items);
            sorted.Sort(CompareForSort);
            GridSnapshot snapshot = Capture();
            BeginBatch();
            ClearInternal();
            bool success = true;

            for (int i = 0; i < sorted.Count && success; i++)
            {
                success = TryFindSpace(sorted[i], out int x, out int y, out bool rotated) && Place(sorted[i], x, y, rotated);
            }

            if (!success)
            {
                Restore(snapshot);
            }

            EndBatch();
        }

        public void Clear()
        {
            ClearInternal();
            NotifyChanged();
        }

        public GridSnapshot Capture()
        {
            GridSnapshot snapshot = new GridSnapshot();

            for (int i = 0; i < items.Count; i++)
            {
                snapshot.Placements.Add(placements[items[i]]);
                snapshot.Counts.Add(items[i].Count);
            }

            return snapshot;
        }

        public void Restore(GridSnapshot snapshot)
        {
            BeginBatch();
            ClearInternal();

            for (int i = 0; i < snapshot.Placements.Count; i++)
            {
                GridPlacement placement = snapshot.Placements[i];
                placement.Item.SetCount(snapshot.Counts[i]);
                Place(placement.Item, placement.X, placement.Y, placement.Rotated);
            }

            changedInBatch = true;
            EndBatch();
        }

        #endregion

        #region Internal API

        internal void RaiseChanged()
        {
            NotifyChanged();
        }

        internal void BeginSilent()
        {
            silentDepth++;
        }

        internal void EndSilent()
        {
            silentDepth--;
            changedInBatch = false;
        }

        #endregion

        #region Private Methods

        private static int CompareForSort(ItemInstance a, ItemInstance b)
        {
            int areaA = a.Definition.Width * a.Definition.Height;
            int areaB = b.Definition.Width * b.Definition.Height;

            if (areaA != areaB)
            {
                return areaB.CompareTo(areaA);
            }

            int category = a.Definition.Category.CompareTo(b.Definition.Category);
            return category != 0 ? category : string.CompareOrdinal(a.Definition.Id, b.Definition.Id);
        }

        private void Write(GridPlacement placement, ItemInstance value)
        {
            for (int cy = placement.Y; cy < placement.Y + placement.Height; cy++)
            {
                for (int cx = placement.X; cx < placement.X + placement.Width; cx++)
                {
                    cells[cx, cy] = value;
                }
            }
        }

        private void ClearInternal()
        {
            Array.Clear(cells, 0, cells.Length);
            placements.Clear();
            items.Clear();
        }

        private void BeginBatch()
        {
            batchDepth++;
        }

        private void EndBatch()
        {
            batchDepth--;

            if (batchDepth == 0 && changedInBatch)
            {
                changedInBatch = false;

                if (silentDepth == 0)
                {
                    Changed?.Invoke();
                }
            }
        }

        private void NotifyChanged()
        {
            if (batchDepth > 0)
            {
                changedInBatch = true;
                return;
            }

            if (silentDepth == 0)
            {
                Changed?.Invoke();
            }
        }

        #endregion
    }
}
