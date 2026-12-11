using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory.Demo
{
    public abstract class Interactable : MonoBehaviour
    {
        #region Inspector

        [Header("Interaction")]
        [SerializeField, Tooltip("Name shown above the object and in the prompt.")]
        internal string displayName = "Object";

        [SerializeField, Min(0.5f), Tooltip("Distance from which the player can interact.")]
        internal float range = 2.4f;

        [SerializeField, Tooltip("Height of the name tag above the object.")]
        internal float labelHeight = 1.8f;

        [SerializeField, Tooltip("Color of the name tag.")]
        internal Color labelColor = new Color(0.9f, 0.86f, 0.74f);

        #endregion

        #region State

        private static readonly List<Interactable> all = new List<Interactable>();

        #endregion

        #region Properties

        public static IReadOnlyList<Interactable> All => all;
        public string DisplayName => displayName;
        public Color LabelColor => labelColor;
        public Vector3 LabelPosition => transform.position + Vector3.up * labelHeight;
        public abstract bool IsAvailable { get; }
        public abstract string Prompt { get; }

        #endregion

        #region Unity Callbacks

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
        }

        protected virtual void OnEnable()
        {
            all.Add(this);
        }

        protected virtual void OnDisable()
        {
            all.Remove(this);
        }

        #endregion

        #region Public API

        public abstract void Interact();

        public static Interactable FindNearest(Vector3 position)
        {
            Interactable best = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < all.Count; i++)
            {
                Interactable candidate = all[i];
                Vector3 offset = candidate.transform.position - position;
                offset.y = 0f;
                float distance = offset.magnitude;

                if (candidate.IsAvailable && distance <= candidate.range && distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            return best;
        }

        #endregion
    }
}
