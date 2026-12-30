# Changelog

## Unreleased

- Enter leaves a text field in the F7 window.
- Servers check messages from players more strictly. Not tested on a server yet.

## 0.9.25

- Walls that are built by the tools turn the same side towards you as the ghost piece does. Before, many wooden walls always showed their back. This goes
  for the gaps around a door, new wall rows, gables, swapped walls and foundations. For drawn rooms and chimneys, the side of the ghost piece that you
  see when you choose the tool becomes the outside.

## 0.9.24

- New setting **Stop blinking where pieces overlap** (on from the start). Walls and floors that are inside each other no longer blink, because one of them is
  shown a few millimetres to the side. The piece itself does not move, and nothing is saved.
- Filling around a door also works when you look straight at the door, and leaves out the thin strips along its sides.

## 0.9.23

- Look at a door or window with a wall in hand and hold Left Alt to fill the gaps around it, such as the corners above an arched door. The wall is cut to
  the shape of the door. It also closes gaps of up to 1 m to the walls beside and above it.

## 0.9.22

Fixes from a review of the code:

- Moving a built piece on somebody else's server could lose it, with everything in it, because the server was not told about the new place.
- A chest that another player has open cannot be moved. Your own private chest can, also with things in it. The bed of another player cannot, because they
  would lose their spawn point. A moved ward is checked with its whole size.
- **Swap** of a row of walls also builds the wall above and below doors and windows that are lower than the row.
- Copying leaves out scaffoldings, ladders and platforms from Ryfylki - Buildables, because they would lose their height.
- Undo and redo with the hoe and the cultivator respect wards.
- With a full inventory, a swap could give the materials for one piece for free. Redoing the removal of a piece built with cheats gave normal materials.
- Undo also works for the few pieces that cannot be damaged, when a tool built them.
- The poles under a roof are worked out again at once when you choose another roof material.
- Damaged data in a cut piece is ignored, and very old settings files get the right limit for copied pieces.

## 0.9.21

- **Precise moving**: press **H** again in precise rotation to move the piece in small steps in all directions. Coloured arrows show the directions, and
  the step goes from 1 cm to 2 m. The piece is held still from the first scroll step until you click or press Esc. It also works for drawn rooms and copies.
- H works on what is **already built**: look at a piece and press H with Repair chosen, or **Left Alt + H** with a piece in hand. A click puts it
  down, and Esc puts it back where it was. It costs nothing, a chest keeps what is in it, and undo moves it back.
- **H** now switches between turning and moving, and **Esc** ends it.
- The panel shows the keys as buttons that light up while you press them, and marks the line that the wheel changes.

## 0.9.20

- Two new choices for the cultivator: **Cultivate (Keep road)** and **Grass (Keep road)**. They work like the normal ones, but leave paved road as it is,
  also its height.

## 0.9.19

- **Left Alt + Z** and **Left Alt + Shift + Z** also undo and redo what you build and remove one piece at a time with the hammer. A removed piece that
  comes back is new: a chest is empty, and a sign or portal has no text. Scaffoldings and hanging platforms from Ryfylki - Buildables are left out.
- Undoing a bed that is your spawn point also clears the spawn point, like the hammer does.
- The green preview shows the ends of thick walls, such as stone, which were missing. This is also fixed for chimneys.
- The preview no longer shows the sides between walls that touch each other, so a room looks like one shape.

## 0.9.18

- **C** with the hammer in hand selects the same kind of piece as the one you look at, turned the same way. It works on Repair too. C still
  switches between walking and running when you do not look at a piece. Both the key and the feature are in the settings ("Pick piece").

## 0.9.17

- Copying with the hammer, and **Copy a room**, left out doors and gates. A copied door is closed when it is pasted.
- A **chimney** can snap to what is built already: **Q** and **E** choose one of its corners or its middle, before the first click and while moving it with M.

## 0.9.16

- **Draw square** with thick walls, such as stone: **Ctrl + scroll** makes the inside an even number of metres in one direction, the other, or both.
  It was always odd before, so a door of 2 m could not stand in the middle. The text shows the size of the inside.
- These rooms are built from whole stones, also in the rows on top and in the foundation. **New wall row** cut some stones there before.
- **M** also moves a **chimney** that you have started. It keeps its size and the side with the opening for the fire, and scroll turns it.

