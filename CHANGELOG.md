# Changelog

## Unreleased

- **Undo with the grid off:** changes made with vanilla's round brushes can now be undone and redone with `Ctrl+Z` and `Ctrl+Y`, like changes made on the grid.
- The mod's safety net for game updates takes less time each frame. Nothing changes in play.

## 1.1.0

- **Settings apply live:** saving the config file applies the changes straight away, in game or on a server, without a restart. On a server, synced settings reach every player. The log lists the settings that changed. A step, blend, smoothing radius or noise that isn't one of the scroll steps goes back to its default when the file is reloaded too, not only at startup.

## 1.0.2

- **Run while levelling to a locked height:** with the height locked, Level ground uses it as it is even while `Shift` is held, so you can run and keep levelling. Before, `Shift` rounded the locked height to the grid.

## 1.0.1

- The mod's safety net for game updates no longer wraps the game's item and prefab startup methods, which Jotunn tracks; doing so could drop the game to a few frames a second. Nothing changes in play.

## 1.0.0

- **Level to the build grid's heights:** `Shift+Left-Click` with Level ground levels to the nearest height on BetterHammer's grid (its snap distance, or 0.5 m without it), and `Shift+Middle-Click` locks that height, so floors built on the ground line up with the grid. A plain click keeps the exact height. Holding `Shift` at a wall, or at steep ground, shows a grid on it with the height you'd level to.
- **Mark the ground under BetterHammer's selection:** aim at a selected piece and `Alt+Middle-Click` marks the ground under the whole selection, `Alt+Right-Click` unmarks it.
- **Keep ground paint is a toggle on `Z`**, in place of holding `Shift`, and the keyhints show whether it's on.
- **Keyhints follow the keys you hold:** the modifiers on the left say what `Left Alt`, `Left Ctrl` and `Left Shift` do with the selected tool, and the game's mouse and scroll hints along the bottom change while one is held. Laid out like BetterHammer's and PaintBrush's, in the same place with the same spacing, so they don't move when you switch tools.
- **The terrain grid looks like BetterHammer's:** lines at its snap distance (0.5 m by default) and the same size, fade and height above the ground. The ground still changes in whole metres.

## 0.5.0

- **Edge blend for every height tool:** Level, Raise and Lower ground and Reset height ease the ground around the area, or marked ground, into the change in a smooth curve instead of a step, like a ramp's sides. It previews in violet; change it with `Ctrl+Alt+Scroll` (0 to 6 m). The ramp shares it, so the setting moved from `[Ramp]` to `[Area]`, and your value carries over.
- **New Smooth ground tool:** rounds off steps and sharp edges, such as the sides of a raised base, into natural curves. Each click is one pass. `Alt+Scroll` sets the radius (1 to 6 m) and `Shift+Alt+Scroll` adds natural bumps (0 to 0.75 m).
- **Keep ground paint:** `Shift+Left-Click` levels, raises, lowers or builds a ramp without painting dirt, so paths, paving and grass stay. A plain click still paints dirt.
- **Chunk brush:** `Y` switches the area to the quarter, half or whole chunk under the crosshair, to mark or change a chunk in one go. It's held to the server's `Max Region Size`.
- **Key hints in two panels**, like BetterHammer's: marking, brush, area size and grid hints at the left edge below the hotbar, and the selected tool's hints at the bottom right, so they no longer run up behind the minimap.
- README reorganised to follow the hoe menu, with new screenshots.

## 0.4.1

- `N` takes out the hoe in BetterCamera's photo mode too, which can now shape the ground from the free camera.

## 0.4.0

- **Key combos:** every keybind is now a key plus an optional `Modifier` (`None`, `Shift`, `Ctrl` or `Alt`), both picked from a list in the config, so combos like Shift + B can be bound. Settings from older versions carry over.
- With `debugmode` on, the mod's key combos no longer also trigger the game's debug keys, such as Ctrl+Z toggling flying.
- **Safer after game updates:** if an update breaks the key hints or the hoe menu's title, only that part turns off and the log says which, in one line; the grid, marking, ramps and undo still work. If shaping terrain itself breaks, the whole mod turns off cleanly instead of throwing errors.
- **Debug setting:** the new `DisabledFeatures` setting under `[Debug]` turns parts of the mod off by name, for testing.
- Updated Jotunn to 2.30.3.

## 0.3.1

- No longer logs a warning about a missing LiberationSans SDF font.

## 0.3.0

- Mark ground to change it all at once: sweep the area over the grid with `Alt+Middle-Click` to mark any shape (`Alt+Right-Click` unmarks, `Backspace` clears, and pressing it again with nothing marked brings the last cleared ground back), then one click levels, raises, lowers, paints or resets all of it. It can be up to 64 m across (`Max Region Size`, set by the server); at the limit, only the part of the area that fits is marked.

## 0.2.0

- New Cultivate tool: cultivates exactly the marked area for planting, without changing its height and without needing a cultivator.
- Fixed paint changes sometimes being lost on logging out: swapping one paint for another, such as undoing a path or cultivated ground, wasn't saved.

## 0.1.0

- First release.
- The hoe works on a 1 m terrain grid, like BetterHammer's build grid, and changes exactly the marked area instead of a round patch. Set its width with `Ctrl+Scroll` and its length with `Shift+Scroll`.
- Level ground flattens the area to the aimed height; middle-click locks that height.
- Raise ground and the new Lower ground move the area by a step you set with `Alt+Scroll`.
- New Ramp tool: click a start and an end for a smooth slope with blended sides.
- New Reset height and Reset paint tools return the ground to its natural height or grass.
- A preview and readout show the result, size, height and slope before you click.
- Undo and redo terrain changes with `Ctrl+Z` and `Ctrl+Y`.
- Press `N` to take out a hoe without having one.
- Shaping the ground is free, painting costs what vanilla charges, and no tool needs a workbench.
- Tidier key hints and hoe menu.
- `Ctrl+Right-Click` switches the vanilla tools back to vanilla's round brushes.
