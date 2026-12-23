using BepInEx;

using BetterHoe.Core;
using BetterHoe.Equip;
using BetterHoe.Grid;
using BetterHoe.History;
using BetterHoe.Pieces;
using BetterHoe.Terrain;

using HarmonyLib;

using Jotunn.Utils;

namespace BetterHoe;

[BepInPlugin(PluginGUID, PluginName, PluginVersion)]
[BepInDependency(Jotunn.Main.ModGuid)]
[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
public class BetterHoePlugin : BaseUnityPlugin
{
    public const string PluginGUID = "javidahmed64592.betterhoe";
    public const string PluginName = "Better Hoe";
    public const string PluginVersion = "1.2.0";

    private Harmony _harmony;

    private void Awake()
    {
        PhantomHoe.BindConfig(Config);
        AreaTool.BindConfig(Config);
        UndoHistory.BindConfig(Config);
        GridOverlay.BindConfig(Config);
        Translations.Load();

        _harmony = new Harmony(PluginGUID);
        if (!SafePatcher.PatchAll(_harmony, Config, Logger))
        {
            return;
        }

        HoePieces.Register();
        ConfigReload.Watch(this, Logger);
    }

    private void OnDestroy()
    {
        ConfigReload.Stop();
        _harmony?.UnpatchSelf();
        AreaTool.Destroy();
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822", Justification = "Unity message")]
    private void Update()
    {
        if (!SafePatcher.ModEnabled)
        {
            return;
        }

        Player player = Player.m_localPlayer;
        PhantomHoe.Update(player);
        AreaTool.Update(player);
    }
}