## 0.9.15

- New setting "Grid rotation": turns the world grid by 0 to 90 degrees, in steps of 0.5.
- **Left Alt + Shift + G** now goes through the points of the world grid that pieces snap to: off, where lines cross, the middle of the lines, and
  the middle of the squares. Blue marks show them. It only works while the grid is on, and no longer turns the grid on.

## 0.9.14

- Together with the mod Jotunn, right-click opened the build menu instead of choosing a corner of a copy selection. For the same reason M could open
  the map while moving a selection or a room, and Q and E could start running or open doors while choosing a corner to snap.

## 0.9.13

- Removing a place where something grows is now **Delete + E**, and **Delete + Shift + E** for everything close by. It was Left Alt + E, which stopped
  working together with the tool menu of Ryfylki - Quality of Life+. The key can be changed with F7 ("Remove spawn").

## 0.9.12

- Fill floor in a room that has some floor already: the new pieces get the height of that floor. They could end up higher, level with the edge of a wall.
- Every hole is filled with as few pieces as possible, lined up with the floor around it. A hole of 2 x 2 m gets one whole piece of 2 x 2 m,
  wherever the piece in your hand is. Cracks smaller than about 10 x 10 cm are left alone.
- Fill floor no longer covers trapdoors, such as those of Ryfylki - Buildables.

## 0.9.11

- Fill no longer makes the game stutter close to a house. The text says "Looking for walls..." for a moment, until it knows how much it will add.
- Raise Ground with a square: everything inside the outline is raised, and every click adds something. A small square could miss all points of
  the ground, and on a steep side the closest point was often too high already.
- The categories in the settings window can be closed and opened, and stay that way.

## 0.9.10

- On a server of somebody else that has this mod, the limits, costs and features of the server count. F7 shows them in grey, and your own come
  back when you leave. Keys, looks and choices such as the roof style are still your own. Not tested on a server yet.
- The settings window has a search field and categories.

## 0.9.9

- Fill comes closer to walls. Where a wooden or iron floor hides the ground, it is lowered a little below the floor to make room for the slope. Pieces that stand on the ground keep it.

## 0.9.8

- Bases with many cut roofs, floors and walls load faster. Pieces that are cut in the same way now share one model, also when you come back.

## 0.9.7

- New choice for the hoe: Fill. It fills low ground up to the walls, but never through walls or floors.
- Undo also works for what you plant with the cultivator, and gives the seeds back. Everything planted with one click is undone together.
- The hoe and the cultivator: the key for undo is shown for a few seconds after each use, and the message tells what was undone.

## 0.9.6

- The hoe and the cultivator: the outline no longer disappears when a crop, a bush, a tree or a stone is in front of the ground. You can
  also click there. Floors and other built things still stop the aim.

## 0.9.5

- The cultivator has the same choices as the hoe: circle or square, size, angle, slope and undo. Planting seeds works as before.

## 0.9.4

- F7: when Ryfylki - Creative is installed too, both mods share one window with a tab for each. Neither needs the other.
- Scrolling in the F7 window no longer zooms the camera.

## 0.9.3

- Copy selection and Draw square: the box stays on the same side of the point you look at, instead of jumping to the other side.
  Scroll turns it if you want another corner there.
- M no longer moves the box or room when you press it. It stays where it is, follows the aim from there, and turns around its middle.
- Draw square and Draw circle: Shift + scroll moves the room up and down, before you put it down and while you move it with M.

## 0.9.2

- Copy selection: Shift + scroll moves the box or circle up and down before you put it down, and while you move it with M.
- Draw square and Draw circle: M picks up the room with the size it has, so you can put it down somewhere else.

## 0.9.1

- Copy selection: right-click chooses the corner closest to the middle of the screen, and it stays chosen until the next right-click.
- Copy selection: the direction you look in decides which side the scroll wheel moves. You no longer have to look at the box.
- M picks up the box with the size it has, so you can put it down somewhere else.

## 0.9.0

- Copy selection square: look at a corner to choose it. Red, green and blue arrows show the corner, and only the three sides that meet
  there can be moved. The side that the scroll wheel moves is yellow.
- Copy selection: look over or under the box and scroll to move the top or the bottom, without holding Ctrl.
- All sides of the box can be moved in again, down to 1 m.
- New setting, off from the start: Disable collision checks. Pieces can then be built through other pieces, players and animals.

