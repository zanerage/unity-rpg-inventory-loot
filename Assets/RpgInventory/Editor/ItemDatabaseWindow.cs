using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RpgInventory.EditorTools
{
    public sealed class ItemDatabaseWindow : EditorWindow
    {
        #region Constants

        private const float ListWidth = 290f;
        private const float PreviewCell = 22f;

        #endregion

        #region State

        private readonly List<ItemDefinition> filtered = new List<ItemDefinition>();
        private readonly List<string> issues = new List<string>();
        private readonly Dictionary<string, int> idCounts = new Dictionary<string, int>();
        private ItemDatabase database;
        private ItemDefinition selected;
        private Editor selectedEditor;
        private string search = string.Empty;
        private int categoryIndex;
        private Vector2Int bagSize = new Vector2Int(10, 6);
        private Vector2 listScroll;
        private Vector2 detailScroll;
        private string[] categoryOptions;

        #endregion

        #region Unity Callbacks

        [MenuItem("Tools/RPG Inventory/Item Database")]
        public static void Open()
        {
            ItemDatabaseWindow window = GetWindow<ItemDatabaseWindow>("Item Database");
            window.minSize = new Vector2(760f, 460f);
        }

        private void OnEnable()
        {
            string[] names = Enum.GetNames(typeof(ItemCategory));
            categoryOptions = new string[names.Length + 1];
            categoryOptions[0] = "All categories";
            Array.Copy(names, 0, categoryOptions, 1, names.Length);

            if (database == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:ItemDatabase");

                if (guids.Length > 0)
                {
                    database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }
        }

        private void OnDisable()
        {
            DestroyImmediate(selectedEditor);
        }

        private void OnGUI()
        {
            DrawToolbar();

            if (database == null)
            {
                EditorGUILayout.HelpBox("Assign an Item Database asset, or run Tools > RPG Inventory > Rebuild Demo Content to generate one.", MessageType.Info);
                return;
            }

            CountIds();

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawList();
                DrawDetails();
            }
        }

        #endregion

        #region Toolbar

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                database = (ItemDatabase)EditorGUILayout.ObjectField(database, typeof(ItemDatabase), false, GUILayout.Width(220f));
                GUILayout.Space(8f);
                GUILayout.Label("Bag", GUILayout.Width(28f));
                bagSize.x = Mathf.Max(1, EditorGUILayout.IntField(bagSize.x, GUILayout.Width(32f)));
                GUILayout.Label("x", GUILayout.Width(10f));
                bagSize.y = Mathf.Max(1, EditorGUILayout.IntField(bagSize.y, GUILayout.Width(32f)));
                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(database == null))
                {
                    if (GUILayout.Button("New Item", EditorStyles.toolbarButton, GUILayout.Width(70f)))
                    {
                        CreateItem(null);
                    }

                    using (new EditorGUI.DisabledScope(selected == null))
                    {
                        if (GUILayout.Button("Duplicate", EditorStyles.toolbarButton, GUILayout.Width(70f)))
                        {
                            CreateItem(selected);
                        }
                    }
                }
            }
        }

        #endregion

        #region List

        private void DrawList()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(ListWidth)))
            {
                search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
                categoryIndex = EditorGUILayout.Popup(categoryIndex, categoryOptions);
                Filter();
                EditorGUILayout.LabelField($"{filtered.Count} of {database.Items.Count} items", EditorStyles.miniLabel);

                using (EditorGUILayout.ScrollViewScope scroll = new EditorGUILayout.ScrollViewScope(listScroll))
                {
                    listScroll = scroll.scrollPosition;

                    for (int i = 0; i < filtered.Count; i++)
                    {
                        DrawRow(filtered[i]);
                    }
                }

                List<string> all = ItemDatabaseValidator.Validate(database, bagSize.x, bagSize.y);
                MessageType type = all.Count == 0 ? MessageType.Info : MessageType.Warning;
                EditorGUILayout.HelpBox(all.Count == 0 ? "No validation issues." : $"{all.Count} validation issue(s) in this database.", type);
            }
        }

        private void DrawRow(ItemDefinition item)
        {
            Rect row = EditorGUILayout.GetControlRect(false, 22f);

            if (item == selected)
            {
                EditorGUI.DrawRect(row, new Color(0.24f, 0.48f, 0.9f, 0.35f));
            }

            Rect swatch = new Rect(row.x + 3f, row.y + 4f, 14f, 14f);
            EditorGUI.DrawRect(swatch, item.IconColor);
            Rect label = new Rect(row.x + 22f, row.y + 2f, row.width - 110f, 18f);
            GUI.Label(label, item.DisplayName);
            Rect info = new Rect(row.xMax - 86f, row.y + 2f, 62f, 18f);
            GUI.Label(info, $"{item.Category} {item.Width}x{item.Height}", EditorStyles.miniLabel);

            if (HasIssues(item))
            {
                Rect warning = new Rect(row.xMax - 20f, row.y + 2f, 18f, 18f);
                GUI.Label(warning, EditorGUIUtility.IconContent("console.warnicon.sml"));
            }

            if (Event.current.type == EventType.MouseDown && row.Contains(Event.current.mousePosition))
            {
                Select(item);
                Event.current.Use();
            }
        }

        private void Filter()
        {
            filtered.Clear();
            IReadOnlyList<ItemDefinition> items = database.Items;

            for (int i = 0; i < items.Count; i++)
            {
                ItemDefinition item = items[i];

                if (item == null)
                {
                    continue;
                }

                if (categoryIndex > 0 && (int)item.Category != categoryIndex - 1)
                {
                    continue;
                }

                bool matches = string.IsNullOrEmpty(search)
                    || item.DisplayName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                    || item.Id.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

                if (matches)
                {
                    filtered.Add(item);
                }
            }
        }

        #endregion

        #region Details

        private void DrawDetails()
        {
            using (new EditorGUILayout.VerticalScope())
            {
                if (selected == null)
                {
                    EditorGUILayout.HelpBox("Select an item on the left, or create a new one.", MessageType.None);
                    return;
                }

                using (EditorGUILayout.ScrollViewScope scroll = new EditorGUILayout.ScrollViewScope(detailScroll))
                {
                    detailScroll = scroll.scrollPosition;
                    CollectIssues(selected);

                    for (int i = 0; i < issues.Count; i++)
                    {
                        EditorGUILayout.HelpBox(issues[i], MessageType.Warning);
                    }

                    DrawFootprint(selected);
                    EditorGUI.BeginChangeCheck();
                    Editor.CreateCachedEditor(selected, null, ref selectedEditor);
                    selectedEditor.OnInspectorGUI();

                    if (EditorGUI.EndChangeCheck())
                    {
                        database.Invalidate();
                    }

                    EditorGUILayout.Space();

                    if (GUILayout.Button("Select Asset In Project", GUILayout.Width(180f)))
                    {
                        EditorGUIUtility.PingObject(selected);
                        Selection.activeObject = selected;
                    }
                }
            }
        }

        private void DrawFootprint(ItemDefinition item)
        {
            int width = Mathf.Clamp(item.Width, 1, 12);
            int height = Mathf.Clamp(item.Height, 1, 12);
            EditorGUILayout.LabelField($"Footprint {item.Width} x {item.Height}", EditorStyles.boldLabel);
            Rect area = GUILayoutUtility.GetRect(width * PreviewCell, height * PreviewCell, GUILayout.ExpandWidth(false));

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Rect cell = new Rect(area.x + x * PreviewCell, area.y + y * PreviewCell, PreviewCell - 2f, PreviewCell - 2f);
                    EditorGUI.DrawRect(cell, item.IconColor);
                }
            }

            EditorGUILayout.Space();
        }

        #endregion

        #region Validation

        private void CountIds()
        {
            idCounts.Clear();
            IReadOnlyList<ItemDefinition> items = database.Items;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null || string.IsNullOrEmpty(items[i].Id))
                {
                    continue;
                }

                idCounts.TryGetValue(items[i].Id, out int count);
                idCounts[items[i].Id] = count + 1;
            }
        }

        private bool HasIssues(ItemDefinition item)
        {
            CollectIssues(item);
            return issues.Count > 0;
        }

        private void CollectIssues(ItemDefinition item)
        {
            issues.Clear();
            ItemDatabaseValidator.Validate(item, bagSize.x, bagSize.y, issues);

            if (!string.IsNullOrEmpty(item.Id) && idCounts.TryGetValue(item.Id, out int count) && count > 1)
            {
                issues.Add($"{item.name}: id '{item.Id}' is used by {count} items.");
            }
        }

        #endregion

        #region Commands

        private void Select(ItemDefinition item)
        {
            selected = item;
            GUI.FocusControl(null);
            Repaint();
        }

        private void CreateItem(ItemDefinition source)
        {
            string databasePath = AssetDatabase.GetAssetPath(database);
            string folder = Path.GetDirectoryName(databasePath).Replace('\\', '/') + "/Items";

            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), "Items");
            }

            ItemDefinition item = source != null ? Instantiate(source) : CreateInstance<ItemDefinition>();
            item.displayName = source != null ? source.DisplayName + " Copy" : "New Item";
            item.id = UniqueId(source != null ? source.Id + "_copy" : "new_item");
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{item.displayName.Replace(" ", string.Empty)}.asset");
            AssetDatabase.CreateAsset(item, path);
            Undo.RecordObject(database, "Add Item");
            database.items.Add(item);
            database.Invalidate();
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            search = string.Empty;
            categoryIndex = 0;
            Select(item);
        }

        private string UniqueId(string baseId)
        {
            string id = baseId;
            int suffix = 2;

            while (database.GetItem(id) != null)
            {
                id = $"{baseId}_{suffix}";
                suffix++;
            }

            return id;
        }

        #endregion
    }
}
