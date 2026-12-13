using System;
using System.Collections.Generic;
using System.Linq;

using BetterHoe.Core;
using BetterHoe.History;
using BetterHoe.Terrain;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

using Object = UnityEngine.Object;

namespace BetterHoe.UI;

/// <summary>
/// <para>
/// The key hints while the hoe is out, in three sections laid out the same way as BetterHammer's and PaintBrush's:
/// the modifiers at the left edge just below the hotbar, the mouse buttons along the bottom (the game's own row,
/// relabelled), and every other key at the bottom right, just above the mouse row.
/// </para>
/// <para>
/// The hints follow the modifier keys held, rather than listing every combination. Each modifier has a row saying
/// what it does with the selected tool (Left Alt for marking, Left Ctrl for the width and grid, Left Shift for the
/// length and keeping the paint, or the game's aimed height; while Alt is held, what adding Ctrl or Shift does), and
/// the mouse row says what each button and the scroll wheel do with the modifiers held now. The game's other hints
/// in that row (snapping and copying) are hidden, as they do nothing with the hoe.
/// </para>
/// <para>
/// The panels are built from clones of the vanilla hint parts. Each hint has a fixed row: one that doesn't apply
/// right now is invisible but keeps its space, so nothing moves when the tool, the grid or the keys held change.
/// With the hoe menu open, the mouse row shows the menu's own hints instead. Everything vanilla is put back when
/// the hoe is put away.
/// </para>
/// </summary>
internal static class HoeKeyHints
{
    private const string ContainerName = "BetterHoe_KeyHints";

    /// <summary>
    /// In a hint's keys, the configured undo and redo shortcuts, shown as their keys.
    /// </summary>
    private const string UndoKey = "@undo";
    private const string RedoKey = "@redo";

    /// <summary>
    /// In a hint's keys, the configured key that clears the marked region.
    /// </summary>
    private const string ClearRegionKey = "@clearregion";

    /// <summary>
    /// In a hint's keys, the configured key that changes the brush size.
    /// </summary>
    private const string BrushKey = "@brush";

    /// <summary>In a hint's keys, the configured key that toggles Keep Ground Paint.</summary>
    private const string KeepPaintKey = "@keeppaint";

    private const float LabelFontSize = 16f;
    private const float KeyHeight = 32f;
    private const float RowSpacing = 12f;

    /// <summary>
    /// The left panel's label column is at least this wide, so its keys start in the same place in all three mods.
    /// The layout is shared with BetterHammer and PaintBrush (row spacing and height, the left panel's place and label
    /// width, the right panel's place), so the panels stay put when switching tools.
    /// </summary>
    private const float LeftLabelMinWidth = 230f;

    /// <summary>
    /// How far the right panel sits above the mouse row.
    /// </summary>
    private const float RightPanelLift = 12f;

    /// <summary>
    /// The left panel's top left corner, in HUD units from the screen's top left corner: lined up with the hotbar's
    /// left edge, with room for the top-left messages under it, as BetterHammer's left panel.
    /// </summary>
    private static readonly Vector2 LeftStackOffset = new(16f, 190f);

    /// <summary>
    /// What a hint's label depends on, worked out once a frame.
    /// </summary>
    private sealed class State
    {
        public Player Player;
        public Piece Piece;

        /// <summary>
        /// The selected piece's terrain tool, whether or not the grid is on; null for the stones.
        /// </summary>
        public HoeTool TerrainTool;

        /// <summary>
        /// The terrain tool when it uses the grid; null with vanilla's brush.
        /// </summary>
        public HoeTool AreaTool;

        /// <summary>Aiming at a piece selected with BetterHammer, whose ground Alt+clicks mark or unmark.</summary>
        public bool AimsSelection;

        /// <summary>The modifier keys held.</summary>
        public bool Alt;
        public bool Ctrl;
        public bool Shift;
    }

    /// <summary>
    /// Which panel a hint is in.
    /// </summary>
    private enum Side { Left = 0, Right = 1 }

