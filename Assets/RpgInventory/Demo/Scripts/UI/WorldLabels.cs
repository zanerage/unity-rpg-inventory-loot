using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RpgInventory.Demo
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class WorldLabels : MonoBehaviour
    {
        #region Types

        private sealed class ItemLabel
        {
            public Label Label;
            public Vector2 Position;
            public float Width;
            public int ShownCount;
        }

        private sealed class GoblinBar
        {
            public VisualElement Root;
            public VisualElement Fill;
        }

        private sealed class FloatingText
        {
            public Label Label;
            public Vector3 WorldPosition;
            public float Elapsed;
        }

        #endregion

        #region Inspector

        [Header("Scene")]
        [SerializeField, Tooltip("Session that raises floating text.")]
        internal GameSession session;

        [SerializeField, Tooltip("Player that picks up clicked items.")]
        internal PlayerAvatar player;

        [SerializeField, Tooltip("Camera used to project world positions. Falls back to the main camera.")]
        internal Camera worldCamera;

        [Header("Item Labels")]
        [SerializeField, Min(1f), Tooltip("Vertical space kept between overlapping item labels.")]
        internal float labelSpacing = 22f;

        [Header("Floating Text")]
        [SerializeField, Min(0.1f), Tooltip("Seconds a floating text stays visible.")]
        internal float textDuration = 1f;

        [SerializeField, Tooltip("Panel units a floating text rises over its lifetime.")]
        internal float textRise = 56f;

        #endregion

        #region State

        private readonly Dictionary<GroundItem, ItemLabel> itemLabels = new Dictionary<GroundItem, ItemLabel>();
        private readonly Dictionary<Interactable, Label> nameTags = new Dictionary<Interactable, Label>();
        private readonly Dictionary<LootGoblin, GoblinBar> goblinBars = new Dictionary<LootGoblin, GoblinBar>();
        private readonly List<GroundItem> staleItems = new List<GroundItem>();
        private readonly List<ItemLabel> placed = new List<ItemLabel>();
        private readonly List<FloatingText> texts = new List<FloatingText>();
        private readonly Stack<FloatingText> textPool = new Stack<FloatingText>();
        private VisualElement layer;

        #endregion

        #region Unity Callbacks

        private void Start()
        {
            layer = GetComponent<UIDocument>().rootVisualElement.Q<VisualElement>("world-layer");

            if (worldCamera == null)
            {
                worldCamera = Camera.main;
            }

            if (session != null)
            {
                session.FloatingTextRequested += OnFloatingTextRequested;
            }
        }

        private void OnDestroy()
        {
            if (session != null)
            {
                session.FloatingTextRequested -= OnFloatingTextRequested;
            }
        }

        private void LateUpdate()
        {
            if (layer == null || layer.panel == null || worldCamera == null)
            {
                return;
            }

            UpdateNameTags();
            UpdateItemLabels();
            UpdateGoblinBars();
            UpdateTexts();
        }

        #endregion

        #region Name Tags

        private void UpdateNameTags()
        {
            IReadOnlyList<Interactable> interactables = Interactable.All;

            for (int i = 0; i < interactables.Count; i++)
            {
                Interactable target = interactables[i];

                if (!nameTags.TryGetValue(target, out Label tag))
                {
                    tag = new Label(target.DisplayName) { pickingMode = PickingMode.Ignore };
                    tag.AddToClassList("name-tag");
                    tag.style.color = target.LabelColor;
                    layer.Add(tag);
                    nameTags.Add(target, tag);
                }

                Vector2 position = Project(target.LabelPosition);
                tag.style.left = position.x;
                tag.style.top = position.y;
                tag.style.opacity = target.IsAvailable ? 1f : 0.35f;
            }
        }

        #endregion

        #region Item Labels

        private void UpdateItemLabels()
        {
            IReadOnlyList<GroundItem> items = GroundItem.Active;
            placed.Clear();

            for (int i = 0; i < items.Count; i++)
            {
                GroundItem ground = items[i];

                if (ground.Item == null)
                {
                    continue;
                }

                if (!itemLabels.TryGetValue(ground, out ItemLabel view))
                {
                    view = CreateItemLabel(ground);
                    itemLabels.Add(ground, view);
                }

                if (view.ShownCount != ground.Item.Count)
                {
                    view.ShownCount = ground.Item.Count;
                    view.Label.text = ground.Item.Count > 1 ? $"{ground.Item.DisplayName} x{ground.Item.Count}" : ground.Item.DisplayName;
                    view.Width = view.Label.text.Length * 7.4f + 22f;
                }

                view.Position = Project(ground.LabelPosition);
                placed.Add(view);
            }

            placed.Sort((a, b) => b.Position.y.CompareTo(a.Position.y));

            for (int i = 0; i < placed.Count; i++)
            {
                ItemLabel current = placed[i];
                bool moved = true;

                while (moved)
                {
                    moved = false;

                    for (int j = 0; j < i; j++)
                    {
                        ItemLabel other = placed[j];
                        bool overlapsX = Mathf.Abs(current.Position.x - other.Position.x) < (current.Width + other.Width) * 0.5f;
                        bool overlapsY = Mathf.Abs(current.Position.y - other.Position.y) < labelSpacing;

                        if (overlapsX && overlapsY)
                        {
                            current.Position.y = other.Position.y - labelSpacing;
                            moved = true;
                        }
                    }
                }

                current.Label.style.left = current.Position.x;
                current.Label.style.top = current.Position.y;
            }

            staleItems.Clear();

            foreach (KeyValuePair<GroundItem, ItemLabel> pair in itemLabels)
            {
                if (pair.Key == null)
                {
                    staleItems.Add(pair.Key);
                }
            }

            for (int i = 0; i < staleItems.Count; i++)
            {
                itemLabels[staleItems[i]].Label.RemoveFromHierarchy();
                itemLabels.Remove(staleItems[i]);
            }
        }

        private ItemLabel CreateItemLabel(GroundItem ground)
        {
            Label label = new Label();
            label.AddToClassList("ground-label");
            Color rarity = ground.Item.Rarity.Color;
            label.style.color = rarity;
            Color border = new Color(rarity.r, rarity.g, rarity.b, ground.Item.Rarity.Tier > 0 ? 0.75f : 0.25f);
            label.style.borderTopColor = border;
            label.style.borderBottomColor = border;
            label.style.borderLeftColor = border;
            label.style.borderRightColor = border;
            label.RegisterCallback<PointerDownEvent>(pointerEvent =>
            {
                if (pointerEvent.button == 0 && player != null && ground != null)
                {
                    player.TryClickPickUp(ground);
                    pointerEvent.StopPropagation();
                }
            });
            layer.Add(label);
            return new ItemLabel { Label = label, ShownCount = -1 };
        }

        #endregion

        #region Goblin Bars

        private void UpdateGoblinBars()
        {
            IReadOnlyList<LootGoblin> goblins = LootGoblin.All;

            for (int i = 0; i < goblins.Count; i++)
            {
                LootGoblin goblin = goblins[i];

                if (!goblinBars.TryGetValue(goblin, out GoblinBar bar))
                {
                    bar = CreateGoblinBar(goblin);
                    goblinBars.Add(goblin, bar);
                }

                bar.Root.style.display = goblin.IsAlive ? DisplayStyle.Flex : DisplayStyle.None;
                Vector2 position = Project(goblin.BarPosition);
                bar.Root.style.left = position.x;
                bar.Root.style.top = position.y;
                bar.Fill.style.width = Length.Percent(Mathf.Clamp01(goblin.Health / goblin.MaxHealth) * 100f);
            }
        }

        private GoblinBar CreateGoblinBar(LootGoblin goblin)
        {
            VisualElement root = new VisualElement { pickingMode = PickingMode.Ignore };
            root.AddToClassList("world-bar");
            Label name = new Label(goblin.DisplayName) { pickingMode = PickingMode.Ignore };
            name.AddToClassList("world-bar-name");
            VisualElement track = new VisualElement { pickingMode = PickingMode.Ignore };
            track.AddToClassList("world-bar-track");
            VisualElement fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.AddToClassList("world-bar-fill");
            track.Add(fill);
            root.Add(name);
            root.Add(track);
            layer.Add(root);
            return new GoblinBar { Root = root, Fill = fill };
        }

        #endregion

        #region Floating Text

        private void OnFloatingTextRequested(string message, Color color, Vector3 worldPosition)
        {
            if (layer == null)
            {
                return;
            }

            FloatingText text = textPool.Count > 0 ? textPool.Pop() : CreateText();
            text.Label.text = message;
            text.Label.style.color = color;
            text.Label.style.display = DisplayStyle.Flex;
            text.WorldPosition = worldPosition + new Vector3(Random.Range(-0.3f, 0.3f), 0f, 0f);
            text.Elapsed = 0f;
            texts.Add(text);
        }

        private FloatingText CreateText()
        {
            Label label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList("floating-text");
            layer.Add(label);
            return new FloatingText { Label = label };
        }

        private void UpdateTexts()
        {
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                FloatingText text = texts[i];
                text.Elapsed += Time.deltaTime;
                float progress = text.Elapsed / textDuration;

                if (progress >= 1f)
                {
                    text.Label.style.display = DisplayStyle.None;
                    texts.RemoveAt(i);
                    textPool.Push(text);
                    continue;
                }

                Vector2 position = Project(text.WorldPosition);
                text.Label.style.left = position.x;
                text.Label.style.top = position.y - textRise * progress;
                text.Label.style.opacity = 1f - progress * progress;
            }
        }

        #endregion

        #region Private Methods

        private Vector2 Project(Vector3 worldPosition)
        {
            return RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, worldPosition, worldCamera);
        }

        #endregion
    }
}
