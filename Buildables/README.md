# Ryfylki - Buildables

New pieces for the hammer in Valheim, made from the models and textures of the game.

**Needs [Jotunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/).** Everybody on a server needs this mod, and the server too.

> **Before you remove the mod:** the game deletes built pieces that it does not know. If you open a world without this mod, all
> scaffoldings, ladders, trapdoors, tall doors and stone blocks of this mod in the areas you visit are gone for good. The rest of the world is not changed.

## Pieces

| Piece | Cost | |
| --- | --- | --- |
| Scaffolding | 2 wood + 1 per metre, rounded up | 2 x 4 m, 1 to 6 m high, with a floor on top and a ladder at one short end |
| Ladder | 1 wood per metre, rounded up | 1 to 10 m high, can be climbed from both sides |
| Hanging platform | 2 wood | 2 x 2 m floor on a truss, for building out in the air |
| Trapdoor | Half of the wood door, rounded up | 1 x 1 m, fits in a floor |
| Ashwood trapdoor | Half of the ashwood door, rounded up | |
| Iron trapdoor | Half of the iron gate, rounded up | |
| Tall wooden door | One and a half times the wood door, rounded up | 2 m wide and 3 m high: a door of 2.5 m with a beam on top |
| Stone block 1x0.5 and 2x0.5 | Half of the stone block, rounded up | 1 m high and 0.5 m thick, 1 or 2 m long |
| L stone block 1x1 and 2x1 | Three quarters of the stone block, rounded up | 1 m high and thick, with a foot of two steps of 0.25 m. You can walk onto the foot, but not onto the top |

## Keys

| Key | What it does |
| --- | --- |
| Shift + scroll | Changes the height of the scaffolding or ladder in hand |
| Alt + scroll | Chooses in the scaffolding menu, with a scaffolding in hand |
| Alt + click | Does the chosen thing |
| E on a ladder | Starts climbing, also with the hammer in hand |
| Forward and back | Climbs up and down. The run key makes it faster |
| E while climbing | Opens the trapdoor you look at. Otherwise you step off to the nearest floor, or fall if there is none |
| Jump while climbing | Lets go |
| Ctrl + E above a trapdoor | Opens it and drops you through, also without a ladder |
| F7 | Settings |

While precise rotation (H) of Ryfylki - Building Tools is on, the wheel belongs to that mod.

At the top and bottom of a ladder you step off by yourself when there is a floor. Ladders and scaffoldings on top of each other are
climbed in one go.

## Scaffolding menu

- **Build on top of the tower** puts the next one on top of the highest, wherever on the tower you are.
- **Remove connected scaffoldings** takes down all that share a corner, and the hanging platforms connected to them. You get the materials in your inventory. What does not fit, or is too
  heavy, lands in front of you. If you stand on the tower, you fall.
- **Fill down to the ground** builds the one in hand and as many as are needed below it. You need the materials for all of them. The one in
  hand must be upright.

The tower is the one you aim at, otherwise the one you are on or beside. One action handles at most 200 scaffoldings (a setting).

## Building in the air

2 scaffoldings or at least 10 hanging platforms hold in a row with nothing below them, when they start from something solid. Change the
numbers in the settings. A higher number counts at once, a lower one when the world is loaded again. Normal wooden pieces may not hold on the outermost ones.

## Trapdoors

A ladder close to a trapdoor snaps to the middle of one of its sides. Shift turns snapping off. A ladder that stands a bit to the side also
works, as the opening is larger for climbers than it looks. You always climb on the side where the trapdoor is.

They are doors for the game. With [Ryfylki - Quality of Life+](../QualityOfLife/README.md) they close by themselves, and Shift + E keeps them open.

## Build

Copy `RyfylkiBuildables.local.props.example` to `RyfylkiBuildables.local.props` and write your folders in it. Then:

```powershell
dotnet build RyfylkiBuildables.csproj -c Release -o build/mod
dotnet run --project tests/GeometryTests.csproj -c Release
.\install.ps1
```

Close Valheim before installing. `src/Geometry` has no game code, so it is tested outside the game.
