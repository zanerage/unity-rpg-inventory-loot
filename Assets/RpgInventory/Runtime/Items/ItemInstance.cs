using System;
using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory
{
    [Serializable]
    public sealed class RolledAffix
    {
        #region Serialized

        [SerializeField] private string affixId;
        [SerializeField] private float value;

        #endregion

        #region State

        [NonSerialized] private AffixDefinition definition;

        #endregion

        #region Properties

        public string AffixId => affixId;
        public float Value => value;
        public AffixDefinition Definition => definition;

        #endregion

        #region Public API

        private RolledAffix()
        {
        }

        public RolledAffix(AffixDefinition definition, float value)
        {
            this.definition = definition;
            this.value = value;
            affixId = definition.Id;
        }

        #endregion

        #region Internal API

        internal void Bind(AffixDefinition resolved)
        {
            definition = resolved;
        }

        #endregion
    }

    [Serializable]
    public sealed class ItemInstance
    {
        #region Serialized

        [SerializeField] private string guid;
        [SerializeField] private string definitionId;
        [SerializeField] private string rarityId;
        [SerializeField] private int itemLevel;
        [SerializeField] private int count;
        [SerializeField] private List<RolledAffix> affixes = new List<RolledAffix>();

        #endregion

        #region State

        [NonSerialized] private ItemDefinition definition;
        [NonSerialized] private Rarity rarity;
        [NonSerialized] private string cachedName;

        #endregion

        #region Properties

        public string Guid => guid;
        public string DefinitionId => definitionId;
        public string RarityId => rarityId;
        public ItemDefinition Definition => definition;
        public Rarity Rarity => rarity;
        public int ItemLevel => itemLevel;
        public int Count => count;
        public IReadOnlyList<RolledAffix> Affixes => affixes;
        public bool IsResolved => definition != null && rarity != null;
        public int UnitValue => Mathf.Max(1, Mathf.RoundToInt(definition.BaseValue * rarity.ValueMultiplier * (1f + 0.2f * affixes.Count)));
        public int TotalValue => UnitValue * count;

        public string DisplayName
        {
            get
            {
                if (cachedName == null)
                {
                    cachedName = BuildName();
                }

                return cachedName;
            }
        }

        #endregion

        #region Public API

        private ItemInstance()
        {
        }

        public ItemInstance(ItemDefinition definition, Rarity rarity, int itemLevel, int count = 1)
        {
            this.definition = definition;
            this.rarity = rarity;
            this.itemLevel = Mathf.Max(1, itemLevel);
            this.count = Mathf.Max(1, count);
            guid = System.Guid.NewGuid().ToString("N");
            definitionId = definition.Id;
            rarityId = rarity.Id;
        }

        public bool CanStackWith(ItemInstance other)
        {
            if (other == null || other == this || definition != other.definition || rarity != other.rarity)
            {
                return false;
            }

            return definition.IsStackable && affixes.Count == 0 && other.affixes.Count == 0;
        }

        public void CollectStats(Dictionary<StatDefinition, float> totals)
        {
            IReadOnlyList<StatValue> baseStats = definition.BaseStats;

            for (int i = 0; i < baseStats.Count; i++)
            {
                Add(totals, baseStats[i].stat, Mathf.Round(baseStats[i].value * rarity.StatMultiplier));
            }

            for (int i = 0; i < affixes.Count; i++)
            {
                if (affixes[i].Definition != null)
                {
                    Add(totals, affixes[i].Definition.Stat, affixes[i].Value);
                }
            }
        }

        #endregion

        #region Internal API

        internal void AddAffix(RolledAffix affix)
        {
            affixes.Add(affix);
            cachedName = null;
        }

        internal void SetCount(int value)
        {
            count = Mathf.Max(0, value);
        }

        internal void Bind(ItemDefinition resolvedDefinition, Rarity resolvedRarity)
        {
            definition = resolvedDefinition;
            rarity = resolvedRarity;
            cachedName = null;
        }

        internal static ItemInstance CreateUnresolved(string definitionId, int count)
        {
            ItemInstance item = new ItemInstance();
            item.guid = System.Guid.NewGuid().ToString("N");
            item.definitionId = definitionId;
            item.rarityId = string.Empty;
            item.itemLevel = 1;
            item.count = Mathf.Max(1, count);
            return item;
        }

        internal ItemInstance SplitOff(int amount)
        {
            ItemInstance other = new ItemInstance(definition, rarity, itemLevel, amount);
            count -= amount;
            return other;
        }

        #endregion

        #region Private Methods

        private static void Add(Dictionary<StatDefinition, float> totals, StatDefinition stat, float value)
        {
            if (stat == null)
            {
                return;
            }

            totals.TryGetValue(stat, out float current);
            totals[stat] = current + value;
        }

        private string BuildName()
        {
            string prefix = null;
            string suffix = null;

            for (int i = 0; i < affixes.Count; i++)
            {
                AffixDefinition affix = affixes[i].Definition;

                if (affix == null)
                {
                    continue;
                }

                if (affix.Kind == AffixKind.Prefix && prefix == null)
                {
                    prefix = affix.Label;
                }
                else if (affix.Kind == AffixKind.Suffix && suffix == null)
                {
                    suffix = affix.Label;
                }
            }

            string name = definition.DisplayName;

            if (prefix != null)
            {
                name = prefix + " " + name;
            }

            if (suffix != null)
            {
                name = name + " " + suffix;
            }

            return name;
        }

        #endregion
    }
}
