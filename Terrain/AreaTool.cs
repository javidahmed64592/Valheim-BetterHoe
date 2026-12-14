using System;
using System.Collections.Generic;
using System.Globalization;

using BepInEx.Configuration;

using BetterHoe.Core;
using BetterHoe.Grid;
using BetterHoe.History;
using BetterHoe.Pieces;
using BetterHoe.UI;

using UnityEngine;

namespace BetterHoe.Terrain;

/// <summary>
/// The hoe's area tools. While a terrain piece is selected on the hoe, the aim point picks a rectangle of
/// terrain vertices sized by Width x Length, and placing the piece flattens, raises, lowers or paints exactly
/// that rectangle instead of vanilla's round brush. The ramp tool instead takes two clicks, a start and an end,
/// and builds a constant slope between them, Width metres wide. Vanilla still charges the stamina, durability
/// and materials of one placement per click (not for setting a ramp's start).
/// </summary>
internal static class AreaTool
{
    private const string HoeTableName = "_HoePieceTable";

    private static readonly float[] Steps = [0.1f, 0.25f, 0.5f, 1f, 2f];
    private static readonly float[] Blends = [0f, 1f, 2f, 3f, 4f, 6f];
    private static readonly int[] SmoothRadii = [1, 2, 3, 4, 6];
    private static readonly float[] Noises = [0f, 0.1f, 0.2f, 0.3f, 0.5f, 0.75f];

    private static ConfigEntry<bool> _gridEnabled;
    private static ConfigEntry<int> _width;
    private static ConfigEntry<int> _length;
    private static ConfigEntry<float> _step;
    private static ConfigEntry<bool> _keepPaint;
    private static ConfigEntry<int> _maxSize;
    private static ConfigEntry<float> _blend;
    private static ConfigEntry<int> _smoothRadius;
    private static ConfigEntry<float> _noise;
    private static ConfigEntry<BrushSize> _brush;
    private static ConfigEntry<int> _maxRegionSize;

    /// <summary>
    /// True from an Alt+middle-click that reached the region size limit until the button is let go, so the
    /// warning shows once per sweep. Past the limit, only the part of the area that fits is marked.
    /// </summary>
    private static bool _regionLimitWarned;

    private static readonly GridOverlay Overlay = new();
    private static readonly Readout Readout = new();

    /// <summary>
    /// Latest aim point from Player.PieceRayTest while an area tool is active.
    /// </summary>
    private static int _aimFrame = -10;
    private static Vector3 _aimPoint;

    /// <summary>
    /// True when the aim is on bare terrain rather than on a piece.
    /// </summary>
    private static bool _aimOnTerrain;

    private static float? _lockedHeight;

    /// <summary>
    /// The ramp's first point, once set; cleared when it's built, cancelled or another tool is picked.
    /// </summary>
    private static Vector3? _rampStart;

    private static readonly List<(int x, int z, float height, float weight)> RampVertices = [];

    /// <summary>
    /// Cached: whether any vertex would hit vanilla's 8 m limit, for the readout.
    /// </summary>
    private static (Area area, HoeTool tool, float value, float blend) _limitKey;
    private static bool _limit;
    private static int _limitFrame = -100;

    /// <summary>
    /// Frames between limit recounts while nothing changes, so edits made since are picked up.
    /// </summary>
    private const int LimitRefreshFrames = 15;

    /// <summary>
    /// True while an area tool was active last frame; stops vanilla rotating the piece on modifier+scroll.
    /// </summary>
    internal static bool Active { get; private set; }

    private static int MaxSize => _maxSize.Value;
    private static int Width => Mathf.Clamp(_width.Value, 1, MaxSize);
    private static int Length => Mathf.Clamp(_length.Value, 1, MaxSize);
    private static float Step => _step.Value;
    private static float Blend => _blend.Value;
    private static int SmoothRadius => _smoothRadius.Value;
    private static float Noise => _noise.Value;
    private static int MaxRegionSize => _maxRegionSize.Value;

    internal static KeyBinding ClearRegionKey { get; private set; }
    internal static KeyBinding KeepPaintKey { get; private set; }

    internal static KeyBinding BrushKey { get; private set; }

    /// <summary>
    /// True when the area under the aim is a part of a chunk rather than Width x Length.
    /// </summary>
    internal static bool ChunkBrush => _brush.Value != BrushSize.Area;

