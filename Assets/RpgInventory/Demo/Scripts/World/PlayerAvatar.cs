using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RpgInventory.Demo
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerAvatar : MonoBehaviour
    {
        #region Inspector

        [Header("Scene")]
        [SerializeField, Tooltip("Session that owns the inventory and character stats.")]
        internal GameSession session;

        [SerializeField, Tooltip("Visual root that turns and lunges.")]
        internal Transform model;

        [Header("Movement")]
        [SerializeField, Min(0f), Tooltip("Units per second before move speed bonuses.")]
        internal float moveSpeed = 6f;

        [SerializeField, Min(0f), Tooltip("Degrees per second the model turns toward its heading.")]
        internal float turnSpeed = 900f;

        [Header("Pickup")]
        [SerializeField, Min(0.1f), Tooltip("Distance at which ground items are collected by walking over them.")]
        internal float pickupRadius = 1.1f;

        [SerializeField, Min(0.1f), Tooltip("Distance from which a clicked ground item can be collected.")]
        internal float clickPickupRadius = 5f;

        [Header("Combat")]
        [SerializeField, Min(0.1f), Tooltip("Distance from which enemies can be hit.")]
        internal float attackRange = 2.6f;

        [SerializeField, Min(0.05f), Tooltip("Seconds between hits before attack speed bonuses.")]
        internal float attackInterval = 0.5f;

        [SerializeField, Min(1f), Tooltip("Damage multiplier of critical hits.")]
        internal float critMultiplier = 2f;

        #endregion

        #region State

        private readonly List<GroundItem> pickupBuffer = new List<GroundItem>();
        private CharacterController controller;
        private Vector3 destination;
        private bool hasDestination;
        private float attackTimer;
        private float lunge;

        #endregion

        #region Properties

        public bool IsWalking => hasDestination;
        public float ClickPickupRadius => clickPickupRadius;

        #endregion

        #region Unity Callbacks

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void Update()
        {
            attackTimer -= Time.deltaTime;
            lunge = Mathf.Lerp(lunge, 0f, 1f - Mathf.Exp(-14f * Time.deltaTime));
            bool blocked = session == null || session.InputBlocked;
            Vector3 direction = blocked ? Vector3.zero : ReadMoveInput();

            if (direction.sqrMagnitude > 0f)
            {
                hasDestination = false;
            }
            else if (hasDestination && !blocked)
            {
                direction = SteerToDestination();
            }

            float speed = session != null ? moveSpeed * (1f + session.MoveSpeedBonus) : moveSpeed;
            controller.SimpleMove(direction * speed);
            Face(direction);

            if (model != null)
            {
                model.localPosition = new Vector3(0f, 0f, lunge * 0.45f);
            }

            if (blocked)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                Interact();
            }

            bool attackPressed = (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame);

            if (attackPressed)
            {
                TryAttack();
            }

            CollectNearbyItems();
        }

        #endregion

        #region Public API

        public void WalkTo(Vector3 position)
        {
            destination = new Vector3(position.x, 0f, position.z);
            hasDestination = true;
        }

        public void StopWalking()
        {
            hasDestination = false;
        }

        public void Teleport(Vector3 position)
        {
            hasDestination = false;
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
        }

        public bool Interact()
        {
            Interactable target = Interactable.FindNearest(transform.position);

            if (target == null)
            {
                return false;
            }

            target.Interact();
            return true;
        }

        public bool TryAttack()
        {
            if (attackTimer > 0f || session == null)
            {
                return false;
            }

            LootGoblin target = FindTarget();

            if (target == null)
            {
                return false;
            }

            bool critical = Random.value * 100f < session.CritChance;
            float damage = session.Damage * (critical ? critMultiplier : 1f);
            attackTimer = attackInterval / (1f + Mathf.Max(0f, session.AttackSpeedBonus));
            lunge = 1f;
            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;

            if (model != null && toTarget.sqrMagnitude > 0.001f)
            {
                model.rotation = Quaternion.LookRotation(toTarget);
            }

            target.Hit(damage, critical);
            return true;
        }

        public bool TryClickPickUp(GroundItem ground)
        {
            if (ground == null || session == null)
            {
                return false;
            }

            Vector3 offset = ground.transform.position - transform.position;
            offset.y = 0f;

            if (offset.magnitude > clickPickupRadius)
            {
                session.Notify("Too far away", session.WarningColor);
                return false;
            }

            return session.TryPickUp(ground);
        }

        #endregion

        #region Private Methods

        private static Vector3 ReadMoveInput()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
            {
                return Vector3.zero;
            }

            float x = 0f;
            float z = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                x -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                x += 1f;
            }

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            {
                z -= 1f;
            }

            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            {
                z += 1f;
            }

            return new Vector3(x, 0f, z).normalized;
        }

        private Vector3 SteerToDestination()
        {
            Vector3 offset = destination - transform.position;
            offset.y = 0f;

            if (offset.magnitude < 0.15f)
            {
                hasDestination = false;
                return Vector3.zero;
            }

            return offset.normalized;
        }

        private void Face(Vector3 direction)
        {
            if (model == null || direction.sqrMagnitude < 0.001f)
            {
                return;
            }

            Quaternion target = Quaternion.LookRotation(direction);
            model.rotation = Quaternion.RotateTowards(model.rotation, target, turnSpeed * Time.deltaTime);
        }

        private LootGoblin FindTarget()
        {
            LootGoblin best = null;
            float bestDistance = attackRange;
            IReadOnlyList<LootGoblin> goblins = LootGoblin.All;

            for (int i = 0; i < goblins.Count; i++)
            {
                Vector3 offset = goblins[i].transform.position - transform.position;
                offset.y = 0f;

                if (goblins[i].IsAlive && offset.magnitude <= bestDistance)
                {
                    best = goblins[i];
                    bestDistance = offset.magnitude;
                }
            }

            return best;
        }

        private void CollectNearbyItems()
        {
            pickupBuffer.Clear();
            IReadOnlyList<GroundItem> items = GroundItem.Active;

            for (int i = 0; i < items.Count; i++)
            {
                Vector3 offset = items[i].LandingPosition - transform.position;
                offset.y = 0f;

                if (items[i].CanPickUp && offset.magnitude <= pickupRadius)
                {
                    pickupBuffer.Add(items[i]);
                }
            }

            for (int i = 0; i < pickupBuffer.Count; i++)
            {
                session.TryPickUp(pickupBuffer[i]);
            }
        }

        #endregion
    }
}
