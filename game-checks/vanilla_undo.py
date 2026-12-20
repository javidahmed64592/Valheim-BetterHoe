"""Undo and redo for the game's own round brushes, used with the grid off.

    devharness --profile Dev check game-checks/vanilla_undo.py --use bin/Release/BetterHoe.dll
"""

import math
import os
import tempfile
import time
from pathlib import Path

from valheim_devharness.game import CheckFailed

MODS = ["BetterHoe"]
SETTINGS = {"javidahmed64592.betterhoe": {"Area": {"Use With Vanilla Tools": False}}}

# The character settles a few millimetres differently on a slope each time it's put there.
TOLERANCE = 0.02

# Flat, open ground in the test world, and the ground the brush is used on, east of it.
SITE = (-283, 283)
TARGET = (SITE[0] + 3, SITE[1])
REACH = 3
# The Pathen pictures are for looking at, not for the repository.
PICTURES = Path(os.environ.get("BETTERHOE_PICTURES", Path(tempfile.gettempdir()) / "betterhoe-checks"))


def before_each(game):
    """Start at noon on open ground with the hoe in hand and stone for Raise ground, unnoticed."""
    game.console("tod 0.5")
    game.console("env Clear")
    game.cheat("god", True)
    game.cheat("ghost", True)
    if not game.state()["takesInput"]:
        game.press("Escape")
    game.wait_until(lambda: game.state()["takesInput"], "the windows to close")
    if not any(item["prefab"] == "Hoe" for item in game.state()["inventory"]):
        game.give("Hoe", equip=True)
        game.give("Stone", count=50)
        game.console(f"goto {SITE[0]} {SITE[1]}")
        game.wait_until(lambda: arrived(game), "the character to arrive", timeout=60)
        time.sleep(10)
    game.wait_until(lambda: game.state()["piece"], "the hoe to be in hand")


def arrived(game):
    """Whether the character is standing still at the site, after the teleport."""
    before = game.state()["position"]
    time.sleep(0.5)
    after = game.state()["position"]
    return math.dist(after[::2], SITE) < 5 and math.dist(before, after) < 0.01 and after[1] > 31


def ground(game):
    """The height of the ground at every whole metre around the target, found by standing there."""
    heights = {}
    for dz in range(-REACH, REACH + 1):
        for dx in range(-REACH, REACH + 1):
            x, z = TARGET[0] + dx, TARGET[1] + dz
            game.move([x, 600, z])
            heights[x, z] = round(game.state()["position"][1], 3)
    return heights


def back_to_site(game):
    """Stand at the site and aim at the target, ready to use the brush."""
    game.move([SITE[0], 600, SITE[1]])
    time.sleep(0.5)
    game.look_at([TARGET[0], game.state()["position"][1] - 0.5, TARGET[1]])


def use(game, piece):
    """Use a hoe piece on the target."""
    game.select(piece)
    back_to_site(game)
    game.controls.click("left")
    time.sleep(1.5)


def press(game, keys, message):
    """Press undo or redo, and wait for what it says."""
    back_to_site(game)
    since = game.now()
    game.press(keys)
    game.wait_for_message(message, since)
    time.sleep(1)


def settles_at(game, heights, what):
    """Wait until the ground is at these heights."""
    try:
        game.wait_until(lambda: changed(heights, ground(game)) == 0, what, timeout=15)
    except CheckFailed:
        now = ground(game)
        off = {point: (heights[point], now[point]) for point in heights if abs(heights[point] - now[point]) > TOLERANCE}
        game.expect(False, f"{what}; {len(off)} points differ, (wanted, found): {off}")


def changed(before, after):
    """How many points of the ground moved."""
    return sum(abs(after[point] - before[point]) > TOLERANCE for point in before)


def check_raise_ground_undoes_and_redoes(game):
    """Raise ground with the grid off, twice: undo takes each back exactly, and redo brings it back."""
    original = ground(game)
    use(game, "raise_v2")
    once = ground(game)
    game.expect(changed(original, once) > 0, "Raise ground to change the ground")
    use(game, "raise_v2")
    twice = ground(game)
    game.expect(changed(once, twice) > 0, "the second Raise ground to change the ground")

    press(game, "Ctrl+Z", "Undid")
    settles_at(game, once, "the ground to be as after the first Raise ground")
    press(game, "Ctrl+Z", "Undid")
    settles_at(game, original, "the ground to be as before")
    press(game, "Ctrl+Y", "Redid")
    settles_at(game, once, "the ground to be raised again")
    press(game, "Ctrl+Z", "Undid")
    settles_at(game, original, "the ground to be as before again")


def check_level_ground_undoes(game):
    """Level ground with the grid off on raised ground: undo puts the raised ground back exactly."""
    original = ground(game)
    use(game, "raise_v2")
    use(game, "raise_v2")
    raised = ground(game)
    use(game, "mud_road_v2")
    levelled = ground(game)
    game.expect(changed(raised, levelled) > 0, "Level ground to change the ground")

    press(game, "Ctrl+Z", "Undid")
    settles_at(game, raised, "the ground to be raised as before")
    for _ in range(2):
        press(game, "Ctrl+Z", "Undid")
    settles_at(game, original, "the ground to be as at the start")


def picture(game, name):
    """A picture of the target from the side, so the character isn't in front of it."""
    PICTURES.mkdir(parents=True, exist_ok=True)
    game.move([TARGET[0] - 4, 600, TARGET[1] - 6])
    time.sleep(0.5)
    game.look_at([TARGET[0], game.state()["position"][1] - 1, TARGET[1]])
    time.sleep(1)
    game.screenshot(PICTURES / f"{name}.png")


def check_pathen_undoes(game):
    """Pathen with the grid off: undo takes the path away. The pictures show before, after and undone."""
    game.select("path_v2")
    picture(game, "pathen-before")
    for _ in range(3):
        use(game, "path_v2")
    picture(game, "pathen-after")
    for _ in range(3):
        press(game, "Ctrl+Z", "Undid")
    picture(game, "pathen-undone")
