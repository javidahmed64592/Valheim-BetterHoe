using BetterHoe.Core;
using BetterHoe.History;

using HarmonyLib;

namespace BetterHoe.Patches;

/// <summary>
/// Marks the hoe piece the local player is placing, so that the game's brush it applies can be undone.
/// </summary>
[HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
[Feature(TerrainOp_Awake_Patch.Feature)]
internal static class Player_TryPlacePiece_Undo_Patch
{
    [HarmonyPrefix]
    private static void Prefix(Player __instance, Piece piece)
    {
        VanillaBrushUndo.BeginPlace(__instance, piece);
    }

    [HarmonyFinalizer]
    private static void Finalizer()
    {
        VanillaBrushUndo.EndPlace();
    }
}
