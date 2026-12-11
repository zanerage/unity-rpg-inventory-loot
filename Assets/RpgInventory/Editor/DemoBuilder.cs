using System.IO;
using RpgInventory.Demo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace RpgInventory.EditorTools
{
    public static partial class DemoBuilder
    {
        #region Constants

        private const string Root = "Assets/RpgInventory/Demo";
        private const string ScenePath = Root + "/Scenes/LootRoom.unity";
        private const float RoomHalfWidth = 13f;
        private const float RoomHalfDepth = 9f;

        #endregion

        #region Public API

        [MenuItem("Tools/RPG Inventory/Rebuild Demo Content")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UniversalRenderPipelineAsset pipeline = BuildRendering();
            ArtSet art = BuildArt();
            DataSet data = BuildData();
            PrefabSet prefabs = BuildPrefabs(art);
            AssetDatabase.SaveAssets();
            BuildScene(scene, art, data, prefabs);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"RPG Inventory demo rebuilt. Pipeline: {pipeline.name}. Scene: {ScenePath}");
        }

        #endregion

        #region Scene

        private static void BuildScene(Scene scene, ArtSet art, DataSet data, PrefabSet prefabs)
        {
            EnsureFolder(Root + "/Scenes");
            BuildEnvironment(art);
            BuildLighting(art);

            PlayerAvatar player = BuildPlayer(art);
            Camera camera = BuildCamera(player.transform);

            GameObject systems = new GameObject("Systems");
            GameSession session = new GameObject("GameSession").AddComponent<GameSession>();
            session.transform.SetParent(systems.transform);
            ConfigureSession(session, data, prefabs, player);
            player.session = session;

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(systems.transform);

            BuildInteractables(art, data, prefabs);

            GameObject uiObject = new GameObject("UI");
            UIDocument document = uiObject.AddComponent<UIDocument>();
            document.panelSettings = BuildPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "/UI/Game.uxml");
            GameUI ui = uiObject.AddComponent<GameUI>();
            ui.session = session;
            ui.player = player;
            WorldLabels labels = uiObject.AddComponent<WorldLabels>();
            labels.session = session;
            labels.player = player;
            labels.worldCamera = camera;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void ConfigureSession(GameSession session, DataSet data, PrefabSet prefabs, PlayerAvatar player)
        {
            session.database = data.Database;
            session.recipes.AddRange(data.Recipes);
            session.groundItemPrefab = prefabs.GroundItem;
            session.player = player.transform;
            session.dropBounds = new Vector2(RoomHalfWidth - 1f, RoomHalfDepth - 1f);
            session.healthStat = data.Health;
            session.damageStat = data.Damage;
            session.armorStat = data.Armor;
            session.critStat = data.Crit;
            session.attackSpeedStat = data.AttackSpeed;
            session.moveSpeedStat = data.MoveSpeed;
            session.magicFindStat = data.MagicFind;
            session.baseStats.Add(new StatValue(data.Damage, 6f));
            session.baseStats.Add(new StatValue(data.Armor, 0f));
            session.baseStats.Add(new StatValue(data.Health, 100f));
            session.baseStats.Add(new StatValue(data.Crit, 5f));
            session.baseStats.Add(new StatValue(data.AttackSpeed, 0f));
            session.baseStats.Add(new StatValue(data.MoveSpeed, 0f));
            session.baseStats.Add(new StatValue(data.MagicFind, 0f));

            AddStart(session, data, "rusty_dagger", 1, data.Common, 1, StartingContainer.Bag);
            AddStart(session, data, "leather_cap", 1, data.Common, 1, StartingContainer.Bag);
            AddStart(session, data, "health_potion", 3, null, 1, StartingContainer.Bag);
            AddStart(session, data, "iron_ore", 6, null, 1, StartingContainer.Bag);
            AddStart(session, data, "oak_wood", 2, null, 1, StartingContainer.Bag);
            AddStart(session, data, "healing_herb", 4, null, 1, StartingContainer.Bag);

            AddStart(session, data, "longsword", 1, data.Magic, 8, StartingContainer.Stash);
            AddStart(session, data, "round_shield", 1, data.Common, 1, StartingContainer.Stash);
            AddStart(session, data, "iron_ingot", 4, null, 1, StartingContainer.Stash);
            AddStart(session, data, "leather_scrap", 5, null, 1, StartingContainer.Stash);
            AddStart(session, data, "ruby", 1, null, 1, StartingContainer.Stash);

            AddStart(session, data, "battle_axe", 1, data.Rare, 10, StartingContainer.Vendor);
            AddStart(session, data, "chainmail", 1, data.Magic, 10, StartingContainer.Vendor);
            AddStart(session, data, "hunting_bow", 1, data.Magic, 10, StartingContainer.Vendor);
            AddStart(session, data, "iron_helm", 1, data.Common, 1, StartingContainer.Vendor);
            AddStart(session, data, "leather_boots", 1, data.Magic, 10, StartingContainer.Vendor);
            AddStart(session, data, "gold_ring", 1, data.Magic, 10, StartingContainer.Vendor);
            AddStart(session, data, "health_potion", 5, null, 1, StartingContainer.Vendor);
            AddStart(session, data, "greater_health_potion", 2, null, 1, StartingContainer.Vendor);
            AddStart(session, data, "iron_ingot", 8, null, 1, StartingContainer.Vendor);
            AddStart(session, data, "oak_wood", 6, null, 1, StartingContainer.Vendor);
            AddStart(session, data, "leather_scrap", 8, null, 1, StartingContainer.Vendor);
        }

        private static void AddStart(GameSession session, DataSet data, string id, int count, Rarity rarity, int itemLevel, StartingContainer container)
        {
            session.startingItems.Add(new StartingItem { item = data.Items[id], count = count, rarity = rarity, itemLevel = itemLevel, container = container });
        }

        private static void BuildEnvironment(ArtSet art)
        {
            GameObject environment = new GameObject("Environment");

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.SetParent(environment.transform);
            floor.transform.localScale = new Vector3((RoomHalfWidth + 1f) / 5f, 1f, (RoomHalfDepth + 1f) / 5f);
            floor.GetComponent<Renderer>().sharedMaterial = art.Floor;

            float width = RoomHalfWidth * 2f + 2f;
            float depth = RoomHalfDepth * 2f + 2f;
            CreateBlock(environment.transform, "WallNorth", new Vector3(0f, 1.6f, RoomHalfDepth + 0.5f), new Vector3(width, 3.2f, 1f), art.Wall, true);
            CreateBlock(environment.transform, "WallSouth", new Vector3(0f, 0.4f, -RoomHalfDepth - 0.5f), new Vector3(width, 0.8f, 1f), art.Wall, true);
            CreateBlock(environment.transform, "WallEast", new Vector3(RoomHalfWidth + 0.5f, 1.1f, 0f), new Vector3(1f, 2.2f, depth), art.Wall, true);
            CreateBlock(environment.transform, "WallWest", new Vector3(-RoomHalfWidth - 0.5f, 1.1f, 0f), new Vector3(1f, 2.2f, depth), art.Wall, true);

            for (int i = 0; i < 4; i++)
            {
                float x = -9f + i * 6f;
                GameObject pillar = CreateBlock(environment.transform, "Pillar" + i, new Vector3(x, 1.9f, RoomHalfDepth - 0.3f), new Vector3(1.1f, 3.8f, 1.1f), art.WallTrim, true);
                CreateBlock(pillar.transform, "Sconce", new Vector3(x, 2.5f, RoomHalfDepth - 1f), new Vector3(0.3f, 0.5f, 0.3f), art.Iron, false);
                CreateBlock(pillar.transform, "Flame", new Vector3(x, 2.95f, RoomHalfDepth - 1f), new Vector3(0.24f, 0.36f, 0.24f), art.Ember, false);
                Light torch = new GameObject("TorchLight").AddComponent<Light>();
                torch.transform.SetParent(pillar.transform);
                torch.transform.position = new Vector3(x, 3.1f, RoomHalfDepth - 1.6f);
                torch.type = LightType.Point;
                torch.color = new Color(1f, 0.62f, 0.3f);
                torch.intensity = 7f;
                torch.range = 9f;
            }

            CreateBlock(environment.transform, "CrateA", new Vector3(10.6f, 0.5f, 6.8f), new Vector3(1f, 1f, 1f), art.Wood, true).transform.Rotate(0f, 18f, 0f);
            CreateBlock(environment.transform, "CrateB", new Vector3(11.4f, 0.4f, 5.4f), new Vector3(0.8f, 0.8f, 0.8f), art.Wood, true).transform.Rotate(0f, -24f, 0f);
            CreateBlock(environment.transform, "CrateC", new Vector3(10.7f, 1.3f, 6.9f), new Vector3(0.7f, 0.6f, 0.7f), art.DarkWood, true).transform.Rotate(0f, 40f, 0f);
            CreateBlock(environment.transform, "Rug", new Vector3(0f, 0.01f, -1.5f), new Vector3(7f, 0.02f, 4.4f), art.Rug, false);
            CreateBlock(environment.transform, "RugBorder", new Vector3(0f, 0.005f, -1.5f), new Vector3(7.5f, 0.01f, 4.9f), art.RugTrim, false);
        }

        private static void BuildLighting(ArtSet art)
        {
            Light sun = new GameObject("KeyLight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.86f, 0.9f, 1f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(56f, -28f, 0f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.4f, 0.42f, 0.52f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.3f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.12f, 0.12f);

            Volume volume = new GameObject("PostProcessing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = BuildVolumeProfile();
        }

        private static PlayerAvatar BuildPlayer(ArtSet art)
        {
            GameObject root = new GameObject("Player");
            root.transform.position = new Vector3(0f, 0f, -2f);
            CharacterController controller = root.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.height = 1.8f;
            controller.radius = 0.4f;

            Transform model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            CreatePart(model, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.75f, 0f), new Vector3(0.78f, 0.75f, 0.78f), art.PlayerBody);
            CreatePart(model, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.72f, 0f), new Vector3(0.56f, 0.56f, 0.56f), art.PlayerSkin);
            CreatePart(model, PrimitiveType.Cube, "Backpack", new Vector3(0f, 0.95f, -0.42f), new Vector3(0.56f, 0.6f, 0.3f), art.Leather);
            CreatePart(model, PrimitiveType.Cube, "Belt", new Vector3(0f, 0.62f, 0f), new Vector3(0.82f, 0.1f, 0.82f), art.Leather);
            CreatePart(model, PrimitiveType.Cube, "Blade", new Vector3(0.52f, 0.95f, 0.3f), new Vector3(0.08f, 0.08f, 0.9f), art.Steel);

            PlayerAvatar avatar = root.AddComponent<PlayerAvatar>();
            avatar.model = model;
            return avatar;
        }

        private static Camera BuildCamera(Transform target)
        {
            GameObject cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 40f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.03f, 0.045f);
            camera.farClipPlane = 100f;
            cameraObject.AddComponent<AudioListener>();
            UniversalAdditionalCameraData cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            TopDownCamera rig = cameraObject.AddComponent<TopDownCamera>();
            rig.target = target;
            Vector3 focus = target.position * rig.followAmount;
            focus.y = 0f;
            cameraObject.transform.position = focus + rig.offset;
            cameraObject.transform.rotation = Quaternion.LookRotation(-rig.offset, Vector3.up);
            return camera;
        }

        private static void BuildInteractables(ArtSet art, DataSet data, PrefabSet prefabs)
        {
            GameObject group = new GameObject("Interactables");
            PlaceChest(group.transform, prefabs, "Wooden Chest", new Vector3(-5.5f, 0f, 6.4f), data.WoodenChest, 4, 0f, art.Iron, new Color(0.85f, 0.78f, 0.62f));
            PlaceChest(group.transform, prefabs, "Iron Chest", new Vector3(0f, 0f, 6.9f), data.IronChest, 10, 0.25f, art.Steel, new Color(0.78f, 0.84f, 0.95f));
            PlaceChest(group.transform, prefabs, "Golden Chest", new Vector3(5.5f, 0f, 6.4f), data.GoldenChest, 18, 1f, art.Gold, new Color(1f, 0.82f, 0.35f));

            LootGoblin goblin = (LootGoblin)PrefabUtility.InstantiatePrefab(prefabs.Goblin);
            goblin.transform.SetParent(group.transform);
            goblin.transform.SetPositionAndRotation(new Vector3(8.5f, 0f, -1.5f), Quaternion.Euler(0f, 200f, 0f));
            goblin.table = data.Goblin;
            PrefabUtility.RecordPrefabInstancePropertyModifications(goblin);
            PrefabUtility.RecordPrefabInstancePropertyModifications(goblin.transform);

            BuildStash(group.transform, art);
            BuildWorkbench(group.transform, art);
            BuildVendor(group.transform, art);
        }

        private static void PlaceChest(Transform parent, PrefabSet prefabs, string name, Vector3 position, LootTable table, int itemLevel, float magicFind, Material trim, Color labelColor)
        {
            LootChest chest = (LootChest)PrefabUtility.InstantiatePrefab(prefabs.Chest);
            chest.name = name;
            chest.transform.SetParent(parent);
            chest.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 180f, 0f));
            chest.displayName = name;
            chest.table = table;
            chest.itemLevel = itemLevel;
            chest.bonusMagicFind = magicFind;
            chest.labelColor = labelColor;
            PrefabUtility.RecordPrefabInstancePropertyModifications(chest);
            PrefabUtility.RecordPrefabInstancePropertyModifications(chest.transform);

            foreach (Renderer renderer in chest.GetComponentsInChildren<Renderer>())
            {
                if (renderer.name.StartsWith("Trim"))
                {
                    renderer.sharedMaterial = trim;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
            }
        }

        private static void BuildStash(Transform parent, ArtSet art)
        {
            Station station = CreateStation(parent, "Stash", new Vector3(-10.6f, 0f, 3.6f), SidePanel.Stash, "Open", new Color(0.6f, 0.78f, 1f), 2.2f);
            Transform root = station.transform;
            CreateLocalBlock(root, "Base", new Vector3(0f, 0.55f, 0f), new Vector3(2.2f, 1.1f, 1.3f), art.DarkWood, true);
            CreateLocalBlock(root, "Lid", new Vector3(0f, 1.25f, 0f), new Vector3(2.3f, 0.3f, 1.4f), art.StashBlue, false);
            CreateLocalBlock(root, "BandLeft", new Vector3(-0.75f, 0.6f, 0f), new Vector3(0.16f, 1.24f, 1.36f), art.Steel, false);
            CreateLocalBlock(root, "BandRight", new Vector3(0.75f, 0.6f, 0f), new Vector3(0.16f, 1.24f, 1.36f), art.Steel, false);
            CreateLocalBlock(root, "Lock", new Vector3(0.68f, 0.95f, 0f), new Vector3(0.1f, 0.3f, 0.26f), art.Gold, false);
        }

        private static void BuildWorkbench(Transform parent, ArtSet art)
        {
            Station station = CreateStation(parent, "Workbench", new Vector3(-10.6f, 0f, -0.4f), SidePanel.Crafting, "Use", new Color(1f, 0.74f, 0.45f), 2.3f);
            Transform root = station.transform;
            CreateLocalBlock(root, "Top", new Vector3(0f, 0.95f, 0f), new Vector3(2.4f, 0.16f, 1.3f), art.Wood, true);
            CreateLocalBlock(root, "LegA", new Vector3(-1f, 0.45f, 0.5f), new Vector3(0.18f, 0.9f, 0.18f), art.DarkWood, false);
            CreateLocalBlock(root, "LegB", new Vector3(1f, 0.45f, 0.5f), new Vector3(0.18f, 0.9f, 0.18f), art.DarkWood, false);
            CreateLocalBlock(root, "LegC", new Vector3(-1f, 0.45f, -0.5f), new Vector3(0.18f, 0.9f, 0.18f), art.DarkWood, false);
            CreateLocalBlock(root, "LegD", new Vector3(1f, 0.45f, -0.5f), new Vector3(0.18f, 0.9f, 0.18f), art.DarkWood, false);
            CreateLocalBlock(root, "AnvilBase", new Vector3(0.5f, 1.15f, 0f), new Vector3(0.4f, 0.24f, 0.36f), art.Iron, false);
            CreateLocalBlock(root, "AnvilTop", new Vector3(0.5f, 1.36f, 0f), new Vector3(0.9f, 0.2f, 0.42f), art.Iron, false);
            CreateLocalBlock(root, "Ingot", new Vector3(-0.55f, 1.09f, 0.2f), new Vector3(0.42f, 0.12f, 0.2f), art.Steel, false);
            CreateLocalBlock(root, "Ember", new Vector3(-0.6f, 1.1f, -0.3f), new Vector3(0.3f, 0.14f, 0.3f), art.Ember, false);
        }

        private static void BuildVendor(Transform parent, ArtSet art)
        {
            Station station = CreateStation(parent, "Vendor", new Vector3(-10.4f, 0f, -5.2f), SidePanel.Vendor, "Trade with", new Color(0.7f, 1f, 0.7f), 3.1f);
            Transform root = station.transform;
            station.range = 2.8f;
            CreateLocalBlock(root, "Counter", new Vector3(0.9f, 0.5f, 0f), new Vector3(0.7f, 1f, 2.6f), art.Wood, true);
            CreateLocalBlock(root, "PostA", new Vector3(0.9f, 1.5f, 1.2f), new Vector3(0.14f, 3f, 0.14f), art.DarkWood, false);
            CreateLocalBlock(root, "PostB", new Vector3(0.9f, 1.5f, -1.2f), new Vector3(0.14f, 3f, 0.14f), art.DarkWood, false);
            GameObject awning = CreateLocalBlock(root, "Awning", new Vector3(0.3f, 2.9f, 0f), new Vector3(2.2f, 0.1f, 2.9f), art.Cloth, false);
            awning.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            CreatePart(root, PrimitiveType.Capsule, "Merchant", new Vector3(-0.2f, 0.8f, 0f), new Vector3(0.8f, 0.8f, 0.8f), art.Cloth);
            CreatePart(root, PrimitiveType.Sphere, "MerchantHead", new Vector3(-0.2f, 1.82f, 0f), new Vector3(0.56f, 0.56f, 0.56f), art.PlayerSkin);
            CreateLocalBlock(root, "Goods", new Vector3(0.9f, 1.1f, 0.6f), new Vector3(0.4f, 0.2f, 0.5f), art.Gold, false);
            CreateLocalBlock(root, "Potion", new Vector3(0.9f, 1.15f, -0.5f), new Vector3(0.2f, 0.3f, 0.2f), art.PotionGlass, false);
        }

        private static Station CreateStation(Transform parent, string name, Vector3 position, SidePanel panel, string verb, Color labelColor, float labelHeight)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = position;
            Station station = root.AddComponent<Station>();
            station.displayName = name;
            station.panel = panel;
            station.verb = verb;
            station.labelColor = labelColor;
            station.labelHeight = labelHeight;
            station.range = 2.6f;
            return station;
        }

        #endregion

        #region Object Helpers

        private static GameObject CreateBlock(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool keepCollider)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.position = position;
            block.transform.localScale = scale;
            block.transform.SetParent(parent, true);
            block.GetComponent<Renderer>().sharedMaterial = material;

            if (!keepCollider)
            {
                Object.DestroyImmediate(block.GetComponent<Collider>());
            }

            return block;
        }

        private static GameObject CreateLocalBlock(Transform parent, string name, Vector3 localPosition, Vector3 scale, Material material, bool keepCollider)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = localPosition;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;

            if (!keepCollider)
            {
                Object.DestroyImmediate(block.GetComponent<Collider>());
            }

            return block;
        }

        private static GameObject CreatePart(Transform parent, PrimitiveType type, string name, Vector3 localPosition, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        #endregion

        #region Asset Helpers

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static T Asset<T>(string folder, string name) where T : ScriptableObject
        {
            string directory = Root + "/" + folder;
            EnsureFolder(directory);
            string path = $"{directory}/{name}.asset";
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);

            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            EditorUtility.SetDirty(asset);
            return asset;
        }

        #endregion
    }
}
