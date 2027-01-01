---
name: valheim-mod
description: Background, game internals, build, install and test steps for Trym's Valheim mods (BepInEx, Harmony, Unity), first of all Ryfylki - Building Tools (formerly SimHeim and Sims Building), which adds Sims 4 style building such as filling a room with floor, roofs, wall rows, swapping materials, drawing and copying rooms. Use whenever the user mentions Valheim, a Valheim mod, Ryfylki, Building Tools, Creative, SimHeim, SimsBuilding, r2modman, BepInEx, building pieces, floors or walls in the game, or sends Valheim screenshots.
---

# Valheim mods

## Two people work on these mods

Trym and Exerian (since 27 December 2026). "The user" in the notes below is Trym, unless a name is written. Read "Working together on the Ryfylki
repository" in the `github` skill before changing code: everyone uses own branches, and merges only happen when they decide so.

First time on another PC: the folders and profile names below are Trym's. If the user is Exerian and there is no `this-pc.md` beside this file, ask for or
find these and write them there. Never upload that file. It counts instead of the section "Setup on this PC":

- The game folder and version, the mod profile for testing and its BepInEx version, and whether Jotunn is installed (Buildables needs it).
- The character and world for testing. Make new ones, never use a real save: "ModTest" is Trym's.
- .NET 9 SDK or newer, Git, and `gh` signed in to the person's own account. The `.local.props` file for each mod, made from its `.example`.
- For the decompiler: VS Code with the C# extension.

Only one version of a mod can be installed in a profile. Say which branch is installed, and check it again before a test. To play together, both
should have the same build.

## Rules from the user

- Add new useful knowledge about Valheim modding to this skill whenever it is learned.
- Test only with the character "ModTest" in the world "ModTest".
- Follow the `coding-standards` skill.
- Big actions need a maximum size, so the game does not crash from overload.
- A window with a scroll bar must never zoom the game while scrolling (Trym, 28 December 2026). `GameCamera` does not ask whether a window is open: hide the wheel with a
  postfix on the private `ZInput.Internal_GetMouseScrollWheel` that returns 0 while the window is open (`Common/ScrollWheel.cs`). IMGUI scrolling does not use it.

## Setup on this PC (December 2026)

- Game: `<Steam folder>\steamapps\common\Valheim`, version 1.0.32, Unity 6000.0.85.
- Mod profile: r2modman profile `NewMod` in `%APPDATA%\r2modmanPlus-local\Valheim\profiles\NewMod` (BepInExPack 5.4.2360).
  The `BepInEx` folder inside the game folder is an unused leftover from 2024. The `Default` profile holds the user's
  many normal mods: do not touch it.
- Log: `BepInEx\LogOutput.log` in the profile. Also `%USERPROFILE%\AppData\LocalLow\IronGate\Valheim\Player.log`.
- New folders in `%APPDATA%` made directly by the Claude desktop app are only visible to the app. Install through the
  Terminal panel (`run_in_terminal`).
- The game loads plugins at start only, so it must be restarted. A loaded DLL cannot be overwritten.

## Reading the game's code

