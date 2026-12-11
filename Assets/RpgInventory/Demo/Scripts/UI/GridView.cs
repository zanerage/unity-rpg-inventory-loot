using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RpgInventory.Demo
{
    public enum ContainerKind
    {
        None,
        Bag,
        Stash,
        Vendor,
        Equipment,
        Ground
    }

    public sealed class GridView
    {
        #region State

        private readonly VisualElement[,] cells;
        private readonly VisualElement itemLayer;
        private readonly List<VisualElement> highlighted = new List<VisualElement>();

        #endregion

        #region Properties

        public GridInventory Grid { get; }
        public ContainerKind Kind { get; }
        public int CellSize { get; }
        public VisualElement Root { get; }

        #endregion

        #region Public API

        public GridView(VisualElement host, GridInventory grid, ContainerKind kind, int cellSize)
        {
            Grid = grid;
            Kind = kind;
            CellSize = cellSize;
            Root = new VisualElement { pickingMode = PickingMode.Ignore };
            Root.AddToClassList("grid");
            Root.style.width = grid.Width * cellSize;
            Root.style.height = grid.Height * cellSize;
            cells = new VisualElement[grid.Width, grid.Height];

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    VisualElement cell = new VisualElement { pickingMode = PickingMode.Ignore };
                    cell.AddToClassList("cell");
                    cell.style.left = x * cellSize;
                    cell.style.top = y * cellSize;
                    cell.style.width = cellSize;
                    cell.style.height = cellSize;
                    cells[x, y] = cell;
                    Root.Add(cell);
                }
            }

            itemLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            itemLayer.AddToClassList("grid-items");
            Root.Add(itemLayer);
            host.Add(Root);
        }

        public void Refresh(ItemInstance dragged)
        {
            itemLayer.Clear();
            IReadOnlyList<ItemInstance> items = Grid.Items;

            for (int i = 0; i < items.Count; i++)
            {
                Grid.TryGetPlacement(items[i], out GridPlacement placement);
                itemLayer.Add(CreateItemView(placement, items[i] == dragged));
            }
        }

        public bool Contains(Vector2 panelPosition)
        {
            return Root.worldBound.Contains(panelPosition);
        }

        public void GetCell(Vector2 panelPosition, out int x, out int y)
        {
            Rect bounds = Root.worldBound;
            x = Mathf.FloorToInt((panelPosition.x - bounds.x) / CellSize);
            y = Mathf.FloorToInt((panelPosition.y - bounds.y) / CellSize);
        }

        public ItemInstance ItemAt(Vector2 panelPosition)
        {
            if (!Contains(panelPosition))
            {
                return null;
            }

            GetCell(panelPosition, out int x, out int y);
            return Grid.GetAt(x, y);
        }

        public Vector2 CellCenter(int x, int y)
        {
            Rect bounds = Root.worldBound;
            return new Vector2(bounds.x + (x + 0.5f) * CellSize, bounds.y + (y + 0.5f) * CellSize);
        }

        public Rect ItemRect(ItemInstance item)
        {
            Rect bounds = Root.worldBound;

            if (!Grid.TryGetPlacement(item, out GridPlacement placement))
            {
                return new Rect(bounds.x, bounds.y, CellSize, CellSize);
            }

            return new Rect(bounds.x + placement.X * CellSize, bounds.y + placement.Y * CellSize, placement.Width * CellSize, placement.Height * CellSize);
        }

        public void ShowPreview(int x, int y, int width, int height, bool valid)
        {
            ClearPreview();
            string className = valid ? "cell--valid" : "cell--invalid";

            for (int cy = Mathf.Max(0, y); cy < Mathf.Min(Grid.Height, y + height); cy++)
            {
                for (int cx = Mathf.Max(0, x); cx < Mathf.Min(Grid.Width, x + width); cx++)
                {
                    cells[cx, cy].AddToClassList(className);
                    highlighted.Add(cells[cx, cy]);
                }
            }
        }

        public void ClearPreview()
        {
            for (int i = 0; i < highlighted.Count; i++)
            {
                highlighted[i].RemoveFromClassList("cell--valid");
                highlighted[i].RemoveFromClassList("cell--invalid");
            }

            highlighted.Clear();
        }

        #endregion

        #region Private Methods

        private VisualElement CreateItemView(GridPlacement placement, bool dragged)
        {
            ItemInstance item = placement.Item;
            Color rarity = item.Rarity.Color;
            VisualElement view = new VisualElement { pickingMode = PickingMode.Ignore };
            view.AddToClassList("item");
            view.EnableInClassList("item--dragged", dragged);
            view.style.left = placement.X * CellSize;
            view.style.top = placement.Y * CellSize;
            view.style.width = placement.Width * CellSize;
            view.style.height = placement.Height * CellSize;
            view.style.backgroundColor = new Color(rarity.r, rarity.g, rarity.b, item.Rarity.Tier > 0 ? 0.2f : 0.07f);
            Color border = new Color(rarity.r, rarity.g, rarity.b, item.Rarity.Tier > 0 ? 0.9f : 0.28f);
            view.style.borderTopColor = border;
            view.style.borderBottomColor = border;
            view.style.borderLeftColor = border;
            view.style.borderRightColor = border;
            ItemIcon icon = new ItemIcon();
            icon.Set(item.Definition, placement.Rotated);
            view.Add(icon);

            if (item.Count > 1)
            {
                Label count = new Label(item.Count.ToString()) { pickingMode = PickingMode.Ignore };
                count.AddToClassList("item-count");
                view.Add(count);
            }

            return view;
        }

        #endregion
    }
}