    public static void BindConfig(ConfigFile config)
    {
        _gridEnabled = config.Bind("Area", "Use With Vanilla Tools", true,
            "Use the area grid with the hoe's vanilla tools (Level ground, Raise ground, Pathen and Paved road). " +
            "Toggle it in game with Ctrl+Right-Click. BetterHoe's own tools always use it.");
        _width = config.Bind("Area", "Width", 4,
            new ConfigDescription("Width in metres of the area from west to east. Change it in game with Ctrl+Scroll.",
                new AcceptableValueRange<int>(1, 64)));
        _length = config.Bind("Area", "Length", 4,
            new ConfigDescription("Length in metres of the area from south to north. Change it in game with Shift+Scroll.",
                new AcceptableValueRange<int>(1, 64)));
        _step = config.Bind("Area", "Height Step", 0.5f,
            new ConfigDescription("Metres that Raise ground and Lower ground move the area per use (0.1, 0.25, 0.5, 1 or 2). " +
                "Change it in game with Alt+Scroll.",
                new AcceptableValueRange<float>(Steps[0], Steps[Steps.Length - 1])));
        _maxSize = config.Bind("Server", "Max Area Size", 16,
            new ConfigDescription("Largest width or length in metres of the area. (Synced with server)",
                new AcceptableValueRange<int>(1, 64),
                new ConfigurationManagerAttributes { IsAdminOnly = true }));
        _maxRegionSize = config.Bind("Server", "Max Region Size", 64,
            new ConfigDescription("Largest width or length in metres of ground marked with Alt+Middle-Click, which a tool " +
                "then changes in one use. (Synced with server)",
                new AcceptableValueRange<int>(1, 128),
                new ConfigurationManagerAttributes { IsAdminOnly = true }));
        ClearRegionKey = KeyBinding.Bind(config, "Keybinds", "Clear Marked Region", KeyCode.Backspace, KeyModifier.None,
            "Unmarks all the ground marked with Alt+Middle-Click.");

        _brush = config.Bind("Area", "Brush", BrushSize.Area,
            "What the area under the aim covers: Width x Length, or the quarter, half or whole chunk (the 64 m zones " +
            "the grid outlines) under it, to change or mark a chunk in one go. A half runs the way the camera faces. " +
            "Change it in game with the Brush Size key.");
        _keepPaint = config.Bind("Area", "Keep Ground Paint", false,
            "Level, Raise, Lower and Ramp change the height without painting dirt, so paths, paving and grass stay. " +
            "Toggle it in game with the Keep Ground Paint key.");
        KeepPaintKey = KeyBinding.Bind(config, "Keybinds", "Keep Ground Paint", KeyCode.Z, KeyModifier.None,
            "Turns Keep Ground Paint on or off: Level, Raise, Lower and Ramp change the height without painting dirt.");
        BrushKey = KeyBinding.Bind(config, "Keybinds", "Brush Size", KeyCode.Y, KeyModifier.None,
            "Switches the area under the aim between Width x Length and a quarter, half or whole chunk.");

        MoveOldBlend(config);
        _blend = config.Bind("Area", "Edge Blend", 2f,
            new ConfigDescription("Metres around a change where the ground eases into it, so it meets the ground in a smooth " +
                "curve instead of a step (0, 1, 2, 3, 4 or 6): beside a ramp, and around the area or marked ground for Level, " +
                "Raise, Lower and Reset height. Change it in game with Ctrl+Alt+Scroll, or Alt+Scroll with the Ramp tool.",
                new AcceptableValueRange<float>(Blends[0], Blends[Blends.Length - 1])));

        _smoothRadius = config.Bind("Area", "Smoothing Radius", 2,
            new ConfigDescription("How far around each point Smooth ground averages the ground, in metres (1, 2, 3, 4 or 6). " +
                "Larger rounds off broader shapes. Change it in game with Alt+Scroll while Smooth ground is selected.",
                new AcceptableValueRange<int>(SmoothRadii[0], SmoothRadii[SmoothRadii.Length - 1])));

        _noise = config.Bind("Area", "Smoothing Noise", 0f,
            new ConfigDescription("Height in metres of the natural bumps Smooth ground leaves in the ground, so it isn't " +
                "perfectly smooth (0, 0.1, 0.2, 0.3, 0.5 or 0.75; 0 for none). Change it in game with Shift+Alt+Scroll " +
                "while Smooth ground is selected.",
                new AcceptableValueRange<float>(Noises[0], Noises[Noises.Length - 1])));

        // Hand-edited values that aren't one of the scroll steps go back to the default, now and when the file is
        // reloaded.
        CheckSteps();
        _noise.SettingChanged += (_, _) => CheckSteps();
        _smoothRadius.SettingChanged += (_, _) => CheckSteps();
        _blend.SettingChanged += (_, _) => CheckSteps();
        _step.SettingChanged += (_, _) => CheckSteps();
    }

    private static void CheckSteps()
    {
        if (Array.IndexOf(Noises, _noise.Value) < 0)
        {
            _noise.Value = 0f;
        }

        if (Array.IndexOf(SmoothRadii, _smoothRadius.Value) < 0)
        {
            _smoothRadius.Value = 2;
        }

        if (Array.IndexOf(Blends, _blend.Value) < 0)
        {
            _blend.Value = 2f;
        }

        if (Array.IndexOf(Steps, _step.Value) < 0)
        {
            _step.Value = 0.5f;
        }
    }

    /// <summary>
    /// The blend was a Ramp setting before every height tool used it; the player's choice carries over.
    /// </summary>
    private static void MoveOldBlend(ConfigFile config)
    {
        ConfigDefinition old = new("Ramp", "Edge Blend");
        ConfigDefinition moved = new("Area", "Edge Blend");
        if (HarmonyLib.AccessTools.Property(typeof(ConfigFile), "OrphanedEntries")?.GetValue(config) is Dictionary<ConfigDefinition, string> saved
            && saved.TryGetValue(old, out string text))
        {
            _ = saved.Remove(old);
            if (!saved.ContainsKey(moved))
            {
                saved[moved] = text;
            }
        }
    }

    public static void Destroy()
    {
        Overlay.Destroy();
        Readout.Destroy();
    }

    // ----- Tool selection -----

    /// <summary>
    /// The selected piece when the local player holds a hoe in build mode.
    /// </summary>
    private static Piece SelectedHoePiece(Player player)
    {
        if (player == null || !player.InPlaceMode() || player.m_buildPieces == null)
        {
            return null;
        }

        PieceTable table = player.GetRightItem()?.m_shared?.m_buildPieces;
        return table == null || table != player.m_buildPieces
            || (table.name != HoeTableName && table.name.IndexOf("hoe", StringComparison.OrdinalIgnoreCase) < 0)
            ? null
            : table.GetSelectedPiece();
    }

    /// <summary>
    /// The area tool for a hoe piece, or null for pieces that aren't terrain tools (e.g. the placeable stones).
    /// `own` is true for BetterHoe's pieces, which always use the area.
    /// </summary>
    private static HoeTool ToolFor(Piece piece, out bool own)
    {
        own = false;
        if (piece == null)
        {
            return null;
        }

        switch (Utils.GetPrefabName(piece.gameObject))
        {
            case "mud_road_v2":
                return HoeTool.Flatten;
            case "raise_v2":
                return HoeTool.Raise;
            case "path_v2":
                return HoeTool.PaintDirt;
            case "paved_road_v2":
                return HoeTool.PaintPaved;
            case HoePieces.LowerName:
                own = true;
                return HoeTool.Lower;
            case HoePieces.RampName:
                own = true;
                return HoeTool.Ramp;
            case HoePieces.ResetHeightName:
                own = true;
                return HoeTool.ResetHeight;
            case HoePieces.SmoothName:
                own = true;
                return HoeTool.Smooth;
            case HoePieces.CultivateName:
                own = true;
                return HoeTool.PaintCultivate;
            case HoePieces.ResetPaintName:
                own = true;
                return HoeTool.PaintReset;
            default:
                return null;
        }
    }