    private sealed class Hint
    {
        public Side Side = Side.Right;
        public string[] Keys;

        /// <summary>
        /// The hint's label token, or null to hide it.
        /// </summary>
        public Func<State, string> Label;
        public CanvasGroup Group;
        public TextMeshProUGUI LabelText;
        public string ShownLabel;
    }

    /// <summary>
    /// Top to bottom on each side. The left panel holds the area and marking hints, which apply to every tool;
    /// the right one the selected tool's own hints, with the ones that show most often at the bottom.
    /// </summary>
    private static readonly List<Hint> Hints =
    [
        // The modifiers, at the left edge.
        new Hint { Side = Side.Left, Keys = ["Left Alt"], Label = AltLabel },
        new Hint { Side = Side.Left, Keys = ["Left Ctrl"], Label = CtrlLabel },
        new Hint { Side = Side.Left, Keys = ["Left Shift"], Label = ShiftLabel },

        // Every other key, above the mouse row's right end; the ones used most at the bottom.
        new Hint { Keys = [UndoKey], Label = _ => UndoHistory.CanUndo ? "$betterhoe_hint_undo" : null },
        new Hint { Keys = [RedoKey], Label = _ => UndoHistory.CanRedo ? "$betterhoe_hint_redo" : null },
        new Hint { Keys = [ClearRegionKey], Label = ClearRegionLabel },
        new Hint
        {
            Keys = [KeepPaintKey],
            Label = s => (KeepPaintApplies(s), AreaTool.KeepPaint) switch
            {
                (true, true) => "$betterhoe_hint_keep_paint_on",
                (true, false) => "$betterhoe_hint_keep_paint_off",
                _ => null,
            },
        },
        new Hint { Keys = [BrushKey], Label = s => AreaTool.CanMark(s.AreaTool) ? "$betterhoe_hint_brush" : null },
    ];

    /// <summary>
    /// Every label each panel's hints can show, so its label column is made wide enough for all of them.
    /// </summary>
    private static readonly string[][] PanelLabels =
    [
        [
            "$betterhoe_hint_mode_marking", "$betterhoe_hint_step", "$betterhoe_hint_blend", "$betterhoe_hint_smooth_radius",
            "$betterhoe_hint_mode_size", "$betterhoe_hint_width", "$betterhoe_hint_grid", "$betterhoe_hint_noise",
            "$betterhoe_hint_mode_length_grid", "$betterhoe_hint_length", "$betterhoe_hint_grid_height", "$betterhoe_hint_altplace",
        ],
        [
            "$betterhoe_hint_undo", "$betterhoe_hint_redo", "$betterhoe_hint_clear_region", "$betterhoe_hint_restore_region",
            "$betterhoe_hint_brush", "$betterhoe_hint_keep_paint_on", "$betterhoe_hint_keep_paint_off",
        ],
    ];

    /// <summary>Ctrl + scroll sets the width; a chunk brush has a fixed size, but the ramp's width still applies.</summary>
    private static bool WidthApplies(State state)
    {
        return state.AreaTool != null && (state.AreaTool.Shape == ShapeMode.Ramp || !AreaTool.ChunkBrush);
    }

    /// <summary>Shift + scroll sets the length, except for the ramp (which runs between its two ends) and a chunk brush.</summary>
    private static bool LengthApplies(State state)
    {
        return state.AreaTool != null && state.AreaTool.Shape != ShapeMode.Ramp && !AreaTool.ChunkBrush;
    }

    /// <summary>The shaping tools, which Keep Ground Paint applies to.</summary>
    private static bool KeepPaintApplies(State state)
    {
        return state.AreaTool != null && state.AreaTool.CanKeepPaint;
    }

    /// <summary>
    /// The game's own Level ground and Paved road (with the grid off) level to the aimed height instead of the
    /// player's feet with the game's alternative placement key, Left Shift.
    /// </summary>
    private static bool AltPlaceApplies(State state)
    {
        return state.AreaTool == null && state.TerrainTool != null && state.Piece.m_allowAltGroundPlacement;
    }