`tools\` has a small decompiler that uses the DLL from the VS Code C# extension (fix the version in the path if it moved).
Copy it to a scratch folder, `dotnet build -c Release -o out`, then
`out\decompile.exe <Managed>\assembly_valheim.dll <output folder> Player Piece WearNTear`.
`ZInput` and `StringExtensionMethods` are in `assembly_utils.dll`, `Localization` in `assembly_guiutils.dll`.

## Building a plugin

- The user has installed BepInExPack and Jotunn (2.30.3 in `NewMod`, 26 December 2026) and said on that date that both may always be used
  if needed, without asking. This covers only these two: a Ryfylki mod that needs another Ryfylki mod (except the library below) or any other mod still needs a yes.
- The user also allows (26 December 2026) an own mod "Ryfylki - Library" that the other Ryfylki mods depend on, if it saves a lot of code.
  Not made yet: Creative (3400 lines) and Building Tools (15200) have only about 5 equal lines, and the 360 lines in `Shared/` are already
  written once and compiled into both. Look again when a third mod comes. Good reasons: much code that several mods use, or something
  that must exist only once while the game runs. Until then, put common code in `Shared/`, which players do not notice.
- The published mods (Creative 0.1.4, Building Tools 0.9.4) do not use Jotunn. A mod that starts to use it needs
  `[BepInDependency("com.jotunn.jotunn")]` (check the id in the dll), and players must install it too: write it in the README, the
  release notes and the changelog. Use it where it saves real work, such as adding own items, pieces or monsters, or syncing settings with a server.

- Target `net48` and reference the game's `Managed` DLLs, its `netstandard.dll`, and BepInEx and 0Harmony from the profile.
- Unity DLLs need netstandard 2.1, so tests outside the game must target .NET 9, not net48. `Vector2`, `Vector3` and
  `Mathf` work there. `Mesh`, `Matrix4x4.inverse` and other native calls do not.
- The game has global classes named `Game`, `Room`, `Location` and `Inventory`. Avoid those names, or write `global::Game`.
- Long paths: a deep scratch folder passes the 260 character limit in `obj`.

## Game facts (read from the 1.0.32 code)

- Held piece: private `Player.m_placementGhost`, named like the prefab, on layer `ghost`. Vanilla Shift (`AltPlace`)
  turns snapping off. Left Alt is not used by default for building.
- `Player.UpdatePlacement` calls `TryPlacePiece(piece)`. When that returns true it takes the materials for ONE piece,
  stamina and durability. A prefix that builds n pieces must take n - 1 itself.
- `Player.PlacePiece` creates the object, sets the creator and plays effects. It returns nothing. To give the new piece
  data, set a static value before the call and read it in a postfix on `WearNTear.Awake` (the ZDO exists by then).
- `ZNetView.GetZDO()` is the saved and synchronised data. `ZDO.Set(int hash, byte[])` keeps custom data in the world
  file. Unknown keys are harmless without the mod. A held piece has no ZDO.
- `Piece.m_usage` has flags such as Floor, Wall, Roof and Doors. Snap points are direct children with the tag `snappoint`.
  `Piece.GetAllPiecesInRadius` skips held pieces.
- Prefab names: `woodwall`, `wood_floor`, `wood_floor_1x1`, `wood_beam`, `wood_pole2`.
- Support (`WearNTear.UpdateSupport`) falls with the distance between piece centres and reads the colliders once. So many
  small pieces hold where one huge piece would fall. Roof and rain are checked at the position of the piece.
- `RandomPieceRotation` turns child models in Awake, possibly after `WearNTear.Awake`: change models in `Start` then.
- Models may not be readable by scripts. `Mesh.GetVertexBuffer` and `GetIndexBuffer` can copy them from the graphics card.
- Read keys with `ZInput.GetKey(KeyCode, false)`. The shader `Sprites/Default` ships with the game.

- Real shapes from the log: `woodwall` x -1..1, y -1..1. `stone_wall_2x1` x -1..1, y -0.5..0.5. `wood_wall_roof_45` y 0..2.
  `wood_floor` has flat snap points at y 0. `stone_floor_2x2` is a thick block with snap points at the top AND the bottom.
- Roof pieces `wood_roof`, `wood_roof_45`, `wood_roof_67`, `darkwood_roof_45` and `_67`, `piece_grausten_roof_45`: 2x2 m, low
  edge at z = 1, rising towards -z by 1, 2 or 4 m. Ridge and corner pieces are not simple rectangles.
- Support looks for colliders inside each collider's box plus 0.15 m on every side. Sloping mesh colliders get a large
  upright box, so they easily touch the wall below.
- Scroll wheel: `UpdatePlacement` changes the private int `Player.m_placeRotation` by 1 per step.
- Z toggles flying in debug mode (`Player.ToggleDebugFly`), and B toggles free building. Check the private
  `Player.TakeInput()` before using a hotkey, so typing in the chat does not trigger it.
- Removing a piece without drops: `ZNetView.ClaimOwnership()`, then `ZNetScene.instance.Destroy(object)`. Find it again
  with `ZNetScene.FindInstance(ZDOID)`, which returns null when it is too far away.
- `Inventory.AddItem(ItemData)` returns false when full, and `m_stack` is then what did not fit.

- Support per material (`WearNTear.GetMaterialProperties`): wood max 100, min 10, loses 20 % per metre sideways and 12.5 % per
  metre up. Stone max 1000 but loses 100 % per metre sideways. Two supports on opposite sides (angle above 100 degrees) count
  as their average, so roofs held from both sides reach further.
- Removing with the hammer gives back only requirements with `m_recover`, and a third for pieces no player built (`DropResources`).
- `ZInput.GetKey(KeyCode)` THROWS for keys that the input system lacks. Test each key in a try block before reading them all.
- Free the mouse and block the game's keys for an own window: postfix on `TextInput.IsVisible` that returns true. Keep it true
  one frame after closing, or Escape opens the game's menu too.
- `ZDO.IsCheated` is internal: compare `GetInt(ZDOVars.s_cheated)` with 2.
- `Player.GetHoveringPiece` only works within the reach of the hammer, and the held piece is inactive outside it.
- Keys not used by the game (1.0.32): H, J, N, Y, U, I, O, P. R hides the hammer, X sits, V pickup, G and T menus (`Player.CheckKeyboardRadialPressed`,
  postfix it to use Alt + G).

- Support in detail (`UpdateSupport`), for a neighbour with support s at centre distance d + 0.1: `s*(1-hLoss*d)`; when the contact
  is below the piece's own centre, the loss is between hLoss and vLoss depending on how steep it is; two contacts 100 degrees or more
  apart give the average of `s*(1-vLoss*d)`. Touching the ground gives max. The current value is ZDO float `ZDOVars.s_support`.
  max/min/vLoss/hLoss: Wood 100/10/.125/.2, HardWood 140/10/.1/.167, Stone 1000/100/.125/1, Iron 1500/20/.077/.077, Marble
  1500/100/.125/.5, Ashstone 2000/100/.1/.333, Ancient 5000/100/.067/.25. So a log can never carry stone, but an iron pole can.
- `WearNTear.m_noSupportWear` is TRUE for pieces that need support, despite the name.
- Pieces destroyed in this frame are still in the piece lists, with a null ZDO. Check `ZNetView.IsValid()`.
- Camera zoom in build mode asks `Player.CanRotatePiece()` and `GetPlacementStatus()`, and nothing else does: postfix both to stop it.
- Ctrl is crouch (a toggle, given to `Player.SetControls`). Escape opens the menu through `Menu.Show`.
- Terrain: hoe pieces have `TerrainOp`; changes live in `TerrainComp` (private arrays `m_levelDelta` +-8 m in the normal game, `m_smoothDelta` +-1 m,
  `m_paintMask`; index y*65+x; then `Save` and `Heightmap.Poke(1)`), and are saved without the mod. The +-1 is why the normal hoe
  stops flattening. Height points are 1 m apart, paint pixels are shifted 0.5 m, border points exist in both zones.
- `TerrainOp` settings are looked up by prefab name in `ObjectDB.m_terrainOpsByHash`, so cloned hoe pieces must be placed as the
  original piece with changed settings. After `ZNetView.ClaimOwnership()` an RPC to the owner runs at once.
- `PieceTable.m_pieces` is an asset that lives until the game closes: add own pieces only once. Clone prefabs under an inactive
  object, so that `Awake` does not run. `ObjectDB.UpdateRegisters` is a good place to add things.
- `Pickable` (stones, branches, bushes) grows back when `m_respawnTimeMinutes` > 0. `PickableItem` and `ItemDrop` do not. An
  `ItemDrop` cannot be picked up during its first 0.5 s. `Player.Interact(go, hold, alt)` is private; alt is Shift.

- New pieces are checked for support at once, because `Player.PlacePiece` calls `WearNTear.OnPlaced`, which sets the private
  `m_createTime` to -1. Set it to `Time.time` while a large job is built (30 s of peace), and to -1 when all pieces are there.
- The held piece is placed in `Player.UpdatePlacementGhost`, called from `Player.LateUpdate`. Change it in a postfix there, because
  the order of `LateUpdate` between scripts is not fixed. Hide it with `Renderer.forceRenderingOff`: an inactive one cannot be placed.
  Its rotation is the first `Quaternion.Euler` in that method, and the only place to change to tilt pieces with snapping intact.
- Doors open away from the player to both sides, but the hinge side is fixed. A double door is two doors turned 180 degrees apart.
- The 8 m terrain limit is a literal `8f` in `TerrainComp.ApplyToHeightmap`, `LevelTerrain` and `RaiseTerrain`, and 7.95 in
  `Heightmap.AtMaxWorldLevelDepth`. Larger changes are saved fine, and are cut to 8 m when shown without the patch.
- Real caves are not possible with the ground itself: it has one height per point, `Character.UnderWorldCheck` lifts a player up who
  is more than 1 m below that height (every frame), and `ItemDrop.TerrainCheck` does the same for items. It would need holes in the
  terrain mesh, an own underground mesh with collider, own saving, and patches of these checks: a project of its own.
- Harmony patches cannot be tried outside the game on this PC (.NET Framework cannot load the game's DLLs, HarmonyX not on .NET 9).
  Check targets and constants with Mono.Cecil from the BepInEx core folder instead (PowerShell `Add-Type`).

- Fire and rain: a `Fireplace` burns low (wet) when it rains and `Cover.IsUnderRoof` finds nothing straight above it (sphere of 0.1 m,
  100 m up, pieces whose collider has the tag `leaky` do not count), or when the wind is 0.8 or more and under 70 % of 17 rays are
  covered. It goes out (blocked) when something solid is within 0.5 m above it, or when its `SmokeSpawner` has been inside
  something, smoke included, for 4 s. Smoke is solid balls that rise, so a chimney needs open sides below its cap. `Cover` is in
  `assembly_utils`.

## Ryfylki - Building Tools (called Sims Building in 0.1.0 and SimHeim in 0.2.0 and 0.3.0)

Source: made in a scratch session without a project, so it may have moved. Look for `RyfylkiBuildingTools.csproj` (in
`BuildingTools`, inside a folder still named SimHeim), otherwise ask. The user chose the name. Never change the ZDO key `SimsBuilding_FloorShape`, or every
saved cut piece becomes whole. Two copies with different names must not be installed together (`install.ps1` removes old ones).
GitHub: https://github.com/Trymv/Ryfylki-Valheim-Mods (public, GPL 3.0), the user's collection "Ryfylki - Valheim Mods". This mod is
in `BuildingTools/`, and a new mod gets its own folder and a line in the top README. If the scratch folder is gone, clone it from
there and make `RyfylkiBuildingTools.local.props` again. Follow the `github` skill, and ask before every push. Folders of this PC belong in the ignored `RyfylkiBuildingTools.local.props`. Players get a zip with the dll, README,
LICENSE and CHANGELOG. GitHub's servers cannot build the mod, because the game's dlls may not be uploaded; only the geometry tests could run there.

Left Alt with a piece shows the tools for it (`ToolPicker`), Ctrl + scroll chooses one, F7 the settings (`SettingsMenu`, made from the
BepInEx config entries, so a new setting shows up by itself). Every tool makes a `BuildPlan`; `BuildRunner` pays, builds, undoes.

- Floor fill, roof (hip, gable, shed; overhang), wall row, poles down: see `README.md`.
- Inward roof corners need valleys (`ValleyTracer`, the "motorcycle graph" method). Roofs rest on the outer edge of thick walls.
- Gable walls (`GableFiller`, `GableProfile`): wall tool when a roof rests on the loop. The roof is measured along three lines
  (both wall sides and the middle), or thick walls would get slivers along the eaves. Cut shape seen from the front.
- Swap (`PieceSwapper`, `WallSwapper`): floors are joined to one area and tiled again, roofs keep their cuts one to one, walls
  are planned again around doors. New pieces are built BEFORE old ones are removed, so nothing loses support.
- Poles under roofs (`RoofSupports`, `SupportScene`, `SupportNetwork`): copies the colliders of the planned pieces to a local physics
  scene, finds contacts exactly as `UpdateSupport` does, and adds poles only where pieces fall. An earlier guess from outlines was
  far too optimistic for stone. Every kind of pole needs its own time limit, or hopeless logs use up the time for iron poles.
- Chimney (`ChimneyDrawer`, `ChimneyWalls`, `ShaftOpening`, `ChimneyShape`, 0.7.0): rows of walls with holes seen from the front,
  floors/roofs/beams above cut seen from above, small hip roof on top (`RoofFiller.PlanHip`). `SupportScene.CountFalling` checks it.
- Cut pieces must stand in the MIDDLE of what is left (`PlannedTile.PartsRelativeToPosition`): the game measures support from the
  position of the piece, so a small post cut from one end of a stone "hangs in the air". Split loose parts into own pieces.
- New sides of cut models (`CapTexture`): copy the texture of the model's own end. Continuing it from the edge ran into other parts
  of the texture on stone, and looked blue and shiny. The log line "Read model ... new sides" tells which way was used.
- Drawing (`RoomDrawer`, `DrawnRectangle`), precise rotation (`PreciseRotation`, H), height limit (`TerrainLimit`),
  world grid (`WorldGrid`, Alt + G; from 0.9.15 Alt + Shift + G chooses the snap points, see below).
  Say "ghost piece" to the user, as "piece in hand" was misunderstood as the hammer.
- The user decided on 25 December 2026 that caves should wait, and maybe become a separate mod.
- Round roofs: only hip and shed fit. The columns are tried centred and shifted, and the plan with fewest pieces wins.
- Doors (`DoorPlacer`): walls as low as the door are cut seen from above, higher ones get a hole seen from the front.
- Hoe (`HoeController`, `HoeStroke`, `TerrainEditor`, `TerrainZone`, `TerrainHistory`, `HoePieces`): circles are done by the game
  with scaled settings, squares and flattening by the mod. Own undo list. Pick up tools: `PickupHelper`.
- The cultivator uses the same `HoeController` (its ground choices also have `TerrainOp`; seeds do not). `HoePieces.ToolInHand` is null for seeds,
  so use that, not the item in hand, to decide who gets the wheel. In the Deep North the green paint is the depth of the snow, and
  cultivating ADDS to green only instead of mixing colours (`TerrainComp.PaintCleared`, `TerrainZone.ChangeSnow`).
- Several sessions work on the collection in own clones: `git fetch` first, as an old clone may be behind the installed version.
- `Player.UpdatePlacementGhost` hides pieces with `m_groundPiece` when the aim (`PieceRayTest`) hits anything but terrain, crops and pebbles
  included. `AimAtGroundBehindPlantsPatch` looks through them, but not through things with `WearNTear`.
- `PlacePiece` does not return the new object: `PlantRecorder` catches it in a postfix on `Piece.SetCreator`. A plant that grows up becomes a
  new object with a new id, so an old id is not found. Quality of Life+ plants areas by calling `PlacePiece` many times in one frame.
- Fill (`WallFill`, `FillSurvey`, `FillBoundary`, `GroundFill`): ground points are 1 m apart and every square metre is split from (x+1, y) to (x, y+1),
  so a point raised outside a thin wall lifts the ground inside. Earth spreads over spots of 0.25 m until something on layer `piece` stops it,
  the rest is protected, and points are raised only as far as that allows. Tested outside the game with houses of many angles.
  From 0.9.9 it also lowers hidden ground under wooden floors (never stone, which would lose its support). Beside a 0.3 m wall a slope always remains:
  that is geometry, not a bug. Before digging, always check what stands on the ground: `GroundSupport` copies the boxes of `WearNTear.SetupColliders`
  (0.15 m extra) and keeps the points a piece needs. The material of the floor alone says nothing about poles and walls below it. Measured average missing within 0.5 m of the wall, for a 2 m fill: 1.34 m before, 1.01 m after; 1 m thick walls 0.40 -> 0.07.
- New defaults do not reach players with an old settings file: see `RaiseOldLimits`.
- Undo builds replaced pieces again with new ids. `BuildHistory.RenamePieces` must update all other jobs.
- Repair on the hammer (`HammerController`): there is no ghost piece, so `m_placeRotation` never changes and `TryPlacePiece` never runs.
  Read `ZInput.GetMouseScrollWheel()` and patch `Player.Repair` for the click, and `Player.InRepairMode` or the wheel zooms.
- `Adjustment` holds turn, tilt, roll and height. `PreciseRotation` changes the one of the held piece or of the tool in use. Rooms are
  planned level (ground, foundation) and tilted afterwards with `BuildPlan.Turned`.
- Snap points (`SnapChoice`): Q and E are the buttons `TabLeft` and `TabRight`, but also `AutoRun` and `Use` (opens doors), so those are
  hidden from the game while a tool uses them. Free keys: N, J, B; but B, K, L and Z do things in debug mode.
- Two `[HarmonyPatch(name)]` on one patch method do not give two targets. Use `TargetMethods`.
- `BuildPlan.FacesFrame`: a preview that only moves keeps its mesh when the list of faces is the same object. Needed for large copies.
- Changed defaults do not reach existing settings files: raise `CurrentSettingsVersion` and change the value once.
- Copy (`RoomCopier`, `AreaCopier`, shared `CopyClipboard`): saved in `BepInEx\config\<plugin id>.copy.txt`.
- Copy box (`SelectionVolume`): right-click chooses the corner, the look direction alone chooses the side (the user did not want to have
  to look at the box). The bottom starts 0.5 m under the ground, so markers there need a shader that ignores depth (`CornerAxes`).
- Game keys that a tool uses are hidden in `KeepKeysFromGamePatch` (`BuildMenu` = right-click, `Map` = M, see `MoveKey`). The game reads them in
  `Update` and the mod changes its state in `LateUpdate`, so the state is still right when the game asks.
- The game's collision checks for the ghost piece are `Player.TestGhostClipping` (only pieces with `m_noClipping`) and
  `Player.CheckPlacementGhostVSPlayers`. The setting "Disable collision checks" turns both off.
- `FloorShapeSerializer` versions: 1 and 2 from above, 3 from the side (poles), 4 from the front (gables). Keep reading old ones.
- The scroll offset must be forgotten when the piece changes (it once cut wooden walls because stones had been shifted before).

`src/Geometry` has no game code and is tested outside the game. Build and test commands are in `README.md`. Look at the test
pictures too. Install with `install.ps1` through the Terminal panel. Settings: `BepInEx\config\trym.valheim.ryfylki.buildingtools.cfg`.

Status 26 December 2026: the user tested 0.6.2 and says everything tried works as expected. In the log, a stone roof of 121 pieces
was predicted to lose 59 without poles and 1 with 4 iron poles, and 141 of 142 stood afterwards, so the prediction is good.
The user tested the chimney (0.7.0): it works in stone and wood, but cut stones were blue and a grausten roof on a 5 x 3 m chimney
broke (10 predicted to fall, 7 did). 0.7.1 was made to fix both and was loaded without errors, but the user has not said how it looks.
0.8.0 (hammer menu, copy selection, H for rooms and copies, snapping with Q/E and N, 800 copied pieces) was tried by the user:
the hammer menu and the copy box show up, but choosing the side was confusing and the height could not be changed (cause not found).
0.9.0: arrows and the yellow side are seen in the game. The user says 0.9.1 (right-click
for corners, side by look direction, M) works well. In 0.9.2 M with Shift + scroll worked for selections.
The user disliked that the box jumped to the other side of the aim (its side was chosen again from the look in every plan), that M
pulled the box to the aim, and that drawn rooms had no Shift + scroll height. 0.9.3 fixes these (`MoveGrip`: keeps the distance from
the aimed ground to the box, terrain layer only, so walls in the way cause no jumps). The user played 0.9.3 (drew and pasted, no errors in the log) and
said "I think we are done", without details about each fix. Lesson:
decide a direction from the look once, not in every update, and never move something just because it was picked up.
Nothing was said about the collision setting.
0.9.5: the cultivator has the shapes, size, angle, slope and undo of the hoe. The user tried it: the outline disappeared on a planted field.
0.9.6 (27 December 2026) aims through plants and stones; the user says it works.
0.9.7: new hoe choice Fill (up to walls, never through; asked for by the user), undo also covers planting, a hint with the undo key after each use, and undo is written to the log ("Hoe or cultivator: ..."). The user
asked for undo of raise and level although it existed: features that only show while Left Alt is held are easy to miss. Installed, not
tried or committed yet. Look in the log whether undo of `raise_v2` and `mud_road_v2` really works.
The user's picture also showed one long pale line in the air; its source is unknown.
0.9.8 (27 December 2026): cut models are shared (`SharedCutMeshes`, key = source mesh or box, matrix, saved shape), with a use count and at most 500000
unused vertices. Before, each cut piece was cut again on every load (up to 80 ms for one arch). The log line "Cut pieces: ..." comes 5 s after the
last one. The user says portals are much better. The log: 2549 ms the first time, then about 850 ms; 1408 of 5557 models are still cut again
on each trip (cause not found). The first load of a base still cuts every different shape once.
After a test, read the log first, then update this paragraph.

0.9.9 (27 December 2026): Fill comes closer to walls (8 spots per metre for small shapes, digging below wooden floors). The user found the gap of
0.9.8 too wide. Slanted pieces along the outside of a wall, as in the user's picture, are not in the tests. Not tried in the game.

0.9.10 (27 December 2026): uses `Shared/ServerSettings` (server settings in grey in F7). Never run against a server. Installed, not tried yet. A setting that
the mod itself changes during play (roof style, rotation step, square hoe) MUST have the tag `ServerSettings.OwnChoice`, or scrolling
overwrites the value of the server. Find them with a search for `.Value =`. Limits, costs and features follow the server.

0.9.11 (27 December 2026): the user confirmed that undo works, but Fill lagged near a house and Raise Ground (square 1 x 1 m) changed 0 to 2 points.
- The game first moves the aim to the nearest ground point (`WorldToVertex`) and measures from there. An own shape at the exact aim can hold no
  point at all: see `GroundRaise`. Raise Ground: raise radius 2 m by 1 m, paint radius 2.5 m, so scaling by the largest radius made it too small.
- `WallFill` works 2 ms per frame while the aim is still, and calculates in a `Task`. Physics only works on the main thread; plain math on
  `Vector2`, `Vector3` and `Mathf` also works beside it. A click finishes the plan at once if it is not ready. The code of 0.9.11 and the new `Shared/` files are on GitHub (commit 5549d2f), without a release; the last release is 0.9.4. The user says 0.9.11 looks good (the last log shows no use of the hoe, so Fill and Raise Ground may not have been part of that).

Idea that the user REJECTED on 27 December 2026 (not worth it if it can cause lag), so do not suggest it again: an "earth piece", an own mesh between the real ground and the wall, cut at the wall.
- `ZNetScene` DESTROYS objects with an unknown prefab for good when the world runs without the mod. Use a normal game piece as carrier, as cut pieces do.
- Grass, planting and the hoe need a `Heightmap`, so none of them work on it. Layer `terrain` gives pieces full support, as real ground.

## Ryfylki - Creative (started 26 December 2026)

In `Creative/` of the GitHub collection, plugin id `trym.valheim.ryfylki.creative`. The user
wants every Ryfylki mod to work alone: ask before making one depend on another. Its README lists the features.

- `Shared/` at the top of the repository is compiled into every mod. `SettingsTabs` keeps the tabs of the F7 window in
  `AppDomain.SetData` as a list of names and `ConfigFile`s, because classes in `Shared` are different types in each mod. The mod loaded
  first draws the window. A new Ryfylki mod only makes a `SettingsMenu`. Building Tools has this from 0.9.4.
- Menu in the inventory: a copy of `InventoryGui.m_tabUpgrade` as button, a dark uGUI image over `m_crafting` that stops clicks, and
  IMGUI drawn on top of it. Pictures in an atlas: draw with `sprite.uv`.
- Text fields: E, I and Tab close the inventory, so `InventoryGui.Hide` is stopped while typing, and `TextInput.IsVisible` is true.
- `Player.SetNoPlacementCost(true)` covers building, crafting, stations and unlocking, and Building Tools follows it (`NoCostCheat`).
- Vanilla debug flying moves half the way to the wanted speed per step; the wanted speed is `2 * new - old`.
- `InGhostMode` is only known on the player's own PC, but monsters run on the PC of whoever owns them: share it through the ZDO.
- The most stars of a monster: `LevelEffects.m_levelSetups.Count`. Level = stars + 1.
- Weather `EnvMan.m_debugEnv`, sun `m_debugTimeOfDay` and `m_debugTime`; both only count on the PC where they are set. Time: `ZNet.SetNetTime` on
  the server, forwards only. Day parts: the sun is up from 0.15 to 0.85 of `m_dayLengthSec`.
- Own network messages: `ZRoutedRpc.Register` in a postfix on `Game.Start`. The server finds the ID with `ZNet.GetPeer(sender).m_socket.GetHostName()`.
  `SyncedList` (assembly_utils) is a text list that notices changes in the file.
- `ZDO.SetCheated` is internal: set `ZDOVars.s_cheated` to 2. `PlayerProfile.m_usedCheats` marks a character for good; ask first.
- The world generator knows the ground height far away: `WorldGenerator.instance.GetHeight(x, z)`.
- Do not name a namespace `Menu`: the game has a class with that name.

- The game uses linear colours: IMGUI text colours look much darker than their value. Use `color.gamma`. Textures are shown as they are.
- `GameCamera.UpdateCamera` zooms without asking `TextInput.IsVisible`. Hide the wheel with a postfix on the private
  `ZInput.Internal_GetMouseScrollWheel` (assembly_utils). IMGUI scrolling does not use it.
- Ctrl flies down in vanilla debug flying AND switches crouching (`Player.SetControls`, private `m_crouchToggled`).
- Unfinished monsters have names like `[enemy_hive]`, and some names hold `<color=orange>` codes: use `GameText`.
- Pictures of monsters (`MonsterPortraits`): copy the prefab under an INACTIVE object so nothing wakes up, remove all but the model, then
  activate and render with an own camera on layer 31, from `Update`.
- Loose items: `ItemDrop` without `IsPiece()`. Swimming fish are `ItemDrop`s too (`Fish.IsOutOfWater`).

- While debug flying the game thinks the player is on the ground (`m_lastGroundTouch` = 0), so Space also jumps: set `jump` to false in
  `Player.SetControls`. Flying reads the keys itself.

Status 26 December 2026: the user tried 0.1.2 and says it looks good, monster pictures included; no errors in the log. 0.1.4 (no jump while flying, "Fly through walls" renamed,
cover reaches the bottom of the crafting panel) is installed but not tried. Servers and the white list are untested. The user has nobody to test servers with.
Creative 0.1.4 and Building Tools 0.9.4 were published on 26 December 2026. Other Ryfylki mods may be fixed along the way.

## Ryfylki - Quality of Life+ (started 26 December 2026)

In `QualityOfLife/` of the collection, plugin id `trym.valheim.ryfylki.qualityoflife`. No Jotunn. Every feature has its own switch, all on
except "Show time left and contents". Balance settings follow the server from 0.5.0 (not tested).

- `Shared/SettingsMenu` has search and categories. The newest window (`SettingsTabs.WindowVersion`) draws for all Ryfylki mods, so raise
  the number when the window changes. Section "9. Internal" is hidden.
- `PatchInstaller` installs each patch class by itself. `GameAccess` holds all private access.
- Extra slots (`ExtraSlots`) are 2 real rows below the inventory. The unique key `invrows` must keep the normal number of rows. The game drops
  items outside the rows at spawn (`DropInvalidItems`).
- `InventoryGrid.DropItem` removes the item before it knows whether the new place takes it: refuse in a prefix, or the item is LOST.
- Containers: add rows only. Items in missing columns are lost on loading, items in missing rows are kept. Loading cuts stacks to `m_maxStackSize`.
- `Inventory.AddItem(ItemData)`: on false, `m_stack` is what did not fit. `ClaimOwnership` before changing a chest.
- Roads: `Heightmap.GetPaintMask` (0.5 m shifted), r = dirt, g = cultivated, b = paved, all 1 = deep snow.
- `MineRock5` (copper, silver): own ZDO float `ryfylki.oreLeft`; the health of the parts is never changed.
- Diving: velocity in a postfix on `Character.UpdateSwimming`, and `GameCamera.m_minWaterDistance` far down.
- A small Mono.Cecil program that compares patch parameters, `___fields` and delegates with the game's DLLs found one real mistake. Worth
  doing for every mod.

- `InventoryGrid.UpdateGui` only sets the places of cells when the size changes, so cells can be moved to another parent (`GearPanel`).
- Never `Instantiate` a held piece: without its network object `Plant.Awake` throws, and the broken plant stops the `SlowUpdater` coroutine, so
  NO plant updates until a restart. Copy only the mesh renderers.
- `Door`: with `m_invertedOpenClosedText` (drawbridge) state 0 is open. `Piece.IsPlacedByPlayer` is still false in `Awake` of a new piece.
- The hot tub is a `Smelter` with `m_maxOre` 0. Under water: set the fog in a postfix on `EnvMan.SetEnv`, which runs again all the time.
- `ZInput.GetKey(KeyCode, bool)` can be patched to hide a key from other mods (`MenuKey`; Building Tools also uses Alt).
- World modifiers are readable as text in `<world>/_main.<n>.fwl2` (Steam cloud folder `userdata/<id>/892970/remote/worlds`). The world ModTest
  has `resourcerate 300`: all drops are 3 times normal. Check this before looking for a mistake in drop amounts.

- Tiny game methods such as `Character.IsSwimming` can be built into their callers by the runtime, so a patch on them may not count there.
  Change the field they read (`m_swimTimer`) around the caller instead (tools while swimming).
- `m_utilityItem` is one field for the belt, Wisplight, wishbone and others. `StrengthBelt` lends it to the belt during `EquipItem` and
  `UnequipItem` and keeps the belt in its own field.
- Behind the inventory is also a large dark shadow image that is nearly invisible. Choose the board by colour and size, not by size alone.
- `Minimap.m_leftDownTime` and `m_dragView` stay set when the map closes while the button is down: the map then follows the mouse (`MapDrag`).
- Portals: only pairs with the same name light up (`TeleportWorld.UpdatePortal`: `m_target_found`, `m_hadTarget`). ZDO objects are used again,
  so keep a `ZDOID`. `ZNetScene.CreateObjects` makes 100 objects per frame in a portal; `TeleportLoading` lowers it and writes a line "Portal: ..."
  in the log with the speed and the time this mod used.
- Stairs (`StairRamp`, `RampWalking`): the slope is measured with `Collider.Raycast`, the player follows it and does not collide with that piece.
  `UpdateWalking` ends with `AddForce(VelocityChange)`, which is added in the physics step to whatever `linearVelocity` a postfix sets, and it
  limits rising to 3 m/s. Take that ordered change off first (`OrderedChange`), or climbing fails.
  A round body with radius r rests r*(sqrt(1+slope^2)-1) above the line over the edges. Spiral stairs use the old probes in `StairWalking`.
- `Sprites/Default` ignores fog and texture tiling. Colours of a mesh must be given as `.linear`, colours of a material not.
- Names of all assets are readable in `valheim_Data/StreamingAssets/SoftRef/manifest_extended`.

- `AutoJumpLedge` (children named `jump_trigger`) on `wood_stepladder` and other stairs calls `Character.OnAutoJump`: the real reason why ladders
  felt bad after two attempts. Look at the prefab before guessing.
- Prefabs can be read outside the game: the bundles in `StreamingAssets/SoftRef/Bundles` are UnityFS (LZ4). `manifest_extended` names the bundle of each
  asset. A Python script of about 100 lines (LZ4, header, object table) prints names, positions and box colliders in 7 seconds. Read only.
- Portals: one frame of up to 0.9 s, only when coming to a large base, because up to 100 objects are made in one frame. Limit the TIME per call and not
  the number, and watch the frame length too, because new objects also need time after they are made. Never spread the REMOVING of a base:
  pieces that stand without their neighbours could lose support.
- The water surface from below (`WaterLight`): sky and sun through a round window right above (refraction 1.333), a dark mirror outside it. Try the
  formula as a picture with plain Python first. Lines of light looked wrong to the user.
- Settings of players: `QualityOptions.UpdateOldSettings` changes old defaults once ("Settings version" in the hidden section).

- A field or box must get its direction ONCE and then only turn with the wheel. The game also turns plants by itself: with `Piece.m_randomInitBuildRotation`
  both `PlacePiece` and `SetupPlacementGhost` (also called when new recipes are found) set `Player.m_placeRotation` at random.
- Detail in a picture that moves with the camera must come from textures, not from colours of mesh points: points give blocks and flicker, and cost
  the processor. The water is 12 sheets with repeating pictures (`SurfaceTextures`): one picture for each "how much sky is seen here". `Sprites/Default`
  ignores texture offset too, so the texture positions are written in the mesh in every frame.
- `Player.GetGuardianPowerHUD` is built into `TextsDialog.AddActiveEffects`: a patch on it did nothing. Change `m_guardianSE` around the caller.
- Overweight: `IsEncumbered` is asked in `Character.UpdateWalking` (crouch speed, animation) and `Player.CanMove` (stops without stamina). Jump, roll
  and run ask it themselves. Swimming: `Player.UpdateStats` gives no stamina, and `m_staminaRegenTimer` keeps counting below 0.
- Portals always take 8 s (`m_teleportTimer > 8` in `UpdateTeleport`). Leaving earlier is only safe on the host: a client does not know if the server has
  sent all objects. After arrival the game makes 10 objects per frame, so the time limit must go on for a while.
- The "Portal:" log line showed that making CUT pieces of Building Tools is the slowest part at the user's base: `piece_grausten_roof_45_arch` 3379 ms,
  `darkwood_roof_67` 678 ms and `stone_wall_2x1` 610 ms in one trip, up to 80 ms for one piece.
- Loading an inventory cuts stacks above `m_maxStackSize` for good (private `Inventory.AddItem` with `prefabHash`). `StackLoading` raises the limit of the
  prefab during that call; items share `m_shared` with their prefab, so it can be put back at once.
- Objects made in a world are destroyed at logout, but static fields still point to them: never call `GetComponent` on them when cleaning up.
- Server settings (`Shared/ServerSettings`): the client asks, the server answers with all settings except keys and those with the tag `OwnChoice`. While
  joined `SaveOnConfigSet` is off, so the player's file is never changed. Other mods only need to make one and call `Update` before any check
  for a player. The user cannot test servers.

- Stronger buildings (`src/Building`, 0.8.0): postfix on `WearNTear.GetMaterialProperties` divides both losses by the strength. Raising max support instead
  gives little (reach grows with its logarithm), and nothing for stone sideways, which loses 100 % per metre. After a change call `ClearCachedSupport` on
  `WearNTear.GetAllInstances()`, or old pieces keep their value. Lower values wait for the next world load, as sliders send every value on the way.
  Materials: Timberwood = `stave_*`, HardWood = logs and dvergr wood, Ancient = ruins only. Wood is also darkwood and ashwood.
  Building Tools (`SupportReader.Materials`) remembers the numbers until the game is restarted, so its pole prediction is old after a change in F7.

- Armour stands (`src/Stands`, 0.9.0): the buildable `ArmorStand` has 14 slots, 7 types twice, and only uses the first of each. The second Utility holds the belt
  and the second BackLeft the trinket, weapons are in BackRight and BackLeft, so the game saves and drops all. It has a full skeleton with hands. Its animator has the
  poses 0 A, 1 T, 2 upright, 3 wave, 4 forge, 5 cooking, 6 to 8 equip back, mid, loop, 9 mast, 10 kick, 11 thumbs up, 12 roar, 13 warrior, 14 sitting (int `Pose`).
  Own numbers 100 and 101 lend it the player's animator controller (same avatar): set `wakeup` to false first (its default is
  TRUE: the player squats, getting up from bed), then `statef`, `statei`, `onGround`, `blocking`, run `Animator.Update` for 10 s, then speed 0. `unarmed_kick` is a trigger.
  Poses 102 and 103 (`StandHands`) bend the arms with own maths and switch the animator off. All held weapons point along +z of the `_Attach` joint in the hand, in metres,
  but atgeirs are tilted 22 degrees around the hand: take the longest side of the mesh bounds as their direction. Fingers close by turning `...HandIndex1` to `Pinky3` around
  their x axis. `VisEquipment.m_helmet` points where the face looks; player animations leave the head turned aside (`StandHead`), as the game adds the look by IK.
  Capes are `MagicaCloth` (MagicaClothV2.dll): a jump to another pose pulls them through the body, so call `ResetCloth()` a moment later.
  `VisEquipment` reads the look from ZDO keys (`s_rightItem`, ...), which outlive the mod. `ArmorStand_Male` and `_Female` are only buildable with
  another mod (the user has More Vanilla Build Prefabs): same skeleton, avatar and controller, 9 slots with HandLeft, HandRight, BackLeft (weapon) and BackRight (shield), a switch
  per body part and one for the pose. There the belt is stored in BackLeft and the trinket in BackRight.
- Own windows: `Common/GamePanels` copies the board, buttons and cells of the inventory. `Portrait` moves its subject to layer 31 for its own camera only.
  Held items have colliders that are switched off, so check `Collider.enabled`, not only whether there is one.

Status 27 December 2026: the user tested 0.4.0: ladder "very easy", gear window "great", water better but blocky, portals at least 20 FPS but slower.
The user tested 0.5.0: portals "much faster" (log: 6 s, and 8 s to the base), water "looks great", planting area "works as expected". The server
settings are untested. 0.6.1: the user confirmed that the portal choice on the map is remembered. 0.7.0 (columns and
rows per container, categories in F7 can be closed): the user said "looks good", no errors in the log. Published 27 December 2026
(`quality-of-life-v0.7.0`). 0.8.0 (stronger buildings: wood 50 %, stone kinds 300 %, iron 25 %): the user said "looks good", no errors in the log.
0.8.0 and 0.9.0 were released on 27 December 2026 as `quality-of-life-v0.9.0`. 0.9.0 (armour stand window) was tried once: the window works, poses and portrait were wrong and are fixed, the inventory was added. In the second test Guard worked with a sword but not with an atgeir. That fix and the male and female stands were tried after that: only the cape hung in front. Trym then tested Remove All, the cape fix, Swap All without marked gear and left-click as direct action, and says it looks good.

- Containers: `Inventory` drops items with x >= width while loading, but keeps too high rows (`Container.UpdateRows`). `ContainerSizes` therefore saves places
  counted in the game's own width, plus the ZDO int `RyfylkiColumns`. Never change that key. The chest window fits 8 columns. Boats and carts have a child container with
  `m_rootObjectOverride`. Normal sizes are in `ContainerKind`.
- Map pins: `Minimap.GetClosestPin` skips pins with `m_save` false, so clicks cannot change them. Type `None` has no icon filter, so own pins stay
  visible. `AddPin` turns a hidden filter on again. Pin names are hidden when zoomed out: show `PinNameGameObject` in a postfix on `UpdatePins`.
- An IMGUI text field keeps `GUIUtility.keyboardControl` after its window closes: set it to 0 when closing.
- The sender in a `ZRoutedRpc` message is written by the sender and not checked by the game, so comparing it with the server is no protection against a
  changed client. A plain `ZRpc` on the server's own connection cannot be faked by other players.
- Large map: the skull and boss icons are in `IconPanel2` (parent of the parent of `m_selectedIconBoss`), 42 apart; the panel is anchored at the bottom.

- `Character.UpdateMotion` returns right after `UpdateDebugFly`, so no animation value is updated while flying: `forward_speed`, `sideway_speed`,
  `turn_speed`, `inWater`, `falling` and `onGround` keep their last value. Creative 0.1.5 sets them to standing with `Character.GetZAnim()`.

- Always build with `-o build/mod` as in the README. Without it the build succeeds but `install.ps1` copies the OLD dll (this happened with Creative
  0.1.5). After installing, check the file version of the installed dll, not only that two copies are equal. When the user says that a fix
  does not work, look first at the version in the "Loading [...]" line of the log. Creative's `install.ps1` now refuses another version.

- Creative 0.1.6 published 27 December 2026 (`creative-v0.1.6`). The user confirmed in game that no movement animation is left while flying, and
  that the inventory opens in the Creative part again (crafting at a workbench).

- IMGUI (`OnGUI`) is always drawn on top of the game's UI. Hide it while `InventoryGui` has a window open: `IsTextPanelOpen`, `IsSkillsPanelOpen`,
  `IsTrophisPanelOpen`, `IsAchievementsPanelOpen`, `m_splitDialog.IsActive`, `m_variantDialog` (Creative 0.1.7, released in 0.1.10 on 27 December 2026).

- Routed messages: `ZRoutedRpc.RPC_RoutedRPC` trusts the sender id written in the message, so a changed client can pretend to be the host, an admin
  or the server. A check on `sender` alone is no protection. The real sender is the `ZRpc` the message came from (known only to the server).
  Creative 0.1.8 fixes this with `MessageOrigin` (patch on `RPC_RoutedRPC` that remembers the `ZRpc`, then checks `m_socket.GetHostName()`), and the
  server drops answers that players pretend to send for it. Not tested with a second player.
- `GUIUtility.keyboardControl` can stay set after an IMGUI window with a text field closes. Set it to 0 on closing.
- Creative 0.1.8 (released in 0.1.10 on 27 December 2026): uses `Shared/ServerSettings.cs`. Only the limits (items, monsters, nearby distance) follow the server; cheat
  switches are `OwnChoice`, or a host who starts flying would make everyone fly.

- Creative 0.1.9 pushed to `main` 27 December 2026 without tag or release (the user's choice); the latest Creative release is 0.1.6. The user tried
  0.1.9 and says it works. Several sessions push to this repository: fetch and merge before every push.
- On/off for fires and ovens (`FireSwitch`, `OvenSwitch`, branch `quality-of-life-fuel-switches`, built 28 December 2026, not tried or committed): setting "Ovens
  and fires on and off", off by default. Off = `ZDOVars.s_fuel` 0, so everything can still be lit with wood without the mod. The game's own switch is
  `ZDOVars.s_state` (1 on, 2 off), but only fires with `m_canTurnOff` can be turned on again without the mod.
- An oven is a `CookingStation` with `m_useFuel`; its fuel only falls in the private `UpdateFuel`. A `Fireplace` counts the time since `ZDOVars.s_lastTime`, also
  while you were away. Skipping the original with one prefix does not stop the other prefixes of HarmonyX, so each needs its own check.

## Ryfylki - Buildables (started 27 December 2026)

In `Buildables/` of the collection, plugin id `trym.valheim.ryfylki.buildables`. Uses Jotunn (`CustomPiece`, icons with `RenderManager`), and
`NetworkCompatibility` EveryoneMustHaveMod. New prefabs, so built pieces are deleted when a world runs without the mod. NEVER change the prefab names
`ryfylki_scaffolding`, `ryfylki_rungs`, `ryfylki_trapdoor_wood`, `_ashwood`, `_iron`, or the ZDO key `ryfylki.height`.

- The user's wishes: scaffolding 2 wood whatever the height, ladder cost rises with the height and is rounded up, Shift + scroll for height, Alt menu
  (on top, remove connected, fill down), E on a trapdoor opens it from the ladder instead of stepping off.
- `AdjustablePiece` makes look, colliders and snap points in Awake, before `WearNTear.Awake` looks for renderers. Cost: change the resources of the prefab, because
  the build menu reads those, and of the instance for the refund.
- Parts are the game's own meshes, scaled (`PartSource`). Wooden pieces share one cube mesh, but each has other long, wide and thin axes.
- Climbing (`Climber`): prefix on `Character.UpdateMotion`, `Player.IsAttached` true, `excludeLayers` on the capsule. The game has no climbing animation: `ClimbingPose`
  puts hands and feet on the rungs in `LateUpdate` with own two-bone maths, and shares the ladder through the player's ZDO.
- `Player.UpdateHover` finds nothing with the hammer in hand, and E is also `TabRight` (snap points) there.
- A trapdoor is a real `Door` on an own model: clone a door, keep the root and an empty child for the Animator, `cullingMode` AlwaysAnimate, and turn the own lid from
  ZDO `s_state`. Doors of other mods' features (auto close) then work by themselves. QoL treats prefab names with "stair" or "ladder" as stairs.
- `WearNTear` without own fragments: `m_fragmentRoots` empty, or it uses destroyed objects.

- `Utils.GetBoneTransform` looks for a child with the NAME of the Unity bone, so only Head, Hand and Foot are found. The player's bones are `LeftArm`, `LeftForeArm`,
  `LeftHand`, `LeftUpLeg`, `LeftLeg`, `LeftFoot` (and Right): use `Utils.FindChild`. Log a warning when a bone is missing: 0.1.0 failed silently.
- `$KEY_Jump` and others take the name from the Windows keyboard language ("Mellomrom"). `InputControlPath.ToHumanReadableString(path, OmitDevice)` is English (`KeyNames`).
- Reach in the air (`AirSupport`, `ReachInAir`): own losses in a postfix on `WearNTear.GetMaterialProperties`, worked out from the number of pieces in the settings.
- Other mods can ask Building Tools whether the H mode is on: property `Precise.IsUsingWheel` (0.9.21 and newer; before that `Rotating.IsInUse`) by reflection (`BuildingTools.IsRotating`). Do not rename these: the rename in 0.9.21 broke it.
- The player's capsule (0.98 m) is wider than a 1 m trapdoor's opening (0.84 m), so falling through must be done by the mod (`TrapdoorPass`).
- What was paid is saved in the ZDO int `ryfylki.cost` (cost + 1). New prefab name in 0.2.0: `ryfylki_platform`.

Status 27 December 2026: the user tried 0.1.0: pieces, icons, climbing and stepping off work, no errors in the log, but no climbing animation, and only one scaffolding held in the air.
0.2.0 fixes the eight points of the user. 0.2.1: only 2 scaffoldings in a row in the air (the user's wish, as the hanging platform is for that). Not committed (branch `buildables`).
The user says the climbing animation looks great on upright ladders. 0.2.1 crashed the game with H on and Alt held, and climbing was wrong on leaning ladders.
0.2.2 fixes both: the user tested everything on the list and found no other issues.
0.2.3: removing connected scaffoldings includes hanging platforms (`TowerPart`), platforms cost 2 wood (older ones give 4 back). Installed, not tried yet. First release `buildables-v0.2.3`, 27 December 2026.
0.2.4 (29 December 2026, branch `buildables-review-fixes`, committed together with 0.3.1, most fixes not confirmed in the game): fixes from a code review. `Priority.Last` on `SupportPatch` and `SnapKeyPatch`, "Fill down" refuses tilted
scaffoldings, and `AirReach` holds the numbers in a row: higher counts at once (`ClearCachedSupport`), lower waits for a new world, as in `BuildingStrength` of Quality of Life+.
0.3.0 (30 December 2026, same branch, the user says the door "works great"): tall wooden door `ryfylki_door_wood_tall` (NEVER rename), the user's wish: 2.5 m door + 0.5 m beam = 3 m.
`TallDoorModel` stretches a clone of `wood_door` in place, so animation, worn look and sounds are the game's own.
- `wood_door`: 2 x 2 m, middle at y 0, posts 0.3 wide and 0.5 deep, sill 0.1, no beam on top. Child `door` (hinge at x 0.686) is turned by the Animator; its planks are 1 m cubes with Z upwards.
0.3.1 (30 December 2026, same branch, in `dev` since 30 December (pull request 11), not in `main`, no release yet; Trym tested on 30 December: the hatch works fine now. Not confirmed: the wait for H with Building Tools 0.9.21): ladders at trapdoors. `LadderAtTrapdoorPatch` (postfix on `Player.FindClosestSnapPoints`) prefers the middle of a side,
`HatchPassage` moves the climber into the opening, ignores the frame and the open lid, and chooses the side with the trapdoor.
0.4.0 (31 December 2026, branch `buildables-stone-blocks`, uploaded for `dev` 1 January 2027, no release; seen in the game by Trym): four stone blocks, `ryfylki_stone_thin_1x1`, `_thin_2x1`, `ryfylki_stone_step_1x1`, `_step_2x1` (NEVER rename), clones of `stone_wall_1x1` and `_2x1`.
Thin = 0.5 m thick (middle taken out), step = L, upper front quarter gone (`StepBlock` folds that part of the top and front inwards, so nothing is stretched). `StoneBlockModel` changes colliders, snap points and snow.
0.4.1 (same day, loads without errors, but Trym has not said if walking onto the foot works): the foot of the L has two steps of 0.25 m, so that players can walk onto it but not onto the top (`StepProfile` is the outline). All colliders are boxes.
- Walking over edges: the player is a capsule with radius 0.49 m, so lower edges push it up and edges of 0.5 m or more are a wall. Slopes above 38 degrees make players slide after a moment.
- `stone_wall_*`: looks `new`, `worn`, `broken`, each with `stone_hgih` (420 triangles, up to 0.1 m of bumps) and `stone_low` (12), readable, texture not repeating: each side has its own place in it. Vertices are closed by position.
- Meshes can be read from the bundle with Python, reshaped with the mod's own geometry code and drawn to a PNG outside the game. This showed a wrong seam before any test in the game.
- Jotunn's `RenderManager` removes the LODGroup, so all detail levels are drawn at once: switch the simple ones off in the example. With `IsometricRotation` the picture shows the top, the front (+z) and the left end (-x).
- The user's rule: scaffoldings must fall with more than 2 in a row without support. Hanging platforms are for building in the air.
- The game snaps the two closest points of ANY piece, so a piece with two rails can pair the wrong rail or a floor corner. Correct the pair in a postfix on `FindClosestSnapPoints`.
- A patch that sets ABSOLUTE values must run last (`Priority.Last`), or another mod that multiplies the same value changes it afterwards.
- A crash in ntdll (0xc0000005) with nothing in the log can be an endless recursion: look in the Windows event log (`Get-WinEvent`, Application). Here a patch on
  `ZInput.GetKey` asked Building Tools `IsInUse`, which reads Alt with `ZInput.GetKey`. A patch on a key must never ask another mod without a guard (`GuardedQuestion`).
- Building Tools can tilt every piece, so own pieces must work at any angle: use the directions of the piece and not `Vector3.up`. The game only turns
  players around the upright axis, so stand them upright again after leaning (`BodyControl.Release`).

## Fill floor in a room with some floor (Building Tools 0.9.12, 27 December 2026)

The user tried 0.9.12 in the game: "Seems to work well now." Released on 27 December 2026 as `building-tools-v0.9.12`.

- `FloorFitter` splits what is uncovered into holes and tries the grids of the floors around each hole and of its own corners; fewest pieces wins
  (`FloorGrid`). Before, one grid from the ghost piece was used for the whole room, so a hole of 2x2 m got two cut pieces.
- The height comes from the floor in the room first and from wall edges second. In the user's house a wall edge was 17 cm above the floor.
- Trapdoors (`PieceShape.Trapdoor`): a piece with a `Door` part and the flat shape of a floor. The ones of Buildables are not tagged as doors or floors
  in a way the catalogue noticed ("not a wall, floor, roof or pole" in the log).
- The log line "placed at world height" (Unity Log) tells at once whether new floors are level with old ones.
- Videos from the user: no ffmpeg on this PC. Windows can do it from PowerShell 5.1: `Windows.Media.Editing.MediaClip` in a `MediaComposition`, add the
  clip through `ICollection[MediaClip].GetMethod('Add').Invoke`, then `GetThumbnailAsync(time, 1280, 720, NearestFrame)`.
- Buildables is made by another session, in its own clone. Only read there.
- Creative 0.1.10 (released in 0.1.10 on 27 December 2026, not tried in the game): cheats turn on again if they were on when the character left that world. Saved in `Player.m_customData`
  (string dictionary, saved with the character, harmless without the mod) with `ZNet.instance.GetWorldUID()` in the key: a good place for
  anything remembered for each character and world. Not confirmed in the game yet.

## Ryfylki - Settlers

Settlers (NPCs), commander table, mines, thralls, raids and merchant: everything about this mod is in the own skill `ryfylki-settlers`. Read that one too when working
on it. It also holds facts about AI, path finding, `MineRock5`, raids, carts and IMGUI that can help other mods.

Found while making Settlers, useful for every mod (30 December 2026):

- Heavy attacks of monsters are weapons in their hand, so `Humanoid.GetCurrentWeapon().m_shared.m_attack.m_attackAnimation` tells what comes next, before it starts. Melee attacks
  (`Attack.DoMeleeAttack`) never hit anything behind the attacker unless `m_attackAngle` is 180 or more. `m_speedFactorRotation` times the turn speed is how fast it still turns.
- When reading prefabs from the bundles with an own script, print enum and int fields as they are: read as floats they all look like 0.
- A piece cloned from a prefab whose children were removed needs `WearNTear.m_fragmentRoots = new GameObject[0]`, or breaking it throws after the materials were dropped.
- `SE_Finder` (wishbone) asks `Beacon.FindClosestBeaconInRange` once a second: a postfix there can silence or replace what it finds.
- Lower a default in the settings: `Replace(setting, oldDefault)` with a new settings version, or everybody with an old file keeps the old value.
- `Animator` emotes: `emote_sit` and similar are bools, most others are triggers that play once. `emote_stop` ends them.
- Several mods that add icons to the panel of the large map: name them "Ryfylki...", and count those that are there, so they do not overlap.

## Knowledge from the other mods (27 to 30 December 2026)

- Building Tools 0.9.13 (27 December 2026): removing a spawn is Delete + E (setting "Remove spawn"), no longer Left Alt + E. Quality of Life+ hides
  Left Alt from every `ZInput.GetKey` while its tool menu is open or a plant is held (`MenuKey`), so the other mods see no Alt then. Before giving
  a feature Left Alt, check when another Ryfylki mod takes it, and prefer an own key setting.
- Jotunn has postfixes on `ZInput.GetButton`, `GetButtonDown` and `GetButtonUp` that read the button AGAIN and overwrite `__result`, so what other mods hid
  comes back. A postfix that hides a button from the game needs `[HarmonyPriority(Priority.Last)]`. `ZInput.GetKey` is not touched by Jotunn.
  Found in Building Tools 0.9.14 (right-click opened the build menu while copying). `SnapKeyPatch` in Buildables had the same weakness until 0.2.4.
  The order of patches CAN be tested outside the game: load the dlls of `BepInEx\core` in Windows PowerShell and patch small own classes with `Add-Type`.
- Items with the same name and icon: Fallen Warriors (`FW_...`) and Shadow Persons (`SP_...`, see-through) carry own copies of 25 player items, such as
  `FW_SwordBlackmetal`. What a monster carries: `Humanoid.m_defaultItems`, `m_randomWeapon`, `m_randomArmor`, `m_randomShield`, `m_randomSets`, `m_randomItems`.
  `ObjectDB.GetRecipe` compares the display name, so it finds the player's recipe for these copies too: compare the prefab name instead.
  Creative tells them apart with `ItemVariants` and `ModelPictures` (branch `creative-item-variants`, 28 December 2026, not tried in the game yet).
- Names of all prefabs can be read without the game: `grep -a` in `valheim_Data\StreamingAssets\SoftRef\manifest_extended`. The folder tells whose item it is.
- `Shared/TextFieldKeys.LeaveFieldOnEnter()`: call it before drawing any own text field, so Enter ends the writing (the user's wish for all mods).
- Status 28 December 2026: the user confirmed 0.9.13 (Delete + E) and the grid rotation and snap points of 0.9.15 in the game ("Both work"). No errors from the mod in the log.
- Even rooms in Building Tools 0.9.16: stone walls are 2 m long and 1 m thick, so a room between whole walls is always odd inside.
  Ctrl + scroll while drawing a square adds one thickness (`EvenSides`). It needs no cut stones when one wall gets both corners and the opposite wall none
  (`CornerSharing`, used by every row, so new rows and foundations fit too). Drawn rooms are planned along the world, like the rows built on top later,
  or the two would choose different corners. `Quaternion` methods do not run in the geometry tests: turn points with sine and cosine.
- M moves a started chimney too (0.9.16): `ChimneyDrawer.PlanMove` with `MoveGrip`. The check for weak pieces is skipped while
  moving, and the small roof on top is chosen again after it is put down. It only follows the height of its fire while the fire is inside the walls.
- Building Tools 0.9.17 (28 December 2026, the user tried it with 0.9.16: "Everything works"): copies left out doors, most likely because doors have a `Rigidbody` and `CopyClipboard.CanCopy` skipped every
  piece with one (meant for carts and ships). Pieces with a `Door` are now copied. The log line "Copied x of y pieces, left out: ..." names what is skipped.
  The chimney snaps with Q / E like a room (four corners or the middle), also while it is moved.
- Pick piece in Building Tools 0.9.18 (`PiecePicker`, C, the user says it "works great"): the game has its own private `Player.CopyPiece` (Shift + middle click), which selects the
  kind of piece aimed at with its rotation, so call that. C is the game's button `ToggleWalk` (walk or run), hidden only in the frame when a piece is picked.
- Preview in Building Tools 0.9.19 (the user says it looks good): wall pieces are blocks (`PreviewSolid`), and `HiddenFaceRemover` takes away what lies between
  or inside them, in `FillPreview.Show`. Boxes around chairs, stairs and markers are "loose": they hide nothing. Shown again only when the faces changed.
  Before, `ForWall` had no ends, which nobody saw with thin wood. World positions are only correct to about 1 mm, so compare with 1 cm.
- Undo for normal building in Building Tools 0.9.19 (`NormalBuilding`, the user says it looks good): placing is noticed in `Player.PlacePiece` inside `TryPlacePiece`,
  removing in `WearNTear.Remove` or `Piece.DropResources` inside `Player.RemovePiece`. Each becomes a `BuildJob` in the same `BuildHistory` as the tools.
  The saved data of a piece (sign text, portal name, contents) does not come back. Pieces with a `TowerPart` (Buildables) are left out, because their height and price would be lost.
  Undo and redo now write a line in the log, so a test can tell undo from a collapse.
- Cultivator in Building Tools 0.9.20 (`HoeToolKind.KeepRoad`, `PavedGround`, the user says it works well): the normal choices are `cultivate_v2` (also smooths 3 m) and `replant_v2`.
  Paint mixes r dirt, g cultivated, b paved in each square metre, so the share of road is kept and only the rest is painted. Always done by the mod, never by the game.
- Precise rotation and moving in Building Tools 0.9.21 (`PreciseMode`, before `PreciseRotation`; `PrecisePanel`, `StillGhost`, `PlacedPieceMover`; the user says all of it works well, also moving built pieces):
  H switches, Esc ends. To hold the ghost piece still, set its place, `m_placementStatus` and the highlight in a postfix on `UpdatePlacementGhost` every frame.
- Moving a built piece (`PieceTransfer`): other players never see a changed position of a static piece, and moving the real object at once would let its
  neighbours fall. So only a copy of the model moves (`PieceModelCopy`). On the click, `ZDO.Serialize` into a new ZDO, private `ZNetScene.CreateObject`, then destroy
  the old one without `m_onDestroyed`, or chests drop what they hold. All saved data is kept.
- Building Tools 0.9.22 fixes a code review by the Settlers chat (not tried in the game yet). Lessons: `ZDO.Deserialize` does not raise `DataRevision` or call
  `ZDOMan.ClientChanged`, so a joined player must do both or the server never gets the object. `Container.IsInUse` only knows this PC (others: ZDO `s_inUse`).
  `Bed.IsCurrent` allows 1 m, and `FindBedNearby` ignores its distance. `InvalidDataException` is not an `IOException`. To stop `Player.ConsumeResources`, empty its
  list in a prefix with `Priority.First`: returning false does not stop the prefixes of other mods. Known and left: quitting the game in the 3 s of a large build
  loses the materials for what is not built yet.
- Gaps around doors (0.9.23; the corners worked in the game, thin strips and aiming at the door itself are fixed in 0.9.24, which the user says works great): `DoorGapFiller` runs from `WallStacker` when the target is a door. Snap points of an arched door are
  square, so `DoorOutlineReader` reads the prefab's model and `DoorOutline.Trace` takes the highest point per 2 cm. `DoorGaps` finds the space to walls within 1.05 m.
  With detailed logging on, the outline is in the log ("door outline from").
- `Player.PieceRayTest` fails on colliders with a Rigidbody (the leaf of a door), so the ghost piece is inactive and keeps its old position there, while
  `GetHoveringPiece` still gives the door. Use `FillRequest.Position`, not `HeldPiece.position`.
- Blinking (z-fighting) of overlapping pieces: `OverlapShifter` (0.9.24, works great according to the user, no lag in a town of normal size) moves only the renderers' transforms 3 mm per level along all
  three axes, with another level for each overlapping piece. Queued from `WearNTear.Awake`, 1.5 ms per frame. Pieces with an `Animator` or `Rigidbody` are left alone.
- Which side of a wall is out (0.9.25, not tried in the game yet): `woodwall` and others have a nice side and a back with beams, and the snap points run in
  different directions per model, so the direction from `WallShape.Start` to `End` says nothing about the nice side. `WallFacing` compares with the ghost
  piece and swaps Start and End to turn a whole row; `SeenSide` decides once for drawn rooms and chimneys, because the ghost is hidden while drawing.
- Building Tools status 30 December 2026: 0.9.25 is the newest version and installed in `NewMod`. It is in `dev` on GitHub (pull request 10),
  not in `main`. `dev` also has newer shared code (Enter leaves a text field, stricter server messages) that is not in the installed dll. The last release for players is 0.9.12. Not tried: the wall sides of 0.9.25,
  the fixes of 0.9.22, and everything with a server or several players.
- `git fetch` in a deep scratch folder can say "Filename too long" from git's own clean-up (`geometric-repack`). The fetch itself worked. Use
  `git -c gc.auto=0 -c maintenance.auto=false fetch` to avoid it.
- World grid in Building Tools 0.9.15: `GridSnapping(size, degrees)` turns around the middle of the world (doubles inside), clockwise like `Quaternion.Euler(0, y, 0)`.
  Alt + Shift + G goes through `GridPoints` (off, crossings, line middles, square middles) and only works while the grid is on; the user did not want it to
  turn the grid on. `Heightmap.GetHeight` only knows whole metres, so mix four of them for points between. The F7 sliders are about 220 pixels wide:
  a range with more steps than that needs rounding in `SettingChanged`, or good values cannot be hit.
- Chests on a server (`SharedChest`, Quality of Life+): the PC that owns the ZDO of a chest is the only one that may save it. The game gives ownership to the one who opens it, and
  `ZDO.SetOwner` + `ZDOMan.ForceSendZDO` send owner and content in the same packet, so ownership can be passed around as a "turn" without lost or doubled items. After getting it:
  first `Container.Load` (does nothing while `m_inUse`), then change. NEVER call `Container.Save` without having loaded: other PCs read changes only once a second.
  `Load` makes new `ItemData` objects, so find a dragged item again by place. Own RPCs on a `ZNetView`: an unknown one is only a warning on PCs without the mod, so wait for an answer
  with a time limit. In HarmonyX all prefixes run even when one returns false. A small Python model with random delays tested the protocol (28 December 2026; three players, no
  loss), but it was NOT tried on a server.
- Recipe list at crafting stations (`src/Recipes`, Quality of Life+): `InventoryGui.UpdateRecipeList` fills the private `m_availableRecipes` (list of the private struct
  `RecipeDataPair`). In a postfix, take hidden recipes OUT of that list and destroy their elements: choosing goes by place in the list. Refresh with the private `UpdateCraftingPanel`.
  Recipes have no zone in the game: `RecipeZones` lists the materials by prefab name. All prefab names of the game can be read as text from
  `valheim_Data/StreamingAssets/SoftRef/manifest_extended`, with their folders (`Assets/GameElements/Items/materials/...`), so such lists can be checked by a script.
  Which zone the newest materials (Deep North) belong to is partly guessed from names. The user tried it on 29 December 2026: zones "nice", smooth scrolling "much better" but too slow at 2 recipes per wheel step, then also at 6, so 12 now (own setting,
  not tried). Search not mentioned. The list resizes around its middle, so put the visible part back
  after every change (`RecipeScroll.JumpTo`): the user wants an opened zone at the top.
- Removing vehicles with the hammer (`VehicleRemoval`, Quality of Life+): boats, carts, `Catapult` and `SiegeMachine` are normal `Piece`s. `Player.RemovePiece` stops at
  `Piece.m_canBeRemoved`, so lift it only during the call (prefix + finalizer). `Piece.CanBeRemoved()` is the last check before removal: a good place to prepare. Claim ownership
  there, and `WearNTear.Remove` runs at once. `Container.m_destroyedLootPrefab` is the box for the cargo (prefab `CargoCrate`), loose items without it.
  Built 28 December 2026; the user has not said if they tried it.
- Console (F5) and its commands (`src/Commands`, Quality of Life+): every command, also from mods and Jotunn, is in the static `Terminal.commands` (names in lower case) with one
  help text and `GetTabOptions()` for the FIRST parameter only. The game keeps the first answer of that, also an empty one from the main menu. Its help leaves out parameters
  (`spawn` has no name) or is wrong (`w` has no player name), so `KnownCommands` holds own texts, checked against the code. For mods, `ParameterReader` reads
  `[name] [amount=1] - text` and `[a | b | c]`: write the help of new commands like that, and put texts for single parameters in `KnownCommands.s_parameterTexts`.
  Keys are read in the private `Terminal.UpdateInput` (Chat uses it too, so check for `Console`). A `TMP_InputField` moves its caret to the start or end with up and down.
  The user tried it on 29 December 2026: "looks good", no errors in the log.
- Free building (`Player.m_noPlacementCost`) is only asked before building: `UpdatePlacement` still calls `ConsumeResources`. Crafting does ask. Test it in a world
  without the modifier `nobuildcost`, which hides this (ModTest has it). Creative skips `ConsumeResources` (branch `creative-item-variants`, 29 December 2026, not tried yet).
- A death calls `Skills.Clear` in worlds with `DeathSkillsReset`, otherwise `Skills.OnDeath` -> `LowerAllSkills`. Very small methods such as `OnDeath` may be built into their caller.
- Leave out `Character.Faction.Players` when removing monsters: settlers have it.
- Leave out `Character.Faction.Players` when removing monsters: settlers have it.
- Lessons from the code review of Quality of Life+ (29 December 2026, 23 reports, 22 fixed):
  `Piece.CanBeRemoved` never asks a `Ship` with cargo room about its players. Stations drop their saved fuel in `OnDestroyed`, so free fuel must be set to 0 in a prefix.
  `s_tameTimeLeft` stays 0 on tamed animals. A prefix that uses the same click as another mod needs `bool __runOriginal` and `Priority.Last`. `ItemDrop.DropItem` saves the item
  at once: change a clone first. `Minimap.AddPin` turns a hidden icon type on again, except `PinType.None`. Replaced game methods must also count its statistics.
  Per-frame checks do not run during portals or after death, so a "since" time must be reset after a pause. The hook checker does not know `__runOriginal` (false alarm).
- Ballista = `Turret` (`BallistaFilling`, 30 December 2026, not tried in the game): ammo is ZDO `s_ammo` and `s_ammoType`, allowed types in `m_allowedAmmo`, and
  `m_maxAmmo` 0 means endless. `Interact` ignores `alt`, so Shift + E was free. Let the game add the first missile, then write the rest to the ZDO after `ClaimOwnership`.
- 30 December 2026: the user says that everything they tested in Quality of Life+ (build with the 22 fixes) works well, without saying which parts. The ballista build was installed after that.
- Boats and carts on the map (`VehiclePins`, 30 December 2026, not tried in the game, off by default): vehicles are prefabs with `Ship` or `Vagon`, and `Piece.m_icon` is
  the picture. All things of the world are in the private `ZDOMan.m_objectsBySector`; search it in parts over several frames. A guest on a server only knows things from
  places they have been near (only portals are sent to everybody). Own groups of pins: `MapMarkers`, own switches in the icon panel: `MapSwitch`, order in `MapIcons`.
- 30 December 2026: the user said "Looks good" to the build with boats and carts on the map and Shift + E on ballistas.
- Changing arrows with Alt + scroll while a bow is raised (`ArrowWheel`, Quality of Life+, 30 December 2026, not tried in the game): `EquipItem` with ammo does not stop
  the draw. Raised = `IsDrawingBow()` or the private `Character.m_blocking`; `IsBlocking()` is false while a crossbow is loaded. It stays active until the key is let go,
  or the tool menu would open right after the shot.
- Creative status 30 December 2026: branch `creative-item-variants` (look-alike items, Enter, fixes from the code review) was merged into `dev`, no release yet. It ran in Trym's game without
  errors in the log, but Trym has not said how the item pictures, Enter, free building and "Keep skills" work. `SettingsTabs.WindowVersion` is 5 there.
- Quality of Life+ status 30 December 2026: everything since 0.9.0 is in `dev` (pull request 9), under "Unreleased", without a new version number or release. Not tried:
  arrows with Alt + scroll, and shared chests with several players on a server.
- Git in a deep scratch folder may say "Filename too long ... geometric-repack failed" after a commit or fetch. Only its own cleanup fails; the commit and push are fine.
- Moving a feature between Ryfylki mods (30 December 2026, slots and gear window from Quality of Life+ to the new Ryfylki - UI, tried by Trym): the mods talk through `Shared/ModLinks.cs` (methods under names in AppDomain data), used in `UiMod` and `OfferedFeatures`. A postfix that hides a key or the wheel hides it
  from the other mod too, so the owner of a key offers its state (`quality.isMenuKeyHeld`). `Humanoid.DropInvalidItems` drops items outside the rows at every spawn: a prefix on
  it can give them free places first (`SlotLeftovers`). Settings that are no longer bound stay in the file, so the new mod can read them.
- Plants (31 December 2026): settlers plant with `Instantiate` and no `SetCreator`, so `Piece.IsPlacedByPlayer` is false for their plants. Do not use it to tell wild
  plants from planted ones. In Quality of Life+ the key Delete (setting "Remove plant") now takes up any growing `Plant` with a `Piece`; Shift + E no longer does.
- Turning a ballista off (`BallistaSwitch`, Quality of Life+, Ctrl + E, ZDO bool `RyfylkiBallistaOff`: never rename): `Turret.UpdateAttack` is skipped, and `HasAmmo` says no only
  during `UpdateTarget` and `UpdateTurretRotation`, so it drops its target and lowers its bow while the text still shows the missiles. The PC that owns the
  ballista decides, so on a server everybody near it needs the mod. Not tried in the game.

## Ryfylki - UI (started 30 December 2026)

In `UI/` of the collection, plugin id `trym.valheim.ryfylki.ui`. The first version and the matching Quality of Life+ are in `dev` since 1 January 2027, no release yet. Made from three
sketches by Trym: search and buttons above the items, character window with attributes, own bars, buffs, diamonds, quickbar at the bottom, movable minimap. Its README lists all.
UI and Quality of Life+ must be RELEASED TOGETHER: with an older Quality of Life+ the slots, button row and attributes of UI stay off (`OldQualityOfLife`).
Trym's wishes: say "Eitr", never "Mana". All bars the same size. Only one diamond for the boss power. Abilities, necklaces, rings and most attributes come in later mods.

- New attributes: another mod offers `Func<string>` under `ModLinks.Attribute` + a key from `AttributeList`. Necklace and ring items: `ModLinks.IsNecklace`, `IsRing`.
- `tools/prefabs/tree.py <root> <depth>` prints places, sizes, pictures and texts of the game's screens at 1920 x 1080 (roots `IngameGui_HUD`, `IngameGui`, `InventoryElement`).
  Run `dump.py d59cfac` first (the bundle with the screens in 1.0.32), which writes the file that it reads.
  `tools/hookcheck` compares patches with the game: `cecil.exe <mod dll> <Managed> <BepInEx core>`. "TakeInput found 2" is a false alarm.
- `Hud` writes the places of stamina, adrenaline and Eitr in every frame (y 130, higher while building or sailing): move them in `LateUpdate`. Hide parts of the game with a
  `CanvasGroup` and not `SetActive`, which the game sets itself. `HotkeyBar` only has places up to the last used one.
- `InventoryGui.SetInventorySize` writes the height of the inventory: add own height in a postfix. Free space beside it is x 626 to 1300 of 1920.
- The game does not know buffs from debuffs: `EffectKinds` has the list of bad ones. `Hud.m_loadingImage` holds a grey painting of a troll and two Vikings.
- The repair hammer (`m_repairButton`) hangs outside the crafting window at x 1230: `RepairPlace` moves it. `UpdateRepair` shows it and its plates again in every frame.
- F7: a decimal setting with the tag `SettingsMenu.TypedNumber` is a text field instead of a slider (window version 6). Keep its range, as older windows need one.

Status 30 December 2026: Trym tried the first version: bars, slots, attributes and corner show, no errors from it in the log. Six wishes (clear buff icons, diamonds on one line, hammer moved, typed
seconds, "Mini map", opacity of the hidden quick bar) were built, and later "Minimap" and "Quickbar" as names
and two lines for long texts below buffs ("Comfort:10"). Trym then played it: "Did not find any other issues. Good job." Not tested on a server or with a controller.