    /// <summary>
    /// The active area tool for the local player, or null when vanilla should handle the hoe.
    /// </summary>
    internal static HoeTool ActiveTool(Player player)
    {
        if (player == null || player != Player.m_localPlayer)
        {
            return null;
        }

        HoeTool tool = ToolFor(SelectedHoePiece(player), out bool own);
        return tool != null && (own || _gridEnabled.Value) ? tool : null;
    }

    /// <summary>
    /// True when the local player has one of the hoe's terrain tools selected, whether or not the grid is on.
    /// </summary>
    internal static bool HoeTerrainToolSelected(Player player)
    {
        return player != null && player == Player.m_localPlayer && ToolFor(SelectedHoePiece(player), out _) != null;
    }

    /// <summary>
    /// The piece the local player has selected on the hoe, or null when not using a hoe.
    /// </summary>
    internal static Piece SelectedPiece(Player player)
    {
        return player != null && player == Player.m_localPlayer ? SelectedHoePiece(player) : null;
    }

    /// <summary>
    /// The terrain tool for the selected hoe piece, whether or not the grid is on, or null.
    /// </summary>
    internal static HoeTool SelectedTerrainTool(Player player)
    {
        return ToolFor(SelectedPiece(player), out _);
    }

    /// <summary>
    /// True when the selected piece is one of the vanilla terrain tools, which Ctrl+Right-Click switches between
    /// the area and vanilla's brush.
    /// </summary>
    internal static bool GridToggleApplies(Player player)
    {
        return ToolFor(SelectedPiece(player), out bool own) != null && !own;
    }

    internal static bool HeightLocked => _lockedHeight.HasValue;

    /// <summary>Whether middle-click locks the height: Level ground or the ramp on the grid.</summary>
    internal static bool LocksHeight(Player player)
    {
        return ActiveTool(player)?.Shape is ShapeMode.Flatten or ShapeMode.Ramp;
    }

    internal static bool RampStarted => _rampStart.HasValue;

    internal static bool BlocksMenu
    {
        get
        {
            if (field && !Input.GetMouseButton(1))
            {
                field = false;
            }

            return _rampStart.HasValue || field;
        }

        private set;
    }

    internal static void SetAim(Vector3 point, bool onTerrain, Vector3 normal)
    {
        _aimFrame = Time.frameCount;
        _aimPoint = point;
        _aimOnTerrain = onTerrain;
        _aimNormal = normal;
    }

    /// <summary>The surface's normal where the aim hit, to tell a wall from the ground.</summary>
    private static Vector3 _aimNormal = Vector3.up;

    private static bool HasAim => Time.frameCount - _aimFrame <= 2;

    // ----- Per frame -----

    public static void Update(Player player)
    {
        Active = false;
        if (player == null)
        {
            _lockedHeight = null;
            _rampStart = null;
            UndoHistory.Reset();
            MarkedRegion.Reset();
            Hide();
            return;
        }

        Piece piece = SelectedHoePiece(player);
        if (piece == null || InputBlocked())
        {
            Hide();
            return;
        }

        UndoHistory.UpdateKeys(player, CheckAccess);

        HoeTool tool = ToolFor(piece, out bool own);
        if (tool != HoeTool.Ramp)
        {
            _rampStart = null;
        }

        if (tool != null && !own && Keys.Ctrl && !Keys.Alt && Input.GetMouseButtonDown(1))
        {
            _gridEnabled.Value = !_gridEnabled.Value;
            player.Message(MessageHud.MessageType.TopLeft, _gridEnabled.Value ? "$betterhoe_grid_on" : "$betterhoe_grid_off");
        }

        if (tool == null || (!own && !_gridEnabled.Value))
        {
            Hide();
            return;
        }

        Active = true;
        HandleInput(player, tool);
        HandleMarking(player, tool);

        if (!HasAim)
        {
            Hide();
            return;
        }

        Overlay.LineStep = GridStep;
        ShowWallGrid(tool);
        if (tool == HoeTool.Ramp)
        {
            ShowRamp();
            return;
        }

        Area area = CurrentArea();
        float value = ToolValue(tool);
        PrepareSmoothing(tool, area);
        if (!MarkedRegion.IsEmpty)
        {
            // The brush shows only the part that can be marked; with none of it, its outline shows in red.
            Overlay.ShowRegion(_aimPoint, area, MarkedRegion.AllowedPart(area, MaxRegionSize), tool, value, RegionBand(tool));
            Readout.Show(RegionReadoutText(tool, value));
            return;
        }

        Overlay.Show(_aimPoint, area, tool, value, AreaBand(tool, area));
        Readout.Show(ReadoutText(tool, area, value));
    }

    // ----- Marked region -----

    /// <summary>
    /// True when the marking keys work: any area tool but the ramp, which has no area to mark with.
    /// </summary>
    internal static bool CanMark(HoeTool tool)
    {
        return tool != null && tool != HoeTool.Ramp;
    }

    /// <summary>
    /// True from an Alt+click on a piece selected with BetterHammer until both buttons are let go, so the click marks
    /// (or unmarks) the selection's ground once and doesn't sweep the area along afterwards.
    /// </summary>
    private static bool _selectionClick;