    /// <summary>What Alt + scroll changes for the tool.</summary>
    private static string AltScrollLabel(State state)
    {
        return state.AreaTool?.Shape switch
        {
            ShapeMode.Raise or ShapeMode.Lower => "$betterhoe_hint_step",
            ShapeMode.Ramp => "$betterhoe_hint_blend",
            ShapeMode.Smooth => "$betterhoe_hint_smooth_radius",
            _ => null,
        };
    }

    /// <summary>Left Alt: marking ground, or with a tool that can't mark, what it does to the scroll wheel.</summary>
    private static string AltLabel(State state)
    {
        return AreaTool.CanMark(state.AreaTool) ? "$betterhoe_hint_mode_marking" : AltScrollLabel(state);
    }

    /// <summary>Ctrl + Alt + scroll sets the edge blend, as Alt + scroll does for the ramp.</summary>
    private static bool BlendApplies(State state)
    {
        return EdgeBlend.Applies(state.AreaTool) || state.AreaTool?.Shape == ShapeMode.Ramp;
    }

    /// <summary>Left Ctrl: the width and the grid; while Alt is held, the edge blend.</summary>
    private static string CtrlLabel(State state)
    {
        return (state.Alt, WidthApplies(state), AreaTool.GridToggleApplies(state.Player)) switch
        {
            (true, _, _) when BlendApplies(state) => "$betterhoe_hint_blend",
            (true, _, _) => null,
            (false, true, true) => "$betterhoe_hint_mode_size",
            (false, true, false) => "$betterhoe_hint_width",
            (false, false, true) => "$betterhoe_hint_grid",
            _ => null,
        };
    }

    /// <summary>
    /// Left Shift: the length, and for Level ground and the ramp snapping the height to the grid, as Shift snaps to the
    /// grid in BetterHammer; while Alt is held, Smooth's noise.
    /// </summary>
    private static string ShiftLabel(State state)
    {
        bool grid = AreaTool.LocksHeight(state.Player);
        return (state.Alt, LengthApplies(state), grid) switch
        {
            (true, _, _) when state.AreaTool == HoeTool.Smooth => "$betterhoe_hint_noise",
            (true, _, _) => null,
            (false, false, false) when AltPlaceApplies(state) => "$betterhoe_hint_altplace",
            (false, true, true) => "$betterhoe_hint_mode_length_grid",
            (false, true, false) => "$betterhoe_hint_length",
            (false, false, true) => "$betterhoe_hint_grid_height",
            _ => null,
        };
    }

    /// <summary>
    /// The scroll wheel. With the grid's area and a modifier held, it changes the area, in the order the hoe checks
    /// them. Otherwise it does what the game does: rotates the piece, or zooms the camera when there's nothing to
    /// rotate; rotating the grid's area changes nothing, so that isn't shown.
    /// </summary>
    private static string ScrollLabel(State state)
    {
        bool area = state.AreaTool != null;
        bool modifier = state.Alt || state.Ctrl || state.Shift;
        return (state.Alt, state.Ctrl, state.Shift) switch
        {
            _ when (!area || !modifier) && CameraZooms(state.Player) => "$betterhoe_hint_zoom",
            _ when !area => "$hud_rotate",
            _ when !modifier => null,
            (true, true, _) when BlendApplies(state) => "$betterhoe_hint_blend",
            (true, false, true) when state.AreaTool == HoeTool.Smooth => "$betterhoe_hint_noise",
            (false, true, _) when WidthApplies(state) => "$betterhoe_hint_width",
            (false, false, true) when LengthApplies(state) => "$betterhoe_hint_length",
            (true, false, false) => AltScrollLabel(state),
            _ => null,
        };
    }

