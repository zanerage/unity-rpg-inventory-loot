using System;
using UnityEngine;

namespace RpgInventory
{
    [CreateAssetMenu(menuName = "RPG Inventory/Stat Definition", fileName = "Stat")]
    public sealed class StatDefinition : ScriptableObject
    {
        #region Inspector

        [Header("Identity")]
        [SerializeField, Tooltip("Name shown in tooltips and the character panel.")]
        internal string displayName = "Stat";

        [SerializeField, Tooltip("Show the value with a percent sign.")]
        internal bool isPercent;

        [SerializeField, Tooltip("Position in the character panel. Lower comes first.")]
        internal int order;

        #endregion

        #region Properties

        public string DisplayName => displayName;
        public bool IsPercent => isPercent;
        public int Order => order;

        #endregion

        #region Public API

        public string Format(float value)
        {
            return isPercent ? $"{value:0.#}%" : $"{value:0.#}";
        }

        public string FormatSigned(float value)
        {
            string sign = value >= 0f ? "+" : "-";
            return sign + Format(Mathf.Abs(value));
        }

        #endregion
    }

    [Serializable]
    public struct StatValue
    {
        #region Inspector

        [Tooltip("Stat that receives the value.")]
        public StatDefinition stat;

        [Tooltip("Amount added to the stat.")]
        public float value;

        #endregion

        #region Public API

        public StatValue(StatDefinition stat, float value)
        {
            this.stat = stat;
            this.value = value;
        }

        #endregion
    }
}
