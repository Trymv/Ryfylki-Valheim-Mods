# Changelog

## 0.4.1

- The foot of the L stone blocks has two low steps of 0.25 m, so that you can walk onto it. The top is still too high to walk onto. Blocks that already stand change too.

## 0.4.0

- New pieces: stone block 1x0.5 and 2x0.5, half as thick as the stone blocks of the game. They cost half as much.
- New pieces: L stone block 1x1 and 2x1, without the upper front corner. They cost three quarters as much.
- Enter leaves a text field in the F7 window.
- Servers check messages from players more strictly. Not tested on a server yet.

## 0.3.1

- A ladder close to a trapdoor now always snaps to the middle of one of its sides, and no longer to a corner of it or of the floor beside it.
- Trapdoors are easier to climb through. The frame and the open lid do not stop climbers, and a ladder that stands a bit to the side leads you to the opening.
- You climb on the side of the ladder where the trapdoor is, wherever you stand when you start.
- Fixed: the height and the scaffolding menu did not wait for precise rotation (H) of Building Tools 0.9.21 and newer.

## 0.3.0

- New piece: tall wooden door, 3 m high. The door is 2.5 m, with a beam of half a metre on top. It costs one and a half times as much as the wood door.

## 0.2.4

- Fixed: with stronger wood in Quality of Life+, more scaffoldings and hanging platforms held in a row than the settings say. Rows that are too long because of this fall when the world is loaded. Raise the numbers in the settings first if you want to keep them.
- A higher number of pieces in a row now also counts for pieces that already stand. A lower number waits until the world is loaded again.
- Fixed: "Fill down to the ground" with a tilted scaffolding stopped above the ground and cost too much. It now asks for an upright one.
- Fixed: E on a ladder or trapdoor with the hammer in hand could also change the snap point.

## 0.2.3

- Removing connected scaffoldings also takes down the hanging platforms connected to them. You can also aim at a platform to start.
- A hanging platform costs 2 wood instead of 4. Older ones still give 4 back.

## 0.2.2

- Fixed: the game closed when Alt was held while precise rotation (H) of Building Tools was on.
- Climbing works on leaning ladders. The whole body leans with the ladder, and you climb on its upper side. Ladders that lie almost flat cannot be climbed.

## 0.2.1

- 2 scaffoldings hold in a row in the air, as the hanging platform is made for that. The number is a setting.

## 0.2.0

- Fixed: hands and feet now follow the rungs while climbing. The bones were not found before, so nothing was animated.
- New piece: hanging platform, a floor on a truss that reaches far out in the air.
- Scaffoldings reach further in the air, at least 6 in a row. Both numbers are settings.
- Scaffolding costs 1 wood per metre in addition to the 2 wood. Removing gives back what was paid.
- Ctrl + E drops you through a trapdoor, also without a ladder.
- The ladder snaps with the outside of its rails and not with its middle. On a trapdoor it still goes to the middle of a side.
- At the bottom of a ladder you stay on the side where you climbed.
- Height and the scaffolding menu wait while precise rotation (H) of Building Tools is on.
- Key names in the climbing hint are always English.

## 0.1.0

- Scaffolding with a floor and a ladder, in heights from 1 to 6 m. With a menu to build on top, remove a tower and fill down to the ground.
- Ladder in heights from 1 to 10 m, with a climbing animation.
- Trapdoors of wood, ashwood and iron, which can be opened from the ladder.