    /// <summary>
    /// Whether the scroll wheel moves the camera rather than rotating the piece: with a piece that can't rotate, or
    /// aiming at nothing (the game's own test, in GameCamera.UpdateCamera).
    /// </summary>
    private static bool CameraZooms(Player player)
    {
        return player.InRepairMode() || !player.CanRotatePiece() || player.GetPlacementStatus() == Player.PlacementStatus.NoRayHits;
    }

    /// <summary>
    /// The place button: the tool's action, or with Shift for Level ground, levelling to the grid height, unless the
    /// height is locked (a locked height is used as it is, so you can run while levelling).
    /// </summary>
    private static string AttackLabel(State state)
    {
        return (state.Alt, state.Shift) switch
        {
            (false, true) when state.AreaTool?.Shape == ShapeMode.Flatten && !AreaTool.HeightLocked => "$betterhoe_hint_level_grid",
            _ => PlaceLabel(state),
        };
    }

    /// <summary>Right-click: unmarks ground with Alt, turns the grid on or off with Ctrl, and otherwise opens the menu.</summary>
    private static string BuildMenuLabel(State state)
    {
        return (state.Alt, state.Ctrl) switch
        {
            (true, _) when state.AimsSelection && !MarkedRegion.IsEmpty => "$betterhoe_hint_unmark_selection",
            (true, _) when AreaTool.CanMark(state.AreaTool) && !MarkedRegion.IsEmpty => "$betterhoe_hint_unmark",
            (false, true) when AreaTool.GridToggleApplies(state.Player) => "$betterhoe_hint_grid",
            (false, false) when AreaTool.RampStarted => "$betterhoe_hint_ramp_cancel",
            (false, false) => "$betterhoe_hint_menu",
            _ => null,
        };
    }

    /// <summary>Middle-click: marks ground with Alt, locks the grid height with Shift, and otherwise locks the height.</summary>
    private static string RemoveLabel(State state)
    {
        return (state.Alt, state.Shift) switch
        {
            (true, _) when state.AimsSelection => "$betterhoe_hint_mark_selection",
            (true, _) when AreaTool.CanMark(state.AreaTool) => "$betterhoe_hint_mark",
            (true, _) => null,
            (false, true) when !state.Ctrl && AreaTool.LocksHeight(state.Player) => "$betterhoe_hint_lock_grid",
            (false, true) => null,
            _ => LockLabel(state),
        };
    }

    /// <summary>
    /// Middle-click locks the height for Level ground and the ramp on the grid; with anything else it does nothing.
    /// </summary>
    private static string LockLabel(State state)
    {
        bool locks = state.AreaTool?.Shape is ShapeMode.Flatten or ShapeMode.Ramp;
        string token = AreaTool.HeightLocked ? "$betterhoe_hint_unlock" : "$betterhoe_hint_lock";
        return locks ? token : null;
    }

    /// <summary>
    /// The clear key clears marked ground, or with nothing marked marks the last cleared ground again.
    /// </summary>
    private static string ClearRegionLabel(State state)
    {
        return AreaTool.CanMark(state.AreaTool) switch
        {
            false => null,
            true when !MarkedRegion.IsEmpty => "$betterhoe_hint_clear_region",
            true when MarkedRegion.CanRestore => "$betterhoe_hint_restore_region",
            true => null,
        };
    }

    /// <summary>
    /// What the place key does. The same with the grid on or off, as it does the same thing either way.
    /// </summary>
    private static string PlaceLabel(State state)
    {
        string ramp = AreaTool.RampStarted ? "$betterhoe_hint_ramp_end" : "$betterhoe_hint_ramp_start";
        return state.TerrainTool?.Shape switch
        {
            null => "$hud_place",
            ShapeMode.Ramp => ramp,
            _ => state.TerrainTool.ActionToken,
        };
    }

    /// <summary>
    /// A vanilla hint this class changes: its object, its label and the label's vanilla text.
    /// </summary>
    private sealed class VanillaHint
    {
        public GameObject Item;
        public TextMeshProUGUI Label;
        public string OriginalText;
        public bool Changed;
    }

