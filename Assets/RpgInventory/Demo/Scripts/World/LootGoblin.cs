using System.Collections.Generic;
using UnityEngine;

namespace RpgInventory.Demo
{
    [DisallowMultipleComponent]
    public sealed class LootGoblin : MonoBehaviour
    {
        #region Inspector

        [Header("Identity")]
        [SerializeField, Tooltip("Name shown above the health bar.")]
        internal string displayName = "Loot Goblin";

        [SerializeField, Min(1f), Tooltip("Health restored on every respawn.")]
        internal float maxHealth = 70f;

        [Header("Loot")]
        [SerializeField, Tooltip("Table rolled when the goblin dies.")]
        internal LootTable table;

        [SerializeField, Min(1), Tooltip("Item level of the equipment it drops.")]
        internal int itemLevel = 8;

        [SerializeField, Min(0.5f), Tooltip("Seconds until the goblin comes back.")]
        internal float respawnSeconds = 4f;

        [Header("Combat")]
        [SerializeField, Min(0f), Tooltip("Damage returned to the player on every hit, before armor.")]
        internal float thornsDamage = 9f;

        [SerializeField, Range(0f, 1f), Tooltip("Damage removed per point of player armor.")]
        internal float armorFactor = 0.25f;

        [Header("Visuals")]
        [SerializeField, Tooltip("Root that is hidden while the goblin is dead.")]
        internal Transform model;

        [SerializeField, Tooltip("Height of the health bar above the ground.")]
        internal float barHeight = 2.3f;

        [SerializeField, Tooltip("Color of regular damage numbers.")]
        internal Color hitColor = Color.white;

        [SerializeField, Tooltip("Color of critical damage numbers.")]
        internal Color critColor = new Color(1f, 0.78f, 0.25f);

        #endregion

        #region State

        private static readonly List<LootGoblin> all = new List<LootGoblin>();
        private float respawnTimer;
        private float punch;
        private float bobTime;

        #endregion

        #region Properties

        public static IReadOnlyList<LootGoblin> All => all;
        public string DisplayName => displayName;
        public float Health { get; private set; }
        public float MaxHealth => maxHealth;
        public bool IsAlive => Health > 0f;
        public int Deaths { get; private set; }
        public Vector3 BarPosition => transform.position + Vector3.up * barHeight;

        #endregion

        #region Unity Callbacks

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
        }

        private void OnEnable()
        {
            all.Add(this);
            Health = maxHealth;
        }

        private void OnDisable()
        {
            all.Remove(this);
        }

        private void Update()
        {
            if (!IsAlive)
            {
                respawnTimer -= Time.deltaTime;

                if (respawnTimer <= 0f)
                {
                    Respawn();
                }

                return;
            }

            if (model == null)
            {
                return;
            }

            bobTime += Time.deltaTime;
            punch = Mathf.Lerp(punch, 0f, 1f - Mathf.Exp(-12f * Time.deltaTime));
            float squash = 1f + Mathf.Sin(bobTime * 3f) * 0.03f;
            model.localScale = new Vector3(1f + punch * 0.35f, squash - punch * 0.3f, 1f + punch * 0.35f);
        }

        #endregion

        #region Public API

        public void Hit(float damage, bool critical)
        {
            if (!IsAlive || damage <= 0f)
            {
                return;
            }

            GameSession session = GameSession.Instance;
            Health = Mathf.Max(0f, Health - damage);
            punch = 1f;

            if (session != null)
            {
                string text = critical ? $"{damage:0}!" : $"{damage:0}";
                session.ShowFloatingText(text, critical ? critColor : hitColor, transform.position + Vector3.up * 1.8f);
                session.DamagePlayer(Mathf.Max(1f, thornsDamage - session.Armor * armorFactor));
            }

            if (Health <= 0f)
            {
                Die(session);
            }
        }

        #endregion

        #region Private Methods

        private void Die(GameSession session)
        {
            Deaths++;
            respawnTimer = respawnSeconds;

            if (model != null)
            {
                model.gameObject.SetActive(false);
            }

            if (session != null)
            {
                session.SpawnLoot(table, itemLevel, 0f, transform.position, transform.forward, 360f);
            }
        }

        private void Respawn()
        {
            Health = maxHealth;
            punch = 0f;

            if (model != null)
            {
                model.localScale = Vector3.one;
                model.gameObject.SetActive(true);
            }
        }

        #endregion
    }
}
