using UnityEngine;

namespace RpgInventory.Demo
{
    [DisallowMultipleComponent]
    public sealed class LootChest : Interactable
    {
        #region Inspector

        [Header("Loot")]
        [SerializeField, Tooltip("Table rolled when the chest opens.")]
        internal LootTable table;

        [SerializeField, Min(1), Tooltip("Item level of the equipment inside.")]
        internal int itemLevel = 5;

        [SerializeField, Min(0f), Tooltip("Magic find added on top of the player's own. 1 means +100%.")]
        internal float bonusMagicFind;

        [SerializeField, Min(1f), Tooltip("Seconds until the chest closes and can be opened again.")]
        internal float refillSeconds = 14f;

        [SerializeField, Range(30f, 360f), Tooltip("Width of the arc in front of the chest that drops land in.")]
        internal float dropArc = 150f;

        [Header("Animation")]
        [SerializeField, Tooltip("Pivot that rotates when the lid opens.")]
        internal Transform lid;

        [SerializeField, Tooltip("Lid angle when fully open.")]
        internal float openAngle = -105f;

        [SerializeField, Min(0.1f), Tooltip("How quickly the lid follows its target angle.")]
        internal float lidSpeed = 9f;

        #endregion

        #region State

        private bool opened;
        private float openTimer;
        private float lidAngle;

        #endregion

        #region Properties

        public bool IsOpen => opened;
        public override bool IsAvailable => !opened;
        public override string Prompt => $"Open {displayName}";

        #endregion

        #region Unity Callbacks

        private void Update()
        {
            if (opened)
            {
                openTimer += Time.deltaTime;

                if (openTimer >= refillSeconds)
                {
                    opened = false;
                }
            }

            if (lid != null)
            {
                lidAngle = Mathf.Lerp(lidAngle, opened ? openAngle : 0f, 1f - Mathf.Exp(-lidSpeed * Time.deltaTime));
                lid.localRotation = Quaternion.Euler(lidAngle, 0f, 0f);
            }
        }

        #endregion

        #region Public API

        public override void Interact()
        {
            Open();
        }

        public int Open()
        {
            if (opened || GameSession.Instance == null)
            {
                return 0;
            }

            opened = true;
            openTimer = 0f;
            return GameSession.Instance.SpawnLoot(table, itemLevel, bonusMagicFind, transform.position + transform.forward * 0.6f, transform.forward, dropArc);
        }

        #endregion
    }
}