    private static readonly Dictionary<string, VanillaHint> Vanilla = [];
    private static readonly string[] VanillaNames = ["Place", "Remove", "BuildMenu", "AltPlace", "Snap", "Copy", "rotate"];

    private static readonly State Current = new();

    private static GameObject _container;
    private static RectTransform[] _stacks;
    private static RectTransform _screen;
    private static RectTransform _keyboard;
    private static bool _createFailed;
    private static bool _layoutDirty;

    private static void Update(KeyHints keyHints, Player player)
    {
        Piece piece = AreaTool.SelectedPiece(player);
        bool hoe = piece != null
            && keyHints.m_buildHints != null
            && keyHints.m_buildHints.activeInHierarchy
            && !ZInput.IsGamepadActive();

        if (!hoe)
        {
            RestoreVanilla();
            SetContainerActive(false);
            return;
        }

        if (_container == null && (_createFailed || !Create(keyHints)))
        {
            return;
        }

        Current.Player = player;
        Current.Piece = piece;
        Current.TerrainTool = AreaTool.SelectedTerrainTool(player);
        Current.AreaTool = AreaTool.ActiveTool(player);
        Current.Alt = Keys.Alt;
        Current.Ctrl = Keys.Ctrl;
        Current.Shift = Keys.Shift;
        Current.AimsSelection = Current.Alt && AreaTool.CanMark(Current.AreaTool) && AreaTool.AimedSelection() != null;

        // With the menu open, vanilla's row carries the menu's own hints, so it stays, relabelled.
        if (Hud.IsPieceSelectionVisible())
        {
            UpdateVanillaForMenu();
            SetContainerActive(false);
            return;
        }

        UpdateMouseRow();
        foreach (Hint hint in Hints)
        {
            // A hidden hint keeps its space, so the others don't move.
            string label = hint.Label(Current);
            hint.Group.alpha = label != null ? 1f : 0f;

            if (label != null && label != hint.ShownLabel)
            {
                hint.ShownLabel = label;
                hint.LabelText.text = Localization.instance.Localize(label);
            }
        }

        SetContainerActive(true);
        if (_layoutDirty)
        {
            foreach (RectTransform stack in _stacks)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(stack);
            }

            _layoutDirty = false;
        }

