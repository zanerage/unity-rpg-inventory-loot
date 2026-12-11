using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RpgInventory.Demo
{
    public sealed class InventoryScreen
    {
        #region Types

        private struct Hit
        {
            public ContainerKind Kind;
            public GridView Grid;
            public EquipSlotView Slot;
            public ItemInstance Item;
        }

        private sealed class StatRow
        {
            public Label Value;
            public float Shown;
            public IVisualElementScheduledItem Reset;
        }

        #endregion

        #region State

        private readonly GameSession session;
        private readonly int cellSize;
        private readonly VisualElement root;
        private readonly VisualElement screen;
        private readonly VisualElement dragLayer;
        private readonly VisualElement statsHost;
        private readonly Label bagGold;
        private readonly VisualElement[] panels;
        private readonly VisualElement[] pages = new VisualElement[3];
        private readonly Button[] tabs = new Button[3];
        private readonly GridView bagView;
        private readonly GridView stashView;
        private readonly GridView vendorView;
        private readonly List<EquipSlotView> slotViews = new List<EquipSlotView>();
        private readonly Dictionary<StatDefinition, StatRow> statRows = new Dictionary<StatDefinition, StatRow>();
        private readonly List<StatDefinition> statOrder = new List<StatDefinition>();
        private readonly ItemTooltip tooltip;
        private readonly CraftingPanel crafting;
        private bool dirty = true;
        private ItemInstance dragItem;
        private ContainerKind dragSourceKind;
        private GridView dragSourceGrid;
        private EquipSlot dragSourceSlot;
        private bool dragRotated;
        private Vector2 dragOffset;
        private Vector2 lastPointer;
        private VisualElement ghost;
        private ItemIcon ghostIcon;
        private ItemInstance hovered;

        #endregion

        #region Events

        public event Action<bool> VisibilityChanged;

        #endregion

        #region Properties

        public bool IsOpen { get; private set; }
        public bool IsDragging => dragItem != null;
        public SidePanel ActivePanel { get; private set; }
        public ItemInstance HoveredItem => hovered;
        public CraftingPanel Crafting => crafting;

        #endregion

        #region Setup

        public InventoryScreen(VisualElement root, GameSession session, int cellSize)
        {
            this.root = root;
            this.session = session;
            this.cellSize = cellSize;
            screen = root.Q<VisualElement>("screen");
            dragLayer = root.Q<VisualElement>("drag-layer");
            statsHost = root.Q<VisualElement>("stats");
            bagGold = root.Q<Label>("bag-gold");
            panels = new[] { root.Q<VisualElement>("side-panel"), root.Q<VisualElement>("character-panel"), root.Q<VisualElement>("bag-panel") };
            pages[(int)SidePanel.Stash] = root.Q<VisualElement>("stash-page");
            pages[(int)SidePanel.Crafting] = root.Q<VisualElement>("crafting-page");
            pages[(int)SidePanel.Vendor] = root.Q<VisualElement>("vendor-page");
            tabs[(int)SidePanel.Stash] = root.Q<Button>("tab-stash");
            tabs[(int)SidePanel.Crafting] = root.Q<Button>("tab-crafting");
            tabs[(int)SidePanel.Vendor] = root.Q<Button>("tab-vendor");
            tabs[(int)SidePanel.Stash].clicked += () => ShowPanel(SidePanel.Stash);
            tabs[(int)SidePanel.Crafting].clicked += () => ShowPanel(SidePanel.Crafting);
            tabs[(int)SidePanel.Vendor].clicked += () => ShowPanel(SidePanel.Vendor);

            InventoryProfile profile = session.Profile;
            bagView = new GridView(root.Q<VisualElement>("bag-grid"), profile.Bag, ContainerKind.Bag, cellSize);
            stashView = new GridView(root.Q<VisualElement>("stash-grid"), profile.Stash, ContainerKind.Stash, cellSize);
            vendorView = new GridView(root.Q<VisualElement>("vendor-grid"), session.Vendor.Stock, ContainerKind.Vendor, cellSize);
            BuildPaperDoll(root.Q<VisualElement>("paper-doll"));
            tooltip = new ItemTooltip(root.Q<VisualElement>("tooltip"), root);
            crafting = new CraftingPanel(root.Q<VisualElement>("recipe-list"), session);

            root.Q<Button>("sort-button").clicked += profile.Bag.Sort;
            root.Q<Button>("save-button").clicked += session.Save;
            root.Q<Button>("load-button").clicked += () => session.Load();

            profile.Bag.Changed += MarkDirty;
            profile.Stash.Changed += MarkDirty;
            profile.Equipment.Changed += MarkDirty;
            profile.Wallet.Changed += MarkDirty;
            session.Vendor.Stock.Changed += MarkDirty;
            screen.style.display = DisplayStyle.None;
            ShowPanel(SidePanel.Stash);
        }

        private void BuildPaperDoll(VisualElement host)
        {
            AddSlot(host, EquipSlot.Head, "Head", new Rect(134f, 0f, 80f, 80f));
            AddSlot(host, EquipSlot.Amulet, "Amulet", new Rect(258f, 28f, 52f, 52f));
            AddSlot(host, EquipSlot.MainHand, "Main Hand", new Rect(14f, 90f, 92f, 168f));
            AddSlot(host, EquipSlot.Chest, "Chest", new Rect(122f, 90f, 104f, 136f));
            AddSlot(host, EquipSlot.OffHand, "Off Hand", new Rect(242f, 90f, 92f, 168f));
            AddSlot(host, EquipSlot.RingLeft, "Ring", new Rect(34f, 270f, 52f, 52f));
            AddSlot(host, EquipSlot.Hands, "Hands", new Rect(112f, 236f, 60f, 86f));
            AddSlot(host, EquipSlot.Feet, "Feet", new Rect(176f, 236f, 60f, 86f));
            AddSlot(host, EquipSlot.RingRight, "Ring", new Rect(262f, 270f, 52f, 52f));
        }

        private void AddSlot(VisualElement host, EquipSlot slot, string label, Rect layout)
        {
            slotViews.Add(new EquipSlotView(host, slot, label, layout, cellSize));
        }

        #endregion

        #region Visibility

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            IsOpen = true;
            screen.style.display = DisplayStyle.Flex;
            Refresh();
            VisibilityChanged?.Invoke(true);
        }

        public void Open(SidePanel panel)
        {
            ShowPanel(panel);
            Open();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            CancelDrag();
            HideTooltip();
            IsOpen = false;
            screen.style.display = DisplayStyle.None;
            VisibilityChanged?.Invoke(false);
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void ShowPanel(SidePanel panel)
        {
            ActivePanel = panel;

            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].style.display = i == (int)panel ? DisplayStyle.Flex : DisplayStyle.None;
                tabs[i].EnableInClassList("tab--active", i == (int)panel);
            }

            HideTooltip();
            dirty = true;

            if (IsOpen)
            {
                Refresh();
            }
        }

        public void Tick()
        {
            if (IsOpen && dirty)
            {
                Refresh();
            }
        }

        #endregion

        #region Pointer Input

        public void PointerDown(Vector2 position, int button, bool shift, bool control)
        {
            lastPointer = position;

            if (!IsOpen)
            {
                return;
            }

            if (IsDragging)
            {
                if (button == 1)
                {
                    RotateDrag();
                }

                return;
            }

            Hit hit = HitTest(position);

            if (hit.Item == null)
            {
                return;
            }

            if (button == 1)
            {
                QuickAction(hit);
                HideTooltip();
                return;
            }

            if (button != 0)
            {
                return;
            }

            if (shift && hit.Grid != null && hit.Kind != ContainerKind.Vendor && hit.Item.Count > 1)
            {
                if (hit.Grid.Grid.Split(hit.Item, hit.Item.Count / 2) == null)
                {
                    session.Notify("No free space to split the stack", session.WarningColor);
                }

                return;
            }

            if (control && hit.Grid != null)
            {
                QuickMove(hit);
                HideTooltip();
                return;
            }

            BeginDrag(hit, position);
        }

        public void PointerMove(Vector2 position)
        {
            lastPointer = position;

            if (!IsOpen)
            {
                return;
            }

            if (IsDragging)
            {
                UpdateDrag(position);
                return;
            }

            Hit hit = HitTest(position);

            if (hit.Item != hovered)
            {
                if (hit.Item == null)
                {
                    HideTooltip();
                }
                else
                {
                    ShowTooltip(hit);
                }
            }
        }

        public void PointerUp(Vector2 position, int button)
        {
            lastPointer = position;

            if (!IsOpen || !IsDragging || button != 0)
            {
                return;
            }

            UpdateDrag(position);
            Hit target = ResolveTarget(position, out int x, out int y);
            TryDrop(target, x, y, true);
            EndDrag();
            PointerMove(position);
        }

        public void RotateDrag()
        {
            if (!IsDragging || dragItem.Definition.Width == dragItem.Definition.Height)
            {
                return;
            }

            dragRotated = !dragRotated;
            dragOffset = new Vector2(cellSize * 0.5f, cellSize * 0.5f);
            SizeGhost();
            UpdateDrag(lastPointer);
        }

        public void CancelDrag()
        {
            if (IsDragging)
            {
                EndDrag();
            }
        }

        #endregion

        #region Lookups

        public bool TryGetItemCenter(ItemInstance item, out Vector2 center)
        {
            GridView view = FindGridView(item);

            if (view != null)
            {
                center = view.ItemRect(item).center;
                return true;
            }

            if (session.Profile.Equipment.TryGetSlot(item, out EquipSlot slot))
            {
                center = GetSlotCenter(slot);
                return true;
            }

            center = default;
            return false;
        }

        public Vector2 GetCellCenter(ContainerKind kind, int x, int y)
        {
            GridView view = kind == ContainerKind.Stash ? stashView : kind == ContainerKind.Vendor ? vendorView : bagView;
            return view.CellCenter(x, y);
        }

        public Vector2 GetSlotCenter(EquipSlot slot)
        {
            for (int i = 0; i < slotViews.Count; i++)
            {
                if (slotViews[i].Slot == slot)
                {
                    return slotViews[i].Center;
                }
            }

            return default;
        }

        public Vector2 GetGroundPoint()
        {
            Rect area = root.worldBound;
            return new Vector2(area.center.x, area.yMax - 30f);
        }

        #endregion

        #region Dragging

        private void BeginDrag(Hit hit, Vector2 position)
        {
            dragItem = hit.Item;
            dragSourceKind = hit.Kind;
            dragSourceGrid = hit.Grid;
            dragRotated = false;

            if (hit.Grid != null)
            {
                hit.Grid.Grid.TryGetPlacement(hit.Item, out GridPlacement placement);
                dragRotated = placement.Rotated;
                dragOffset = position - hit.Grid.ItemRect(hit.Item).position;
            }
            else
            {
                dragSourceSlot = hit.Slot.Slot;
                dragOffset = new Vector2(dragItem.Definition.Width, dragItem.Definition.Height) * (cellSize * 0.5f);
            }

            ghost = new VisualElement { pickingMode = PickingMode.Ignore };
            ghost.AddToClassList("ghost");
            Color rarity = dragItem.Rarity.Color;
            ghost.style.borderTopColor = rarity;
            ghost.style.borderBottomColor = rarity;
            ghost.style.borderLeftColor = rarity;
            ghost.style.borderRightColor = rarity;
            ghostIcon = new ItemIcon();
            ghost.Add(ghostIcon);
            dragLayer.Add(ghost);
            SizeGhost();
            HideTooltip();

            for (int i = 0; i < slotViews.Count; i++)
            {
                slotViews[i].SetAccepting(hit.Kind != ContainerKind.Vendor && hit.Kind != ContainerKind.Equipment && Equipment.Accepts(slotViews[i].Slot, dragItem.Definition));
            }

            dirty = true;
            UpdateDrag(position);
        }

        private void SizeGhost()
        {
            GridInventory.GetSize(dragItem, dragRotated, out int width, out int height);
            ghost.style.width = width * cellSize;
            ghost.style.height = height * cellSize;
            ghostIcon.Set(dragItem.Definition, dragRotated);
        }

        private void UpdateDrag(Vector2 position)
        {
            ghost.style.left = position.x - dragOffset.x;
            ghost.style.top = position.y - dragOffset.y;
            ClearPreviews();
            Hit target = ResolveTarget(position, out int x, out int y);
            bool valid = TryDrop(target, x, y, false);
            ghost.EnableInClassList("ghost--invalid", !valid);

            if (target.Grid != null)
            {
                GridInventory.GetSize(dragItem, dragRotated, out int width, out int height);
                target.Grid.ShowPreview(x, y, width, height, valid);
            }
            else if (target.Slot != null)
            {
                target.Slot.SetPreview(true, valid);
            }
        }

        private void EndDrag()
        {
            ClearPreviews();

            for (int i = 0; i < slotViews.Count; i++)
            {
                slotViews[i].SetAccepting(false);
            }

            ghost.RemoveFromHierarchy();
            ghost = null;
            ghostIcon = null;
            dragItem = null;
            dragSourceGrid = null;
            dirty = true;
        }

        private void ClearPreviews()
        {
            bagView.ClearPreview();
            stashView.ClearPreview();
            vendorView.ClearPreview();

            for (int i = 0; i < slotViews.Count; i++)
            {
                slotViews[i].SetPreview(false, false);
            }
        }

        private Hit ResolveTarget(Vector2 position, out int x, out int y)
        {
            Hit hit = HitTest(position);
            x = 0;
            y = 0;

            if (hit.Grid != null)
            {
                Vector2 corner = position - dragOffset + new Vector2(cellSize * 0.5f, cellSize * 0.5f);
                hit.Grid.GetCell(corner, out x, out y);
            }

            return hit;
        }

        private bool TryDrop(Hit target, int x, int y, bool commit)
        {
            InventoryProfile profile = session.Profile;

            switch (target.Kind)
            {
                case ContainerKind.Bag:
                case ContainerKind.Stash:
                case ContainerKind.Vendor:
                    return TryDropOnGrid(target, x, y, commit);
                case ContainerKind.Equipment:
                    if (dragSourceGrid == null || dragSourceKind == ContainerKind.Vendor)
                    {
                        return false;
                    }

                    if (!commit)
                    {
                        return EquipmentTransfer.CanEquipFromGrid(dragSourceGrid.Grid, profile.Equipment, dragItem, target.Slot.Slot);
                    }

                    return EquipmentTransfer.EquipFromGrid(dragSourceGrid.Grid, profile.Equipment, dragItem, target.Slot.Slot);
                case ContainerKind.Ground:
                    if (dragSourceKind == ContainerKind.Vendor)
                    {
                        return false;
                    }

                    if (commit)
                    {
                        if (dragSourceGrid != null)
                        {
                            dragSourceGrid.Grid.Remove(dragItem);
                        }
                        else
                        {
                            profile.Equipment.Unequip(dragSourceSlot);
                        }

                        session.DropToGround(dragItem);
                        session.Notify($"Dropped {dragItem.DisplayName}", session.InfoColor);
                    }

                    return true;
                default:
                    return false;
            }
        }

        private bool TryDropOnGrid(Hit target, int x, int y, bool commit)
        {
            InventoryProfile profile = session.Profile;
            GridInventory grid = target.Grid.Grid;

            if (dragSourceKind == ContainerKind.Equipment)
            {
                if (target.Kind == ContainerKind.Vendor || !grid.CanPlace(dragItem, x, y, dragRotated))
                {
                    return false;
                }

                return !commit || EquipmentTransfer.UnequipToGrid(profile.Equipment, dragSourceSlot, grid, x, y, dragRotated);
            }

            if (dragSourceKind == ContainerKind.Vendor && target.Kind != ContainerKind.Vendor)
            {
                bool affordable = profile.Wallet.CanAfford(session.Vendor.BuyPrice(dragItem));

                if (!commit)
                {
                    return affordable && grid.CanPlace(dragItem, x, y, dragRotated);
                }

                int price = session.Vendor.BuyPrice(dragItem);
                TradeResult result = session.Vendor.BuyAt(dragItem, grid, profile.Wallet, x, y, dragRotated);
                ReportPurchase(dragItem, price, result);
                return result == TradeResult.Success;
            }

            if (dragSourceKind != ContainerKind.Vendor && target.Kind == ContainerKind.Vendor)
            {
                if (commit)
                {
                    Sell(dragItem, dragSourceGrid.Grid);
                }

                return true;
            }

            if (!commit)
            {
                return GridTransfer.Preview(dragSourceGrid.Grid, grid, dragItem, x, y, dragRotated) != TransferResult.Failed;
            }

            return GridTransfer.Move(dragSourceGrid.Grid, grid, dragItem, x, y, dragRotated) != TransferResult.Failed;
        }

        #endregion

        #region Quick Actions

        private void QuickAction(Hit hit)
        {
            InventoryProfile profile = session.Profile;

            switch (hit.Kind)
            {
                case ContainerKind.Bag:
                    if (hit.Item.Definition.IsEquippable)
                    {
                        if (!EquipmentTransfer.EquipFromGrid(profile.Bag, profile.Equipment, hit.Item))
                        {
                            session.Notify("No room for the replaced equipment", session.WarningColor);
                        }
                    }
                    else if (hit.Item.Definition.IsConsumable)
                    {
                        session.UseItem(hit.Item);
                    }

                    break;
                case ContainerKind.Stash:
                    if (!GridTransfer.MoveAnywhere(profile.Stash, profile.Bag, hit.Item))
                    {
                        session.Notify("Backpack is full", session.WarningColor);
                    }

                    break;
                case ContainerKind.Vendor:
                    Buy(hit.Item);
                    break;
                case ContainerKind.Equipment:
                    if (!EquipmentTransfer.UnequipToGrid(profile.Equipment, hit.Slot.Slot, profile.Bag))
                    {
                        session.Notify("Backpack is full", session.WarningColor);
                    }

                    break;
            }
        }

        private void QuickMove(Hit hit)
        {
            InventoryProfile profile = session.Profile;

            if (hit.Kind == ContainerKind.Vendor)
            {
                Buy(hit.Item);
            }
            else if (hit.Kind == ContainerKind.Stash)
            {
                if (!GridTransfer.MoveAnywhere(profile.Stash, profile.Bag, hit.Item))
                {
                    session.Notify("Backpack is full", session.WarningColor);
                }
            }
            else if (ActivePanel == SidePanel.Vendor)
            {
                Sell(hit.Item, profile.Bag);
            }
            else if (ActivePanel == SidePanel.Stash && !GridTransfer.MoveAnywhere(profile.Bag, profile.Stash, hit.Item))
            {
                session.Notify("Stash is full", session.WarningColor);
            }
        }

        private void Buy(ItemInstance item)
        {
            int price = session.Vendor.BuyPrice(item);
            ReportPurchase(item, price, session.Vendor.Buy(item, session.Profile.Bag, session.Profile.Wallet));
        }

        private void ReportPurchase(ItemInstance item, int price, TradeResult result)
        {
            switch (result)
            {
                case TradeResult.Success:
                    session.Notify($"Bought {item.DisplayName} for {price} gold", session.GoldColor);
                    break;
                case TradeResult.NotEnoughGold:
                    session.Notify("Not enough gold", session.WarningColor);
                    break;
                case TradeResult.NoSpace:
                    session.Notify("No room for that item", session.WarningColor);
                    break;
            }
        }

        private void Sell(ItemInstance item, GridInventory source)
        {
            int price = session.Vendor.SellPrice(item);
            string name = item.DisplayName;

            if (session.Vendor.Sell(item, source, session.Profile.Wallet) == TradeResult.Success)
            {
                session.Notify($"Sold {name} for {price} gold", session.GoldColor);
            }
        }

        #endregion

        #region Hit Testing

        private Hit HitTest(Vector2 position)
        {
            Hit hit = default;

            if (bagView.Contains(position))
            {
                hit.Kind = ContainerKind.Bag;
                hit.Grid = bagView;
                hit.Item = bagView.ItemAt(position);
                return hit;
            }

            GridView side = ActivePanel == SidePanel.Stash ? stashView : ActivePanel == SidePanel.Vendor ? vendorView : null;

            if (side != null && side.Contains(position))
            {
                hit.Kind = side.Kind;
                hit.Grid = side;
                hit.Item = side.ItemAt(position);
                return hit;
            }

            for (int i = 0; i < slotViews.Count; i++)
            {
                if (slotViews[i].Contains(position))
                {
                    hit.Kind = ContainerKind.Equipment;
                    hit.Slot = slotViews[i];
                    hit.Item = session.Profile.Equipment.Get(slotViews[i].Slot);
                    return hit;
                }
            }

            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i].worldBound.Contains(position))
                {
                    hit.Kind = ContainerKind.None;
                    return hit;
                }
            }

            hit.Kind = ContainerKind.Ground;
            return hit;
        }

        private GridView FindGridView(ItemInstance item)
        {
            if (bagView.Grid.Contains(item))
            {
                return bagView;
            }

            if (stashView.Grid.Contains(item))
            {
                return stashView;
            }

            return vendorView.Grid.Contains(item) ? vendorView : null;
        }

        #endregion

        #region Tooltip

        private void ShowTooltip(Hit hit)
        {
            hovered = hit.Item;
            Equipment equipment = session.Profile.Equipment;
            bool isEquipped = hit.Kind == ContainerKind.Equipment;
            Rect anchor = hit.Grid != null ? hit.Grid.ItemRect(hit.Item) : hit.Slot.Root.worldBound;
            ItemInstance compare = hit.Item.Definition.IsEquippable && !isEquipped ? equipment.GetComparable(hit.Item.Definition) : null;
            string price;
            string hint;

            switch (hit.Kind)
            {
                case ContainerKind.Vendor:
                    price = $"Buy for {session.Vendor.BuyPrice(hit.Item)} gold";
                    hint = "Right-click or drag to your backpack to buy";
                    break;
                case ContainerKind.Equipment:
                    price = $"Sells for {session.Vendor.SellPrice(hit.Item)} gold";
                    hint = "Right-click to unequip";
                    break;
                case ContainerKind.Stash:
                    price = $"Sells for {session.Vendor.SellPrice(hit.Item)} gold";
                    hint = "Right-click to take";
                    break;
                default:
                    price = $"Sells for {session.Vendor.SellPrice(hit.Item)} gold";
                    hint = hit.Item.Definition.IsEquippable ? "Right-click to equip" : hit.Item.Definition.IsConsumable ? "Right-click to use" : hit.Item.Count > 1 ? "Shift-click to split" : string.Empty;
                    break;
            }

            tooltip.Show(hit.Item, anchor, compare, isEquipped, price, hint);
        }

        private void HideTooltip()
        {
            hovered = null;
            tooltip.Hide();
        }

        #endregion

        #region Refresh

        private void MarkDirty()
        {
            dirty = true;
        }

        private void Refresh()
        {
            dirty = false;
            InventoryProfile profile = session.Profile;
            bagView.Refresh(dragItem);
            stashView.Refresh(dragItem);
            vendorView.Refresh(dragItem);

            for (int i = 0; i < slotViews.Count; i++)
            {
                ItemInstance item = profile.Equipment.Get(slotViews[i].Slot);
                slotViews[i].Refresh(item, profile.Equipment.IsBlocked(slotViews[i].Slot), item != null && item == dragItem);
            }

            bagGold.text = $"{profile.Wallet.Gold} gold";
            crafting.Refresh();
            RefreshStats();

            if (hovered != null && !IsDragging)
            {
                HideTooltip();
                PointerMove(lastPointer);
            }
        }

        private void RefreshStats()
        {
            IReadOnlyDictionary<StatDefinition, float> totals = session.Sheet.Totals;

            if (statRows.Count == 0)
            {
                foreach (KeyValuePair<StatDefinition, float> pair in totals)
                {
                    statOrder.Add(pair.Key);
                }

                statOrder.Sort((a, b) => a.Order.CompareTo(b.Order));

                for (int i = 0; i < statOrder.Count; i++)
                {
                    VisualElement row = new VisualElement();
                    row.AddToClassList("stat-row");
                    Label name = new Label(statOrder[i].DisplayName);
                    name.AddToClassList("stat-name");
                    Label value = new Label();
                    value.AddToClassList("stat-value");
                    row.Add(name);
                    row.Add(value);
                    statsHost.Add(row);
                    statRows[statOrder[i]] = new StatRow { Value = value, Shown = float.NaN };
                }
            }

            for (int i = 0; i < statOrder.Count; i++)
            {
                StatRow row = statRows[statOrder[i]];
                float value = session.Sheet.Get(statOrder[i]);

                if (!float.IsNaN(row.Shown) && Mathf.Abs(value - row.Shown) > 0.01f)
                {
                    Flash(row, value > row.Shown);
                }

                row.Shown = value;
                row.Value.text = statOrder[i].Format(value);
            }
        }

        private static void Flash(StatRow row, bool increased)
        {
            Label label = row.Value;
            label.EnableInClassList("stat-value--up", increased);
            label.EnableInClassList("stat-value--down", !increased);
            row.Reset?.Pause();
            row.Reset = label.schedule.Execute(() =>
            {
                label.RemoveFromClassList("stat-value--up");
                label.RemoveFromClassList("stat-value--down");
            }).StartingIn(1600);
        }

        #endregion
    }
}
