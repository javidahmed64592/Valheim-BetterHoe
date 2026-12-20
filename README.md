[![CI](https://img.shields.io/github/actions/workflow/status/javidahmed64592/valheim-betterhoe/ci.yml?branch=main&style=flat-square&label=CI&logo=github)](https://github.com/javidahmed64592/valheim-betterhoe/actions/workflows/ci.yml)
[![Package](https://img.shields.io/github/actions/workflow/status/javidahmed64592/valheim-betterhoe/package.yml?branch=main&style=flat-square&label=Package&logo=github)](https://github.com/javidahmed64592/valheim-betterhoe/actions/workflows/package.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

# BetterHoe

Shape terrain on a grid with the hoe: level, smooth, raise, lower, paint and reset exact areas, build smooth ramps, and take out a hoe with one key.

- **Equip a hoe**: press `N` to take out a hoe without having one, and again to put it away.
- **Terrain grid**: a grid on the ground, matching [BetterHammer](https://thunderstore.io/c/valheim/p/Aestelwen/BetterHammer/)'s build grid, with a preview of every change before you click.
- **Mark ground**: mark any shape, a whole chunk, or the ground under a building selected with BetterHammer, and change all of it in one click.
- **New tools**: Ramp, Smooth ground, Lower ground, Reset height, Cultivate and Reset paint.
- **Edge blend**: height changes curve smoothly into the ground around them instead of leaving a step.
- **Costs**: shaping the ground is free and painting costs what vanilla charges, with no workbench or stonecutter needed.
- **Undo and redo** every change made with the hoe, on the grid or with vanilla's brush.

![Hoe Menu](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/hoe_menu.png)

## Building With BetterHammer, BetterHoe and PaintBrush

These three mods are made to be used together to build tidy bases that look the way you want, and they work the same way: the same modifier keys, the same keyhints and the same grid.

- **[BetterHammer](https://thunderstore.io/c/valheim/p/Aestelwen/BetterHammer/)** builds and arranges: a sectioned build menu, a build grid, and selecting, copying and moving pieces, including every piece of one type.
- **[BetterHoe](https://thunderstore.io/c/valheim/p/Aestelwen/BetterHoe/)** shapes the ground on the same grid: mark the ground under a building selected with the hammer and level it in one click, with `Shift` snapping the height to the hammer's grid.
- **[PaintBrush](https://thunderstore.io/c/valheim/p/Aestelwen/PaintBrush/)** colours it all: paint the hammer's selection, one type of piece, or every piece as you build it.

Each one works on its own, and the parts that use another turn on when it's installed.

## Terrain Grid

While a terrain tool is selected, a grid is drawn on the ground with chunk borders and centre lines, and the area the tool changes is outlined in gold.
The text under the crosshair shows the tool, the area's size and the tool's settings.
With the grid off, Level ground, Raise ground, Pathen and Paved road work like vanilla; the other tools always use it.

| Key                | Action                                                                              |
| ------------------ | ----------------------------------------------------------------------------------- |
| `Ctrl+Scroll`      | Area width (west to east).                                                          |
| `Shift+Scroll`     | Area length (south to north).                                                       |
| `Y`                | Brush: width x length, or the quarter, half or whole chunk under the crosshair.    |
| `Ctrl+Right-Click` | Turn the grid on or off for the vanilla tools.                                      |

Chunks are the 64 m zones the grid outlines: a quarter is 32 x 32 m, a half 32 x 64 m (running the way the camera faces) and a whole chunk 64 x 64 m.

![Terrain Grid](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/terrain_grid.png)

## Marking Ground

Mark out ground with the brush, then use any tool except Ramp on all of it in one click. Marked ground is outlined in teal and stays until you clear it.

| Key                | Action                                                                     |
| ------------------ | -------------------------------------------------------------------------- |
| `Alt+Middle-Click` | Mark the brush's ground. Hold to sweep, even while running.                |
| `Alt+Right-Click`  | Unmark the brush's ground. Hold to sweep.                                  |
| `Backspace`        | Clear all marked ground, or with nothing marked, bring the last back.     |
| `Left-Click`       | Use the selected tool on all marked ground.                                |

With [BetterHammer](https://thunderstore.io/c/valheim/p/Aestelwen/BetterHammer/), aim at a piece you selected with the hammer: `Alt+Middle-Click` marks the ground under the whole selection, and `Alt+Right-Click` unmarks it. Then Level ground makes a flat footprint for the building, or a path runs right up to its walls. The selection glows while the hoe can mark it.

![Marked Ground](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/selected_region_edit.png)

![Marked Ground Paved](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/selected_region_applied.png)

## Terrain Height Modifications

The height tools preview the new surface in blue. Their edges blend into the ground around them in a smooth curve, previewed in violet.
Like vanilla, ground can't move more than 8 m from its natural height.
Level, Ramp, Raise and Lower also paint dirt like vanilla, unless you turn on Keep ground paint with `Z`, so paths, paving and grass stay. It stays on until you press `Z` again.

| Key                | Action                                                       |
| ------------------ | ------------------------------------------------------------ |
| `Ctrl+Alt+Scroll`  | Edge blend: 0, 1, 2, 3, 4 or 6 m (0 for none).               |
| `Z`                | Keep ground paint on or off: change the height without painting dirt. |

### Level

Flattens the area to the height you aim at. Hold `Shift` to snap the height to the build grid instead ([BetterHammer](https://thunderstore.io/c/valheim/p/Aestelwen/BetterHammer/)'s snap distance, or 0.5 m without it), as `Shift` snaps to the grid in BetterHammer, so floors built on it line up with the grid. A plain click keeps the exact height, so ground under a base built off the grid can still be levelled to meet it. A locked height is used as it is, even with `Shift` held, so you can run while levelling to it.

Hold `Shift` while aiming at a wall, or ground steep enough to be one, and a grid shows on it, with a line every grid step up the wall and the height a click would level to across it in gold, so you can see where the ground will meet the wall before you level.

| Key                  | Action                                                       |
| -------------------- | ------------------------------------------------------------ |
| `Left-Click`         | Level the area.                                              |
| `Shift+Left-Click`   | Level the area to the nearest grid height.                   |
| `Middle-Click`       | Lock or unlock the height, to level several areas the same.  |
| `Shift+Middle-Click` | Lock the nearest grid height.                                |

![Level Before](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/level_before.png)

![Level After](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/level_after.png)

### Ramp

Builds a constant slope between two points, with sides that blend into the ground.

| Key            | Action                                                              |
| -------------- | ------------------------------------------------------------------- |
| `Left-Click`   | Set the start, then build the ramp to the crosshair.                |
| `Right-Click`  | Cancel the start.                                                   |
| `Ctrl+Scroll`  | Ramp width.                                                         |
| `Alt+Scroll`   | Edge blend (`Ctrl+Alt+Scroll` works too).                           |
| `Middle-Click` | Lock or unlock the height; each end uses it if it's on.             |
| `Shift+Middle-Click` | Lock the nearest grid height.                                  |

![Ramp Before](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/ramp_before.png)

![Ramp After](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/ramp_after.png)

### Smooth

Rounds off steps and sharp edges into natural curves, such as the sides of a raised base. Each click is one pass, so click again to smooth more. Noise leaves natural bumps, fixed to the world so neighbouring uses join up.

| Key                | Action                                                     |
| ------------------ | ---------------------------------------------------------- |
| `Left-Click`       | Smooth the area.                                           |
| `Alt+Scroll`       | Smoothing radius: 1, 2, 3, 4 or 6 m.                       |
| `Shift+Alt+Scroll` | Noise: 0, 0.1, 0.2, 0.3, 0.5 or 0.75 m.                    |

![Smooth Before](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/smooth_before.png)

![Smooth After](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/smooth_after.png)

### Raise and Lower

Lifts or sinks the whole area by a fixed step.

| Key          | Action                                          |
| ------------ | ----------------------------------------------- |
| `Left-Click` | Raise or lower the area.                        |
| `Alt+Scroll` | Step: 0.1, 0.25, 0.5, 1 or 2 m.                 |

![Raise Before](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/raise_before.png)

![Raise After](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/raise_after.png)

### Reset Height

Undoes every height change in the area, back to the natural ground. It leaves the paint alone.

![Reset Before](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/reset_height_before.png)

![Reset After](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/reset_height_after.png)

## Terrain Painting

Pathen, Paved road, Cultivate and Reset paint paint exactly the area, or all marked ground. Cultivate prepares ground for planting without changing its height, and Reset paint removes paths, paving and cultivated ground so the grass grows back.

![Terrain Painting](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/painting.png)

## Undo and Redo

| Key      | Action                          |
| -------- | ------------------------------- |
| `Ctrl+Z` | Undo the last terrain change.   |
| `Ctrl+Y` | Redo the last change you undid. |

- Covers every change made with the hoe, on the grid and with the grid off.
- Free, and materials aren't refunded. Nothing happens if the ground isn't loaded or is behind someone else's ward.
- Holds 50 changes until you log out. A new change clears what you could redo.

## Keyhints

The keyhints follow the keys you hold, so they show what each key does right now rather than every combination at once. They're laid out the same way in [BetterHammer](https://thunderstore.io/c/valheim/p/Aestelwen/BetterHammer/), [BetterHoe](https://thunderstore.io/c/valheim/p/Aestelwen/BetterHoe/) and [PaintBrush](https://thunderstore.io/c/valheim/p/Aestelwen/PaintBrush/): the modifiers on the left, the mouse buttons along the bottom and every other key at the bottom right.

### Modifiers

They say what each modifier does with the selected tool: `Left Alt` for marking ground, `Left Ctrl` for the width and the grid, and `Left Shift` for the length and, with Level ground and the ramp, the grid height (or the game's aimed height for its own Level ground and Paved road). While `Alt` is held they show what adding `Ctrl` (edge blend) or `Shift` (Smooth's noise) does.

![Keyhints Modifiers](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/keyhints_modifiers.png)

### Mouse Buttons

Hold a modifier and the hints along the bottom change to say what each mouse button and the scroll wheel do with it, such as **Mark ground** on the middle button with `Alt`, **Width** on the scroll wheel with `Ctrl`, or **Level to grid height** with `Shift`.

![Keyhints Mouse Buttons](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/keyhints_mouse.png)

### Other Keys

Clearing marked ground, the brush size, Keep ground paint (with whether it's on), undo and redo.

![Keyhints Other Keys](https://github.com/javidahmed64592/Valheim-BetterHoe/raw/main/images/keyhints_keys.png)

## Configuration

Settings are in the BepInEx config file `javidahmed64592.betterhoe.cfg`.
Settings marked "(Synced with server)" use the server's values.
Changes saved to the file apply straight away, in game or on a server; a server sends its synced settings to every player.
Each keybind has a key and a `Modifier` (`None`, `Shift`, `Ctrl` or `Alt`), both picked from a list, so combos like Shift + B can be bound.
`DisabledFeatures` under `[Debug]` is for testing: it turns parts of the mod off by name. Leave it empty to play normally.

## Compatibility

- Every player and the server need the mod, because the terrain changes are sent to whoever looks after that piece of ground.
- Mods that change the hoe's tools or how terrain is edited may clash with the grid.
- Works alongside [BetterHammer](https://thunderstore.io/c/valheim/p/Aestelwen/BetterHammer/): `B` takes out its hammer and `N` this mod's hoe. Marking the ground under its selection and levelling to its grid's snap distance need BetterHammer 1.6.0 or later.
- Works with [BetterCamera](https://thunderstore.io/c/valheim/p/Aestelwen/BetterCamera/)'s photo mode: take out a hoe there, or press `N`, to shape the ground from the free camera.
- If a game update breaks part of the mod, that part turns off on its own and the log says which one; the rest keeps working.
- This mod has not been tested with a gamepad, only with keyboard and mouse.

## Uninstalling

The terrain changes are ordinary vanilla terrain data, so they stay in the world after the mod is removed. Ramp, Smooth ground, Lower ground, Reset height, Cultivate and Reset paint disappear from the hoe, and Raise ground and Paved road need their vanilla materials and stations again.

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/javidahmed64592/Valheim-BetterHoe/blob/main/LICENSE) file for details.