        Align();
    }

    /// <summary>
    /// The game's row as the mouse row: each button and the scroll wheel with what it does with the modifiers held,
    /// hidden when it does nothing, and the game's other hints hidden.
    /// </summary>
    private static void UpdateMouseRow()
    {
        string remove = RemoveLabel(Current);
        string buildMenu = BuildMenuLabel(Current);
        string scroll = ScrollLabel(Current);
        SetVanilla("Place", true, AttackLabel(Current));
        SetVanilla("Remove", remove != null, remove);
        SetVanilla("BuildMenu", buildMenu != null, buildMenu);
        SetVanilla("rotate", scroll != null, scroll);
        SetVanilla("AltPlace", false, null);
        SetVanilla("Snap", false, null);
        SetVanilla("Copy", false, null);
    }

    /// <summary>
    /// With the hoe menu open: the vanilla hints the hoe uses, relabelled, and the rest hidden.
    /// </summary>
    private static void UpdateVanillaForMenu()
    {
        SetVanilla("Place", true, PlaceLabel(Current));
        SetVanilla("Remove", false, null);
        SetVanilla("BuildMenu", true, "$betterhoe_hint_menu");
        SetVanilla("AltPlace", false, null);
        SetVanilla("Snap", false, null);
        SetVanilla("Copy", false, null);
        SetVanilla("rotate", false, null);
    }

    /// <summary>
    /// Sets a vanilla hint's visibility and, if `label` is given, its text. Remembers the vanilla text first.
    /// </summary>
    private static void SetVanilla(string name, bool active, string label)
    {
        if (!Vanilla.TryGetValue(name, out VanillaHint hint) || hint.Item == null)
        {
            return;
        }

        if (hint.Item.activeSelf != active)
        {
            hint.Item.SetActive(active);
            hint.Changed = true;
        }

        if (hint.Label == null || !active)
        {
            return;
        }

        string text = label != null ? Localization.instance.Localize(label) : hint.OriginalText;
        if (hint.Label.text != text)
        {
            hint.Label.text = text;
            hint.Changed = true;
        }
    }

    private static void RestoreVanilla()
    {
        foreach (VanillaHint hint in Vanilla.Values)
        {
            if (!hint.Changed || hint.Item == null)
            {
                continue;
            }

            hint.Item.SetActive(true);
            if (hint.Label != null)
            {
                hint.Label.text = hint.OriginalText;
            }

            hint.Changed = false;
        }
    }

    private static void SetContainerActive(bool active)
    {
        if (_container != null && _container.activeSelf != active)
        {
            _container.SetActive(active);
            _layoutDirty |= active;
        }
    }

    /// <summary>
    /// The right panel sits just above the mouse row, its right edge where the row's last hint ends (the row is
    /// right-aligned). The left panel is at a fixed place near the screen's top left corner.
    /// </summary>
    private static void Align()
    {
        Vector3[] corners = new Vector3[4];
        _keyboard.GetWorldCorners(corners); // 0 = bottom left, 1 = top left, 2 = top right, 3 = bottom right
        HorizontalLayoutGroup layout = _keyboard.GetComponent<HorizontalLayoutGroup>();
        float right = layout != null ? layout.padding.right * _keyboard.lossyScale.x : 0f;
        RectTransform panel = _stacks[(int)Side.Right];
        panel.position = new Vector3(corners[2].x - right, corners[2].y + (RightPanelLift * _keyboard.lossyScale.y), corners[2].z);

        _screen.GetWorldCorners(corners);
        Vector3 scale = _screen.lossyScale;
        _stacks[(int)Side.Left].position = new Vector3(corners[1].x + (LeftStackOffset.x * scale.x),
            corners[1].y - (LeftStackOffset.y * scale.y), corners[1].z);
    }

    private static bool Create(KeyHints keyHints)
    {
        Transform keyboard = keyHints.m_buildHints.transform.Find("Keyboard");
        Transform copy = keyboard != null ? keyboard.Find("Copy") : null;
        Transform labelTemplate = copy != null ? copy.Find("Text") : null;
        Transform plusTemplate = copy != null ? copy.Find("Text (1)") : null;
        Transform keyTemplate = copy != null ? copy.Find("key_bkg") : null;
        HorizontalLayoutGroup rowLayout = copy != null ? copy.GetComponent<HorizontalLayoutGroup>() : null;

        if (labelTemplate == null || plusTemplate == null || keyTemplate == null || rowLayout == null)
        {
            _createFailed = true;
            Jotunn.Logger.LogWarning("Vanilla build key hints layout not as expected, not changing the hoe's key hints.");
            return false;
        }

        Vanilla.Clear();
        foreach (string name in VanillaNames)
        {
            Transform item = keyboard.Find(name);
            if (item == null)
            {
                continue;
            }

            TextMeshProUGUI label = item.Find("Text")?.GetComponent<TextMeshProUGUI>();
            Vanilla[name] = new VanillaHint { Item = item.gameObject, Label = label, OriginalText = label != null ? label.text : null };
        }

        RectTransform container = new GameObject(ContainerName, typeof(RectTransform)).GetComponent<RectTransform>();
        container.SetParent(keyHints.m_buildHints.transform, false);
        RectTransform[] stacks = [CreateStack(container, Side.Left), CreateStack(container, Side.Right)];
        string longestLabel = LongestLabel();

        foreach (Hint hint in Hints)
        {
            // A vanilla multi-key hint (for its row settings), emptied: a label, then a group with the keys, as the
            // game's own hints are.
            GameObject item = Object.Instantiate(copy.gameObject, stacks[(int)hint.Side], false);

            item.name = "BetterHoe_Hint";
            item.SetActive(true);
            for (int i = item.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(item.transform.GetChild(i).gameObject);
            }

            // Sized with the longest label first, so the column fits every label.
            hint.LabelText = AddText(labelTemplate, item.transform, longestLabel);
            hint.LabelText.alignment = TextAlignmentOptions.Right;
            hint.ShownLabel = null;

            Transform keys = CreateKeyGroup(item.transform, rowLayout, hint.Side);

            string[] keyNames = ExpandShortcuts(hint.Keys);
            for (int i = 0; i < keyNames.Length; i++)
            {
                if (i > 0)
                {
                    _ = AddText(plusTemplate, keys, "+");
                }

                GameObject key = Object.Instantiate(keyTemplate.gameObject, keys, false);
                key.SetActive(true);
                key.GetComponentInChildren<TextMeshProUGUI>().text = Localization.instance.Localize(keyNames[i]);
            }

            hint.Group = item.GetComponent<CanvasGroup>() ?? item.AddComponent<CanvasGroup>();
        }

        foreach (RectTransform stack in stacks)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(stack);
        }

        EqualiseWidths();
        foreach (Hint hint in Hints)
        {
            hint.LabelText.text = "";
        }

        _container = container.gameObject;
        _stacks = stacks;
        _screen = (RectTransform)keyHints.GetComponentInParent<Canvas>().rootCanvas.transform;
        _keyboard = (RectTransform)keyboard;
        _layoutDirty = true;
        return true;
    }

    private static string LongestLabel()
    {
        string longest = "";
        foreach (string token in PanelLabels[0].Concat(PanelLabels[1]))
        {
            string text = Localization.instance.Localize(token);
            if (text.Length > longest.Length)
            {
                longest = text;
            }
        }

        return longest;
    }

    /// <summary>
    /// One panel: the left one hangs down from its top left corner, the right one grows up from its bottom right.
    /// </summary>
    private static RectTransform CreateStack(RectTransform parent, Side side)
    {
        RectTransform stack = new GameObject(ContainerName + "_" + side, typeof(RectTransform)).GetComponent<RectTransform>();
        stack.SetParent(parent, false);
        stack.pivot = side == Side.Left ? new Vector2(0f, 1f) : new Vector2(1f, 0f);

        VerticalLayoutGroup layout = stack.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = RowSpacing;
        layout.childAlignment = side == Side.Left ? TextAnchor.UpperLeft : TextAnchor.LowerRight;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = stack.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return stack;
    }

    /// <summary>
    /// The keys of a row in their own group, laid out like a vanilla hint, starting from the left.
    /// </summary>
    private static Transform CreateKeyGroup(Transform row, HorizontalLayoutGroup template, Side side)
    {
        GameObject group = new("Keys", typeof(RectTransform));
        group.transform.SetParent(row, false);
        HorizontalLayoutGroup layout = group.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = template.spacing;
        layout.childAlignment = side == Side.Left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        layout.childControlWidth = template.childControlWidth;
        layout.childControlHeight = template.childControlHeight;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        // As tall as a key box, whether or not the row controls its children's heights.
        ((RectTransform)group.transform).sizeDelta = new Vector2(0f, KeyHeight);
        LayoutElement size = group.AddComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = KeyHeight;
        return group.transform;
    }

    /// <summary>
    /// The undo, redo and clear region keybinds as their modifier and key, named as the vanilla hints name them.
    /// </summary>
    private static string[] ExpandShortcuts(string[] keys)
    {
        List<string> expanded = [];
        foreach (string key in keys)
        {
            KeyBinding binding = key switch
            {
                UndoKey => UndoHistory.UndoKey,
                RedoKey => UndoHistory.RedoKey,
                ClearRegionKey => AreaTool.ClearRegionKey,
                BrushKey => AreaTool.BrushKey,
                KeepPaintKey => AreaTool.KeepPaintKey,
                _ => null,
            };
            if (binding == null)
            {
                expanded.Add(key);
            }
            else
            {
                expanded.AddRange(binding.HintKeys());
            }
        }

        return [.. expanded];
    }

    /// <summary>
    /// The left panel's labels get the width of its widest label (at least <see cref="LeftLabelMinWidth"/>) and its key
    /// boxes the width of its widest, so its keys line up in a column in the same place as BetterHammer's and
    /// PaintBrush's. The right panel's rows keep their own widths, right-aligned, as theirs do.
    /// </summary>
    private static void EqualiseWidths()
    {
        float labelWidth = LeftLabelMinWidth;
        float boxWidth = 0f;
        TextMeshProUGUI measure = Hints.Count > 0 ? Hints[0].LabelText : null;
        if (measure != null)
        {
            // The label with the most letters isn't always the widest, so measure every label.
            foreach (string token in PanelLabels[(int)Side.Left])
            {
                labelWidth = Mathf.Max(labelWidth, measure.GetPreferredValues(Localization.instance.Localize(token)).x);
            }
        }

        foreach (Hint hint in Hints)
        {
            if (hint.Side == Side.Left)
            {
                foreach (Transform box in KeyBoxes(hint))
                {
                    boxWidth = Mathf.Max(boxWidth, LayoutUtility.GetPreferredWidth((RectTransform)box));
                }
            }
        }

        foreach (Hint hint in Hints)
        {
            if (hint.Side != Side.Left)
            {
                continue;
            }

            SetWidth(hint.LabelText.gameObject, labelWidth);
            foreach (Transform box in KeyBoxes(hint))
            {
                LayoutElement layout = box.GetComponent<LayoutElement>() ?? box.gameObject.AddComponent<LayoutElement>();
                layout.minWidth = boxWidth;
            }
        }
    }

    /// <summary>The boxed keys of a row (not the "+" between them).</summary>
    private static List<Transform> KeyBoxes(Hint hint)
    {
        List<Transform> boxes = [];
        foreach (Transform child in KeyGroup(hint))
        {
            if (child.GetComponent<Image>() != null)
            {
                boxes.Add(child);
            }
        }

        return boxes;
    }

    /// <summary>
    /// The row's group of keys: its child that isn't the label.
    /// </summary>
    private static RectTransform KeyGroup(Hint hint)
    {
        Transform row = hint.Group.transform;
        return (RectTransform)(row.GetChild(0) == hint.LabelText.transform ? row.GetChild(1) : row.GetChild(0));
    }

    private static void SetWidth(GameObject part, float width)
    {
        LayoutElement layout = part.GetComponent<LayoutElement>() ?? part.AddComponent<LayoutElement>();
        layout.minWidth = width;
        layout.preferredWidth = width;
    }

    private static TextMeshProUGUI AddText(Transform template, Transform parent, string text)
    {
        GameObject clone = Object.Instantiate(template.gameObject, parent, false);
        clone.SetActive(true);

        // Vanilla labels can have a fixed width sized for their own text.
        LayoutElement fixedSize = clone.GetComponent<LayoutElement>();
        if (fixedSize != null)
        {
            Object.DestroyImmediate(fixedSize);
        }

        TextMeshProUGUI label = clone.GetComponent<TextMeshProUGUI>();
        label.enableAutoSizing = false;
        label.fontSize = LabelFontSize;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = text;
        return label;
    }

    /// <summary>
    /// Called after vanilla's KeyHints.UpdateHints.
    /// </summary>
    internal static void AfterUpdateHints(KeyHints keyHints)
    {
        // The hints live under the HUD, which is rebuilt with each world load.
        if (!ReferenceEquals(_container, null) && _container == null)
        {
            Reset();
        }

        Update(keyHints, Player.m_localPlayer);
    }

    private static void Reset()
    {
        _container = null;
        _stacks = null;
        _screen = null;
        _keyboard = null;
        _createFailed = false;
        Vanilla.Clear();
        foreach (Hint hint in Hints)
        {
            hint.Group = null;
            hint.LabelText = null;
            hint.ShownLabel = null;
        }
    }
}
