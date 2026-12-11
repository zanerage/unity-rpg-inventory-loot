# RPG Inventory, Loot and Crafting for Unity

A grid inventory with drag and drop, equipment, randomly rolled affixes, nested loot tables, crafting, a vendor and versioned saves, with a playable loot room that exercises every part of it.

![Loot room demo](Docs/demo.gif)

Items, rarities, affixes, loot tables and recipes are all ScriptableObject assets. Adding a new sword, a new "of the Bear" suffix or a new boss drop table is a matter of creating assets; no code changes are needed.

## What is in the box

| Area | What it does |
| --- | --- |
| **Grid inventory** | Items of any footprint (1x1 to 2x4 in the demo), rotation, stacking, merge, split, first-fit auto placement, sort, snapshots and rollback. |
| **Transfers** | Move, merge or swap between any two grids, with a side-effect-free preview that drives the green / red placement highlight. |
| **Equipment** | Nine slots, two ring slots, two-handed weapons that block the off hand, displaced items returned to the bag, stat totals. |
| **Items** | Rarity tiers with magic find, prefixes and suffixes with item-level tiers and category rules, generated names such as *Keen Hunting Bow of the Bear*. |
| **Loot tables** | Weighted entries, nested tables, guaranteed drops, quantity ranges, a "nothing" weight and gold ranges. Expected drop rates are computed analytically. |
| **Crafting** | Recipes with ingredients, gold cost, output item level and a minimum rarity. A failed craft rolls the bag back. |
| **Vendor** | Buy and sell with markup and sell rate, backed by the same grid as every other container. |
| **Save / load** | Versioned JSON with a migration from the version 1 format, and a load report of restored, relocated and dropped items. |
| **UI** | UI Toolkit screen: backpack, stash, paper doll, crafting list, vendor, tooltips with compare-to-equipped, stat panel, world loot labels. |
| **Tooling** | Item Database window, Loot Table Simulator window and a one-click demo content builder. |
| **Tests** | 109 edit-mode tests for the rules and 10 play-mode tests that run the real loot room scene. |

## Try it

1. Open the project with **Unity 6000.3** (URP).
2. Open `Assets/RpgInventory/Demo/Scenes/LootRoom.unity` and press Play.

| Input | Action |
| --- | --- |
| `WASD` | Move |
| `E` | Open a chest, the stash, the workbench or the vendor |
| `Space` / `LMB` | Hit the loot goblin |
| `I` / `Tab` | Toggle the inventory |
| Walk over or click loot | Pick it up |
| Drag | Move items between backpack, stash, vendor and equipment slots |
| `R` or right-click while dragging | Rotate the item |
| Right-click | Equip, use, buy, or send to the backpack |
| `Shift` + click | Split a stack |
| `Ctrl` + click | Quick move, or sell while the vendor is open |
| Drop outside the panels | Throw the item on the ground |

Three chests roll different tables at different item levels and refill after a few seconds. The golden chest rolls with bonus magic find. The loot goblin drops its sack when it dies and hits back, so the potions have a job. The workbench turns ore, wood, leather and herbs into ingots, potions and rolled weapons.

![Inventory screenshot](Docs/inventory.png)

### Editor tools

- **Tools > RPG Inventory > Item Database** lists every item with search and a category filter, creates and duplicates items, edits the selected one in place and flags validation problems: duplicate ids, footprints that cannot fit the bag, stackable equipment, consumables with no effect.
- **Tools > RPG Inventory > Loot Table Simulator** rolls a table thousands of times with a seed, item level and magic find, then shows the measured drop rate of every item and rarity next to the expected value.
- **Tools > RPG Inventory > Rebuild Demo Content** regenerates the render pipeline assets, materials, textures, 24 items, 5 rarities, 14 affixes, 10 loot tables, 7 recipes, prefabs and the scene.

## Architecture

```mermaid
flowchart LR
    Data[ScriptableObject data<br/>items, rarities, affixes, tables, recipes] --> Generator[ItemGenerator]
    Tables[LootTable] --> Roller[LootRoller]
    Roller --> Generator
    Generator --> Instance[ItemInstance]
    Instance --> Grid[GridInventory]
    Grid <--> Transfer[GridTransfer]
    Grid <--> Equip[Equipment]
    Equip --> Sheet[CharacterSheet]
    Grid --> Craft[CraftingService]
    Grid <--> Vendor[Vendor]
    Profile[InventoryProfile<br/>bag, stash, equipment, wallet] --> Save[SaveSystem JSON]
    Grid -->|Changed| UI[UI Toolkit screen]
    Equip -->|Changed| UI
```

