using System;
using System.Collections.Generic;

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
/// The key hints while the hoe is out. With the hoe menu closed, the vanilla hint row is hidden and the hints are
/// drawn in two panels instead, built from clones of the vanilla hint parts.
/// </para>
/// <para>
/// The hints follow the modifier keys held, rather than listing every combination. The left panel, at the left
/// edge just below the hotbar, has a row per modifier saying what it's for with the selected tool (Left Alt for
/// marking, Left Ctrl for the width and grid, Left Shift for the length and keeping the paint; while Alt is held,
/// what adding Ctrl or Shift does), plus the clear region and brush keys. The right panel, at the bottom right, has
/// the mouse buttons and scroll wheel, labelled with what they do with the modifiers held now, plus undo and redo.
/// </para>
/// <para>
/// Each hint has a fixed row: one that doesn't apply right now is invisible but keeps its space, so nothing moves
/// when the tool, the grid or the keys held change. With the hoe menu open, the vanilla row (with its menu hints)
/// is shown, relabelled for the hoe. Everything vanilla is put back when the hoe is put away.
/// </para>
/// </summary>
internal static class HoeKeyHints
{
    private const string ContainerName = "BetterHoe_KeyHints";
    private const string ScrollIcon = "@scroll";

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

    private const float LabelFontSize = 16f;
    private const float IconHeight = 32f;
    private const float IconScale = 1.8f;
    private const float RowSpacing = 12f;

