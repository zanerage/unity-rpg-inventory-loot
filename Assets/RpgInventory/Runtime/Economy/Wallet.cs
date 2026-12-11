using System;
using UnityEngine;

namespace RpgInventory
{
    public sealed class Wallet
    {
        #region Events

        public event Action Changed;

        #endregion

        #region Properties

        public int Gold { get; private set; }

        #endregion

        #region Public API

        public Wallet(int gold = 0)
        {
            Gold = Mathf.Max(0, gold);
        }

        public bool CanAfford(int amount)
        {
            return amount <= Gold;
        }

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Gold += amount;
            Changed?.Invoke();
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || amount > Gold)
            {
                return false;
            }

            Gold -= amount;
            Changed?.Invoke();
            return true;
        }

        public void Set(int amount)
        {
            Gold = Mathf.Max(0, amount);
            Changed?.Invoke();
        }

        #endregion
    }

    public sealed class InventoryProfile
    {
        #region Properties

        public GridInventory Bag { get; }
        public GridInventory Stash { get; }
        public Equipment Equipment { get; }
        public Wallet Wallet { get; }

        #endregion

        #region Public API

        public InventoryProfile(int bagWidth, int bagHeight, int stashWidth, int stashHeight, int gold = 0)
        {
            Bag = new GridInventory(bagWidth, bagHeight);
            Stash = new GridInventory(stashWidth, stashHeight);
            Equipment = new Equipment();
            Wallet = new Wallet(gold);
        }

        #endregion
    }
}
