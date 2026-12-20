using BetterHoe.Core;
using BetterHoe.History;

using HarmonyLib;

namespace BetterHoe.Patches;

/// <summary>
/// Captures the ground under the game's own brush before it changes, and records it for undo.
/// </summary>
[HarmonyPatch(typeof(TerrainOp), "Awake")]
[Feature(Feature)]
internal static class TerrainOp_Awake_Patch
{
    /// <summary>Without it, changes made with the grid off can't be undone.</summary>
    public const string Feature = "Undo with the grid off";

    [HarmonyPrefix]
    private static void Prefix(TerrainOp __instance, out VanillaBrushUndo.Pending __state)
    {
        __state = VanillaBrushUndo.BeforeOperation(__instance);
    }

    [HarmonyPostfix]
    private static void Postfix(VanillaBrushUndo.Pending __state)
    {
        VanillaBrushUndo.AfterOperation(__state);
    }
}
