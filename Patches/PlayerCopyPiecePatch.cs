using BetterHoe.Terrain;

using HarmonyLib;

namespace BetterHoe.Patches;

/// <summary>
/// The game copies the terrain tool used on the ground aimed at with Shift+middle-click. With Level ground or the
/// ramp on the grid, Shift+middle-click locks the aimed height rounded to the grid instead, so the copy is skipped.
/// </summary>
[HarmonyPatch(typeof(Player), "CopyPiece")]
internal static class Player_CopyPiece_Patch
{
    [HarmonyPrefix]
    private static bool Prefix(Player __instance, ref bool __result)
    {
        if (!AreaTool.LocksHeight(__instance))
        {
            return true;
        }

        __result = false;
        return false;
    }
}
