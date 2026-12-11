using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RpgInventory.EditorTools
{
    public sealed class LootSimulatorWindow : EditorWindow
    {
        #region State

        private readonly List<ItemDefinition> itemOrder = new List<ItemDefinition>();
        private readonly List<Rarity> rarityOrder = new List<Rarity>();
        private ItemDatabase database;
        private LootTable table;
        private int rolls = 10000;
        private int itemLevel = 10;
        private float magicFindPercent;
        private int seed = 12345;
        private LootSimulationResult result;
        private Dictionary<ItemDefinition, float> expected;
        private float simulatedMagicFind;
        private Vector2 scroll;

        #endregion

        #region Unity Callbacks

        [MenuItem("Tools/RPG Inventory/Loot Table Simulator")]
        public static void Open()
        {
            LootSimulatorWindow window = GetWindow<LootSimulatorWindow>("Loot Simulator");
            window.minSize = new Vector2(560f, 420f);
        }

        private void OnEnable()
        {
            if (database == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:ItemDatabase");

                if (guids.Length > 0)
                {
                    database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }

            if (table == null && Selection.activeObject is LootTable selectedTable)
            {
                table = selectedTable;
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Setup", EditorStyles.boldLabel);
            database = (ItemDatabase)EditorGUILayout.ObjectField("Item Database", database, typeof(ItemDatabase), false);
            table = (LootTable)EditorGUILayout.ObjectField("Loot Table", table, typeof(LootTable), false);
            rolls = Mathf.Clamp(EditorGUILayout.IntField("Rolls", rolls), 1, 1000000);
            itemLevel = Mathf.Max(1, EditorGUILayout.IntField("Item Level", itemLevel));
            magicFindPercent = Mathf.Max(0f, EditorGUILayout.FloatField("Magic Find %", magicFindPercent));
            seed = EditorGUILayout.IntField("Seed", seed);

            using (new EditorGUI.DisabledScope(database == null || table == null))
            {
                if (GUILayout.Button($"Roll {rolls:N0} times", GUILayout.Height(26f)))
                {
                    Run();
                }
            }

            if (result == null)
            {
                EditorGUILayout.HelpBox("Pick a loot table and roll it to compare real drop rates against the expected values.", MessageType.Info);
                return;
            }

            using (EditorGUILayout.ScrollViewScope view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;
                DrawItems();
                DrawRarities();
            }
        }

        #endregion

        #region Simulation

        private void Run()
        {
            simulatedMagicFind = magicFindPercent / 100f;
            result = LootSimulator.Run(table, database, rolls, new LootContext(itemLevel, simulatedMagicFind), seed);
            expected = LootMath.ExpectedQuantities(table);
            itemOrder.Clear();

            foreach (KeyValuePair<ItemDefinition, float> pair in expected)
            {
                itemOrder.Add(pair.Key);
            }

            itemOrder.Sort((a, b) => expected[b].CompareTo(expected[a]));
            rarityOrder.Clear();
            rarityOrder.AddRange(database.Rarities);
            rarityOrder.Sort((a, b) => a.Tier.CompareTo(b.Tier));
        }

        #endregion

        #region Drawing

        private void DrawItems()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Items per roll ({result.Rolls:N0} rolls, average gold {result.TotalGold / (float)result.Rolls:0.0})", EditorStyles.boldLabel);
            DrawHeader("Item", "Total", "Per roll", "Expected", "Difference");

            for (int i = 0; i < itemOrder.Count; i++)
            {
                ItemDefinition item = itemOrder[i];
                result.ItemQuantities.TryGetValue(item, out int total);
                float actual = result.AveragePerRoll(item);
                float target = expected[item];
                float difference = target > 0f ? (actual - target) / target * 100f : 0f;
                DrawRow(item.DisplayName, item.IconColor, total.ToString("N0"), actual.ToString("0.0000"), target.ToString("0.0000"), $"{difference:+0.0;-0.0}%");
            }
        }

        private void DrawRarities()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Rarity of equipment drops ({result.EquipmentDrops:N0} items, magic find {simulatedMagicFind * 100f:0}%)", EditorStyles.boldLabel);
            DrawHeader("Rarity", "Count", "Share", "Expected", "Difference");

            for (int i = 0; i < rarityOrder.Count; i++)
            {
                Rarity rarity = rarityOrder[i];
                result.RarityCounts.TryGetValue(rarity, out int count);
                float actual = result.RarityShare(rarity) * 100f;
                float target = RarityRoller.GetChance(database.Rarities, rarity, simulatedMagicFind) * 100f;
                DrawRow(rarity.DisplayName, rarity.Color, count.ToString("N0"), $"{actual:0.00}%", $"{target:0.00}%", $"{actual - target:+0.00;-0.00} pt");
            }
        }

        private static void DrawHeader(string first, string second, string third, string fourth, string fifth)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Space(20f);
                GUILayout.Label(first, EditorStyles.miniBoldLabel, GUILayout.Width(180f));
                GUILayout.Label(second, EditorStyles.miniBoldLabel, GUILayout.Width(80f));
                GUILayout.Label(third, EditorStyles.miniBoldLabel, GUILayout.Width(80f));
                GUILayout.Label(fourth, EditorStyles.miniBoldLabel, GUILayout.Width(80f));
                GUILayout.Label(fifth, EditorStyles.miniBoldLabel, GUILayout.Width(80f));
                GUILayout.FlexibleSpace();
            }
        }

        private static void DrawRow(string name, Color color, string second, string third, string fourth, string fifth)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                Rect swatch = GUILayoutUtility.GetRect(14f, 14f, GUILayout.Width(14f));
                swatch.y += 3f;
                swatch.height = 12f;
                EditorGUI.DrawRect(swatch, color);
                GUILayout.Label(name, GUILayout.Width(180f));
                GUILayout.Label(second, GUILayout.Width(80f));
                GUILayout.Label(third, GUILayout.Width(80f));
                GUILayout.Label(fourth, GUILayout.Width(80f));
                GUILayout.Label(fifth, GUILayout.Width(80f));
                GUILayout.FlexibleSpace();
            }
        }

        #endregion
    }
}
