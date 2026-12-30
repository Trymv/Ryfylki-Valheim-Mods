# Ryfylki - Quality of Life+

A Valheim mod that removes chores: crafting from chests, sorting, own slots for armour, potions and arrows, planting in rows, a portal
map, diving and much more. Every feature has its own switch in the F7 window.

> Unofficial fan project. It is not made by or affiliated with Iron Gate or Coffee Stain. The code was written with Claude.

## Install

Made for Valheim 1.0.32 with BepInExPack Valheim. No other mod is needed.

1. Install BepInExPack Valheim, for example with the r2modman mod manager.
2. Put `RyfylkiQualityOfLife.dll` in the `BepInEx/plugins` folder of the game, or of your r2modman profile
   (Settings, Browse profile folder).
3. Start the game and press **F7** for the settings. Search at the top, or choose a category on the left.

**Back up your world and character first, and read "Before you remove the mod" below.**

## Keys

All keys can be changed in the F7 window.

| Key | What it does |
| --- | --- |
| P | Puts items into nearby chests that already hold that type. Never from the hotbar. |
| 0 | Takes food, arrows and potions from nearby chests, for the types you carry |
| K, in the inventory | The type below the mouse is never put away, or is again |
| F, in the inventory | The item below the mouse is a favourite: never put away, sorted, dropped or destroyed |
| L, in the inventory | The shield below the mouse is equipped together with one-handed weapons |
| Y, U, I | Drink from potion slot 1, 2 or 3 |
| H, J, N | Use arrow slot 1, 2 or 3 (not with the hammer, hoe or cultivator in hand) |
| Left Alt + scroll | Choose an axe, pickaxe, hoe or cultivator |
| Left Alt + scroll, while you aim or block with a bow or crossbow | Change between the three arrow slots |
| Left Alt + scroll, with a plant in hand | Choose between one plant and an area. Add Shift for the width, Ctrl for the depth. |
| Left Ctrl | Dive while swimming. Then swim where you look. Space takes you up. |
| Shift, while swimming or diving | Swim fast, for more stamina |
| 9 | Empties your gravestone when you are close to it |
| Shift + E | On a smelter, kiln or ballista: fill it completely. On a plant, berry or mushroom: pick all of that type nearby. On a loose item: pick up all of that type nearby. On a door, gate or drawbridge: it stays open. |
| Shift + click with the hammer on Repair | Repairs everything nearby |

## Features

- **Chests:** craft, build and refuel from chests within 20 m. Sort buttons, restocking, and a search that marks the right chest in the
  world for a minute after you close the inventory. Carts and boats count as chests, but P only
  puts things in them when you are within 4 m.
- **Shared chests:** several players can use the same chest, cart or boat at the same time on a server. A click may take a moment when somebody else used the
  chest last. All who share need this mod, and gravestones and carts that are being pulled are not shared.
- **Inventory:** a gear window beside the inventory with slots for armour, three potions and three arrows around a picture of you. The strength belt has its own slot, so you can wear it with a Wisplight or wishbone. And a trash can that asks first (pick up the item with the mouse, then
  click Trash).
- **Sizes:** 200 in a stack and half the weight for ores, metals, logs and stones. Chests hold about 2, carts 2.5 and boats 3 times as much, and
  every type of chest, cart and boat has its own number of columns (up to 8) and rows in F7.
  Carts ignore weight.
- **Stations:** one click repairs everything. Smelters and kilns hold twice as much, and work with nearby chests. Kilns only take normal
  wood by themselves, leave 100 in the chests and stop at 200 coal. Workbenches reach twice as far, and so do their upgrades. The hot tub is turned
  on and off with E and needs no wood. "Ovens and fires on and off" does the same for ovens, campfires, hearths and torches, but is off from the start. Time left and contents can be shown too, but that is off from the start.
- **Recipes:** search at workbenches, forges and all other crafting stations, and recipes sorted by the zone where you find the ingredients. Click a zone to
  close or open it. The mouse wheel scrolls smoothly.
- **Farming:** plants in rows that grow away from you and to the right with a line around the field (scroll to turn it), Shift + E to take up a plant that is still growing, area harvest, taming and breeding status with the number of animals nearby and the most allowed, animals that stay calm once taming has begun, and tame animals
  that eat from chests while there is room for more animals. Every kind of animal breeds until there are 10 in the pen.
