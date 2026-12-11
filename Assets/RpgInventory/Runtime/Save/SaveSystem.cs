using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RpgInventory
{
    [Serializable]
    public sealed class SavedGridItem
    {
        public ItemInstance item;
        public int x;
        public int y;
        public bool rotated;
    }

    [Serializable]
    public sealed class SavedEquippedItem
    {
        public string slot;
        public ItemInstance item;
    }

    [Serializable]
    public sealed class SaveData
    {
        public int version;
        public int gold;
        public List<SavedGridItem> bag = new List<SavedGridItem>();
        public List<SavedGridItem> stash = new List<SavedGridItem>();
        public List<SavedEquippedItem> equipment = new List<SavedEquippedItem>();
    }

    public readonly struct LoadReport
    {
        public readonly bool Success;
        public readonly int SourceVersion;
        public readonly int Restored;
        public readonly int Relocated;
        public readonly int Dropped;

        public LoadReport(bool success, int sourceVersion, int restored, int relocated, int dropped)
        {
            Success = success;
            SourceVersion = sourceVersion;
            Restored = restored;
            Relocated = relocated;
            Dropped = dropped;
        }
    }

    public static class SaveSystem
    {
        #region Constants

        public const int CurrentVersion = 2;

        #endregion

        #region Legacy Formats

        [Serializable]
        private sealed class VersionProbe
        {
            public int version;
        }

        [Serializable]
        private sealed class SaveDataV1
        {
            public int gold;
            public List<SavedItemV1> items = new List<SavedItemV1>();
            public List<string> equipped = new List<string>();
        }

        [Serializable]
        private sealed class SavedItemV1
        {
            public string id;
            public int count;
            public int x;
            public int y;
        }

        #endregion

        #region Public API

        public static SaveData Capture(InventoryProfile profile)
        {
            SaveData data = new SaveData { version = CurrentVersion, gold = profile.Wallet.Gold };
            CaptureGrid(profile.Bag, data.bag);
            CaptureGrid(profile.Stash, data.stash);

            for (int i = 0; i < Equipment.AllSlots.Length; i++)
            {
                ItemInstance item = profile.Equipment.Get(Equipment.AllSlots[i]);

                if (item != null)
                {
                    data.equipment.Add(new SavedEquippedItem { slot = Equipment.AllSlots[i].ToString(), item = item });
                }
            }

            return data;
        }

        public static string ToJson(InventoryProfile profile, bool prettyPrint = true)
        {
            return JsonUtility.ToJson(Capture(profile), prettyPrint);
        }

        public static SaveData Parse(string json, out int sourceVersion)
        {
            sourceVersion = 0;

            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                VersionProbe probe = JsonUtility.FromJson<VersionProbe>(json);
                sourceVersion = probe != null ? probe.version : 0;

                switch (sourceVersion)
                {
                    case 1:
                        return Migrate(JsonUtility.FromJson<SaveDataV1>(json));
                    case CurrentVersion:
                        return JsonUtility.FromJson<SaveData>(json);
                    default:
                        return null;
                }
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static LoadReport FromJson(string json, ItemDatabase database, InventoryProfile profile)
        {
            SaveData data = Parse(json, out int sourceVersion);

            if (data == null)
            {
                return new LoadReport(false, sourceVersion, 0, 0, 0);
            }

            int restored = 0;
            int relocated = 0;
            int dropped = 0;
            profile.Bag.Clear();
            profile.Stash.Clear();
            profile.Equipment.Clear();
            profile.Wallet.Set(data.gold);
            ApplyGrid(data.bag, profile.Bag, database, ref restored, ref relocated, ref dropped);
            ApplyGrid(data.stash, profile.Stash, database, ref restored, ref relocated, ref dropped);

            for (int i = 0; i < data.equipment.Count; i++)
            {
                SavedEquippedItem saved = data.equipment[i];

                if (saved == null || !database.Resolve(saved.item))
                {
                    dropped++;
                    continue;
                }

                bool hasSlot = Enum.TryParse(saved.slot, out EquipSlot slot) && Equipment.Accepts(slot, saved.item.Definition) && profile.Equipment.Get(slot) == null;

                if (!hasSlot)
                {
                    hasSlot = profile.Equipment.TryFindSlot(saved.item.Definition, out slot) && profile.Equipment.Get(slot) == null;
                }

                if (hasSlot && !profile.Equipment.IsBlocked(slot) && profile.Equipment.Equip(saved.item, slot, null))
                {
                    restored++;
                }
                else if (profile.Bag.TryAdd(saved.item))
                {
                    relocated++;
                }
                else
                {
                    dropped++;
                }
            }

            return new LoadReport(true, sourceVersion, restored, relocated, dropped);
        }

        public static void WriteFile(string path, string json)
        {
            string directory = Path.GetDirectoryName(path);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, json);
        }

        public static bool TryReadFile(string path, out string json)
        {
            json = null;

            if (!File.Exists(path))
            {
                return false;
            }

            json = File.ReadAllText(path);
            return true;
        }

        #endregion

        #region Private Methods

        private static void CaptureGrid(GridInventory grid, List<SavedGridItem> target)
        {
            for (int i = 0; i < grid.Items.Count; i++)
            {
                grid.TryGetPlacement(grid.Items[i], out GridPlacement placement);
                target.Add(new SavedGridItem { item = placement.Item, x = placement.X, y = placement.Y, rotated = placement.Rotated });
            }
        }

        private static void ApplyGrid(List<SavedGridItem> source, GridInventory grid, ItemDatabase database, ref int restored, ref int relocated, ref int dropped)
        {
            for (int i = 0; i < source.Count; i++)
            {
                SavedGridItem saved = source[i];

                if (saved == null || !database.Resolve(saved.item))
                {
                    dropped++;
                    continue;
                }

                saved.item.SetCount(Mathf.Min(saved.item.Count, saved.item.Definition.MaxStack));

                if (grid.Place(saved.item, saved.x, saved.y, saved.rotated))
                {
                    restored++;
                }
                else if (grid.TryAdd(saved.item))
                {
                    relocated++;
                }
                else
                {
                    dropped++;
                }
            }
        }

        private static SaveData Migrate(SaveDataV1 legacy)
        {
            SaveData data = new SaveData { version = CurrentVersion, gold = Mathf.Max(0, legacy.gold) };

            for (int i = 0; i < legacy.items.Count; i++)
            {
                SavedItemV1 old = legacy.items[i];
                data.bag.Add(new SavedGridItem { item = ItemInstance.CreateUnresolved(old.id, old.count), x = old.x, y = old.y });
            }

            for (int i = 0; i < legacy.equipped.Count; i++)
            {
                data.equipment.Add(new SavedEquippedItem { slot = string.Empty, item = ItemInstance.CreateUnresolved(legacy.equipped[i], 1) });
            }

            return data;
        }

        #endregion
    }
}
