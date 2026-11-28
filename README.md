[![CI](https://img.shields.io/github/actions/workflow/status/javidahmed64592/valheim-betterhoe/ci.yml?branch=main&style=flat-square&label=CI&logo=github)](https://github.com/javidahmed64592/valheim-betterhoe/actions/workflows/ci.yml)
[![Package](https://img.shields.io/github/actions/workflow/status/javidahmed64592/valheim-betterhoe/package.yml?branch=main&style=flat-square&label=Package&logo=github)](https://github.com/javidahmed64592/valheim-betterhoe/actions/workflows/package.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

# BetterHoe

Shape terrain on a grid with the hoe: level, raise, lower, paint and reset exact areas, build smooth ramps, and take out a hoe with one key.

- **Equip a hoe**: Press `N` to take out a hoe without having one in your inventory, and again to put it away.
- **Terrain grid**: A grid is drawn on the ground at the terrain's 1 m spacing, matching [BetterHammer](https://thunderstore.io/c/valheim/p/Aestelwen/BetterHammer/)'s build grid.
- **Level ground**: Flatten the whole area to the height you aim at, or lock a height to level several areas to the same height.
- **Smooth ground**: A new hoe tool that rounds off steps and sharp edges into natural curves, such as the sides of a raised base.
- **Ramp**: Click a start and an end to build a smooth, constant slope between them, with sides that blend into the ground.
- **Raise and lower ground**: Lift or sink the whole area by a fixed step. Lower ground is a new hoe tool.
- **Reset height**: A new hoe tool that undoes every height change in the area, back to the natural ground.
- **Edge blend**: Level, smooth, raise, lower and reset with edges that curve smoothly into the ground around them, instead of a step.
- **Paint**: Pathen, Paved road and the new Cultivate and Reset paint tools paint exactly the area. Cultivate prepares the ground for planting without changing its height, and Reset paint removes paths, paving and cultivated ground so the grass grows back.
- **Costs**: Shaping the ground is free and painting costs what vanilla charges, with no workbench or stonecutter needed.
- **Mark ground**: Draw out any shape on the grid with `Alt+Middle-Click`, then level, raise, paint or reset all of it in one click.
- **Chunk brush**: Press `Y` to switch the area to a quarter, half or whole chunk, to change or mark a chunk in one go.
- **Preview**: See the area's outline and the surface it will have before you click, with its size and height under the crosshair.
- **Undo and redo**: Undo terrain changes with `Ctrl+Z` and redo them with `Ctrl+Y`.

![Hoe Menu](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/hoe_menu.png)

## Terrain Grid

While one of the hoe's terrain tools is selected, the area it changes is outlined in gold on the ground.
Level, Smooth, Raise and Lower ground and Reset height also show the new surface in blue.
Like vanilla, ground can't be moved more than 8 m above or below its natural height.

Level, Smooth, Raise and Lower ground and Reset height blend their edges: the ground around the area, or around marked ground, eases into the change in a smooth curve instead of a step. The blend shows in violet, fading out towards the ground. Ramp uses the same edge blend for its sides, and at 0 m there's no blend.

With the grid off, Level ground, Raise ground, Pathen and Paved road work like vanilla. Ramp, Smooth ground, Lower ground, Reset height, Cultivate and Reset paint always use the grid.

| Key                | Action                                                        |
| ------------------ | ------------------------------------------------------------- |
| `Ctrl+Scroll`      | Change the area's width (west to east).                       |
| `Shift+Scroll`     | Change the area's length (south to north).                    |
| `Alt+Scroll`       | Change how far Raise and Lower ground move the ground, or Smooth ground's radius. |
| `Ctrl+Alt+Scroll`  | Change how far the edges blend into the ground (0 to 6 m).    |
| `Shift+Left-Click` | Level, Raise or Lower ground (or build a ramp) without painting dirt, keeping paths, paving and grass. |
| `Middle-Click`     | Level ground: lock or unlock the height you are aiming at.    |
| `Ctrl+Right-Click` | Turn the grid on or off for the vanilla tools.                |

![Terrain Grid](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/terrain_grid.png)

## Smooth Ground

**Smooth ground** moves each point of the area towards the average height of the ground around it, so steps and sharp edges round off into natural curves while broad slopes stay. Use it along the edge of a raised base or a levelled terrace to blend it into the land, instead of building a ramp on each side. Each click is one pass, so click again to smooth further.

`Alt+Scroll` sets the smoothing radius (1, 2, 3, 4 or 6 m): how far around each point it averages. A small radius tidies small bumps, and a larger one rounds off bigger shapes. The blue preview shows the smoothed surface before you click, and it works on marked ground and with the edge blend like the other tools.

`Shift+Alt+Scroll` adds noise (0, 0.1, 0.2, 0.3, 0.5 or 0.75 m): natural bumps left in the smoothed ground, so a slope looks like land rather than a perfectly smooth ramp. The bumps are fixed to the world, so the preview shows exactly what you'll get, neighbouring uses join up without a seam, and smoothing the same ground again keeps the same bumps.

## Marking Ground

Mark out the ground you want to change, then use a tool on all of it at once.
The area under the crosshair is the brush: hold `Alt+Middle-Click` and sweep it over the ground to mark it, outlined in teal.
While ground is marked, every tool except Ramp previews its result over all of it, and one click changes all of it.

| Key                | Action                                                                            |
| ------------------ | --------------------------------------------------------------------------------- |
| `Alt+Middle-Click` | Mark the area under the crosshair. Hold to sweep, even while running.             |
| `Alt+Right-Click`  | Unmark the area under the crosshair. Hold to sweep.                               |
| `Backspace`        | Clear all marked ground. With nothing marked, mark the last cleared ground again. |
| `Y`                | Switch the brush: Width x Length, quarter chunk, half chunk or whole chunk.       |
| `Left-Click`       | Use the selected tool on all marked ground.                                       |

### Chunk Brush

Press `Y` to switch the brush between the Width x Length area and a **quarter chunk** (32 x 32 m), **half chunk** (32 x 64 m) or **whole chunk** (64 x 64 m). Chunks are the 64 m zones the grid outlines, and their centre lines split them into halves and quarters. The brush snaps to that part of the chunk under the crosshair, and a half chunk runs the way the camera faces. Mark it with `Alt+Middle-Click`, sweeping across chunks to add more, or click to use the tool on it straight away. A chunk brush is held to the server's `Max Region Size` (64 m by default) rather than the area's size limit.

![Selected Region Edit](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/selected_region_edit.png)

![Selected Region Applied](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/selected_region_applied.png)

## Ramp

Select **Ramp** in the hoe menu, click where the ramp starts, then click where it ends. Until the second click, a preview shows the ramp's surface in blue, its outline on the ground in gold, and the edge blend in violet, fading out towards the ground. The text under the crosshair shows the ramp's length, end height, rise and slope.

| Key             | Action                                                              |
| --------------- | ------------------------------------------------------------------- |
| `Left-Click`    | Set the start, then build the ramp to the point you're aiming at. `Shift+Left-Click` builds it without painting dirt. |
| `Right-Click`   | Cancel the start.                                                   |
| `Ctrl+Scroll`   | Change the ramp's width.                                            |
| `Alt+Scroll`    | Change how far the sides blend into the ground around the ramp. `Ctrl+Alt+Scroll` works too. |
| `Middle-Click`  | Lock or unlock the height you are aiming at. Each end uses the lock if it's on when you click. |

![Ramp Ghost with no Blend](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/ramp_ghost_no_blend.png)

## Undo and Redo

| Key      | Action                                   |
| -------- | ---------------------------------------- |
| `Ctrl+Z` | Undo the last terrain change.            |
| `Ctrl+Y` | Redo the last terrain change you undid.  |

- This covers every change made on the grid: levelling, raising, lowering, resetting, painting and ramps. Changes made with the grid off use vanilla's brush and can't be undone.
- Undoing puts the ground back exactly as it was, and redoing puts the change back exactly. Neither costs anything, and materials aren't refunded.
- If the ground is too far away to be loaded, or is now behind someone else's ward, nothing happens.
- The history holds 50 changes by default and lasts until you log out. Making a new change clears what you could redo.

## Keyhints

The mod adds on-screen keyhints with all the listed keybinds.

![Keyhints](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/keyhints.png)

## Configuration

Settings are in the BepInEx config file `javidahmed64592.betterhoe.cfg`.
Settings marked "(Synced with server)" use the server's values.
Each keybind has a key and a `Modifier` (`None`, `Shift`, `Ctrl` or `Alt`), both picked from a list, so combos like Shift + B can be bound.
`DisabledFeatures` under `[Debug]` is for testing: it turns parts of the mod off by name. Leave it empty to play normally.

## Compatibility

- Every player and the server need the mod, because the terrain changes are sent to whoever looks after that piece of ground.
- Mods that change the hoe's tools or how terrain is edited may clash with the grid.
- Works alongside [BetterHammer](https://thunderstore.io/c/valheim/p/Aestelwen/BetterHammer/): `B` takes out its hammer and `N` this mod's hoe.
- Works with [BetterCamera](https://thunderstore.io/c/valheim/p/Aestelwen/BetterCamera/)'s photo mode: take out a hoe there, or press `N`, to shape the ground from the free camera.
- If a game update breaks part of the mod, that part turns off on its own and the log says which one; the rest keeps working.
- This mod has not been tested with a gamepad, only with keyboard and mouse.

## Uninstalling

The terrain changes are ordinary vanilla terrain data, so they stay in the world after the mod is removed. Ramp, Lower ground, Reset height, Cultivate and Reset paint disappear from the hoe, and Raise ground and Paved road need their vanilla materials and stations again.

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/javidahmed64592/Valheim-BetterHoe/blob/main/LICENSE) file for details.
