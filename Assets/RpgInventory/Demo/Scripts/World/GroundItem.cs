using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory.Demo
{
    [DisallowMultipleComponent]
    public sealed class GroundItem : MonoBehaviour
    {
        #region Inspector

        [Header("Visuals")]
        [SerializeField, Tooltip("Block tinted with the item's icon color.")]
        internal Renderer body;

        [SerializeField, Tooltip("Light beam tinted with the rarity color.")]
        internal Renderer beam;

        [SerializeField, Tooltip("Brightness multiplier of the beam color.")]
        internal float beamIntensity = 2.2f;

        [SerializeField, Tooltip("Beam height for the lowest rarity tier that shows a beam.")]
        internal float beamBaseHeight = 2.2f;

        [SerializeField, Tooltip("Extra beam height for every rarity tier above that.")]
        internal float beamHeightPerTier = 1.1f;

        [Header("Motion")]
        [SerializeField, Min(0.05f), Tooltip("Seconds the item takes to fly to its landing spot.")]
        internal float tossDuration = 0.45f;

        [SerializeField, Tooltip("Peak height of the toss arc.")]
        internal float tossHeight = 1.5f;

        [SerializeField, Tooltip("Height the item floats at after landing.")]
        internal float hoverHeight = 0.4f;

        [SerializeField, Tooltip("Vertical bob distance.")]
        internal float bobAmplitude = 0.07f;

        [SerializeField, Tooltip("Degrees per second the item spins.")]
        internal float spinSpeed = 70f;

        [SerializeField, Tooltip("Height of the name label above the ground.")]
        internal float labelHeight = 1f;

        #endregion

        #region State

        private static readonly List<GroundItem> active = new List<GroundItem>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock block;
        private Vector3 from;
        private Vector3 landing;
        private float age;
        private float pickupDelay;

        #endregion

        #region Properties

        public static IReadOnlyList<GroundItem> Active => active;
        public ItemInstance Item { get; private set; }
        public bool CanPickUp => Item != null && age >= pickupDelay;
        public Vector3 LandingPosition => landing;
        public Vector3 LabelPosition => new Vector3(transform.position.x, labelHeight, transform.position.z);

        #endregion

        #region Unity Callbacks

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            active.Clear();
        }

        private void OnEnable()
        {
            active.Add(this);
        }

        private void OnDisable()
        {
            active.Remove(this);
        }

        private void Update()
        {
            age += Time.deltaTime;
            float progress = Mathf.Clamp01(age / tossDuration);
            Vector3 position = Vector3.Lerp(from, landing, progress);
            float bob = progress >= 1f ? Mathf.Sin((age - tossDuration) * 2.6f) * bobAmplitude : 0f;
            position.y = Mathf.Lerp(from.y, hoverHeight, progress) + Mathf.Sin(progress * Mathf.PI) * tossHeight + bob;
            transform.position = position;

            if (body != null)
            {
                body.transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            }

            if (beam != null)
            {
                Vector3 beamPosition = beam.transform.position;
                beamPosition.y = beam.transform.lossyScale.y;
                beam.transform.position = beamPosition;
                beam.transform.rotation = Quaternion.identity;
            }
        }

        #endregion

        #region Public API

        public void Initialize(ItemInstance item, Vector3 origin, Vector3 landingPosition, float delay)
        {
            Item = item;
            from = origin;
            landing = landingPosition;
            pickupDelay = delay;
            age = 0f;
            transform.position = origin;
            block ??= new MaterialPropertyBlock();
            name = "Ground " + item.DisplayName;

            if (body != null)
            {
                float width = Mathf.Clamp(0.2f * item.Definition.Width + 0.12f, 0.3f, 0.75f);
                float length = Mathf.Clamp(0.2f * item.Definition.Height + 0.12f, 0.3f, 0.95f);
                body.transform.localScale = new Vector3(width, 0.22f, length);
                body.transform.localRotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
                block.SetColor(BaseColorId, item.Definition.IconColor);
                body.SetPropertyBlock(block);
            }

            if (beam == null)
            {
                return;
            }

            int tier = item.Rarity.Tier;
            beam.gameObject.SetActive(tier > 0);

            if (tier > 0)
            {
                float height = beamBaseHeight + beamHeightPerTier * (tier - 1);
                Vector3 scale = beam.transform.localScale;
                beam.transform.localScale = new Vector3(scale.x, height * 0.5f, scale.z);
                Color color = item.Rarity.Color * beamIntensity;
                color.a = 0.85f;
                block.SetColor(BaseColorId, color);
                beam.SetPropertyBlock(block);
            }
        }

        #endregion
    }
}
