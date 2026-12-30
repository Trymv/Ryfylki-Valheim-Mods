# Ryfylki - UI

A new look for the inventory, the character window and the screen while you play. In wood, bronze and the game's own pictures.
Works alone, and together with [Ryfylki - Quality of Life+](../QualityOfLife/README.md) it gets more buttons.

## Inventory

- A row above your items: a search field, and the buttons Sort, Restock, Store and a small bin. The buttons belong to Quality of Life+ and only
  show when that mod is installed and the feature is on.
- Searching dims everything that does not match. With Quality of Life+ it also looks in nearby chests.

## Character window

- Stands beside the inventory: head, cloak, chest, belt, legs and utility on the left, necklace, four rings and trinket on the right, your character
  in the middle, and three potions and three arrows below. The weight is between utility and trinket.
- Nothing in the game fits the necklace and the rings yet. They are ready for a later mod.
- Attributes: health, stamina, Eitr, armour and how much damage you resist. The list gets a scroll bar when it is longer than the window.
- The hammer for repairing stands in the upper right corner of the crafting window.
- Keys (F7 to change): `Y` `U` `I` drink potions, `H` `J` `N` choose arrows. Hold `Left Alt` and scroll while you aim to change arrows.

## Screen

- Health, stamina and Eitr in the upper left corner, always the same size. Eitr hides when you have none. Numbers on the left, on the right or off.
- Buffs in one row below the bars, debuffs in the next.
- Lower left corner: a painting where active abilities will be one day, the boss power beside it, and rows for potions, arrows and food.
- The bar with keys 1 to 8 stands at the bottom. It can fade away some seconds after use (0 = always shown, the default),
  completely or to a low opacity.
- The mini map can be moved to any corner and made larger or smaller.

Press **F7** for the settings. Every part can be switched off or made larger and smaller.

## Install

1. Install [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/).
2. Put `RyfylkiUI.dll` in `BepInEx/plugins/RyfylkiUI`.
3. If you use Quality of Life+, update it at the same time. Versions up to 0.9.0 have their own slots, and then the slots here stay off.

Only you need the mod on a server.

**Before you remove the mod:** take everything out of the character window. Those places are not part of the normal game, and the game drops what is in them.

## Known limits

- Early version. Not tested on a server.
- Made for keyboard and mouse. With a controller the character window may be hard to reach.

## For other mods: attributes

Other mods can fill the list without needing this one. Offer a `Func<string>` through `ModLinks` (in [Shared](../Shared/ModLinks.cs)):

```csharp
ModLinks.Offer(ModLinks.Attribute + "Strength", new Func<string>(() => "12"));
```

The names are in [AttributeList.cs](src/Sheet/AttributeList.cs), such as `Level`, `Vitality`, `ShadowResistance` and `CurseResistance`. A line without a
value does not show. `ModLinks.IsNecklace` and `ModLinks.IsRing` tell which items fit those places.

## Build

Copy `RyfylkiUI.local.props.example` to `RyfylkiUI.local.props`, write your folders in it, and run:

```
dotnet build UI -c Release -o UI/build/mod
```

> Unofficial fan project. It is not made by or affiliated with Iron Gate or Coffee Stain. The code was written with Claude.
