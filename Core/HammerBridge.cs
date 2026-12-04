using System;
using System.Collections.Generic;
using System.Reflection;

using BepInEx.Bootstrap;

namespace BetterHoe.Core;

/// <summary>
/// BetterHammer, if it's installed: the pieces selected for copying, so the hoe can mark the ground under them.
/// BetterHammer's public BetterHammerApi is found through its plugin when first needed, so BetterHoe doesn't
/// reference it, and without it there's simply no selection. PaintBrush finds it the same way.
/// </summary>
internal static class HammerBridge
{
    internal const string BetterHammerGuid = "javidahmed64592.betterhammer";
    private const string ApiType = "BetterHammer.Api.BetterHammerApi";

    private static bool _looked;
    private static Func<List<Piece>> _selection;
    private static Func<Piece, bool> _isSelected;
    private static Action _showSelection;
    private static Func<float> _gridSnap;

    private static bool Available
    {
        get
        {
            Find();
            return _selection != null;
        }
    }

    /// <summary>The pieces selected with BetterHammer that still exist; empty without it.</summary>
    internal static List<Piece> Selection()
    {
        return Available ? _selection() : [];
    }

    internal static bool IsSelected(Piece piece)
    {
        return piece != null && Available && _isSelected(piece);
    }

    /// <summary>
    /// BetterHammer's build grid snap distance in metres, or null without it (or with a BetterHammer whose API doesn't
    /// have it yet).
    /// </summary>
    internal static float? GridSnapDistance()
    {
        Find();
        return _gridSnap != null ? _gridSnap() : null;
    }

    /// <summary>Keeps BetterHammer's selection glowing this frame, while the hoe can mark the ground under it.</summary>
    internal static void ShowSelection()
    {
        if (Available)
        {
            _showSelection();
        }
    }

    private static void Find()
    {
        if (_looked)
        {
            return;
        }

        _looked = true;
        if (!Chainloader.PluginInfos.TryGetValue(BetterHammerGuid, out BepInEx.PluginInfo info) || info.Instance == null)
        {
            return;
        }

        Type api = info.Instance.GetType().Assembly.GetType(ApiType);

        // Added to the API later than the selection, so it's looked for on its own.
        MethodInfo gridSnap = api?.GetMethod("GridSnapDistance", BindingFlags.Public | BindingFlags.Static);
        if (gridSnap != null)
        {
            _gridSnap = (Func<float>)Delegate.CreateDelegate(typeof(Func<float>), gridSnap);
        }

        MethodInfo selection = api?.GetMethod("Selection", BindingFlags.Public | BindingFlags.Static);
        MethodInfo isSelected = api?.GetMethod("IsSelected", BindingFlags.Public | BindingFlags.Static);
        MethodInfo showSelection = api?.GetMethod("ShowSelection", BindingFlags.Public | BindingFlags.Static);
        if (selection == null || isSelected == null || showSelection == null)
        {
            Jotunn.Logger.LogInfo("BetterHammer is installed without the API for its selection; update BetterHammer to mark the ground under selected pieces.");
            return;
        }

        _isSelected = (Func<Piece, bool>)Delegate.CreateDelegate(typeof(Func<Piece, bool>), isSelected);
        _showSelection = (Action)Delegate.CreateDelegate(typeof(Action), showSelection);
        _selection = (Func<List<Piece>>)Delegate.CreateDelegate(typeof(Func<List<Piece>>), selection);
    }
}
