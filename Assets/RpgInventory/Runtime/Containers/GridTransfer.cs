using System.Collections.Generic;

namespace RpgInventory
{
    public enum TransferResult
    {
        Failed,
        Moved,
        Merged,
        Swapped
    }

    public static class GridTransfer
    {
        #region State

        private static readonly List<ItemInstance> overlaps = new List<ItemInstance>();

        #endregion

        #region Public API

        public static TransferResult Preview(GridInventory source, GridInventory target, ItemInstance item, int x, int y, bool rotated)
        {
            if (item == null || !source.TryGetPlacement(item, out GridPlacement origin))
            {
                return TransferResult.Failed;
            }

            ItemInstance occupant = target.GetAt(x, y);

            if (occupant != null && occupant.CanStackWith(item) && occupant.Count < occupant.Definition.MaxStack)
            {
                return TransferResult.Merged;
            }

            int count = target.GetOverlaps(item, x, y, rotated, overlaps, source == target ? item : null);

            if (count == 0)
            {
                return TransferResult.Moved;
            }

            if (count != 1)
            {
                return TransferResult.Failed;
            }

            return CanSwapBack(source, target, item, overlaps[0], origin, x, y, rotated) ? TransferResult.Swapped : TransferResult.Failed;
        }

        public static TransferResult Move(GridInventory source, GridInventory target, ItemInstance item, int x, int y, bool rotated)
        {
            TransferResult preview = Preview(source, target, item, x, y, rotated);

            switch (preview)
            {
                case TransferResult.Merged:
                    MergeAcross(source, target, target.GetAt(x, y), item);
                    return TransferResult.Merged;
                case TransferResult.Moved:
                    return Relocate(source, target, item, x, y, rotated) ? TransferResult.Moved : TransferResult.Failed;
                case TransferResult.Swapped:
                    return Swap(source, target, item, x, y, rotated) ? TransferResult.Swapped : TransferResult.Failed;
                default:
                    return TransferResult.Failed;
            }
        }

        public static bool MoveAnywhere(GridInventory source, GridInventory target, ItemInstance item)
        {
            if (item == null || source == target || !source.Contains(item) || !target.CanAdd(item))
            {
                return false;
            }

            source.Remove(item);
            target.TryAdd(item);
            return true;
        }

        #endregion

        #region Private Methods

        private static void MergeAcross(GridInventory source, GridInventory target, ItemInstance occupant, ItemInstance item)
        {
            int amount = System.Math.Min(occupant.Definition.MaxStack - occupant.Count, item.Count);
            occupant.SetCount(occupant.Count + amount);
            item.SetCount(item.Count - amount);

            if (item.Count == 0)
            {
                source.Remove(item);
            }
            else
            {
                source.RaiseChanged();
            }

            if (target != source)
            {
                target.RaiseChanged();
            }
        }

        private static bool Relocate(GridInventory source, GridInventory target, ItemInstance item, int x, int y, bool rotated)
        {
            if (source == target)
            {
                return source.Move(item, x, y, rotated);
            }

            source.Remove(item);
            return target.Place(item, x, y, rotated);
        }

        private static bool CanSwapBack(GridInventory source, GridInventory target, ItemInstance item, ItemInstance other, GridPlacement origin, int x, int y, bool rotated)
        {
            source.BeginSilent();
            target.BeginSilent();
            GridSnapshot sourceSnapshot = source.Capture();
            GridSnapshot targetSnapshot = source == target ? null : target.Capture();
            bool success = PerformSwap(source, target, item, other, origin, x, y, rotated);
            source.Restore(sourceSnapshot);

            if (targetSnapshot != null)
            {
                target.Restore(targetSnapshot);
            }

            source.EndSilent();
            target.EndSilent();
            return success;
        }

        private static bool Swap(GridInventory source, GridInventory target, ItemInstance item, int x, int y, bool rotated)
        {
            source.TryGetPlacement(item, out GridPlacement origin);
            target.GetOverlaps(item, x, y, rotated, overlaps, source == target ? item : null);
            ItemInstance other = overlaps[0];
            GridSnapshot sourceSnapshot = source.Capture();
            GridSnapshot targetSnapshot = source == target ? null : target.Capture();

            if (PerformSwap(source, target, item, other, origin, x, y, rotated))
            {
                return true;
            }

            source.Restore(sourceSnapshot);

            if (targetSnapshot != null)
            {
                target.Restore(targetSnapshot);
            }

            return false;
        }

        private static bool PerformSwap(GridInventory source, GridInventory target, ItemInstance item, ItemInstance other, GridPlacement origin, int x, int y, bool rotated)
        {
            target.TryGetPlacement(other, out GridPlacement otherPlacement);
            source.Remove(item);
            target.Remove(other);

            if (!target.Place(item, x, y, rotated))
            {
                return false;
            }

            if (source.Place(other, origin.X, origin.Y, otherPlacement.Rotated) || source.Place(other, origin.X, origin.Y, !otherPlacement.Rotated))
            {
                return true;
            }

            return source.TryFindSpace(other, out int freeX, out int freeY, out bool freeRotated) && source.Place(other, freeX, freeY, freeRotated);
        }

        #endregion
    }
}
