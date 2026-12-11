using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RpgInventory.Demo
{
    public enum SidePanel
    {
        Stash,
        Crafting,
        Vendor
    }

    public enum StartingContainer
    {
        Bag,
        Stash,
        Vendor
    }

    [Serializable]
    public struct StartingItem
    {
        #region Inspector

        [Tooltip("Item granted when the session starts.")]
        public ItemDefinition item;

        [Min(1), Tooltip("Stack size for stackable items.")]
        public int count;

        [Tooltip("Rarity forced on equipment. Empty rolls a rarity.")]
        public Rarity rarity;

        [Min(1), Tooltip("Item level used when rolling affixes.")]
        public int itemLevel;

        [Tooltip("Container that receives the item.")]
        public StartingContainer container;

        #endregion
    }

    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class GameSession : MonoBehaviour
    {
        #region Types

        private sealed class SessionRandom : IRandomSource
        {
            private IRandomSource inner = new UnityRandomSource();

            public void Use(IRandomSource source)
            {
                inner = source;
            }

            public float NextFloat()
            {
                return inner.NextFloat();
            }

            public int NextInt(int minInclusive, int maxInclusive)
            {
                return inner.NextInt(minInclusive, maxInclusive);
            }
        }

        #endregion

        #region Inspector

        [Header("Content")]
        [SerializeField, Tooltip("Database used to generate items and resolve save files.")]
        internal ItemDatabase database;

        [SerializeField, Tooltip("Recipes offered in the crafting panel.")]
        internal List<CraftingRecipe> recipes = new List<CraftingRecipe>();

        [Header("Containers")]
        [SerializeField, Tooltip("Backpack size in cells.")]
        internal Vector2Int bagSize = new Vector2Int(10, 6);

        [SerializeField, Tooltip("Stash size in cells.")]
        internal Vector2Int stashSize = new Vector2Int(10, 8);

        [SerializeField, Tooltip("Vendor stock size in cells.")]
        internal Vector2Int vendorSize = new Vector2Int(10, 8);

        [SerializeField, Min(0), Tooltip("Gold the player starts with.")]
        internal int startingGold = 60;

        [SerializeField, Tooltip("Items placed in the containers when the session starts.")]
        internal List<StartingItem> startingItems = new List<StartingItem>();

        [Header("Vendor")]
        [SerializeField, Min(1f), Tooltip("Vendor price as a multiple of item value.")]
        internal float buyMarkup = 1.5f;

        [SerializeField, Range(0f, 1f), Tooltip("Share of item value paid when selling.")]
        internal float sellRate = 0.4f;

        [Header("Character")]
        [SerializeField, Tooltip("Stats the character has without equipment.")]
        internal List<StatValue> baseStats = new List<StatValue>();

        [SerializeField, Tooltip("Stat that sets maximum health.")]
        internal StatDefinition healthStat;

        [SerializeField, Tooltip("Stat that sets hit damage.")]
        internal StatDefinition damageStat;

        [SerializeField, Tooltip("Stat that reduces damage taken.")]
        internal StatDefinition armorStat;

        [SerializeField, Tooltip("Stat that sets critical hit chance in percent.")]
        internal StatDefinition critStat;

        [SerializeField, Tooltip("Stat that shortens the time between attacks, in percent.")]
        internal StatDefinition attackSpeedStat;

        [SerializeField, Tooltip("Stat that raises movement speed, in percent.")]
        internal StatDefinition moveSpeedStat;

        [SerializeField, Tooltip("Stat that shifts rolled rarity upward, in percent.")]
        internal StatDefinition magicFindStat;

        [Header("World Drops")]
        [SerializeField, Tooltip("Prefab spawned for every item on the ground.")]
        internal GroundItem groundItemPrefab;

        [SerializeField, Tooltip("Transform items are dropped next to when discarded.")]
        internal Transform player;

        [SerializeField, Tooltip("Half size of the area drops may land in.")]
        internal Vector2 dropBounds = new Vector2(12f, 8f);

        [SerializeField, Tooltip("Closest and farthest distance drops land from their source.")]
        internal Vector2 dropDistance = new Vector2(1.3f, 2.4f);

        [Header("Feedback")]
        [SerializeField, Tooltip("Color of neutral messages.")]
        internal Color infoColor = new Color(0.86f, 0.84f, 0.78f);

        [SerializeField, Tooltip("Color of warning messages.")]
        internal Color warningColor = new Color(0.95f, 0.45f, 0.4f);

        [SerializeField, Tooltip("Color of gold messages.")]
        internal Color goldColor = new Color(1f, 0.82f, 0.3f);

        [SerializeField, Tooltip("Color of healing messages.")]
        internal Color healColor = new Color(0.5f, 0.88f, 0.55f);

        #endregion

        #region State

        private readonly SessionRandom random = new SessionRandom();
        private readonly List<ItemInstance> lootBuffer = new List<ItemInstance>();
        private LootRoller roller;
        private float fullBagNoticeTime = -10f;

        #endregion

        #region Events

        public event Action<string, Color> Notified;
        public event Action<string, Color, Vector3> FloatingTextRequested;
        public event Action<SidePanel> PanelRequested;
        public event Action HealthChanged;

        #endregion

        #region Properties

        public static GameSession Instance { get; private set; }
        public ItemDatabase Database => database;
        public IReadOnlyList<CraftingRecipe> Recipes => recipes;
        public InventoryProfile Profile { get; private set; }
        public Vendor Vendor { get; private set; }
        public CraftingService Crafting { get; private set; }
        public ItemGenerator Generator { get; private set; }
        public CharacterSheet Sheet { get; private set; }
        public float Health { get; private set; }
        public bool InputBlocked { get; set; }
        public string SavePath { get; set; }
        public float MaxHealth => Mathf.Max(1f, Sheet.Get(healthStat));
        public float Damage => Mathf.Max(1f, Sheet.Get(damageStat));
        public float Armor => Sheet.Get(armorStat);
        public float CritChance => Sheet.Get(critStat);
        public float AttackSpeedBonus => Sheet.Get(attackSpeedStat) / 100f;
        public float MoveSpeedBonus => Sheet.Get(moveSpeedStat) / 100f;
        public float MagicFind => Sheet.Get(magicFindStat) / 100f;
        public Color InfoColor => infoColor;
        public Color WarningColor => warningColor;
        public Color GoldColor => goldColor;

        #endregion

        #region Unity Callbacks

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            SavePath = Path.Combine(Application.persistentDataPath, "inventory-save.json");
            Profile = new InventoryProfile(bagSize.x, bagSize.y, stashSize.x, stashSize.y, startingGold);
            Vendor = new Vendor(new GridInventory(vendorSize.x, vendorSize.y), buyMarkup, sellRate);
            Generator = new ItemGenerator(database, random);
            Crafting = new CraftingService(Generator);
            roller = new LootRoller(Generator, random);
            Sheet = new CharacterSheet(baseStats, Profile.Equipment);
            Sheet.Changed += OnSheetChanged;
            GrantStartingItems();
            Health = MaxHealth;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        #endregion

        #region Loot

        public void Reseed(int seed)
        {
            random.Use(new SeededRandomSource(seed));
        }

        public int SpawnLoot(LootTable table, int itemLevel, float bonusMagicFind, Vector3 origin, Vector3 facing, float arcDegrees)
        {
            lootBuffer.Clear();
            roller.Roll(table, new LootContext(itemLevel, MagicFind + bonusMagicFind), lootBuffer);
            bool fullCircle = arcDegrees >= 359f;
            float arc = Mathf.Clamp(arcDegrees, 0f, 360f) * Mathf.Deg2Rad;
            float centerAngle = fullCircle ? UnityEngine.Random.value * Mathf.PI * 2f : Mathf.Atan2(facing.z, facing.x);
            int steps = fullCircle ? lootBuffer.Count : Mathf.Max(1, lootBuffer.Count - 1);

            for (int i = 0; i < lootBuffer.Count; i++)
            {
                float spread = lootBuffer.Count == 1 && !fullCircle ? 0.5f : i / (float)steps;
                float angle = centerAngle + (spread - 0.5f) * arc;
                float distance = Mathf.Lerp(dropDistance.x, dropDistance.y, UnityEngine.Random.value);
                Vector3 landing = origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                SpawnGroundItem(lootBuffer[i], origin + Vector3.up * 0.8f, landing, 0.7f);
            }

            int gold = roller.RollGold(table);

            if (gold > 0)
            {
                Profile.Wallet.Add(gold);
                FloatingTextRequested?.Invoke($"+{gold} gold", goldColor, origin + Vector3.up * 1.6f);
            }

            return lootBuffer.Count;
        }

        public GroundItem DropToGround(ItemInstance item)
        {
            Vector3 origin = player != null ? player.position : transform.position;
            Vector2 offset = UnityEngine.Random.insideUnitCircle.normalized * 1.6f;
            return SpawnGroundItem(item, origin + Vector3.up, origin + new Vector3(offset.x, 0f, offset.y), 2.5f);
        }

        public GroundItem SpawnGroundItem(ItemInstance item, Vector3 from, Vector3 landing, float pickupDelay)
        {
            landing.x = Mathf.Clamp(landing.x, -dropBounds.x, dropBounds.x);
            landing.z = Mathf.Clamp(landing.z, -dropBounds.y, dropBounds.y);
            landing.y = 0f;
            GroundItem ground = Instantiate(groundItemPrefab);
            ground.Initialize(item, from, landing, pickupDelay);
            return ground;
        }

        public bool TryPickUp(GroundItem ground)
        {
            if (ground == null || ground.Item == null)
            {
                return false;
            }

            string name = ground.Item.Count > 1 ? $"{ground.Item.DisplayName} x{ground.Item.Count}" : ground.Item.DisplayName;

            if (!Profile.Bag.TryAdd(ground.Item))
            {
                if (Time.time - fullBagNoticeTime > 2f)
                {
                    fullBagNoticeTime = Time.time;
                    Notify("Backpack is full", warningColor);
                }

                return false;
            }

            Notify($"Picked up {name}", ground.Item.Rarity.Color);
            Destroy(ground.gameObject);
            return true;
        }

        #endregion

        #region Actions

        public bool UseItem(ItemInstance item)
        {
            if (item == null || !item.Definition.IsConsumable || !Profile.Bag.Contains(item))
            {
                return false;
            }

            if (Health >= MaxHealth)
            {
                Notify("Already at full health", infoColor);
                return false;
            }

            float restore = item.Definition.RestoreHealth;
            string name = item.Definition.DisplayName;
            Profile.Bag.Take(item, 1);
            Heal(restore);
            Notify($"Used {name}: +{restore:0} health", healColor);
            return true;
        }

        public CraftResult Craft(CraftingRecipe recipe)
        {
            CraftResult result = Crafting.Craft(recipe, Profile.Bag, Profile.Wallet, MagicFind, out ItemInstance crafted);

            switch (result)
            {
                case CraftResult.Success:
                    Notify($"Crafted {crafted.DisplayName}", crafted.Rarity.Color);
                    break;
                case CraftResult.NoSpace:
                    Notify("No room in the backpack for the result", warningColor);
                    break;
                case CraftResult.NotEnoughGold:
                    Notify("Not enough gold", warningColor);
                    break;
                default:
                    Notify("Missing ingredients", warningColor);
                    break;
            }

            return result;
        }

        public void RequestPanel(SidePanel panel)
        {
            PanelRequested?.Invoke(panel);
        }

        public void Notify(string message, Color color)
        {
            Notified?.Invoke(message, color);
        }

        public void ShowFloatingText(string message, Color color, Vector3 worldPosition)
        {
            FloatingTextRequested?.Invoke(message, color, worldPosition);
        }

        #endregion

        #region Health

        public void DamagePlayer(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            Health = Mathf.Max(1f, Health - amount);
            HealthChanged?.Invoke();
        }

        public void Heal(float amount)
        {
            Health = Mathf.Min(MaxHealth, Health + Mathf.Max(0f, amount));
            HealthChanged?.Invoke();
        }

        #endregion

        #region Save And Load

        public void Save()
        {
            SaveSystem.WriteFile(SavePath, SaveSystem.ToJson(Profile));
            Notify("Game saved", infoColor);
        }

        public bool Load()
        {
            if (!SaveSystem.TryReadFile(SavePath, out string json))
            {
                Notify("No save file found", warningColor);
                return false;
            }

            LoadReport report = SaveSystem.FromJson(json, database, Profile);

            if (!report.Success)
            {
                Notify("Save file could not be read", warningColor);
                return false;
            }

            Health = Mathf.Min(Health, MaxHealth);
            HealthChanged?.Invoke();
            Notify(report.Dropped > 0 ? $"Game loaded, {report.Dropped} items could not be restored" : "Game loaded", infoColor);
            return true;
        }

        #endregion

        #region Private Methods

        private void GrantStartingItems()
        {
            for (int i = 0; i < startingItems.Count; i++)
            {
                StartingItem entry = startingItems[i];

                if (entry.item == null)
                {
                    continue;
                }

                ItemInstance item = entry.item.IsStackable
                    ? Generator.CreateStack(entry.item, entry.count)
                    : Generator.Create(entry.item, Mathf.Max(1, entry.itemLevel), 0f, entry.rarity);

                switch (entry.container)
                {
                    case StartingContainer.Stash:
                        Profile.Stash.TryAdd(item);
                        break;
                    case StartingContainer.Vendor:
                        Vendor.Stock.TryAdd(item);
                        break;
                    default:
                        Profile.Bag.TryAdd(item);
                        break;
                }
            }
        }

        private void OnSheetChanged()
        {
            if (Health > MaxHealth)
            {
                Health = MaxHealth;
            }

            HealthChanged?.Invoke();
        }

        #endregion
    }
}
