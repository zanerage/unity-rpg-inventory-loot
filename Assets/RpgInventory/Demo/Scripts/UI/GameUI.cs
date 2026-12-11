using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace RpgInventory.Demo
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameUI : MonoBehaviour
    {
        #region Inspector

        [Header("Scene")]
        [SerializeField, Tooltip("Session whose inventory is displayed.")]
        internal GameSession session;

        [SerializeField, Tooltip("Player used for interaction prompts.")]
        internal PlayerAvatar player;

        [Header("Layout")]
        [SerializeField, Min(24), Tooltip("Size of one inventory cell in panel units.")]
        internal int cellSize = 48;

        [Header("Message Feed")]
        [SerializeField, Min(1), Tooltip("Most messages shown at once.")]
        internal int maxFeedLines = 6;

        [SerializeField, Min(0.5f), Tooltip("Seconds a message stays on screen.")]
        internal float feedLifetime = 4.5f;

        #endregion

        #region State

        private VisualElement screenElement;
        private VisualElement feed;
        private VisualElement healthFill;
        private Label healthLabel;
        private Label goldLabel;
        private Label prompt;
        private VisualElement controls;
        private int shownGold = -1;
        private float shownHealth = -1f;
        private float shownMaxHealth = -1f;

        #endregion

        #region Properties

        public InventoryScreen Inventory { get; private set; }

        #endregion

        #region Unity Callbacks

        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            screenElement = root.Q<VisualElement>("screen");
            feed = root.Q<VisualElement>("feed");
            healthFill = root.Q<VisualElement>("health-fill");
            healthLabel = root.Q<Label>("health-label");
            goldLabel = root.Q<Label>("gold-label");
            prompt = root.Q<Label>("prompt");
            controls = root.Q<VisualElement>(className: "controls");
            Inventory = new InventoryScreen(root, session, cellSize);
            Inventory.VisibilityChanged += OnScreenVisibilityChanged;
            screenElement.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            screenElement.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            screenElement.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            session.Notified += AddFeedLine;
            session.PanelRequested += Inventory.Open;
        }

        private void OnDestroy()
        {
            if (session != null && Inventory != null)
            {
                session.Notified -= AddFeedLine;
                session.PanelRequested -= Inventory.Open;
            }
        }

        private void Update()
        {
            if (Inventory == null)
            {
                return;
            }

            ReadKeyboard();
            Inventory.Tick();
            UpdateVitals();
            UpdatePrompt();
        }

        #endregion

        #region Input

        private void ReadKeyboard()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
            {
                return;
            }

            if (keyboard.iKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame)
            {
                Inventory.Toggle();
            }
            else if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Inventory.Close();
            }

            if (keyboard.rKey.wasPressedThisFrame)
            {
                Inventory.RotateDrag();
            }
        }

        private void OnPointerDown(PointerDownEvent pointerEvent)
        {
            Inventory.PointerDown(pointerEvent.position, pointerEvent.button, pointerEvent.shiftKey, pointerEvent.ctrlKey);

            if (Inventory.IsDragging && !screenElement.HasPointerCapture(pointerEvent.pointerId))
            {
                screenElement.CapturePointer(pointerEvent.pointerId);
            }
        }

        private void OnPointerMove(PointerMoveEvent pointerEvent)
        {
            Inventory.PointerMove(pointerEvent.position);
        }

        private void OnPointerUp(PointerUpEvent pointerEvent)
        {
            Inventory.PointerUp(pointerEvent.position, pointerEvent.button);

            if (!Inventory.IsDragging && screenElement.HasPointerCapture(pointerEvent.pointerId))
            {
                screenElement.ReleasePointer(pointerEvent.pointerId);
            }
        }

        private void OnScreenVisibilityChanged(bool visible)
        {
            session.InputBlocked = visible;
            controls.style.display = visible ? DisplayStyle.None : DisplayStyle.Flex;
        }

        #endregion

        #region Hud

        private void UpdateVitals()
        {
            int gold = session.Profile.Wallet.Gold;

            if (gold != shownGold)
            {
                shownGold = gold;
                goldLabel.text = $"{gold} gold";
            }

            if (!Mathf.Approximately(session.Health, shownHealth) || !Mathf.Approximately(session.MaxHealth, shownMaxHealth))
            {
                shownHealth = session.Health;
                shownMaxHealth = session.MaxHealth;
                healthFill.style.width = Length.Percent(Mathf.Clamp01(shownHealth / shownMaxHealth) * 100f);
                healthLabel.text = $"{shownHealth:0} / {shownMaxHealth:0}";
            }
        }

        private void UpdatePrompt()
        {
            Interactable target = Inventory.IsOpen || player == null ? null : Interactable.FindNearest(player.transform.position);
            prompt.style.display = target == null ? DisplayStyle.None : DisplayStyle.Flex;

            if (target != null)
            {
                prompt.text = $"E   {target.Prompt}";
            }
        }

        private void AddFeedLine(string message, Color color)
        {
            while (feed.childCount >= maxFeedLines)
            {
                feed.RemoveAt(0);
            }

            Label line = new Label(message) { pickingMode = PickingMode.Ignore };
            line.AddToClassList("feed-line");
            line.style.color = color;
            feed.Add(line);
            long lifetime = (long)(feedLifetime * 1000f);
            line.schedule.Execute(() => line.AddToClassList("feed-line--fading")).StartingIn(lifetime - 500);
            line.schedule.Execute(line.RemoveFromHierarchy).StartingIn(lifetime);
        }

        #endregion
    }
}