- **Player:** use tools and weapons while swimming, get stamina back when you lie still in the water, walk only 25 % slower with too much weight (but no running, jumping or new stamina), dive with a visible surface above you (30 seconds of breath, up to 3 minutes with full skill), food at full strength until it runs out,
  the way to your gravestone, lower crouching, and weapons that hit where you look on slopes.
  Axes and pickaxes hit the spot under the mark on the screen, unless an enemy is close.
- **Bows:** your arrows are shown beside the boss power with the ones in use marked, Left Alt + scroll changes them while you aim or block, and half of the arrows you shoot can be picked up again.
- **Skills:** death only takes the progress to the next level. Three times as much experience for swimming and 1.5 times for sneaking.
- **Boss powers:** Eikthyr (15 % less stamina), The Elder (20 % more chopping and mining, 10 % faster healing) and Moder (full strength) are
  passive. Only the power you have chosen works, and a passive power cannot be used by key. All other powers are as normal.
- **Travel:** "On the road" gives 30 % more speed on stone roads and 20 % on dirt roads. Portals light up and open a map with all portals, which closes when you walk away. The normal map shows them too, and the portal picture on its right side turns that on and off. The boat picture below it shows all boats and carts, and is off from the start. You uncover
  more of the map, most at sea. Even walking up and down stairs and ladder stairs. Clock and day above the small map. Share map button when others are online.
- **Fixes in the game:** the map no longer follows the mouse by itself, portals load in smaller steps and let you out as soon as the place is ready, and stairs no longer make you jump.
- **World:** fires that never need fuel, doors, gates and drawbridges that close, double doors that open together, no intro, smaller buff icons, no weather damage, building at the start,
  rested after 10 seconds by a fire, comfort from further away, tools that last twice as long, and a three times larger area without mist around
  Wisplights and wisp torches.
- **Console (F5):** suggests commands while you write, with what they do, their parameters and the values you can choose. Tab uses the marked one, and up
  and down choose. With an empty line, up and down go through what you wrote before, as in the game. Works with commands of other mods too.
- **Vehicles:** the hammer takes down boats, carts, catapults and battering rams like buildings. You get the materials back, and the cargo is left
  in boxes. As with buildings, you must be near the right crafting station, and not on board.
- **Armour stands:** E opens a window with the gear of the stand, your own and your inventory. Left-click puts an item on the stand, takes it off or swaps what you wear,
  and right-click shows all choices. Or use
  "Swap All" and "Remove All". Gear marked as "Never put away" or favourite stays on you in "Swap All". Stands can hold weapons in their hands or on the back, with wooden arms and 18 poses. "Default" is the stand as in the game.
  The male and female stands work too, when another mod adds them to the hammer.
- **Stronger buildings:** wood can be built 50 % higher and further out before it falls, and stone, black marble and grausten 300 %. Iron
  poles and beams get 25 %. Each material has its own number.
- **Copper and silver** can be mined from one spot. The rock gives ore on the way and breaks when it is empty. It shows how much is left,
  and gives as much as normal.

## Before you remove the mod

- Everything on armour stands is saved by the game itself, so nothing is lost. A stand that holds weapons in its hands may show them twice, until you
  build it again. Choose "Weapons: on the back" first to avoid that.
- Buildings that are higher or reach further out than the game allows **fall down** without the mod, or when you choose lower numbers and
  load the world again. Add supports first.
- Stacks that are larger than the game allows **are cut** when the world or character is loaded without the mod. Split them first.
- Items in the armour, potion and arrow slots fall to the ground where you enter the world.
- Items in extra rows and columns of chests are kept, and the game shows them in rows at the bottom. The rows disappear when they are empty.

## Servers

**Not tested.** When the server has the mod, its settings count for everyone. In the F7 window they are grey and show what the server uses.
Your keys and settings that only change what you see are still your own, and your own settings come back when you leave. A server
without the mod cannot do this, so then every player should have the same settings. Players without the mod can lose the extra part of
large stacks. Tall buildings can fall when a player without the mod is near them. Sharing the map needs the mod for both, and the portal map may not know all portals on a server. Boats and carts on the map are only those you have been near, when you play on a server of somebody else.

## Build

`dotnet build -c Release -o build/mod`. Copy `RyfylkiQualityOfLife.local.props.example` to `RyfylkiQualityOfLife.local.props` first and
write your own folders in it. `install.ps1` copies the mod to your profile.

## License

[GNU General Public License, version 3](../LICENSE), with an [additional permission](../LICENSE-EXCEPTION.md) for Valheim and Unity.
