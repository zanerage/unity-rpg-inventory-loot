using UnityEngine;

namespace RpgInventory
{
    public enum TradeResult
    {
        Success,
        NotEnoughGold,
        NoSpace,
        Invalid
    }

    public sealed class Vendor
    {
        #region State

        private readonly float buyMarkup;
        private readonly float sellRate;

        #endregion

        #region Properties

        public GridInventory Stock { get; }

        #endregion

        #region Public API

        public Vendor(GridInventory stock, float buyMarkup = 1.5f, float sellRate = 0.4f)
        {
            Stock = stock;
            this.buyMarkup = Mathf.Max(1f, buyMarkup);
            this.sellRate = Mathf.Clamp01(sellRate);
        }

        public int BuyPrice(ItemInstance item)
        {
            return Mathf.Max(1, Mathf.CeilToInt(item.TotalValue * buyMarkup));
        }

        public int SellPrice(ItemInstance item)
        {
            return Mathf.Max(1, Mathf.FloorToInt(item.TotalValue * sellRate));
        }

        public TradeResult CanBuy(ItemInstance item, GridInventory bag, Wallet wallet)
        {
            if (item == null || !Stock.Contains(item))
            {
                return TradeResult.Invalid;
            }

            if (!wallet.CanAfford(BuyPrice(item)))
            {
                return TradeResult.NotEnoughGold;
            }

            return bag.CanAdd(item) ? TradeResult.Success : TradeResult.NoSpace;
        }

        public TradeResult Buy(ItemInstance item, GridInventory bag, Wallet wallet)
        {
            TradeResult check = CanBuy(item, bag, wallet);

            if (check != TradeResult.Success)
            {
                return check;
            }

            wallet.TrySpend(BuyPrice(item));
            Stock.Remove(item);
            bag.TryAdd(item);
            return TradeResult.Success;
        }

        public TradeResult BuyAt(ItemInstance item, GridInventory bag, Wallet wallet, int x, int y, bool rotated)
        {
            if (item == null || !Stock.Contains(item))
            {
                return TradeResult.Invalid;
            }

            if (!wallet.CanAfford(BuyPrice(item)))
            {
                return TradeResult.NotEnoughGold;
            }

            if (!bag.CanPlace(item, x, y, rotated))
            {
                return TradeResult.NoSpace;
            }

            wallet.TrySpend(BuyPrice(item));
            Stock.Remove(item);
            bag.Place(item, x, y, rotated);
            return TradeResult.Success;
        }

        public TradeResult Sell(ItemInstance item, GridInventory bag, Wallet wallet)
        {
            if (item == null || !bag.Contains(item))
            {
                return TradeResult.Invalid;
            }

            int price = SellPrice(item);
            bag.Remove(item);
            Stock.TryAdd(item);
            wallet.Add(price);
            return TradeResult.Success;
        }

        #endregion
    }
}
