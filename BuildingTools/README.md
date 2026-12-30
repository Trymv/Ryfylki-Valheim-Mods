# Ryfylki - Building Tools

A Valheim mod that builds whole floors, roofs, walls and rooms at once, in the style of The Sims 4.

> Unofficial fan project. It is not made by or affiliated with Iron Gate, Coffee Stain or Electronic Arts. The code was written with Claude.

## Install

Made for Valheim 1.0.32 with BepInExPack Valheim 5.4.23, and only tested on Windows.

1. Install BepInExPack Valheim, for example with the r2modman mod manager.
2. Put `RyfylkiBuildingTools.dll` in the `BepInEx/plugins` folder of the game, or of your r2modman profile
   (Settings, Browse profile folder).
3. Start the game. F7 shows the settings.

Back up your world first. The mod builds, removes and digs a lot at once, and undo is forgotten when you leave the world.

## How to use it

Take the hammer, choose a piece, and hold **Left Alt**. A list to the left shows the tools for that piece. Hold **Ctrl** as
well and scroll to choose another tool. A green preview shows what will be built, a blue one what will be swapped, and an orange
one what will be removed. Click to do it. A red preview comes with the reason why it cannot be done. The ghost piece is
hidden meanwhile, so it does not cover the preview ("Always show the ghost piece" in the settings turns this off).

| Piece in hand | Tools |
| --- | --- |
| Floor | Fill floor, Swap material, Remove, Copy a room |
| Roof | Build roof, Swap material, Remove, Copy a room |
| Wall | New wall row, Swap material, Draw square, Draw circle, Chimney, Foundation, Remove, Copy a room |
| Door or window | Put it in a wall, Copy a room |
| Pole | Poles down, Poles up, Supports, Copy a room |

- **Fill floor** fills the closed room, cut to shape along the walls. Holes in a floor are filled level and in line with the floor around
  them, and trapdoors stay free.
- **Build roof** covers a closed loop of walls. Look at the top of a wall. Scroll turns the roof, Shift + scroll changes the style.
  A round room always gets a hip roof when a gable is chosen, because a circle has no ends. Poles are added only where the roof
  would fall without them, and they are strong enough for the material: stone roofs get iron poles if you know them.
- **New wall row** builds on top of a closed loop. Scroll moves the joints. When a roof already rests on the walls, it closes
  the open gables under the roof instead. Look at a **door or window** to fill the gaps around it, such as the corners above an
  arched door, up to 1 m to the walls beside and above it. When there are no gaps, a normal row is built.
- **Which side is out**: new walls turn the same side towards you as the ghost piece does. Turn it with the scroll wheel before you hold
  Left Alt. For drawn rooms and chimneys, the side you see when you choose the tool becomes the outside.
- **Swap material** changes the whole floor, roof side or wall row you look at to the piece in your hand. You pay for the new
  pieces and get the old materials back.
- **Remove** takes away the whole floor, roof or wall row you look at, and gives the materials back.
- **Draw square** and **Draw circle**: click to put down the first corner or the middle, which then stays. Scroll to change the
  size, and click to build. A square grows on the side you look at, so look around to change the other sides. Shift + scroll is
  faster. With thick walls such as stone, **Ctrl + scroll** makes the inside even or odd in each direction. Let go of Left Alt first. Before you click, scroll turns it, Shift + scroll moves it up and down, and **Q** and **E** choose a corner (or the middle of a circle) that snaps to what is
  built already. **M** picks up the whole room with the size it has, so you can put it down somewhere else in
  the same way as a copy selection. You stay in draw mode when you let go of Left Alt, until you press Esc or choose another tool.
- **Chimney**: click on the floor or on a fire to put it down, scroll to move the side you look at, and click to build. It gets a
  hole through every floor and roof above it, and ends a bit above the roof. Shift + scroll changes the opening for the fire, on
  the side where you stood. A small roof on top keeps the rain out, and the smoke leaves through the holes below it. It is made
  of the same material as the roof of the house if you know a piece that fits. The height is in the settings. Before the first click,
  **Q** and **E** choose a corner or the middle that snaps to what is built already. **M** picks it up with the
  size it has, so you can put it down somewhere else. If the fire is no longer inside, it stands on the ground like any other chimney.
- **Doors and windows** go into the wall you look at. What is left of the old walls is built again around them. Scroll moves the
  door, Shift + scroll turns it around. The door is shown in the wall before you click. A door right next to another one is
  turned the opposite way, so that they open as a double door.
