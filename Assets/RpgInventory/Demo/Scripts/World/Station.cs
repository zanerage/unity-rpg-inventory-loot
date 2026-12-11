using UnityEngine;

namespace RpgInventory.Demo
{
    [DisallowMultipleComponent]
    public sealed class Station : Interactable
    {
        #region Inspector

        [Header("Station")]
        [SerializeField, Tooltip("Side panel opened next to the backpack.")]
        internal SidePanel panel = SidePanel.Stash;

        [SerializeField, Tooltip("Verb used in the interaction prompt.")]
        internal string verb = "Open";

        #endregion

        #region Properties

        public SidePanel Panel => panel;
        public override bool IsAvailable => true;
        public override string Prompt => $"{verb} {displayName}";

        #endregion

        #region Public API

        public override void Interact()
        {
            if (GameSession.Instance != null)
            {
                GameSession.Instance.RequestPanel(panel);
            }
        }

        #endregion
    }
}