## 0.8.0

- New menu for the hammer when no piece is chosen: Repair, Copy selection square, Copy selection circle and Paste last selection.
- H turns, tilts, raises and lowers a whole room while you draw it, and a copy while you paste it.
- Snapping for Draw square and Draw circle: Q and E choose the corner (or the middle of a circle) before you click. It is off from
  the start, so the first corner no longer jumps to the end of a wall by itself.
- Snapping for paste: Q and E choose the corner that the copy is held by, and N shows only that corner.
- Copies can have 800 pieces, twice as many as before, and up to 2000 in the settings. A limit you have changed yourself is doubled too.

## 0.7.1

- Precise rotation can raise and lower the piece too: Left Alt + scroll, with Shift for larger steps.
- Fixed: cut stones had blue, shiny sides. This also changes what was built before.
- Fixed: the roof on a wide chimney could break. The posts carry it better, and a lighter roof is used when the first one is too heavy.

## 0.7.0

- New tool for walls: a chimney that goes up through floors and roofs, with holes for the smoke and a small roof that keeps the rain out.

## 0.6.2

- Left Alt + Shift + G makes pieces snap to the world grid. It is off from the start.
- Clearer name for the setting that always shows the ghost piece.

## 0.6.1

- World grid: Left Alt + G shows lines on the ground, or level with the floor you look at.

## 0.6.0

- Poles under stone roofs: what falls is now worked out with the real shapes of the pieces, in the same way as the game does it.
- Fixed: parts of a large roof could fall while the rest was still being built.
- Drawing: the first click puts down the start, the scroll wheel changes the size, and the next click builds.
- Precise rotation (H): turn, tilt and roll pieces in small steps.
- Doors next to each other become double doors, and the door is shown in the wall before it is built.
- The ghost piece is hidden while a building tool is in use. There is a setting to always show it.
- The hoe can make slopes with Ctrl + Shift + scroll.
- The ground can be raised and dug 20 m instead of 8 m, or up to 100 m with a setting.
- The text at things on the ground tells what Left Alt and Shift will do.
- Clearer hints in the menus, and a smaller bar in draw mode.

## 0.5.0

- New tools: draw a circle, poles up, doors and windows in walls, and remove a whole floor, roof or wall row.
- Choose tools with Ctrl + scroll instead of H. Drawing goes on until Esc is pressed.
- A copied room can be moved up and down with Shift + scroll.
- The hoe: other sizes, squares, angles, undo, flatten with stone, flatten by digging, and paths that keep the height.
- Pick up everything close by with Shift, or pick something up so that it never grows back with Left Alt.
- Undo remembers 50 builds instead of 5, but not further than 50 m away.
- Poles under new roofs only where the roof would fall, and strong enough for stone roofs.
- Fixed: roofs on round rooms were refused when the gable style was chosen, and used more pieces than needed.
- Fixed: scrolling through the roof styles went the wrong way.
- Fixed: errors in the log right after a swap.

## 0.4.0

- New name: Ryfylki - Building Tools. Buildings from earlier versions keep their shape. Settings start from the defaults.
- A list of tools for the piece in your hand. Tap H while holding the build key for the next one.
- Swap the material of a whole floor, roof or row of walls.
- Close the open gables under gable and shed roofs.
- Draw a room with two clicks, with a foundation on uneven ground.
- Supports under large roofs, added automatically or with a pole in hand.
- Copy a room and place it somewhere else, also in another world.
- A settings menu (F7) with keys, features and limits.

## 0.3.0

- Poles: hold the key to build all the way down to the ground, or to the first thing below.
- Roofs reach outside the walls, also over thick stone walls. The length can be changed in the settings.
- Roofs for rooms of any shape, such as L, T and U.
- Three roof styles with a menu: hip, gable and shed.
- Fixed: the shift of a row of walls stayed on when another wall piece was chosen, so walls were cut without need.

## 0.2.0

- The mod is now called SimHeim. Floors built with version 0.1.0 keep their shape.
- Fill a room with thick stone floors.
- Build a whole roof, cut to fit where the sides meet.
- Build a whole new row of walls on top of a closed loop of walls. Scroll to move the joints.
- Undo and redo the last five builds.

## 0.1.0

- Fill a closed room with floor, cut to shape along the walls.
