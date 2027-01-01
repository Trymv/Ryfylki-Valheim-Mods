---
name: ryfylki-settlers
description: Design decisions, saved names that must never change, code layout, build, test and install steps, and status of Ryfylki - Landnám (formerly Ryfylki - Settlers), Trym's Valheim mod with NPC settlers, a commander table, guards, foresters, miners, cooks, brewers, thralls, a thrall horn, raids, gates, a warning bell and a travelling merchant. Use together with valheim-mod whenever the user mentions settlers, thralls, guards, the Jarl's Table (formerly commander table), the town, mines or veins, the merchant, or sends feedback or screenshots from a test of this mod.
---

# Ryfylki - Landnám (called Ryfylki - Settlers until 1 January 2027)

Trym changed the shown name only. The folder `Settlers/`, `RyfylkiSettlers.dll`, the plugin id `trym.valheim.ryfylki.settlers` and all saved names stay, or settings and towns are lost. The research is also called Landnám.

Also read `valheim-mod` (rules for testing, folders, the game's code), `coding-standards`, and `github` before anything is uploaded.
Read `Settlers/ROADMAP.md`, `README.md` and the end of `CHANGELOG.md` first. `src/Logic` has no game code and is tested outside the game.

## Never change (saved in worlds)

- Pieces and objects: `ryfylki_commandertable`, `ryfylki_settler`, `ryfylki_mine`, `ryfylki_vein_copper`, `_tin`, `_iron`, `_flametal`, `_gold`, `ryfylki_vein_marker`, `ryfylki_warningbell`.
- Items: `ryfylki_commanderbook`, `ryfylki_thrallhorn`. Keys of the world: `ryfylki_portals_1` to `_7`.
- ZDO keys `ryfylki.settlers.*`: `city`, `id`, `table`, `finds`, `mineused`, `minename`, `exposed`, and on bodies `settler`, `name`, `status`, `fallen`, `damage`.
- Numbers in `SettlerJob` (Thrall = 9, Brewer = 10) and `GuardDuty`. `CityRecord` is format 18 and must still read 1 to 17 (raise `Format` itself too, not only the new `FormatWith...`). New fields go last.

## Work on it

1. `dotnet build RyfylkiSettlers.csproj -c Release -o build/mod --no-incremental`, `dotnet run --project tests/LogicTests.csproj -c Release`.
2. Check patches against the game's dlls with a small Mono.Cecil program (target, parameters, `___fields`), and all item names against the prefabs of the game.
3. Close Valheim, `install.ps1` through the Terminal panel, compare the hash of the installed dll (the version stays 0.1.0 until the release).
4. After a test: read `LogOutput.log` first, then update the status here.

Trym tests alone. All players of a server share one town and its settlers. The computer that owns the table decides, raids are planned on the server.

## Decisions of Trym

- Efficiency is shown as "+x % more resources", for cooks "x % less craft time", never as "% work" or "% efficiency".
- Lists only show what can be brought now, and a status names the real problem.
- The town levels are expensive. The merchant must not be a way to get rich: limits for each thing, for the coins, and few rare goods. No trophies, armour or weapons.
- Settlers call the player Bóndi, Jarl (3 stars) and Konungr (5 stars), never commander.
- Raids only at towns, never inside, never within 5 minutes after a death. Orders of thralls: Aggressive, Defensive, Passive, Stay.

## Status

30 December 2026: uploaded to `dev` with pull request 6, no release yet. Version still 0.1.0. Notes below that say "not committed" are older than that.
Before a release: ask whether `DamageLog` shall be off by default, and test the newest changes in the game.

28 December 2026: Trym's 31 points after the fourth test, and torches at night, are built and installed. NOT played yet: stamina, stagger, detours, avoidance, the horn menu, raids and gates,
the bell, portals, the merchant, and cooks who light fires. The same evening: Call to arms (`CallToArms`, `ArmsRules`), also not played yet.
Health: settlers 200, guards and thralls 350, and armour gives none (Trym's wish; the quarter was reverted before it was played).
With a call to arms everybody, guards and thralls too, has +150 health (flat, not %: Trym corrected this) and 15 % more damage. Trym confirmed that a tin vein was found with the wishbone (range was 25 m, now 45 m).
To test (after `devcommands`, in the town): `ryfylki_raid <raid> [seconds of warning]` and `ryfylki_reset upgrades|items|all` (`src/Cheats`, Jotunn `ConsoleCommand`). New upgrades must
also be cleared in `CityRecord.RemoveUpgrades`.
29 December 2026, not played yet: `BruteTactics` (slam = weapon with animation `rageattack`, reach 4 m, only seen on the computer that owns the Berserker), `HornKey` (hides the
key from other mods while the horn is held), bell scale 1.56, the merchant can spend what players pay. The horn is a cloned tankard: `m_ammoType` "mead" and the pose Torch had to be cleared.
Trym says guards take too little damage (a Fuling did about 9 to troll armour; 85 less armour should be about 66). `DamageLog` writes "Damage: ..." lines: read them after
the next test before changing the balance. A guess: small numbers are fire from `GoblinTorch` (45 blunt + 45 fire). Trym wants them to take less than a player, but not that little.
The merchant (same day, not played yet) walks: the owner of the table plans (`MerchantPlanner`, 15 s for the game to make its maps, `CartWays`, own walker `GentlePaths.CartWalker`), saves
the way, and every computer works out the place from the time (`MerchantWalk`), so nothing can block the cart on the way. Doors: `DoorKeeper.IsMerchantAt`. To test: `ryfylki_merchant`.
The setting for this log is on by default: ask whether to turn it off before a release.

After the fifth test (29 December 2026): Trym played the merchant (leaving looked good), the horn and guards. `DamageLog` showed the armour formula is the game's: Fuling 74 to 82 against 40 armour
loses about 36 to 41 (Trym: fine), Skeleton 16 to 25 against 40 to 64 armour loses 1.5 to 3. The "9" was fire ticks. Balance unchanged.
Built after that, NOT played yet: direction of guard posts, `TownWalk`, `TowerWatch` (archers on towers), `Flanking` and `AttackPlace`, `ShoreWait`, water in the maps, doors by the way (`Doorway`), horn turned around.
After the sixth test (29 December 2026) Trym sent 8 points. Built, NOT played yet: brewer (`BrewerJob`, `Barrels`, `Meads`), `Giant`/`GiantTactics` (Berserker and trolls), `DefensiveStyle`,
return to the post (1 m), rounds on roads and floors, `WidenCorners`, `DailyLuck`, half the fish and animals, `LadderSlopes`.
- The capsule of a settler is 0.49 m, the map keeps 0.4 m to walls: that is why they walked against corners. Floors in the open are area 21.
- Stepladders have rungs 0.66 m apart, so no map leads over them (agentClimb 0.3), but `AutoJumpLedge` lifts any Character. `LadderSlopes` adds a box source over them.
  Trym's test tower has three of these, winding. Pieces near a place can be read from the `.chunk` files of the world: position (3 floats), then the prefab hash.
- Fermenter: `s_content` (hash of the base's name), `s_startTime` (ticks), needs a roof and 70% cover. Beehive: `s_level`. Setting content to 0 empties it without drops on the ground.
- Heavy attacks are recognised by the animation of the weapon in the monster's hand: troll `attack`, `swing_logh`, `swing_logv`; frost troll `stomp_l`, `stomp_r`. The trophy of the normal troll is `TrophyFrostTroll`.
- `BaseAI.MoveTo` only looks at the distance seen from above, so it stops right below a place on a tower: `SettlerMind.TryFollowWay` follows `m_path` itself.
- Arrows start `m_attackRange` (1 m) in front of the chest at `m_attackHeight`, not at the eyes: check the line from there (`Archery.CanHitFrom`).
- A walker with `m_canSwim` false walks over the ground of lakes as if they were dry. Use `m_canSwim` with `m_swimDepth`, and a high cost for area 3.
- A Rigidbody with interpolation on a child does not follow a parent that is moved by its transform. Remove it from figures that are only a picture.
- Stuck means no NEW place for some seconds (`VisitedPlaces`). Distance alone misses somebody who walks back and forth.

## Knowledge from raids, trade and movement (28 December 2026, from the game's code)

- Raids: `UpdateRandomEvent` (server) chooses, `GetValidEventPoints` gives the places (positions of players), and the private `SetRandomEvent` starts and is synchronised by name. Prefix it to start later.
  The spawning runs on the players' computers: `UpdateSpawnList(..., eventSpawners: true)`, `FindBaseSpawnPoint`, `IsSpawnPointGood`. `RandomEvent.Clone` also copies the list of monsters.
- Portals: items in an inventory do not share `m_shared` with their prefab outside the editor, so `m_teleportable` is set on the items (prefix on `Inventory.IsTeleportable` and `InventoryGrid.UpdateGui`).
- Emotes and tankards: `CharacterAnimEvent.CustomFixedUpdate` sets the animator speed back to 1, so set a faster one in a postfix there. The attack of a tankard is only the animation `emote_drink`.
- A figure without network: set `ZNetView.m_forceDisableInit` while it is activated, as the main menu does. `VisEquipment` then reads its own fields.
- `Fireplace`: fuel `ZDOVars.s_fuel`, turned off is `ZDOVars.s_state` 2. It looks at them every 2 s.
- The trophy of the last boss is `FrozenKingDrop`. There is no `TrophyFrozenKing`.
- `Character.m_staggerDamageFactor` is the share of the full health for a stagger. An AI must stop while `IsStaggering()`.

## Knowledge from the first versions (started 27 December 2026)

In `Settlers/` of the collection, branch `settlers-first-version` (from `dev`), plugin id `trym.valheim.ryfylki.settlers`. Uses Jotunn, EveryoneMustHaveMod. Trym's whole
wish list and the planned stages are in `Settlers/ROADMAP.md`: read it first. NEVER change the prefab name `ryfylki_commandertable`, the ZDO keys `ryfylki.settlers.city` and
`ryfylki.settlers.id`, or the numbers in `SettlerJob`. `CityRecord` has a format number: keep reading old ones.

- The table's ZDO holds everything (`CityRecord`, `SettlerRecord`). Bodies (`SettlerBody`) have `m_persistent` false and are made again by the owner of the table, so
  nothing can be doubled. The game gives ZDOs new ids when a world is loaded: beds and chests get an own number (`ObjectId`).
- `table.Record` is read again when the ZDO changes, so never keep a `SettlerRecord` between frames, and call `Save` after each change.
- Body: clone of the prefab `Player` (from `FejdStartup.m_playerPrefab`), fields of `Humanoid` and `Character` copied to an own subclass, then `Player` and its helpers removed.
- `BaseAI.MoveTo` returns true both when it arrived and when there is no path: measure the distance yourself (`SettlerMind.WalkTo`).
- Doors block the game's path mesh. `WalkThroughDoorsPatch` adds a markup in `NavMeshBuilder.CollectSources` that leaves out doors in a city, for monsters too, and
  `MonstersAttackDoorsPatch` then makes a door in the way their target.
- Armour only counts for players in `Character.RPC_Damage`: added in a prefix. Weapon durability is only used up by players.
- Foresters do not make real logs (`TreeLoot` adds up the drops of trunk and logs), as rolling logs damage houses.
- IMGUI: a button that changes which controls are drawn must act after drawing (`CityWindow.AfterDrawing`).

Status 27 December 2026: 0.1.0 (stage 1: city, guards, foresters) builds, logic tests pass and all patches fit the game's methods. Trym then played it and sent 31 wishes.
28 December 2026: Trym played the build with all 31 and sent 27 more points. These are built as version 0.1.0 too (compare the hash of the dll, not the version), NOT tried in the
game yet, not committed. `CityRecord` format 3.
Never change the item name `ryfylki_commanderbook`, its key `ryfylki.settlers.table`, or the numbers in `GuardDuty`.

- Everything that walks uses path meshes with slopes up to 85 degrees, and monsters never slide, so they climb steep hills. `GentlePaths` adds an own `AgentType` (24, 40 degrees) in a
  postfix on `Pathfinding.SetupAgents`; ladders fall back to `HumanoidNoSwim`.
- Thick trunks keep a walker more than 1.3 m from the middle of a tree: measure to the bark with `Collider.Raycast`, not to the middle.
- Monsters only attack what they see or hear: settlers call `Character.AddNoise` each second.
- After a click that ends a selection the attack button is still down: keep blocking attacks until it is released, or the player punches.
- A dead body can stay: override `OnDeath` without calling the base, and `IsDead` from an own ZDO bool. `Character.m_isDead` must be reset to revive.
- Loot appears seconds after a kill, when the ragdoll disappears. New drops have a later `ZDOVars.s_spawnTime` than the kill.
- `Player.Interact` repeats every 0.2 s with `hold` true while the key is down: good for a timer.
- Escape for own modes: prefix on `Menu.Show`. M: prefix on `Minimap.SetMapMode`.
- The game has no model or icon of a book: `CommanderBook` draws its own.
- The world ModTest has the modifiers `passivemobs` and `nobuildcost`: monsters attack NOBODY there until they are provoked (`BaseAI.CanSenseTarget`). Check the
  `.fwl2` file before looking for a mistake in monsters.
- Roads for walkers (`RoadPaths`): `ModifierBox` sources with an own area number where the ground is painted, added when `Pathfinding.BuildTile` collects sources for the own
  agent type. Area costs only count in an own `NavMeshQueryFilter`, never below 1, so other ground is made dearer. `Pathfinding.CleanPath` cuts corners across the grass: replace the
  path after `GetPath`. Not tried in the game yet.
- Slow walking of an NPC: `Character.SetWalk(true)`. `run: false` in `MoveTo` is the jog. Speech bubble: `Chat.SetNpcText`. Gestures: trigger `emote_<name>` in small letters.
- A state that depends on a distance ("at the post") needs two distances, one to arrive and a larger one to leave, or it flickers.
- Saplings: move `ZDOVars.s_plantTime` back to make them grow faster.
- A list on top of an IMGUI window: read the mouse for it BEFORE all other controls, draw it AFTER them, and find its place from the difference of
  `Event.mousePosition` outside and inside the scrolling area (`DropDown`).
- The sprite of an inventory cell is white and tinted dark by its `Image`: drawn in white it gives white slots. Trym wants the dark slots of the gear panel.
- Valheim look in IMGUI (`WindowArt`, `WindowStyles`, `Controls`, 28 December 2026, asked for by Trym, not seen in the game yet): `GUIManager.Instance.GetSprite` of Jotunn gives the game's
  sprites (`woodpanel_trophys`, `panel_interior_bkg_128`, `button`, `button_highlight`, `button_pressed`, `button_tab_selected`, `text_field`, `panel_border_128`, `checkbox`,
  `BraidLineHorisontalMedium`, `craft_icon_32`) and `NorseBold` the letters of titles. A `GUIStyle` needs an own texture: copy `textureRect` with `Graphics.Blit` and `ReadPixels`, outside `OnGUI`.
  Titles and buttons orange (1, 0.631, 0.235) with a dark edge, labels beige (0.85, 0.725, 0.533). Trym found plain dark boxes with grey Unity buttons "simple/rushed".
- Preview such a window without the game: read `UIAtlas` (bundle in `manifest_extended`) with Python, let the browser pane decode BC7 (WebGL `EXT_texture_compression_bptc`), and
  build an HTML copy with `border-image` and the game's fonts. Keep these files in the scratchpad, never in the repository.
- Sliders that share 100 %: calculate from the shares before the drag began, or the others lose their values.

## Knowledge from Ryfylki - Settlers, jobs and mining (28 December 2026)

Read from the game's code and files. The jobs are built and tested outside the game, but not played yet.

- MineRock5 underground: set `m_supportCheck` false, or all parts that do not touch the surface break at the first hit. Its parts are all child colliders, each with
  its own renderer, and must share the same material objects. Health is a text in `ZDOVars.s_health` (base64: int count, then floats), so it can also be
  changed for a rock that is not loaded. A loaded rock reads it again within 10 s when the ZDO has changed.
- `rock4_copper_frac`: 130 parts, about 28 x 24 m, from -12.9 to +4 m. `silvervein_frac` 100 parts, `rock3_silver_frac` 171.
- Objects far away: `ZDOMan.CreateNewZDO(place, hash)`, then `Persistent`, `Type`, `Distant`, `SetPrefab`, `SetRotation`. The game makes the object when a player is near. This also
  works in zones that were visited before. A marker prefab in the zone remembers that something was placed.
- `FindSectorObjects(zone, new SimulationDistance(0, 0), list)` gives one zone. `GetAllZDOsWithPrefabIterative` must be called until it returns true; one call per frame costs little.
  Only the host knows all objects. ZDO objects are used again: compare `m_uid`.
- A fishing rod has no skill (0): recognise it by `m_ammoType` `$item_fishingbait`. A fish prefab is itself the item (`Fish.m_pickupItem` is null).
- What lives where: `ZoneSystem.m_vegetation` (plants) and `m_zoneCtrlPrefab.GetComponent<SpawnSystem>().m_spawnLists` (animals and fish).
- `DropTable.GetDropListItems` uses the same list again: copy it before the next roll. `CharacterDrop.GenerateDropList` works on a prefab.
- `CookingStation.IsFireLit` is private; the fuel of an oven is the float `ZDOVars.s_fuel`.
- Models: `New` of a piece can hold a detailed and a simple model side by side (`low`, `low (1)`, `large_lod`), chosen by a `LODGroup` on the root. Remove the simple ones when copying it.
- Jotunn's `GetPrefab` loads assets by name on demand, also at the main menu.
- Settlers: never keep a `SettlerRecord` between frames, as the table is read again after a change. Names that are saved in worlds: `ryfylki_mine`, `ryfylki_vein_*`,
  `ryfylki_vein_marker`, and the keys `ryfylki.settlers.finds` and `ryfylki.settlers.mineused`. Never change them.

## Knowledge from Ryfylki - Settlers, research and absence (28 December 2026)

Built and installed after Trym's 17 points of the third test; not played yet. Update this after the next test.

- Place loaded or not: `ZNetScene.IsAreaReady` also wants the zones around the point, which are never loaded at the edge of the view. `LoadedPlaces` checks single zones
  (`ZoneSystem.IsZoneLoaded` and an instance for each ZDO of `ZDOMan.FindSectorObjects` with `SimulationDistance(0, 0)`).
- Work while nobody is near (`Absence`): take a copy of the times (worked until, fed until) at the first check after loading. Settlers walk, eat and leave on trips before their
  turn, and would otherwise overwrite them.
- NPC with a bow: `Humanoid.StartAttack` reads the protected `m_attackDrawTime` (0 = no draw = weak shot). Animation: bool `m_drawAnimationState` and float `drawpercent`. The arrow
  leaves later and asks `GetAimDir` then. Its speed is that of the bow plus that of the ammo; gravity 5. Crossbows ask `IsWeaponLoaded`.
- A boss is dead: `ZoneSystem.GetGlobalKey(boss.m_defeatSetGlobalKey)`. For testing: `setkey defeated_gdking`.
- Water: the surface is at y 30. Rays from the camera go through it to the bottom, so an area aimed at the sea lands behind the aim (`AreaSelection.OnSurface`).
  Fishermen stand in a work area at the shore (`FishingZone`) since 28 December 2026; animation `fishingrod_throw`, not seen in the game yet.
- A list that silently hides what is too far away looks like a bug (the "missing" silver mine). Show it with the reason.
- New saved settings: raise `CurrentVersion` in `SettlerOptions` and replace old defaults once. The town record is Format 6 since 28 December 2026.

## Knowledge from Ryfylki - Settlers, travel and thralls (28 December 2026)

Built and installed, not played yet. Never change the item name `ryfylki_thrallhorn` or job number 9 (Thrall).

- An NPC that leaves its town with a player (`src/Thralls`): the player's computer owns it (`Companions`), the town only saves the session number of that player
  (`ZDOMan.GetSessionID()`, equal to `PlayerInfo.m_characterID.UserID`, new at each start of the game). So it is never made twice, and is back home after a restart.
- A town that is not loaded can still be read and saved on the host through its ZDO (`FarTown`, `ZDOMan.GetZDO(id)`). A client's copy of it can be old: no items there.
- Portal: objects near the old place are destroyed during `Player.IsTeleporting()`. Remember who comes along when it starts, and make the body again when it ends.
  Crypts are thousands of metres above their entrance, so measure "too far away" with `Utils.DistanceXZ`.
- Carts (`Vagon`, also `Sled`): any Humanoid can be attached (private `AttachTo(GameObject)`), but must be within 1.0 m of the handle (`m_attachPoint`, own offset y 0.8). `AttachTo` calls
  `DetachAll`, which drops all other carts on the same computer. `IsAttached()` without a joint reads the ZDO, so it also tells about other computers.
- `Character.Damage` runs on the computer of the attacker, `RPC_Damage` on that of the victim.
- Costs of boats times ten do not fit in one inventory: `TownPurse` also takes from the chests of the town.
- `AudioClip.SetData` does not compile for net48 (ReadOnlySpan overload): use the reader callback of `AudioClip.Create`. Volume: `AudioMan.GetSFXVolume()`.
- The patch checker only reads `[HarmonyPatch]` on classes: one class for each patch.

## After the seventh test (30 December 2026), NOT played yet

Trym's 11 points: `Avoidance` rewritten (looks 4 m ahead, chooses a side with room), `Tax`/`TaxMath`, `BallistaDefence`, `DoorStrength`, `BoatRide`, `ReachPlace`, `LastJob`, bell for Call to arms.
Trym renamed the commander table to "Jarl's Table" and the book to "Jarl's Book" (30 December 2026). Only the shown names changed: classes, prefabs and items keep the old ones.
- `piece_birdnest` is a `Beehive` with feathers. `piece_sapcollector` has `SapCollector` (ZDO `s_level`), and its `ResourceRoot` must fill up again.
- For a ballista, "players" are only `Player`, so NPCs count as enemies. All its targets go through the static `BaseAI.CanSenseTarget`. Bolts have `HitType.Turret` and no owner.
- Stronger pieces without changing saved health: divide the damage in a prefix on `WearNTear.ApplyDamage`. Its `hitData` is null for rain.
- Boats: seats are `Chair` children, layer `vehicle`. Somebody who sits must ignore all colliders of the ship. `Collider.ClosestPoint` is wrong for a collider that is switched off.
- `Errand` must check that the settler is still at the place: after fleeing they went on "fishing" in the middle of the town.
- Change a job only with `SettlerRecord.ChangeJob`.
Trym's five points of 30 December 2026 (built, not played yet):
- Research no longer gives health. `ArmourLevel` (armour worth 50 % + 10 % each, `WorkMath.ArmourShare`, applied in `SettlerBody.GetBodyArmor`) and `DamageLevel` (+10 % each) are for ALL settlers.
  Old ranks of Guard and Thrall became both levels (the better one). Costs of the armour are Trym's; bones, fangs and needles for the damage were chosen by Claude.
- "300 %" for doors was too much: Trym counts hits. 3 hits became 12, he wanted 9, so +200 % for wood and +50 % for metal and stone.
- All research about fighting is in the box "Combat and defence", paid with `TownPurse`.
- `Reveals.ShowGates` + Delete, `LookedAt` (finds places through walls). `IRecipeSource`/`RecipeText`/`InfoSign`: what a cook, brewer, farmer or forester needs in the chest.

## Knowledge from the code review (29 December 2026)

Fixes built after reading all code; not played yet. Nothing here was tried with a second player.

- `Container.IsInUse()` only knows the player of this computer. `ChestAccess.IsOpen` also reads the ZDO int `s_inUse` when another computer owns the chest.
- Guests only have the ZDOs near them. The host sends others with `ZDOMan.ForceSendZDO(peer, id)`: `MineNews` does this for all mines and their veins.
- What the owner of a monster needs to know about its attacker must be in the ZDO of the attacker (`SettlerBody.DamageFactor`), because `RPC_Damage` runs there.
- Work while away goes one settler after the other, so everything that grows is split with `SharedWork`. A fire lit in the same frame counts as burning (`Kitchen.IsJustLit`).
- A walk to something that moves is a new `Journey` for each metre, so it never gets "stuck". Measure the place of the settler as well (`WatchForStuck`, `ThrallLife.GetsNowhere`).
- Buttons of the window run after drawing, and two clicks can come in one frame: check again whether the thing is still there before giving it or taking money.

## After the eighth test (30 December 2026), built, NOT played yet

Trym's 11 points. Never change the new ZDO key `ryfylki.settlers.exposed`.
- A piece cloned from a prefab whose children were removed MUST get `WearNTear.m_fragmentRoots = new GameObject[0]`. Otherwise `RPC_CreateFragments` throws in `Destroy`, after the
  materials were dropped and before the piece is gone: free materials again and again (mine, bell).
- Veins: silver's `Beacon.m_range` is 50 (its child is named "Becon"), mud piles 25. 8 % of the squares was too rare to find one (nearest 233 m), 20 % too many, so 10 %. `IronOre` exists and smelts to iron.
- `VeinExposure`: raycasts on each collider of the loaded rock, compared with `Heightmap.GetHeight`. Buried veins count as plain ground everywhere, and the texts never tell where they are.
- `Formation`/`FollowPlaces`: each following thrall has an own place, as bodies ignore each other's collisions. Checked with physics and not the walking map, which is removed when nobody asks for it.
- `BoatCrew`: boat orders for all followers. `BoatOrder` rows in `HornMenu` are given once and never become `Chosen`.
- `GuardStyle.Healer` + `Healing`. It also fights like Defensive (chosen by Claude). `emote_kneel` is a trigger (one-shot emote), only Sit and similar are bools; `emote_stop` ends it.
- `StaminaLevel` is saved in the old list of `_stamina` under Guard. Tax is squared (`TaxMath.Steepness`). Biomes and Efficiency are paid with `TownPurse`, because 1000 fine wood does not fit in an inventory.
- `Selections` only opens the window again when it was open before.
- Gold and brains (Trym's wish, 30 December 2026): new prefab name `ryfylki_vein_gold`, never change it. `goldvein` has tool tier 5 (players use dynamite, tier 6; the best pickaxe is 3), so
  miners need at most tier 3 (`VeinKind.PickaxeTier`). `goldvein` is in no vegetation list, so own veins are placed in the Deep North. `giant_brain` drops only `Softtissue`, 118 parts, 50 % each.
- `ZoneSystem.IsLavaPreHeightmap` tells about lava without a loaded zone. Level 5 of the miners still gives nothing (told to Trym).
- `MapSwitch`/`MinePins`: own mines on the large map (setting "Show your mines on the map", `OwnChoice`, off). Quality of Life+ puts its switches at the first places below the boss icon
  without looking for others, so the one of Settlers counts the children of the panel that are named "Ryfylki..." and stands after them. Keep that name prefix.
- `QuietVeins`: `SE_Finder` asks `Beacon.FindClosestBeaconInRange` once a second. A postfix sets `m_range` to 0 for a vein that was dug free and asks again for the next one.
- Trym found iron and tin veins (30 December 2026) and wanted 10 % of the squares in place of 20 (`CurrentVersion` 7). Placed veins stay.
- `BackAttack` + `Combat.TryStrikeFromBehind` (Trym's wish, NOT played yet): all heavy attacks of Berserkers and trolls are melee sweeps, and `Attack.DoMeleeAttack` skips every hit point
  behind the attacker, so the back is safe. Berserkers (75 degrees/s) and trolls turn to their TARGET during the attack, the frost troll's stomp does not. So only non-targets go behind.
- Strike (Trym's wish, 30 December 2026, NOT played yet): `Jobs/Strike` decides (bed before food, after 10 s), `People/StrikeSign` shows it for all players from the ZDO int
  `ryfylki.settlers.sign` (never change it or the numbers of `StrikeReason`), `Logic/SignPicture` paints the paper. The sign is no item: it follows `m_rightHand` in `LateUpdate`, always upright,
  with the arm pose of a torch (`statef`/`statei` 5). Every way out of a strike must call `Strike.End`. "Needs a roof" is no reason for a strike.
- `CookedMeat` has Unity's Standard material without keywords: clone it for own lit pictures. Taking keywords away from another material can pick a shader variant that is not in the game.
- `BallistaFilling`: guards fill at 75 % or less, from their OWN chest (`piece_turret` holds 40, four kinds of missiles, one kind at a time). Missiles on the way are in `Carried`.
- First test of the ballistas (Trym, 30 December 2026, world `ModTest2`): the guard got stuck on the way. Fixes built, NOT played yet:
  - `Pathfinding.HavePath` only accepts a goal within 1 m of the map, so the middle of a table or chest is never a valid goal. `FreePlace.HasExit` looks for a way 7 m out in any direction.
    The tops of beds and tables are small islands in the map: `FreePlace.IsOnFurniture`, `SettlerMind.TryLeaveFurniture`.
  - The game builds ONE map square (32 m) at a time, separately for each kind of walker, and forgets it after 30 s without use. After loading a large town everybody stood still for 30 s.
    `GentlePaths.HasMap` tells whether there is one. `BaseAI.FindPath` remembers a failure for 5 s, also when `m_pathAgentType` changes: set `m_lastFindPathTime` to 0.
  - `LadderChain` (tested) + `LadderWalk`: ladders are followed from end to end without the map. `SettlerBody.Glide` moves a body exactly (ladders, parapets), as a real jump goes over a 1 m wide wall.
  - `EdgeGuard` and no push from hits on high places. `BallistaPlace` finds the floor beside a ballista that stands on a parapet.
  - The game has a class `Ladder`. Pieces of a saved world can be read from the `.chunk` files: x, y, z as floats, and the hash of the prefab 12 bytes after x.
- Second test of the ballistas (Trym, 31 December 2026): Ingrid filled the ballista twice and stayed on her tower. Gaute, without a post there, went up and down. Built after that, NOT played yet:
  - `FloorMap` (tested) + `FloorWalk`: own small map of one floor in steps of 0.5 m, for tops where the map of the game has no way (around the hole of a ladder). `BallistaPlace` prefers
    floors that are reachable from a ladder top. `LadderWalk.Plan` takes "another tower" only once per walk, or a place without a way sends the guard down and up again.
  - `ElbowRoom` (`SettlerMind.StandAround`): who only stands around steps aside. They stood in one spot because `TownWalk` sent everybody without a way to the table itself.
    `TownWalk` also asks the climber map, as somebody can climb into a house that the walker map has no way out of (a guess from the code, not proven).
  - Call to arms also with enemies in the town (3 min + 5 min rest unchanged). `StarterClothes`: `ArmorRagsChest`, `ArmorRagsLegs`; set `m_dropPrefab`, or the item is not saved.
  - Third test (Trym, 31 December 2026): a healer stayed on the knees, and guards outside the walls walked back and forth and jumped. Built after that, NOT played yet:
    `SettlerBody.Kneel`/`StandUp` (every way out must call `StandUp`). `Detour` jumps only over something low (`IsLowObstacle`), or in the wild with a player. `TownWalk` asks the climber
    map only in a house or on a tower (`Footing.IsInTheOpen`), prefers roads, and waits up to 3 times 2 s for the maps. The town is a rectangle, so its corners can be outside the walls.
  - Research Defensive Measures (`DefensiveLevel`, `DefensiveMeasures`): every piece built by a player except doors (Trym, 31 December 2026; first only stakes), in the town and 20 m around it
    (Reinforced Doors has the same 20 m), as `ProtectBuildingsPatch` lets monsters only damage doors
    inside. Sharp stakes damage themselves (`Aoe.m_damageSelf`, `HitType.Self`, no attacker) with every hit, also in a protected town. NOT played yet.
  - Fourth test (Trym, 31 December 2026): all still stood in one spot at the table. The log showed 7 at (311.9, -227.0) within 36 s after the spawn: the maps were not made yet, `TownWalk` gave up
    after 6 s and sent all to the MIDDLE of the table, which nobody reaches. Now it waits 60 s, and `ElbowRoom.FindRoom`/`TryStepStraight` work without a map. A ballista stood 0.7 m outside
    the area and was never looked at (`CityObjects.Ballistas` now has 20 m extra), the other had 34 of 40, which is above the limit of 75 % (Trym wants to keep 75 %). `SmallTalk.HideUnheard`: 8 m from the player, no
    wall. `Chat.SetNpcText` shows a new text for a moment even when it is too far away, so ask before making it. NOT played yet.
  - Landnám (`HasLandnam`, area x2) and Veizla (`HasVeizla`, +5 settlers), prices of Trym, `CityRecord` format 17. NOT played yet.
  - Whole town loaded (`TownZones`, `TownZonePatches`, `ZoneMath`, tested; NOT played yet). The game loads squares of 64 m within 2 of the player, but only gives things an owner within 1.5 squares
    (96 m from the middle of the player's square, `ZNetScene.PointInsideActiveArea`), so NPCs further away stand still. Three places must agree: `ZoneSystem.CreateLocalZones` (ground),
    `ZDOMan.FindSectorObjects` (objects, never the same one twice in the list) and `PointInsideActiveArea` (owner). They ask by the SQUARE of a player, so host and guests get the same answer.
    `IsAreaReady` also wants the 8 squares around a point, so those around the table are kept too.
  - 1 January 2027: Trym moved the town and says it works as expected (a settler spawned inside a wall: fixed with `ElbowRoom.FindRoom`, not played yet). Trym also played the version with Landnám, Veizla and the loaded town and says it looks good. New:
    - `WorldResearch` (world keys `ryfylki_portals_<n>`, `ryfylki_doors_<n>`, `ryfylki_buildings_<n>`, never change) for Portals, Reinforced Doors and Defensive Measures: shared by all towns, and the last
      two count everywhere in the world, not only near towns. Levels in old towns move to the keys (`DefensiveMeasures.ShareLevelsOf`).
    - Move Town (`TownMove`, `Departure`, `MovedTowns`, `MovePage`), format 18 (`LeavingSince`, `MovedBy`, `SettlerRecord.IsPacked`). The packed town is a saved invisible object `ryfylki_movedtown` with the
      keys `ryfylki.settlers.mover`, `.id` (old table, so books still work) and `.city`: never change. A new table without a town asks the host for one of its builder, and the host deletes it only after the table has it.
  - The record of a town can be read from a copy of the `.chunk` file (format 15, see `CityRecord.Read`): it tells the duty and post of each guard.
  - Rotation in the `.chunk` files: after the prefab hash, 2 bytes little-endian, minus 0x8000, in half degrees around the upright axis (seen on level pieces only).