- **Foundation** extends walls down to uneven ground. Drawn rooms get it automatically.
- **Poles down** and **Poles up** build poles to the first thing below or above.
- **Supports** places poles under a roof or ceiling that stands but is weak, so that more can be built on it.
- **Copy a room**: look at a wall and click to copy. Then look somewhere else, scroll to turn, Shift + scroll to
  move it up and down, and click to place it. Shift + click takes the last copy, also after a restart.
- **Left Alt + Z** undoes the last builds, and **Left Alt + Shift + Z** builds them again. This also works for what you build and remove one
  piece at a time. Bringing back a removed piece costs what you got for it, so pick up the materials first. It comes back without what was in it,
  such as the text on a sign or the name of a portal.

## Pick a piece

With the hammer in hand, look at something that is built and press **C**. You then hold the same kind of piece, turned the same way.
C still switches between walking and running when you do not look at a piece, and while you use one of the building tools. The key is in
the settings.

## Copy and paste with the hammer

Choose **Repair** in the build menu, so that no piece is in your hand. Hold **Left Alt** to see the menu, and use **Ctrl + scroll** to
choose. Repair is the normal hammer.

- **Copy selection square** and **Copy selection circle**: click to put down a green box. It starts parallel to the last house you
  looked at, and stays on the same side of the point you aim at. Before you click, scroll turns it and **Shift + scroll** moves it up and down. Then:
  - **Right-click** chooses the corner closest to the middle of the screen. Red, green and blue arrows show which one it is. Only the
    three sides that meet there can be moved.
  - **Scroll** changes the size along the direction you look in: ahead, to the side, or up and down when you look up or far down. You
    do not have to look at the box. The side that moves is yellow. **Shift + scroll** is faster.
  - A circle has no corners: scroll makes it larger, look up for the top and far down for the bottom.
  - **M** picks up the box with the size it has. It stays where it is until you look somewhere else, and then follows your aim over
    the ground. Scroll turns it around its middle, **Shift + scroll** moves it up and down, and click puts it down again. The key is in the settings.
  - **Ctrl + scroll** always moves the top, and **Ctrl + Shift + scroll** always moves the bottom.
  - **Click** copies every piece that is at least 85 % inside. Those pieces are marked in green.
- **Paste last selection**: scroll turns, **Shift + scroll** moves up and down, and click pastes. You can paste many times. It also
  pastes what "Copy a room" copied, and works after a restart. The height where you put down the box lands on the ground.
  - **Q** and **E** choose a corner of the copy. It is then held by that corner, which snaps to what you have built. Snapping is off
    from the start.
  - **N** shows only that corner, so you can see exactly where it goes. Press N again to see everything. The key is in the settings.
- **Esc** goes back to Repair.

## Precise rotation and moving

Press **H** with the hammer in hand to turn the ghost piece in small steps. Press **H** again to switch between turning and moving, and **Esc** to
end it. The panel shows the keys, and lights up those you press.

| | Turning | Moving |
|---|---|---|
| **Scroll** | turns | away and back |
| **Shift + scroll** | tilts | right and left |
| **Ctrl + scroll** | rolls | up and down |
| **Ctrl + Shift + scroll** | step, 0.5 to 90 degrees | step, 1 cm to 2 m |
| **Left Alt + scroll** | up and down by 5 cm, with Shift by 50 cm | |

- When you **move** the ghost piece, it stays where it is from the first scroll step, also when you look away. Click to build it. The next one
  follows your aim again.
- Arrows show the directions, in the same colours as in the panel. They follow the sides of the piece, and are chosen from where you look when you start.
  Something can be moved up to 10 m.
- **Pieces that are already built:** look at one and press H with **Repair** chosen, or **Left Alt + H** with a piece in hand. Click to put it down, or
  press Esc to put it back. It is free, everything in it is kept, and Left Alt + Z moves it back. Boats and carts cannot be moved like this. A piece
  without support falls, like a new one.
- While you **draw a square or circle**, or use the copy and paste of the hammer, H turns and moves the whole thing. Press Esc to
  keep it like that and go on with the size.
- **Shift + middle click** on a built piece copies its exact rotation.

## World grid

**Left Alt + G** with the hammer or hoe in hand shows and hides a grid. It always lies at the same places in the world, and follows
the ground, or is level with the floor you look at. The lines are 2 m apart (1 to 8 m in the settings), and every fifth is yellow.

The setting "Grid rotation" turns the grid by 0 to 90 degrees. A piece turns 22.5 degrees per scroll step, so 22.5, 45 and 67.5 fit turned houses.

