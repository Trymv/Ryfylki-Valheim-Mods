# Ryfylki - Creative

A Valheim mod for building and testing without limits: fly, get any item, spawn monsters, and choose the time and weather.

> Unofficial fan project. It is not made by or affiliated with Iron Gate or Coffee Stain. The code was written with Claude.

## Install

Made for Valheim 1.0.32 with BepInExPack Valheim 5.4.23, and only tested on Windows, by one player.

1. Install BepInExPack Valheim, for example with the r2modman mod manager.
2. Put `RyfylkiCreative.dll` in the `BepInEx/plugins` folder of the game, or of your r2modman profile
   (Settings, Browse profile folder).
3. Start the game, open the inventory with Tab, and click **Creative** next to Craft.

It works alone. Together with version 0.9.4 or newer of [Ryfylki - Building Tools](../BuildingTools/README.md), both share the F7
window with a tab for each. Older versions of Building Tools open a second window on the same key.

Back up your world and character first. **The game marks a character that has used cheats, and that turns achievements off for it for
good.** Items and buildings made with cheats are marked too. The mod asks before you turn on cheats the first time.

## The menu

| Tab | What it does |
| --- | --- |
| Cheats | The main switch, and one for each cheat. Repairs everything nearby, and teleports you back. |
| Items | Click to get an item, right-click to see how it is made, middle-click to make it a favourite. Choose the amount and quality at the top. Can also remove all items on the ground nearby. An orange line marks a version of an item that looks different, such as the sword of a Fallen Warrior. |
| Monsters | Click to spawn. Choose the amount, the stars, and whether they are normal, peaceful or tamed. With more stars than a monster can have, it gets the most it can. |
| World | Morning, day, evening and night, a sun that stands still, the weather, and a button that discovers the whole map. |
| Player | The forsaken power and the level of each skill. |
| White list | Who may use cheats on the server. Only for the host and admins. |

Cheats are off until you turn them on. After that they turn on by themselves when the same character enters the same world, until you
turn them off. "Remember that cheats are on" in F7 stops this. The switches for each cheat are remembered too, except flying.

- **Free building** needs no materials and no crafting station, and unlocks everything. It also counts for Building Tools.
- **Flying** stops at once when you let go of the keys. O starts and stops it, Page Up and Page Down change the speed, Space goes up and
  left Ctrl goes down. **Fly through walls** is off from the start and only works while flying. The ground still stops you.
- **The map:** right-click the large map for a menu with Teleport, Teleport back and Remove marker. Without cheats, a right-click removes
  a marker as usual.

F7 shows all settings, also the keys and the largest number of items and monsters for one click. They are sorted in categories, and
the search field looks through all Ryfylki mods.

On a server that is not yours, the server decides "Maximum items", "Maximum monsters" and "Nearby distance". They are grey in F7, and
your own come back when you leave. Keys, cheats and flying speed are always your own choice.

## Servers

**This part has not been tested yet**: the white list, and time and weather for several players. Please report what does not work.

The server needs the mod too. Without it, cheats stay off for everyone who joins, and only the item list with recipes works.

Players must be on the white list to use cheats. The host is always allowed. Admins can change the list in the menu, but must be on it
themselves to cheat. The list is the file `BepInEx/config/trym.valheim.ryfylki.creative.whitelist.txt` on the server, with one ID per
line, and changes are noticed while the server runs.

The white list controls this mod only. Valheim trusts the PC of each player, so it cannot stop someone who uses another cheat mod or
changes this one.

## Limits

- Players without the mod do not see chosen weather or a sun that stands still, and their PC may let monsters attack you or peaceful
  monsters attack.
- Time only moves forward. Morning is the next morning, not the one that has been.
- While the sun stands still, plants still grow and smelters still work.
- Removing monsters gives no drops, and also removes wild animals. Tamed ones stay.

## Build it yourself

You need Valheim, a mod profile with BepInExPack, and the .NET 9 SDK or newer. No game files are included here.

1. Copy `RyfylkiCreative.local.props.example` to `RyfylkiCreative.local.props` and write your own folders in it.
2. Run `dotnet build RyfylkiCreative.csproj -c Release -o build/mod`
3. Close Valheim and run `install.ps1`

The `Shared` folder next to this one is compiled into each mod.

## License

Copyright (C) 2026 Trymv. Free software under the GNU General Public License, version 3, without any warranty. The full text is in the
`LICENSE` file. `LICENSE-EXCEPTION.md` allows the mod to be combined with Valheim and the Unity engine, which are not open source. The source code is at https://github.com/Trymv/Ryfylki-Valheim-Mods
