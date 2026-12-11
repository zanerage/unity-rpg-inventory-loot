using RpgInventory.Demo;
using UnityEditor;
using UnityEngine;

namespace RpgInventory.EditorTools
{
    public static partial class DemoBuilder
    {
        #region Types

        private sealed class PrefabSet
        {
            public GroundItem GroundItem;
            public LootChest Chest;
            public LootGoblin Goblin;
        }

        #endregion

        #region Constants

        private const string PrefabFolder = Root + "/Prefabs";

        #endregion

        #region Prefabs

        private static PrefabSet BuildPrefabs(ArtSet art)
        {
            EnsureFolder(PrefabFolder);
            return new PrefabSet
            {
                GroundItem = BuildGroundItem(art),
                Chest = BuildChest(art),
                Goblin = BuildGoblin(art)
            };
        }

        private static GroundItem BuildGroundItem(ArtSet art)
        {
            GameObject root = new GameObject("GroundItem");
            GroundItem ground = root.AddComponent<GroundItem>();
            GameObject body = CreatePart(root.transform, PrimitiveType.Cube, "Body", Vector3.zero, new Vector3(0.4f, 0.22f, 0.4f), art.ItemBody);
            GameObject beam = CreatePart(root.transform, PrimitiveType.Cylinder, "Beam", new Vector3(0f, 1.2f, 0f), new Vector3(0.16f, 1.2f, 0.16f), art.Beam);
            Renderer beamRenderer = beam.GetComponent<Renderer>();
            beamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beamRenderer.receiveShadows = false;
            ground.body = body.GetComponent<Renderer>();
            ground.beam = beamRenderer;
            return SavePrefab(root, "GroundItem").GetComponent<GroundItem>();
        }

        private static LootChest BuildChest(ArtSet art)
        {
            GameObject root = new GameObject("LootChest");
            LootChest chest = root.AddComponent<LootChest>();
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.45f, 0f);
            collider.size = new Vector3(1.5f, 0.9f, 1f);

            CreateLocalBlock(root.transform, "Base", new Vector3(0f, 0.32f, 0f), new Vector3(1.4f, 0.64f, 0.9f), art.Wood, false);
            CreateLocalBlock(root.transform, "TrimLeft", new Vector3(-0.5f, 0.32f, 0f), new Vector3(0.14f, 0.68f, 0.94f), art.Iron, false);
            CreateLocalBlock(root.transform, "TrimRight", new Vector3(0.5f, 0.32f, 0f), new Vector3(0.14f, 0.68f, 0.94f), art.Iron, false);
            CreateLocalBlock(root.transform, "Glow", new Vector3(0f, 0.6f, 0f), new Vector3(1.2f, 0.08f, 0.7f), art.Ember, false);

            Transform lid = new GameObject("LidPivot").transform;
            lid.SetParent(root.transform, false);
            lid.localPosition = new Vector3(0f, 0.64f, -0.45f);
            CreateLocalBlock(lid, "Lid", new Vector3(0f, 0.14f, 0.45f), new Vector3(1.44f, 0.28f, 0.94f), art.DarkWood, false);
            CreateLocalBlock(lid, "TrimLidLeft", new Vector3(-0.5f, 0.14f, 0.45f), new Vector3(0.14f, 0.32f, 0.98f), art.Iron, false);
            CreateLocalBlock(lid, "TrimLidRight", new Vector3(0.5f, 0.14f, 0.45f), new Vector3(0.14f, 0.32f, 0.98f), art.Iron, false);
            CreateLocalBlock(lid, "TrimLock", new Vector3(0f, 0.06f, 0.93f), new Vector3(0.2f, 0.26f, 0.08f), art.Iron, false);

            chest.lid = lid;
            chest.labelHeight = 1.7f;
            return SavePrefab(root, "LootChest").GetComponent<LootChest>();
        }

        private static LootGoblin BuildGoblin(ArtSet art)
        {
            GameObject root = new GameObject("LootGoblin");
            LootGoblin goblin = root.AddComponent<LootGoblin>();
            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.8f, 0f);
            collider.height = 1.6f;
            collider.radius = 0.5f;

            Transform model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            CreatePart(model, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.6f, 0f), new Vector3(0.85f, 0.6f, 0.85f), art.GoblinSkin);
            CreatePart(model, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.38f, 0.05f), new Vector3(0.7f, 0.62f, 0.66f), art.GoblinSkin);
            CreatePart(model, PrimitiveType.Cube, "EarLeft", new Vector3(-0.44f, 1.48f, 0f), new Vector3(0.36f, 0.12f, 0.08f), art.GoblinSkin).transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            CreatePart(model, PrimitiveType.Cube, "EarRight", new Vector3(0.44f, 1.48f, 0f), new Vector3(0.36f, 0.12f, 0.08f), art.GoblinSkin).transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
            CreatePart(model, PrimitiveType.Sphere, "EyeLeft", new Vector3(-0.15f, 1.44f, 0.33f), new Vector3(0.12f, 0.12f, 0.08f), art.GoblinEye);
            CreatePart(model, PrimitiveType.Sphere, "EyeRight", new Vector3(0.15f, 1.44f, 0.33f), new Vector3(0.12f, 0.12f, 0.08f), art.GoblinEye);
            CreatePart(model, PrimitiveType.Sphere, "Sack", new Vector3(0f, 0.95f, -0.5f), new Vector3(0.8f, 0.9f, 0.7f), art.GoblinSack);
            CreatePart(model, PrimitiveType.Cube, "SackTie", new Vector3(0f, 1.42f, -0.5f), new Vector3(0.22f, 0.12f, 0.22f), art.Gold);

            goblin.model = model;
            return SavePrefab(root, "LootGoblin").GetComponent<LootGoblin>();
        }

        private static GameObject SavePrefab(GameObject root, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        #endregion
    }
}