**Left Alt + Shift + G** chooses which points of the grid pieces snap to, while the grid is on: off, where lines cross, the middle of the
lines, or the middle of the squares. Blue marks show the points around you. The end or corner of the piece that is closest to such a point is
put exactly on it, also for the first click of a drawing. The height stays as the game has it, and the piece is not turned with the grid.
Hold Shift to place a piece freely.

## The hoe

- **Shift + scroll** changes the size, and **Ctrl + scroll** the angle of a square. **Left Alt + scroll** changes between circle and
  square. **Ctrl + Shift + scroll** makes a slope instead of level ground, rising in the direction of the angle. This works for all choices of the hoe. Choices that cost materials cost more for a larger area.
- **Flatten with stone** fills low ground up to the height where you stand, with stone from your inventory (1 stone per cubic metre).
- **Fill** also fills low ground up to the height where you stand, but stops at walls. Aim at the ground on the side you want to fill. It
  never comes out behind a wall or up through a floor, also with a large size. The ground has only one height per metre, so beside a thin
  wall there is still a slope down to the wall. A thick wall can be filled almost completely. To come closer, Fill lowers the ground a little
  below wooden and iron floors, where nobody sees it. It does that for circles up to 9 m and squares up to about 6 m.
- **Flatten by digging** removes high ground down to the height where you stand. Hold Shift for the height you look at instead.
- **Pathen (Path)** and **Paved road (Path)** only paint the ground, and never change its height.
- **Left Alt + Z** with the hoe in hand undoes the hoe, and not what was built with the hammer. Add Shift for redo.

The **cultivator** has the same circle, square, size, angle and slope, with the same keys, for cultivating and for growing grass.
**Cultivate (Keep road)** and **Grass (Keep road)** do the same, but never change paved road or its height, so you can work right up to it.
Planting works as normal, and **Left Alt + Z** also undoes it and gives the seeds back, as long as the plant has not grown up yet.
The hoe and the cultivator share the shape and the list of what can be undone, so the last thing you did with either is undone first.

## Picking things up

- **Delete + E** picks something up and removes the place where it grows, so it never comes back.
- **Shift + E** picks up everything within 4 m. **Delete + Shift + E** does both.
- While a key is held, the text at the thing you look at tells what will happen.

**F7** opens the settings: change the keys, turn features off, and set the limits.

On a server of somebody else that has this mod, the server decides the limits, the costs and which features are on (**not tested yet**). Those
settings are grey in the window, and your own come back when you leave. Your keys, and choices that only change what you see or plan yourself,
stay your own. Nothing is locked when the server does not have the mod.

**Stop blinking where pieces overlap** (on from the start) shows one of two overlapping walls or floors a few millimetres to the side, so
they do not blink. The piece itself does not move, and only you see it.

**Disable collision checks** (off from the start) lets you build pieces through other pieces, players and animals. Wards, and rules such
as "needs open ground", still count.

## Limits

- Undo works up to 50 m away, for the last 50 builds, where every single piece counts as one. Both can be changed in the settings.
- The ground can be raised or dug down 20 m from its original height, or up to 100 m if you change the settings. The normal game
  has 8 m, so players without this mod see everything beyond that cut off, and so do you if you remove the mod. The points of the ground are 1 m apart, so turned squares get
  slightly uneven edges.
- At most 400 pieces at once, and 800 in a copy. Both can be changed in the settings.
- A roof can only be swapped for one with the same slope. Ridge and corner pieces built by hand are not swapped.
- Walls of another height are swapped when the rows fit, such as two rows of 1 m for one of 2 m.
- Stone needs stone or ground below it. Stone floors high up can fall down after a swap, like in the normal game.
- Chests are copied empty. Carts, ships, plants and dug ground are not copied.
- Everyone who should see the cut shapes needs the mod. Without it, cut pieces look like whole pieces.
- The undo list is forgotten when you leave the world.

## Build it yourself

You need Valheim, a mod profile with BepInExPack, and the .NET 9 SDK or newer. No game files are included here.

1. Copy `RyfylkiBuildingTools.local.props.example` to `RyfylkiBuildingTools.local.props` and write your own folders in it.
2. Run `dotnet build RyfylkiBuildingTools.csproj -c Release -o build/mod`
3. Close Valheim and run `install.ps1`

Tests of the geometry, without the game:

```
dotnet build tests/GeometryTests.csproj -c Release -o build/tests
build/tests/GeometryTests.exe build/pictures
```

## License

Copyright (C) 2026 Trymv. Free software under the GNU General Public License, version 3, without any warranty. The full text is in the
`LICENSE` file. `LICENSE-EXCEPTION.md` allows the mod to be combined with Valheim and the Unity engine, which are not open source. The source code is at https://github.com/Trymv/Ryfylki-Valheim-Mods