    /// <summary>
    /// Alt+middle-click marks the area under the aim and Alt+right-click unmarks it; holding either sweeps it
    /// along as the aim moves. Aimed at a piece selected with BetterHammer, they mark or unmark the ground under the
    /// whole selection instead. The clear key unmarks everything, or with nothing marked marks the last cleared
    /// ground again.
    /// </summary>
    private static void HandleMarking(Player player, HoeTool tool)
    {
        if (CanMark(tool) && HammerBridge.Selection().Count > 0)
        {
            // The selection can be marked, so it stays lit.
            HammerBridge.ShowSelection();
        }

        if (!Input.GetMouseButton(2))
        {
            _regionLimitWarned = false;
        }

        if (BrushKey.IsDown() && CanMark(tool))
        {
            _brush.Value = (BrushSize)(((int)_brush.Value + 1) % 4);
            player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$betterhoe_brush_changed",
                Localization.instance.Localize(ChunkParts.Token(_brush.Value))));
        }

        if (ClearRegionKey.IsDown() && CanMark(tool))
        {
            if (!MarkedRegion.IsEmpty)
            {
                MarkedRegion.Clear();
                player.Message(MessageHud.MessageType.TopLeft, "$betterhoe_region_cleared");
            }
            else if (MarkedRegion.CanRestore)
            {
                int cells = MarkedRegion.Restore();
                player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$betterhoe_region_restored",
                    cells.ToString(CultureInfo.InvariantCulture)));
            }
        }

        if (_selectionClick)
        {
            _selectionClick = Input.GetMouseButton(1) || Input.GetMouseButton(2);
            BlocksMenu |= Input.GetMouseButton(1);
            return;
        }

        bool middle = Input.GetMouseButtonDown(2);
        bool right = Input.GetMouseButtonDown(1);
        if (CanMark(tool) && Keys.Alt && (middle || right) && AimedSelection() != null)
        {
            _selectionClick = true;
            BlocksMenu |= right;
            MarkSelection(player, mark: middle);
            return;
        }

        // Shift (run) and Ctrl (sneak) are fine, so you can mark ground while running or sneaking.
        if (!CanMark(tool) || !Keys.Alt || !HasAim)
        {
            return;
        }

        if (Input.GetMouseButton(2) && !MarkedRegion.Mark(CurrentArea(), MaxRegionSize) && !_regionLimitWarned)
        {
            _regionLimitWarned = true;
            player.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$betterhoe_region_too_big",
                MaxRegionSize.ToString(CultureInfo.InvariantCulture)));
        }

        if (Input.GetMouseButton(1))
        {
            // The build menu stays shut until the button is let go (see Player_UpdateBuildGuiInput_Patch).
            BlocksMenu = true;
            _ = MarkedRegion.Unmark(CurrentArea());
        }
    }

    /// <summary>
    /// The piece aimed at, if it's selected with BetterHammer: the first piece along the camera's line within building
    /// reach, as the game finds the piece to remove.
    /// </summary>
    internal static Piece AimedSelection()
    {
        Player player = Player.m_localPlayer;
        if (player == null || GameCamera.instance == null)
        {
            return null;
        }

        Transform camera = GameCamera.instance.transform;
        if (!Physics.Raycast(camera.position, camera.forward, out RaycastHit hit, 50f, player.m_removeRayMask)
            || Vector3.Distance(hit.point, player.m_eye.position) >= player.m_maxPlaceDistance)
        {
            return null;
        }

        Piece piece = hit.collider.GetComponentInParent<Piece>();
        return HammerBridge.IsSelected(piece) ? piece : null;
    }

    /// <summary>Marks (or unmarks) the ground under every piece selected with BetterHammer.</summary>
    private static void MarkSelection(Player player, bool mark)
    {
        HashSet<(int x, int z)> cells = Footprint.CellsUnder(HammerBridge.Selection());
        if (!mark)
        {
            int removed = MarkedRegion.UnmarkCells(cells);
            player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$betterhoe_region_selection_unmarked",
                removed.ToString(CultureInfo.InvariantCulture)));
            return;
        }

        int added = MarkedRegion.MarkCells(cells, MaxRegionSize, out bool fits);
        player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$betterhoe_region_selection_marked",
            added.ToString(CultureInfo.InvariantCulture)));
        if (!fits)
        {
            player.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$betterhoe_region_too_big",
                MaxRegionSize.ToString(CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>
    /// Uses the tool on every marked cell at once. Vanilla charges one use, as for the area.
    /// </summary>
    private static bool TryPlaceRegion(Player player, Piece piece, HoeTool tool, out bool placed)
    {
        placed = false;
        List<(int x, int z)> core = MarkedRegion.Vertices();
        IReadOnlyDictionary<(int x, int z), float> band = RegionBand(tool);
        List<(int x, int z)> vertices = [.. core, .. band.Keys];
        if (!CheckAccess(player, vertices))
        {
            return true;
        }

        float value = ToolValue(tool);
        Smoothing.Invalidate();
        PrepareSmoothing(tool, CurrentArea());
        TerrainEdits edits = new();
        foreach ((int x, int z) in core)
        {
            EdgeBlend.AddEdit(edits, tool, x, z, value, 1f);
        }

        foreach (KeyValuePair<(int x, int z), float> vertex in band)
        {
            EdgeBlend.AddEdit(edits, tool, vertex.Key.x, vertex.Key.z, value, vertex.Value);
        }

        if (Paints(tool))
        {
            foreach (Area row in MarkedRegion.Rows())
            {
                edits.Paint(row.MinX, row.MinZ, row.MaxX, row.MaxZ, tool.PaintColor);
            }
        }

        Area bounds = MarkedRegion.Bounds;
        Vector3 center = new(bounds.CenterX, _aimPoint.y, bounds.CenterZ);
        float radius = bounds.Radius + 1f + BandReach(band);
        List<TerrainSnapshot> before = [];
        if (!edits.Send(center, radius, before))
        {
            player.Message(MessageHud.MessageType.Center, "$msg_invalidplacement");
            return true;
        }

        UndoHistory.Record(tool.NameToken, center, radius, vertices, before);
        Smoothing.Invalidate();

        PlayEffects(player, piece, center);
        placed = true;
        return true;
    }

    private static string RegionReadoutText(HoeTool tool, float value)
    {
        Area bounds = MarkedRegion.Bounds;
        string text = Localization.instance.Localize("$betterhoe_readout_region",
            Localization.instance.Localize(tool.NameToken),
            MarkedRegion.CellCount.ToString(CultureInfo.InvariantCulture),
            bounds.SizeX.ToString(CultureInfo.InvariantCulture),
            bounds.SizeZ.ToString(CultureInfo.InvariantCulture));
        text += ToolValueText(tool, value);

        if ((tool.Shape is ShapeMode.Flatten or ShapeMode.Raise or ShapeMode.Lower) && RegionAtLimit(tool, value))
        {
            text += "\n<color=#ff8060>" + Localization.instance.Localize("$betterhoe_readout_limit") + "</color>";
        }

        return text;
    }

    private static (int version, HoeTool tool, float value, float blend) _regionLimitKey;
    private static bool _regionLimit;
    private static int _regionLimitFrame = -100;

    /// <summary>
    /// True when the edit would push any of the region's vertices, or its blend's, past vanilla's 8 m limit.
    /// </summary>
    private static bool RegionAtLimit(HoeTool tool, float value)
    {
        (int, HoeTool, float, float) key = (MarkedRegion.Version, tool, value, Blend);
        if (key.Equals(_regionLimitKey) && Time.frameCount - _regionLimitFrame < LimitRefreshFrames * 2)
        {
            return _regionLimit;
        }

        _regionLimit = false;
        foreach ((int x, int z) in MarkedRegion.Vertices())
        {
            _regionLimit |= PastLimit(tool, value, x, z, 1f);
        }

        foreach (KeyValuePair<(int x, int z), float> vertex in RegionBand(tool))
        {
            _regionLimit |= PastLimit(tool, value, vertex.Key.x, vertex.Key.z, vertex.Value);
        }

        _regionLimitKey = key;
        _regionLimitFrame = Time.frameCount;
        return _regionLimit;
    }

    /// <summary>
    /// True when the tool, moving the vertex by `weight`, would take it past vanilla's 8 m limit.
    /// </summary>
    private static bool PastLimit(HoeTool tool, float value, int x, int z, float weight)
    {
        return TerrainHeights.TryGet(x, z, out float height, out float natural)
            && Mathf.Abs(EdgeBlend.Target(tool.Shape, value, x, z, height, natural, weight) - natural) > TerrainRpc.MaxLevelDelta + 0.01f;
    }

    // ----- Edge blend -----

    private static readonly Dictionary<(int x, int z), float> NoBand = [];
    private static (object shape, float blend) _bandKey;
    private static Dictionary<(int x, int z), float> _band = NoBand;

    /// <summary>
    /// The vertices around the area that the edge blend eases into the edit, with their weights; none for tools
    /// that don't change heights, or with no blend.
    /// </summary>
    private static Dictionary<(int x, int z), float> AreaBand(HoeTool tool, Area area)
    {
        return Band(tool, area, () => AreaVertices(area));
    }

    /// <summary>
    /// The vertices around the marked region that the edge blend eases into the edit, with their weights.
    /// </summary>
    private static Dictionary<(int x, int z), float> RegionBand(HoeTool tool)
    {
        return Band(tool, MarkedRegion.Version, MarkedRegion.Vertices);
    }

    private static Dictionary<(int x, int z), float> Band(HoeTool tool, object shape, Func<List<(int x, int z)>> core)
    {
        if (!EdgeBlend.Applies(tool) || Blend <= 0f)
        {
            return NoBand;
        }

        (object, float) key = (shape, Blend);
        if (!key.Equals(_bandKey))
        {
            _band = EdgeBlend.Band(core(), Blend);
            _bandKey = key;
        }

        return _band;
    }

    /// <summary>
    /// How far the blend reaches beyond the edited ground, for the radius sent with the edit.
    /// </summary>
    private static float BandReach(IReadOnlyDictionary<(int x, int z), float> band)
    {
        return band.Count > 0 ? Blend : 0f;
    }

    /// <summary>
    /// For Smooth ground: works out the smoothed heights over the marked ground, or the area, and the edge blend
    /// around it.
    /// </summary>
    private static void PrepareSmoothing(HoeTool tool, Area area)
    {
        if (tool.Shape != ShapeMode.Smooth)
        {
            return;
        }

        Area core = MarkedRegion.IsEmpty ? area : MarkedRegion.Bounds;
        int reach = Mathf.CeilToInt(Blend);
        Smoothing.Prepare(new Area(core.MinX - reach, core.MinZ - reach, core.SizeX + (2 * reach), core.SizeZ + (2 * reach)), SmoothRadius,
            Noise);
    }

    private static void StepBlend(int direction)
    {
        int index = Mathf.Clamp(Array.IndexOf(Blends, _blend.Value) + direction, 0, Blends.Length - 1);
        _blend.Value = Blends[index];
    }

    // ----- Ramp -----

    /// <summary>
    /// The vertex under the aim, at the height a ramp end placed there gets: the locked height, the vertex's
    /// own height on bare ground (so the ramp meets it without a step), or the aimed height on a piece (the top
    /// of a floor).
    /// </summary>
    private static Vector3 RampPoint()
    {
        int x = Mathf.RoundToInt(_aimPoint.x);
        int z = Mathf.RoundToInt(_aimPoint.z);
        float height = _lockedHeight ?? (_aimOnTerrain ? TerrainHeights.Get(x, z, _aimPoint.y) : _aimPoint.y);
        return new Vector3(x, height, z);
    }

    private static RampShape CurrentRamp()
    {
        return new RampShape(_rampStart.Value, RampPoint(), Width, Blend);
    }

    private static void ShowRamp()
    {
        if (!_rampStart.HasValue)
        {
            Vector3 point = RampPoint();
            Overlay.ShowRampStart(_aimPoint, point);
            Readout.Show(Localization.instance.Localize("$betterhoe_readout_ramp_start",
                Width.ToString(CultureInfo.InvariantCulture), Metres(Blend))
                + "\n" + PointHeightText("$betterhoe_readout_ramp_start_height", point.y));
            return;
        }

        RampShape ramp = CurrentRamp();
        Overlay.ShowRamp(_aimPoint, ramp);
        string text = Localization.instance.Localize("$betterhoe_readout_ramp",
            Width.ToString(CultureInfo.InvariantCulture), Metres(ramp.Length), Metres(Blend));
        text += "\n" + PointHeightText("$betterhoe_readout_ramp_end_height", ramp.End.y);
        text += "\n" + Localization.instance.Localize("$betterhoe_readout_ramp_slope",
            (ramp.Rise >= 0f ? "+" : "") + Metres(ramp.Rise), ramp.SlopeDegrees.ToString("0.#", CultureInfo.InvariantCulture));
        if (!ramp.IsValid)
        {
            text += "\n<color=#ff8060>" + Localization.instance.Localize("$betterhoe_ramp_too_short") + "</color>";
        }
        else if (RampAtLimit(ramp))
        {
            text += "\n<color=#ff8060>" + Localization.instance.Localize("$betterhoe_readout_limit") + "</color>";
        }

        Readout.Show(text);
    }

    /// <summary>
    /// "Start height 31.2 m", with "(locked)" when the height lock sets it.
    /// </summary>
    private static string PointHeightText(string token, float height)
    {
        string text = Localization.instance.Localize(token, Metres(height));
        return _lockedHeight.HasValue ? text + " " + Localization.instance.Localize("$betterhoe_readout_locked") : text;
    }

    private static RampShape _rampLimitKey;
    private static bool _rampLimit;
    private static int _rampLimitFrame = -100;

    private static bool RampAtLimit(RampShape ramp)
    {
        if (ramp.Equals(_rampLimitKey) && Time.frameCount - _rampLimitFrame < LimitRefreshFrames)
        {
            return _rampLimit;
        }

        _rampLimitKey = ramp;
        _rampLimitFrame = Time.frameCount;
        _rampLimit = RampExceedsLimit(ramp);
        return _rampLimit;
    }

    private static bool RampExceedsLimit(RampShape ramp)
    {
        ramp.Vertices(RampVertices);
        foreach ((int x, int z, float height, float weight) in RampVertices)
        {
            if (TerrainHeights.TryGet(x, z, out float current, out float natural)
                && Mathf.Abs(Mathf.Lerp(current, height, weight) - natural) > TerrainRpc.MaxLevelDelta + 0.01f)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// First click: remember the start (free). Second click: build the ramp.
    /// </summary>
    private static bool TryPlaceRamp(Player player, Piece piece, out bool placed)
    {
        placed = false;
        Vector3 point = RampPoint();
        if (!_rampStart.HasValue)
        {
            if (!TerrainHeights.TryGet((int)point.x, (int)point.z, out _, out _))
            {
                player.Message(MessageHud.MessageType.Center, "$msg_invalidplacement");
                return true;
            }

            _rampStart = point;
            player.Message(MessageHud.MessageType.TopLeft, "$betterhoe_ramp_started");
            return true;
        }

        RampShape ramp = CurrentRamp();
        if (!ramp.IsValid)
        {
            player.Message(MessageHud.MessageType.Center, "$betterhoe_ramp_too_short");
            return true;
        }

        ramp.Vertices(RampVertices);
        List<(int x, int z)> points = [];
        foreach ((int x, int z, float _, float _) in RampVertices)
        {
            points.Add((x, z));
        }

        if (!CheckAccess(player, points))
        {
            return true;
        }

        TerrainEdits edits = new();
        foreach ((int x, int z, float height, float weight) in RampVertices)
        {
            edits.SetHeight(x, z, height, weight);
        }

        if (Paints(HoeTool.Ramp))
        {
            edits.Paint(ramp.Corners(0f), HoeTool.Ramp.PaintColor);
        }
        List<TerrainSnapshot> before = [];
        if (!edits.Send(ramp.Center, ramp.Radius, before))
        {
            player.Message(MessageHud.MessageType.Center, "$msg_invalidplacement");
            return true;
        }

        UndoHistory.Record(HoeTool.Ramp.NameToken, ramp.Center, ramp.Radius, points, before);

        PlayEffects(player, piece, ramp.Center);
        _rampStart = null;
        placed = true;
        return true;
    }

    private static void Hide()
    {
        Overlay.Hide();
        Readout.Hide();
    }

    private static bool InputBlocked()
    {
        return Menu.IsVisible()
            || InventoryGui.IsVisible()
            || Hud.IsPieceSelectionVisible()
            || (Chat.instance != null && Chat.instance.HasFocus())
            || Console.IsVisible()
            || TextInput.IsVisible()
            || (Minimap.instance != null && Minimap.instance.m_mode == Minimap.MapMode.Large);
    }

    private static void HandleInput(Player player, HoeTool tool)
    {
        float scroll = Input.mouseScrollDelta.y;
        if (scroll != 0f)
        {
            int direction = scroll > 0f ? 1 : -1;
            if (Keys.Ctrl && Keys.Alt)
            {
                if (EdgeBlend.Applies(tool) || tool.Shape == ShapeMode.Ramp)
                {
                    StepBlend(direction);
                }
            }
            else if (Keys.Shift && Keys.Alt)
            {
                if (tool.Shape == ShapeMode.Smooth)
                {
                    int index = Mathf.Clamp(Array.IndexOf(Noises, _noise.Value) + direction, 0, Noises.Length - 1);
                    _noise.Value = Noises[index];
                }
            }
            else if (Keys.Ctrl)
            {
                _width.Value = Mathf.Clamp(Width + direction, 1, MaxSize);
            }
            else if (Keys.Shift)
            {
                _length.Value = Mathf.Clamp(Length + direction, 1, MaxSize);
            }
            else if (Keys.Alt && tool.Shape is ShapeMode.Raise or ShapeMode.Lower)
            {
                int index = Mathf.Clamp(Array.IndexOf(Steps, _step.Value) + direction, 0, Steps.Length - 1);
                _step.Value = Steps[index];
            }
            else if (Keys.Alt && tool.Shape == ShapeMode.Ramp)
            {
                StepBlend(direction);
            }
            else if (Keys.Alt && tool.Shape == ShapeMode.Smooth)
            {
                int index = Mathf.Clamp(Array.IndexOf(SmoothRadii, _smoothRadius.Value) + direction, 0, SmoothRadii.Length - 1);
                _smoothRadius.Value = SmoothRadii[index];
            }
        }

        // Right-click drops a ramp's start (the build menu stays shut, see Player_UpdateBuildGuiInput_Patch).
        if (_rampStart.HasValue && Input.GetMouseButtonDown(1) && !Keys.AnyModifier)
        {
            _rampStart = null;
            BlocksMenu = true;
            player.Message(MessageHud.MessageType.TopLeft, "$betterhoe_ramp_cancelled");
        }

        if (KeepPaintKey.IsDown() && tool.CanKeepPaint)
        {
            _keepPaint.Value = !_keepPaint.Value;
            player.Message(MessageHud.MessageType.TopLeft, _keepPaint.Value ? "$betterhoe_keep_paint_on" : "$betterhoe_keep_paint_off");
        }

        // Shift+middle-click locks the aimed height rounded to the grid; a plain one locks it exactly, or unlocks it.
        if ((tool.Shape is ShapeMode.Flatten or ShapeMode.Ramp) && Input.GetMouseButtonDown(2) && !Keys.Alt && !Keys.Ctrl && HasAim)
        {
            if (Keys.Shift)
            {
                _lockedHeight = SnapHeight(_aimPoint.y);
                player.Message(MessageHud.MessageType.TopLeft,
                    Localization.instance.Localize("$betterhoe_height_locked", Metres(_lockedHeight.Value)));
            }
            else if (_lockedHeight.HasValue)
            {
                _lockedHeight = null;
                player.Message(MessageHud.MessageType.TopLeft, "$betterhoe_height_unlocked");
            }
            else
            {
                _lockedHeight = _aimPoint.y;
                player.Message(MessageHud.MessageType.TopLeft,
                    Localization.instance.Localize("$betterhoe_height_locked", Metres(_aimPoint.y)));
            }
        }
    }

    /// <summary>
    /// The area around the aim point: width runs west to east (world x) and length south to north (world z),
    /// whichever way the camera faces.
    /// </summary>
    private static Area CurrentArea()
    {
        if (!ChunkBrush)
        {
            return Area.Around(_aimPoint, Width, Length);
        }

        Vector3 forward = GameCamera.instance != null ? GameCamera.instance.transform.forward : Vector3.forward;
        Area part = ChunkParts.Around(_aimPoint, _brush.Value, forward);

        // Used straight away, a chunk part is held to the marked ground's size limit instead of Width x Length's.
        return MarkedRegion.IsEmpty && MarkedRegion.AllowedPart(part, MaxRegionSize) is Area allowed ? allowed : part;
    }

    /// <summary>
    /// With Shift held, aimed at a wall (a built piece's side, or ground steep enough to be one): a grid on it, its lines every grid step up the wall, and for Level ground
    /// the height a click would level to across it, so where the ground will meet the wall shows against the grid.
    /// </summary>
    private static void ShowWallGrid(HoeTool tool)
    {
        // Only while Shift (grid heights) is held, so the grid isn't in the way otherwise.
        if (!Keys.Shift || Mathf.Abs(_aimNormal.y) > 0.5f)
        {
            Overlay.HideWall();
            return;
        }

        float? level = tool.Shape == ShapeMode.Flatten ? ToolValue(tool) : null;
        Overlay.ShowWall(_aimPoint, _aimNormal, GridStep, level);
    }

    /// <summary>The build grid's snap distance: BetterHammer's, or 0.5 m without it.</summary>
    private static float GridStep => HammerBridge.GridSnapDistance() ?? 0.5f;

    /// <summary>
    /// For Shift+Left-Click with Level ground (and Shift+Middle-Click's lock): the height rounded to the build grid's
    /// steps, BetterHammer's snap distance or 0.5 m without it, so floors built on the ground line up with the grid. As
    /// with BetterHammer, Shift snaps to the grid. A plain click levels to the height as it is, so ground under a base
    /// built off the grid can still be levelled to meet it. A locked height is used as it is, Shift or not, so you
    /// can run (Shift) while levelling to it.
    /// </summary>
    private static float SnapHeight(float height)
    {
        float step = GridStep;
        return step > 0f ? Mathf.Round(height / step) * step : height;
    }

    /// <summary>
    /// Flatten: the target height. Raise / lower: the signed step. Smooth: the radius. Painting: unused.
    /// </summary>
    private static float ToolValue(HoeTool tool)
    {
        return tool.Shape switch
        {
            ShapeMode.Smooth => SmoothRadius,
            ShapeMode.Flatten => _lockedHeight ?? (Keys.Shift && !Keys.Alt ? SnapHeight(_aimPoint.y) : _aimPoint.y),
            ShapeMode.Raise => Step,
            ShapeMode.Lower => -Step,
            _ => 0f,
        };
    }

    // ----- Placing -----

    /// <summary>
    /// Called instead of Player.TryPlacePiece. Returns false when the piece isn't an active area tool, so vanilla
    /// places it as usual. Otherwise `placed` says whether the terrain was changed, which makes vanilla charge
    /// the usual costs.
    /// </summary>
    internal static bool TryPlace(Player player, Piece piece, out bool placed)
    {
        placed = false;
        HoeTool tool = ActiveTool(player);
        if (tool == null || SelectedHoePiece(player) != piece)
        {
            return false;
        }

        if (!HasAim)
        {
            player.Message(MessageHud.MessageType.Center, "$msg_invalidplacement");
            return true;
        }

        if (tool == HoeTool.Ramp)
        {
            return TryPlaceRamp(player, piece, out placed);
        }

        if (!MarkedRegion.IsEmpty)
        {
            return TryPlaceRegion(player, piece, tool, out placed);
        }

        Area area = CurrentArea();
        IReadOnlyDictionary<(int x, int z), float> band = AreaBand(tool, area);
        List<(int x, int z)> vertices = [.. AreaVertices(area), .. band.Keys];
        if (!CheckAccess(player, vertices))
        {
            return true;
        }

        float value = ToolValue(tool);
        Smoothing.Invalidate();
        PrepareSmoothing(tool, area);
        TerrainEdits edits = BuildEdits(tool, area, value, band);
        Vector3 center = new(area.CenterX, _aimPoint.y, area.CenterZ);
        float radius = area.Radius + 1f + BandReach(band);
        List<TerrainSnapshot> before = [];
        if (!edits.Send(center, radius, before))
        {
            player.Message(MessageHud.MessageType.Center, "$msg_invalidplacement");
            return true;
        }

        UndoHistory.Record(tool.NameToken, center, radius, vertices, before);
        Smoothing.Invalidate();

        PlayEffects(player, piece, center);
        placed = true;
        return true;
    }

    /// <summary>
    /// Whether this use paints the ground: tools with a paint do, except that the tools that shape it leave the paint
    /// as it is while Keep Ground Paint is on.
    /// </summary>
    private static bool Paints(HoeTool tool)
    {
        return tool.Paint != null && !(tool.CanKeepPaint && KeepPaint);
    }

    /// <summary>Keep Ground Paint, toggled with its key: the shaping tools change the height without painting dirt.</summary>
    internal static bool KeepPaint => _keepPaint.Value;

    private static TerrainEdits BuildEdits(HoeTool tool, Area area, float value, IReadOnlyDictionary<(int x, int z), float> band)
    {
        TerrainEdits edits = new();

        if (tool.Shape != ShapeMode.None)
        {
            for (int x = area.MinX; x <= area.MaxX; x++)
            {
                for (int z = area.MinZ; z <= area.MaxZ; z++)
                {
                    EdgeBlend.AddEdit(edits, tool, x, z, value, 1f);
                }
            }
        }

        foreach (KeyValuePair<(int x, int z), float> vertex in band)
        {
            EdgeBlend.AddEdit(edits, tool, vertex.Key.x, vertex.Key.z, value, vertex.Value);
        }

        if (!Paints(tool))
        {
            return edits;
        }

        edits.Paint(area.MinX, area.MinZ, area.MaxX, area.MaxZ, tool.PaintColor);
        return edits;
    }

    private static List<(int x, int z)> AreaVertices(Area area)
    {
        List<(int x, int z)> points = [];
        for (int x = area.MinX; x <= area.MaxX; x++)
        {
            for (int z = area.MinZ; z <= area.MaxZ; z++)
            {
                points.Add((x, z));
            }
        }

        return points;
    }

    /// <summary>
    /// Vanilla only checks the ghost's position; the area can reach much further, so every vertex is checked
    /// against wards and no-build locations.
    /// </summary>
    private static bool CheckAccess(Player player, List<(int x, int z)> vertices)
    {
        bool onTerrain = false;
        foreach ((int x, int z) in vertices)
        {
            if (!TerrainHeights.TryGet(x, z, out float height, out _))
            {
                continue;
            }

            onTerrain = true;
            Vector3 point = new(x, height, z);
            if (Location.IsInsideNoBuildLocation(point))
            {
                player.Message(MessageHud.MessageType.Center, "$msg_nobuildzone");
                return false;
            }

            if (!PrivateArea.CheckAccess(point, 0f, flash: false))
            {
                _ = PrivateArea.CheckAccess(point, 0f, flash: true);
                player.Message(MessageHud.MessageType.Center, "$msg_privatezone");
                return false;
            }
        }

        if (!onTerrain)
        {
            player.Message(MessageHud.MessageType.Center, "$msg_invalidplacement");
        }

        return onTerrain;
    }

    /// <summary>
    /// What Player.PlacePiece and TerrainOp do for a placed terrain piece, minus the piece itself.
    /// </summary>
    private static void PlayEffects(Player player, Piece piece, Vector3 center)
    {
        player.FaceLookDirection();
        ItemDrop.ItemData item = player.GetRightItem();
        if (item != null)
        {
            player.m_zanim.SetTrigger(item.m_shared.m_attack.m_attackAnimation);
        }

        _ = piece.m_placeEffect.Create(center, Quaternion.identity);
        TerrainOp op = piece.GetComponent<TerrainOp>();
        _ = (op?.m_onPlacedEffect.Create(center, Quaternion.identity));
    }

    // ----- Readout -----

    private static string ReadoutText(HoeTool tool, Area area, float value)
    {
        string text = Localization.instance.Localize("$betterhoe_readout_area",
            Localization.instance.Localize(tool.NameToken), area.SizeX.ToString(CultureInfo.InvariantCulture), area.SizeZ.ToString(CultureInfo.InvariantCulture));
        if (ChunkBrush)
        {
            text += "  " + Localization.instance.Localize("(" + ChunkParts.Token(_brush.Value) + ")");
        }

        text += ToolValueText(tool, value);

        if ((tool.Shape is ShapeMode.Flatten or ShapeMode.Raise or ShapeMode.Lower) && AreaAtLimit(tool, area, value))
        {
            text += "\n<color=#ff8060>" + Localization.instance.Localize("$betterhoe_readout_limit") + "</color>";
        }

        return text;
    }

    /// <summary>
    /// The readout's height or step line and edge blend line, each with its line break, or nothing for tools
    /// without them.
    /// </summary>
    private static string ToolValueText(HoeTool tool, float value)
    {
        string text = tool.Shape switch
        {
            ShapeMode.Flatten => "\n" + Localization.instance.Localize(
                _lockedHeight.HasValue ? "$betterhoe_readout_height_locked" : "$betterhoe_readout_height", Metres(value)),
            ShapeMode.Raise or ShapeMode.Lower => "\n" + Localization.instance.Localize("$betterhoe_readout_step",
                (value >= 0f ? "+" : "") + Metres(value)),
            ShapeMode.Smooth => "\n" + Localization.instance.Localize("$betterhoe_readout_smooth", Metres(value))
                + (Noise > 0f ? "\n" + Localization.instance.Localize("$betterhoe_readout_noise", Metres(Noise)) : ""),
            _ => "",
        };

        return EdgeBlend.Applies(tool) && Blend > 0f
            ? text + "\n" + Localization.instance.Localize("$betterhoe_readout_blend", Metres(Blend))
            : text;
    }

    /// <summary>
    /// True when the edit would push any vertex of the area, or of its blend, past vanilla's 8 m limit, where it stops.
    /// </summary>
    private static bool AreaAtLimit(HoeTool tool, Area area, float value)
    {
        (Area, HoeTool, float, float) key = (area, tool, value, Blend);
        if (key.Equals(_limitKey) && Time.frameCount - _limitFrame < LimitRefreshFrames)
        {
            return _limit;
        }

        _limit = false;
        for (int x = area.MinX; x <= area.MaxX; x++)
        {
            for (int z = area.MinZ; z <= area.MaxZ; z++)
            {
                _limit |= PastLimit(tool, value, x, z, 1f);
            }
        }

        foreach (KeyValuePair<(int x, int z), float> vertex in AreaBand(tool, area))
        {
            _limit |= PastLimit(tool, value, vertex.Key.x, vertex.Key.z, vertex.Value);
        }

        _limitKey = key;
        _limitFrame = Time.frameCount;
        return _limit;
    }

    internal static string Metres(float value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
