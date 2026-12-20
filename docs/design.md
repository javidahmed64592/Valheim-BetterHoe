# Better Hoe: Design

What the mod is meant to be, how its parts fit together, and what was decided on the way. How each part works in detail is in the comments of its class.

## Aim

Shape the ground as exactly as the hammer builds: on a grid, with a preview of the result, and with undo.

It belongs with BetterHammer and PaintBrush. What the three share is in the [ModKit guide](https://github.com/javidahmed64592/Valheim-ModKit/blob/main/docs/source/guide/building-mods.rst).

## How It Works

1. **The hoe** (`Equip/`) is never in the inventory. `PhantomHoe` puts an item copied from the game's hoe in the player's hand.
2. **The tools** (`Pieces/`): the game's own, plus Ramp, Smooth ground, Lower ground, Reset height, Cultivate and Reset paint. The new ones are copies of the game's pieces for their ghost, sounds and dust. Their terrain operation never runs.
3. **The area** (`Terrain/`): `AreaTool` picks the ground to change, the brush under the aim or everything that is marked, and works out a new height or paint for each vertex. The preview (`Grid/`) shows the same numbers.
4. **The edit** goes to the owner of each piece of terrain with our own RPCs, `BetterHoe_Edit` and `BetterHoe_Restore`. The game's terrain edits carry only a prefab and a position, which limits them to its round brushes.
5. **Undo** (`History/`) keeps the raw terrain data from before each edit and puts exactly that back. With the grid off, the game's own brush is captured the same way, just before it applies.

### Terrain Facts

- The points whose height can change lie a metre apart, on whole metres, and can move up or down at most 8 m from the world's original ground.
- A vertex on the border between two chunks is in both, so both have to change.
- Paint cells lie half a cell away from the heights.
- The terrain is always saved whole. Saving only the paint compares a hash that misses some changes, such as two cells that trade places.

## Saved Data

None of our own: the result is the game's ordinary terrain data, and stays without the mod. Undo lasts until logging out.

Everyone needs the mod (`EveryoneMustHaveMod`), because whoever owns the terrain has to understand the edits. `TerrainRpc.Version` is the number of the message's format: raise it when the format changes.

## Decisions

- **Shaping is free, and painting costs what the game charges**, with no workbench or stonecutter needed. One click uses the stamina and durability of one vanilla use, whatever the size.
- **Width always runs west to east and length south to north.** They don't turn with the camera.
- **Marked ground stays until it's cleared**, so several tools can be used on it in turn. Every tool except Ramp uses it.
- **Middle-click locks the height**, so that one level can be carried across a site.
- **`Shift` snaps the height to BetterHammer's grid, and `Z` keeps the paint on the ground.**
- **All height tools share one edge blend**, which eases the edit into the ground around it.
- **Smooth ground's bumps are fixed to the world**, so two edits next to each other match.
- **Undo is exact and free**, for the last 50 edits by default. It fails as a whole when part of the ground isn't loaded or is behind someone else's ward.
- **The phantom hoe is core.** The menu title and key hints can turn off on their own.

## Other Mods

- **BetterHammer:** `Core/HammerBridge.cs` reads its selection through `BetterHammerApi`, to mark the ground under a building. Neither mod needs the other.

## Ideas, Not Planned

- One switch for the grids of the hoe and the hammer
- Testing with a gamepad