    /// <summary>
    /// The gap between hints sharing a row.
    /// </summary>
    private const float InlineSpacing = 28f;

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
        /// Shown in the row of the hint before it, to its left, instead of a row of its own. It takes no space while
        /// hidden, and its label is only as wide as its text, so it only moves the inline hints left of it.
        /// </summary>
        public bool Inline;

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
        new Hint { Side = Side.Left, Keys = ["Left Alt"], Label = AltLabel },
        new Hint { Side = Side.Left, Keys = ["Left Ctrl"], Label = CtrlLabel },
        new Hint { Side = Side.Left, Keys = ["Left Shift"], Label = ShiftLabel },
        new Hint { Side = Side.Left, Keys = [ClearRegionKey], Label = ClearRegionLabel },
        new Hint { Side = Side.Left, Keys = [BrushKey], Label = s => AreaTool.CanMark(s.AreaTool) ? "$betterhoe_hint_brush" : null },
        new Hint { Keys = [UndoKey], Label = _ => UndoHistory.CanUndo ? "$betterhoe_hint_undo" : null },
        new Hint { Keys = [RedoKey], Label = _ => UndoHistory.CanRedo ? "$betterhoe_hint_redo" : null },
        new Hint
        {
            // Vanilla Level ground and Paved road level to the aimed height instead of the player's feet.
            Keys = ["$KEY_AltPlace"],
            Label = s => s.AreaTool == null && s.TerrainTool != null && s.Piece.m_allowAltGroundPlacement ? "$betterhoe_hint_altplace" : null,
        },
        new Hint { Keys = [ScrollIcon], Label = ScrollLabel },
        new Hint { Keys = ["$KEY_Attack"], Label = AttackLabel },
        new Hint { Inline = true, Keys = ["$KEY_BuildMenu"], Label = BuildMenuLabel },
        new Hint { Inline = true, Keys = ["$KEY_Remove"], Label = RemoveLabel },
    ];

    /// <summary>
    /// Every label a hint can show, so the label columns are made wide enough for all of them.
    /// </summary>
    private static readonly string[] AllLabels =
    [
        "$betterhoe_hint_undo", "$betterhoe_hint_redo", "$betterhoe_hint_width", "$betterhoe_hint_length",
        "$betterhoe_hint_step", "$betterhoe_hint_blend", "$betterhoe_hint_grid", "$betterhoe_hint_altplace",
        "$hud_rotate", "$betterhoe_hint_lock", "$betterhoe_hint_unlock", "$betterhoe_hint_ramp_cancel",
        "$betterhoe_hint_menu", "$hud_place", "$betterhoe_hint_ramp_start", "$betterhoe_hint_ramp_end",
        "$betterhoe_hint_flatten", "$betterhoe_hint_raise", "$betterhoe_hint_lower", "$betterhoe_hint_reset_height",
        "$betterhoe_hint_path", "$betterhoe_hint_paved", "$betterhoe_hint_cultivate", "$betterhoe_hint_reset_paint",
        "$betterhoe_hint_mark", "$betterhoe_hint_unmark", "$betterhoe_hint_clear_region", "$betterhoe_hint_restore_region",
        "$betterhoe_hint_smooth", "$betterhoe_hint_smooth_radius", "$betterhoe_hint_keep_paint", "$betterhoe_hint_brush",
        "$betterhoe_hint_noise", "$betterhoe_hint_mode_marking", "$betterhoe_hint_mode_size", "$betterhoe_hint_mode_length",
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

    /// <summary>Shift + place keeps the ground's paint, for the shaping tools (the ramp once it's started).</summary>
    private static bool KeepPaintApplies(State state)
    {
        return state.AreaTool != null && state.AreaTool.KeepsPaintWithShift && (state.AreaTool != HoeTool.Ramp || AreaTool.RampStarted);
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

    /// <summary>Left Shift: the length and keeping the ground's paint; while Alt is held, Smooth's noise.</summary>
    private static string ShiftLabel(State state)
    {
        return (state.Alt, LengthApplies(state), KeepPaintApplies(state)) switch
        {
            (true, _, _) when state.AreaTool == HoeTool.Smooth => "$betterhoe_hint_noise",
            (true, _, _) => null,
            (false, true, true) => "$betterhoe_hint_mode_length",
            (false, true, false) => "$betterhoe_hint_length",
            (false, false, true) => "$betterhoe_hint_keep_paint",
            _ => null,
        };
    }

    /// <summary>The scroll wheel with the modifiers held, in the order the hoe checks them.</summary>
    private static string ScrollLabel(State state)
    {
        return (state.Alt, state.Ctrl, state.Shift) switch
        {
            (true, true, _) when BlendApplies(state) => "$betterhoe_hint_blend",
            (true, false, true) when state.AreaTool == HoeTool.Smooth => "$betterhoe_hint_noise",
            (false, true, _) when WidthApplies(state) => "$betterhoe_hint_width",
            (false, false, true) when LengthApplies(state) => "$betterhoe_hint_length",
            (true, false, false) => AltScrollLabel(state),
            (false, false, false) when state.TerrainTool == null => "$hud_rotate",
            _ => null,
        };
    }

    /// <summary>The place button: the tool's action, or with Shift for the shaping tools, keeping the ground's paint.</summary>
    private static string AttackLabel(State state)
    {
        return state.Shift && !state.Alt && KeepPaintApplies(state) ? "$betterhoe_hint_keep_paint" : PlaceLabel(state);
    }

    /// <summary>Right-click: unmarks ground with Alt, turns the grid on or off with Ctrl, and otherwise opens the menu.</summary>
    private static string BuildMenuLabel(State state)
    {
        return (state.Alt, state.Ctrl) switch
        {
            (true, _) when AreaTool.CanMark(state.AreaTool) && !MarkedRegion.IsEmpty => "$betterhoe_hint_unmark",
            (false, true) when AreaTool.GridToggleApplies(state.Player) => "$betterhoe_hint_grid",
            (false, false) when AreaTool.RampStarted => "$betterhoe_hint_ramp_cancel",
            (false, false) => "$betterhoe_hint_menu",
            _ => null,
        };
    }

    /// <summary>Middle-click: marks ground with Alt, and otherwise locks the height.</summary>
    private static string RemoveLabel(State state)
    {
        return state.Alt switch
        {
            true when AreaTool.CanMark(state.AreaTool) => "$betterhoe_hint_mark",
            true => null,
            false => LockLabel(state),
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

        // With the menu open, vanilla's row carries the menu's own hints, so it stays, relabelled.
        if (Hud.IsPieceSelectionVisible())
        {
            UpdateVanillaForMenu();
            SetContainerActive(false);
            return;
        }

        foreach (string name in VanillaNames)
        {
            SetVanilla(name, false, null);
        }

        foreach (Hint hint in Hints)
        {
            string label = hint.Label(Current);

            // A hidden hint keeps its space, so the others don't move; an inline one, at the row's left end, folds away.
            if (hint.Inline)
            {
                if (hint.Group.gameObject.activeSelf != (label != null))
                {
                    hint.Group.gameObject.SetActive(label != null);
                    _layoutDirty = true;
                }
            }
            else
            {
                hint.Group.alpha = label != null ? 1f : 0f;
            }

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
    /// The right panel's bottom right corner sits where the vanilla row's last hint would end. The left panel is
    /// at a fixed place near the screen's top left corner.
    /// </summary>
    private static void Align()
    {
        Vector3[] corners = new Vector3[4];
        _keyboard.GetWorldCorners(corners); // 0 = bottom left, 1 = top left, 2 = top right, 3 = bottom right
        HorizontalLayoutGroup layout = _keyboard.GetComponent<HorizontalLayoutGroup>();
        float right = layout != null ? layout.padding.right * _keyboard.lossyScale.x : 0f;
        float bottom = layout != null ? layout.padding.bottom * _keyboard.lossyScale.y : 0f;
        _stacks[(int)Side.Right].position = new Vector3(corners[3].x - right, corners[3].y + bottom, corners[3].z);

        _screen.GetWorldCorners(corners);
        Vector3 scale = _screen.lossyScale;
        _stacks[(int)Side.Left].position = new Vector3(corners[1].x + (LeftStackOffset.x * scale.x),
            corners[1].y - (LeftStackOffset.y * scale.y), corners[1].z);
    }

    private static bool Create(KeyHints keyHints)
    {
        Transform keyboard = keyHints.m_buildHints.transform.Find("Keyboard");
        Transform copy = keyboard != null ? keyboard.Find("Copy") : null;
        Transform rotate = keyboard != null ? keyboard.Find("rotate") : null;
        Transform labelTemplate = copy != null ? copy.Find("Text") : null;
        Transform plusTemplate = copy != null ? copy.Find("Text (1)") : null;
        Transform keyTemplate = copy != null ? copy.Find("key_bkg") : null;
        Transform iconTemplate = rotate != null ? rotate.Find("mousew_icon") : null;
        HorizontalLayoutGroup rowLayout = copy != null ? copy.GetComponent<HorizontalLayoutGroup>() : null;

        if (labelTemplate == null || plusTemplate == null || keyTemplate == null || iconTemplate == null || rowLayout == null)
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

        Transform row = null;
        foreach (Hint hint in Hints)
        {
            if (!hint.Inline || row == null)
            {
                row = CreateRow(stacks[(int)hint.Side]);
            }

            // A vanilla multi-key hint (for its row settings), emptied: a label and a group with the keys. On the
            // left the keys come first, against the screen's edge, and the label follows. Inline hints go to the
            // left of the row's own hint, so the right panel's keys stay in one column.
            GameObject item = Object.Instantiate(copy.gameObject, row, false);
            if (hint.Inline)
            {
                item.transform.SetAsFirstSibling();
            }

            item.name = "BetterHoe_Hint";
            item.SetActive(true);
            for (int i = item.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(item.transform.GetChild(i).gameObject);
            }

            // Sized with the longest label first, so the column fits every label.
            hint.LabelText = AddText(labelTemplate, item.transform, hint.Inline ? "" : longestLabel);
            hint.LabelText.alignment = hint.Side == Side.Left ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
            hint.ShownLabel = null;

            Transform keys = CreateKeyGroup(item.transform, rowLayout);
            if (hint.Side == Side.Left)
            {
                keys.SetAsFirstSibling();
            }

            string[] keyNames = ExpandShortcuts(hint.Keys);
            for (int i = 0; i < keyNames.Length; i++)
            {
                if (i > 0)
                {
                    _ = AddText(plusTemplate, keys, "+");
                }

                if (keyNames[i] == ScrollIcon)
                {
                    AddScrollIcon(iconTemplate, keys);
                }
                else
                {
                    GameObject key = Object.Instantiate(keyTemplate.gameObject, keys, false);
                    key.SetActive(true);
                    key.GetComponentInChildren<TextMeshProUGUI>().text = Localization.instance.Localize(keyNames[i]);
                }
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
        foreach (string token in AllLabels)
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
    /// A row of the panel: one hint, and any inline hints to its left.
    /// </summary>
    private static Transform CreateRow(Transform stack)
    {
        GameObject row = new("BetterHoe_HintRow", typeof(RectTransform));
        row.transform.SetParent(stack, false);
        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = InlineSpacing;
        layout.childAlignment = TextAnchor.MiddleRight;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return row.transform;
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
    private static Transform CreateKeyGroup(Transform row, HorizontalLayoutGroup template)
    {
        GameObject group = new("Keys", typeof(RectTransform));
        group.transform.SetParent(row, false);
        HorizontalLayoutGroup layout = group.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = template.spacing;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = template.childControlWidth;
        layout.childControlHeight = template.childControlHeight;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        // As tall as a key box, whether or not the row controls its children's heights.
        ((RectTransform)group.transform).sizeDelta = new Vector2(0f, IconHeight);
        LayoutElement size = group.AddComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = IconHeight;
        return group.transform;
    }

    /// <summary>
    /// The scroll wheel icon, laid out the size of a key box but drawn bigger, as its sprite is padded.
    /// </summary>
    private static void AddScrollIcon(Transform template, Transform parent)
    {
        GameObject icon = Object.Instantiate(template.gameObject, parent, false);
        icon.SetActive(true);
        Image image = icon.GetComponent<Image>();
        image.preserveAspect = true;
        float aspect = image.sprite != null ? image.sprite.rect.width / image.sprite.rect.height : 0.6f;
        LayoutElement layout = icon.GetComponent<LayoutElement>() ?? icon.AddComponent<LayoutElement>();
        layout.minWidth = layout.preferredWidth = IconHeight * aspect * IconScale;
        layout.minHeight = layout.preferredHeight = IconHeight;
        layout.flexibleWidth = layout.flexibleHeight = 0f;
        icon.transform.localScale = new Vector3(IconScale, IconScale, 1f);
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
    /// Each panel's labels get the width of its widest label, and its key groups the width of its widest, so the
    /// labels and keys line up in columns.
    /// </summary>
    private static void EqualiseWidths()
    {
        float[] labelWidths = new float[2];
        float[] keyWidths = new float[2];
        if (Hints.Count > 0)
        {
            // The label with the most letters isn't always the widest, so measure every label. Some labels show on
            // either side (a modifier's row on the left, and what the scroll wheel does with it on the right).
            TextMeshProUGUI measure = Hints[0].LabelText;
            foreach (string token in AllLabels)
            {
                float width = measure.GetPreferredValues(Localization.instance.Localize(token)).x;
                labelWidths[(int)Side.Left] = Mathf.Max(labelWidths[(int)Side.Left], width);
                labelWidths[(int)Side.Right] = Mathf.Max(labelWidths[(int)Side.Right], width);
            }
        }

        // Inline hints keep their own widths.
        foreach (Hint hint in Hints)
        {
            if (!hint.Inline)
            {
                keyWidths[(int)hint.Side] = Mathf.Max(keyWidths[(int)hint.Side], LayoutUtility.GetPreferredWidth(KeyGroup(hint)));
            }
        }

        foreach (Hint hint in Hints)
        {
            if (!hint.Inline)
            {
                SetWidth(hint.LabelText.gameObject, labelWidths[(int)hint.Side]);
                SetWidth(KeyGroup(hint).gameObject, keyWidths[(int)hint.Side]);
            }
        }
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