The runtime assembly has no dependency on the demo and no MonoBehaviours. Every rule lives in a plain C# class (`GridInventory`, `GridTransfer`, `Equipment`, `ItemGenerator`, `LootRoller`, `CraftingService`, `Vendor`, `SaveSystem`), so it runs in edit-mode tests without a scene and could run on a server. Containers raise a `Changed` event; the UI redraws from that and never reaches into gameplay state. The UI handles pointer input through three public methods (`PointerDown`, `PointerMove`, `PointerUp`), which is how the play-mode tests drag real items around the real screen.

### How an item is rolled

```
rarity weight = weight * (1 + magicFind * tier)
affix count   = random between the rarity's min and max
affix pool    = affixes that allow the item's category and have a tier unlocked at the item level
affix value   = random inside the highest unlocked tier
base stats    = base * rarity stat multiplier
value         = base value * rarity value multiplier * (1 + 0.2 per affix)
```

Common items have no affixes; legendary items roll five or six, at most three prefixes and three suffixes, never the same affix twice. All randomness goes through `IRandomSource`, so tests and the simulator are seeded and repeatable.

## Add content without code

**A new item**

1. Open **Tools > RPG Inventory > Item Database** and press **New Item**, or use **Create > RPG Inventory > Item Definition** and add it to the database asset.
2. Set the id, name, category, icon shape and color, footprint and stack size.
3. For equipment, pick the equip slot and add base stats. For a consumable, set the health it restores.

**A new affix**

1. **Create > RPG Inventory > Affix Definition**, then add it to the database's affix list.
2. Choose prefix or suffix, the label, the stat and its weight.
3. Add tiers: each one unlocks at an item level and has a value range.
4. Optionally limit it to item categories. An empty list means any equipment.

**A new loot table**

1. **Create > RPG Inventory > Loot Table**.
2. Add entries. Each entry is an item or another table, with a weight and a quantity range.
3. Set the number of rolls, the weight of rolling nothing, guaranteed entries and the gold range.
4. Assign it to a `LootChest` or `LootGoblin`, and check the rates in the Loot Table Simulator.

## Use it from code

The framework works without the demo. This rolls a table, files the drops and writes a save:

```csharp
ItemGenerator generator = new ItemGenerator(database, new SeededRandomSource(seed));
LootRoller roller = new LootRoller(generator, new SeededRandomSource(seed + 1));
InventoryProfile profile = new InventoryProfile(10, 6, 10, 8, gold: 50);

foreach (ItemInstance drop in roller.Roll(bossTable, new LootContext(itemLevel: 20, magicFind: 0.5f)))
{
    if (!profile.Bag.TryAdd(drop))
    {
        profile.Stash.TryAdd(drop);
    }
}

profile.Wallet.Add(roller.RollGold(bossTable));
string json = SaveSystem.ToJson(profile);
```

Swapping the random source is one small class, for example to roll loot from a server seed:

```csharp
public sealed class ServerRandomSource : IRandomSource
{
    private readonly System.Random random;

    public ServerRandomSource(int seed)
    {
        random = new System.Random(seed);
    }

    public float NextFloat()
    {
        return (float)random.NextDouble();
    }

    public int NextInt(int minInclusive, int maxInclusive)
    {
        return random.Next(minInclusive, maxInclusive + 1);
    }
}
```

## Project layout

```
Assets/RpgInventory
├── Runtime      Framework: items, affixes, loot, grids, equipment, crafting, vendor, saves
├── Demo         Loot room scene, player, chests, goblin, UI Toolkit screen, data assets
├── Editor       Item Database window, Loot Table Simulator window, demo content builder
└── Tests        Edit-mode rule tests and play-mode loot room tests
```

## Tests

Open **Window > General > Test Runner**, or run from the command line:

```
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml
```

The edit-mode suite covers grid placement and rotation, stacking, transfers and swaps, equipment rules, item generation, loot table distribution against the expected rates, crafting, vendor trades, save round trips and the version 1 migration. The play-mode suite loads the loot room and opens a chest, picks up loot, fights the goblin, equips by right-click and by drag, moves an item to the stash, splits a stack, crafts, buys from the vendor and saves and loads.

## Requirements

- Unity 6000.3 or newer
- Universal Render Pipeline, Input System and UI Toolkit (all resolved by the package manifest)

## License

MIT. See [LICENSE](LICENSE).

Built by Mario Antolovic · [mario-gamedev.com](https://mario-gamedev.com)
