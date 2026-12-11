using System;
using System.Collections.Generic;

namespace RpgInventory
{
    public sealed class CharacterSheet
    {
        #region State

        private readonly List<StatValue> baseStats = new List<StatValue>();
        private readonly Dictionary<StatDefinition, float> totals = new Dictionary<StatDefinition, float>();
        private readonly Equipment equipment;
        private bool dirty = true;

        #endregion

        #region Events

        public event Action Changed;

        #endregion

        #region Properties

        public IReadOnlyDictionary<StatDefinition, float> Totals
        {
            get
            {
                Rebuild();
                return totals;
            }
        }

        #endregion

        #region Public API

        public CharacterSheet(IEnumerable<StatValue> baseStats, Equipment equipment)
        {
            this.equipment = equipment;

            if (baseStats != null)
            {
                this.baseStats.AddRange(baseStats);
            }

            equipment.Changed += OnEquipmentChanged;
        }

        public float Get(StatDefinition stat)
        {
            Rebuild();
            return stat != null && totals.TryGetValue(stat, out float value) ? value : 0f;
        }

        public float GetBase(StatDefinition stat)
        {
            float total = 0f;

            for (int i = 0; i < baseStats.Count; i++)
            {
                if (baseStats[i].stat == stat)
                {
                    total += baseStats[i].value;
                }
            }

            return total;
        }

        #endregion

        #region Private Methods

        private void OnEquipmentChanged()
        {
            dirty = true;
            Changed?.Invoke();
        }

        private void Rebuild()
        {
            if (!dirty)
            {
                return;
            }

            dirty = false;
            totals.Clear();

            for (int i = 0; i < baseStats.Count; i++)
            {
                if (baseStats[i].stat == null)
                {
                    continue;
                }

                totals.TryGetValue(baseStats[i].stat, out float current);
                totals[baseStats[i].stat] = current + baseStats[i].value;
            }

            equipment.CollectStats(totals);
        }

        #endregion
    }
}
