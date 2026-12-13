using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using NeoRadar.PluginSdk.Display;
using NeoRadar.PluginSdk.Rendering;

namespace CoFranceLight.TopBar;

/// <summary>A laid-out bar: its shapes in drawing order, the open list's scroll as resolved, and the menus it was built from.</summary>
internal sealed record BarScene(IReadOnlyList<Shape> Shapes, int ListScroll, IReadOnlyList<MenuDefinition> Menus);

/// <summary>
/// Lays out 4-Flight's Global Menu in device-independent pixels: the clock and the text menus from the left; the CWP
/// mode, OEs, coordinations, messages, traffic filters, level filter, Default, See ALL and speed vector from the right.
/// </summary>
internal static class BarLayout
{
    public const float Height = 30f;
    public const float FontSize = 13f;
    public const float ClockFontSize = 20f;
    public const float SmallFontSize = 11f;
    public const float TinyFontSize = 9f;
    public const float MenuRowHeight = 22f;
    public const float SeparatorHeight = 7f;
    public const float ListRowHeight = 18f;
    public const int MostListRows = 20;
    public const float RightMargin = 6f;

    public const float PositionWidth = Icons.PersonSize + 4f + ModeWidth;
    public const float OeWidth = 128f;
    public const float CounterWidth = 40f;
    public const float MessagesWidth = 24f;
    public const float FilterWidth = 64f;
    public const float LevelWidth = 124f;
    public const float DefaultWidth = 56f;
    public const float SeeAllWidth = 66f;
    public const float SpeedVectorWidth = 46f;
    public const float DropWidth = 16f;

    // Every width and gap of the right group, left to right; AddRightGroup walks the same sequence.
    public const float RightGroupWidth =
        PositionWidth + Gap + OeWidth + Gap + CounterWidth + SmallGap + MessagesWidth + Gap + 2f + Gap
        + FilterWidth + FilterGap + FilterWidth + FilterGap + FilterWidth + Gap
        + LevelWidth + SmallGap + DefaultWidth + SmallGap + SeeAllWidth + SmallGap + SpeedVectorWidth + DropWidth;

    private const float ModeWidth = 40f;
    private const float Gap = 8f;
    private const float SmallGap = 5f;
    private const float FilterGap = 2f;
    private const float LevelTop = 2f;
    private const float LevelHeight = 26f;
    private const float BandWidth = 11f;
    private const float BandSlope = 0.62f;
    private const float LevelLineLength = 27f;
    private const int LevelScaleTop = 660;
    private const float ClockLeft = 8f;
    private const float MenuPadding = 12f;
    private const float WidestMenuTitle = 260f;
    private const float NarrowestMenuTitle = 100f;
    private const float TickGutter = 24f;
    private const float ArrowGutter = 22f;
    private const float NarrowestPanel = 170f;
    private const float NarrowestList = 56f;
    private const string Ellipsis = "...";

    /// <summary>The filters in bar order and their labels: NeoRadar's three where 4-Flight has VFR and MIL.</summary>
    public static readonly IReadOnlyList<(TrafficFilter Filter, string Label)> Filters =
    [
        (TrafficFilter.Vfr, "VFR"),
        (TrafficFilter.Ground, "GND"),
        (TrafficFilter.Primary, "PRIM"),
    ];

    /// <param name="measure">The width of a text at a font size; the caller answers an estimate before the client has a font.</param>
    public static BarScene Build(float width, float height, BarState state, OpenPopup? popup, string clock, Func<string, float, float> measure)
    {
        ShapeList s = new();
        IReadOnlyList<MenuDefinition> menus = MenuCatalogue.Build(state);

        if (popup is not null) s.Zone(0f, 0f, width, height, new BarTarget(BarPart.Dismiss), BarColours.None, null);
        s.Zone(0f, 0f, width, Height, new BarTarget(BarPart.Background), BarColours.Bar, null);

        float clockRight = AddClock(s, clock, measure);
        float rightLeft = width - RightMargin - RightGroupWidth;
        Dictionary<PopupKind, Rect> owners = AddRightGroup(s, rightLeft, state, popup);
        List<Rect> titles = AddMenuTitles(s, clockRight + 8f, rightLeft - Gap, menus, popup, measure);

        int scroll = -1;
        if (popup is { Kind: PopupKind.Menu } && popup.Menu >= 0 && popup.Menu < titles.Count)
        {
            AddMenuPanel(s, titles[popup.Menu], menus[popup.Menu], popup, width, height, measure);
        }
        else if (popup is not null && owners.TryGetValue(popup.Kind, out Rect owner))
        {
            scroll = AddList(s, owner, popup, state, width, height);
        }

        return new BarScene(s.Shapes, scroll, menus);
    }

    /// <summary>The rows a value list offers; the speed vector's list also offers its units, above the scrolled rows.</summary>
    public static IReadOnlyList<BarChoice> ChoicesFor(PopupKind kind, BarState state)
    {
        DisplaySettings? settings = state.Settings;
        return kind switch
        {
            PopupKind.LowerLevel when settings is not null => BarValues.LowerChoices(settings.LowerLevel),
            PopupKind.UpperLevel when settings is not null => BarValues.UpperChoices(settings.UpperLevel),
            PopupKind.SpeedVector when settings is not null => BarValues.SpeedVectorChoices(settings.SpeedVectorLength),
            _ => [],
        };
    }

    /// <summary>The value the field shows, which its list marks as current.</summary>
    public static int? CurrentOf(PopupKind kind, BarState state) => kind switch
    {
        PopupKind.LowerLevel => state.Settings?.LowerLevel,
        PopupKind.UpperLevel => state.Settings?.UpperLevel,
        PopupKind.SpeedVector => state.Settings?.SpeedVectorLength,
        _ => null,
    };

    public static string SpeedVectorText(DisplaySettings? settings) =>
        settings is null ? PositionText.NotArmed : $"{BarValues.SpeedVectorText(settings.SpeedVectorLength)} {BarValues.UnitText(settings.SpeedVectorUnit)}";

    // Each character in a cell as wide as a digit, twice 0.6 px apart: a bold monospaced clock in any font.
    private static float AddClock(ShapeList s, string clock, Func<string, float, float> measure)
    {
        float cell = MathF.Ceiling(measure("0", ClockFontSize)) + 1f;
        for (int i = 0; i < 8; i++)
        {
            string glyph = i < clock.Length ? clock[i].ToString() : " ";
            foreach (float shift in (ReadOnlySpan<float>)[0f, 0.6f])
            {
                s.Add(new Shape(ShapeKind.Text, BarColours.Clock)
                {
                    Bounds = new Rect(ClockLeft + i * cell + shift, 0f, cell, Height),
                    Text = glyph,
                    FontSize = ClockFontSize,
                    Align = TextAlign.Center,
                    ClockCell = i,
                });
            }
        }

        float right = ClockLeft + 8f * cell + 8f;
        AddSeparator(s, right, 0f, Height);
        return right + 2f;
    }

    private static List<Rect> AddMenuTitles(
        ShapeList s,
        float left,
        float limit,
        IReadOnlyList<MenuDefinition> menus,
        OpenPopup? popup,
        Func<string, float, float> measure)
    {
        // The surveillance title gives up its profile name before any menu after it is left out.
        float others = 0f;
        for (int i = 1; i < menus.Count; i++)
        {
            others += measure(menus[i].Title, FontSize) + 2f * MenuPadding + 4f;
        }

        float firstWidest = Math.Clamp(limit - left - others, NarrowestMenuTitle, WidestMenuTitle);
        List<Rect> titles = [];
        float x = left;
        for (int i = 0; i < menus.Count; i++)
        {
            string text = Fit(menus[i].Title, (i == 0 ? firstWidest : WidestMenuTitle) - 2f * MenuPadding, FontSize, measure);
            float w = measure(text, FontSize) + 2f * MenuPadding;
            if (x + w > limit) break;

            bool open = popup is { Kind: PopupKind.Menu } && popup.Menu == i;
            Rect box = new(x, 3f, w, Height - 6f);
            s.Zone(box.X, box.Y, box.Width, box.Height, new BarTarget(BarPart.Menu, Menu: i), open ? BarColours.Current : BarColours.None,
                open ? null : BarColours.Hover);
            if (open) s.Stroke(box.X + 0.5f, box.Y + 0.5f, box.Width - 1f, box.Height - 1f, BarColours.FieldFrame);
            s.Text(box.X, 0f, box.Width, Height, text, BarColours.Text, FontSize, TextAlign.Center);
            titles.Add(box);
            x += w + 4f;
        }

        return titles;
    }

    private static Dictionary<PopupKind, Rect> AddRightGroup(ShapeList s, float left, BarState state, OpenPopup? popup)
    {
        Dictionary<PopupKind, Rect> owners = [];
        DisplaySettings? settings = state.Settings;
        float x = left;

        // CWP mode: the controller tile and the mode word.
        bool position = PositionText.IsPosition(state.Connection);
        s.Zone(x, 2f, PositionWidth, Height - 4f, new BarTarget(BarPart.Position), BarColours.None, BarColours.HoverWash);
        Icons.Person(s.At(x, 1f), position);
        s.Text(x + Icons.PersonSize + 4f, 0f, ModeWidth, Height, PositionText.Mode(state.Connection), BarColours.Text, FontSize, TextAlign.Left);
        x += PositionWidth + Gap;

        // OEs: the callsign over the frequency.
        s.Fill(x, 2f, OeWidth, 13f, BarColours.OeTop);
        s.Fill(x, 15f, OeWidth, 13f, BarColours.Field);
        s.Zone(x, 2f, OeWidth, 26f, new BarTarget(BarPart.Position), BarColours.None, BarColours.HoverWash);
        s.Text(x + 6f, 2f, OeWidth - 8f, 13f, PositionText.FirstLine(state.Connection), BarColours.Text, SmallFontSize, TextAlign.Left);
        s.Text(x + 6f, 15f, OeWidth - 8f, 13f, PositionText.SecondLine(state.Connection), BarColours.Text, SmallFontSize, TextAlign.Left);
        x += OeWidth + Gap;

        // Coordinations waiting for an answer, orange while there are any.
        int pending = state.PendingCoordinations;
        s.Fill(x, 5f, CounterWidth, 20f, pending > 0 ? BarColours.Accent : BarColours.ButtonFace);
        s.Stroke(x + 0.5f, 5.5f, CounterWidth - 1f, 19f, pending > 0 ? BarColours.FieldFrame : BarColours.MutedFrame);
        s.Zone(x, 5f, CounterWidth, 20f, new BarTarget(BarPart.Coordinations), BarColours.None, null);
        s.Text(x, 5f, CounterWidth, 20f, pending.ToString(CultureInfo.InvariantCulture), pending > 0 ? BarColours.Text : BarColours.Muted,
            FontSize, TextAlign.Center);
        x += CounterWidth + SmallGap;

        // Messages: the chat.
        bool chatOn = state.IsOn(TopBarActions.ChatAction);
        bool hasChat = state.HasAction(TopBarActions.ChatAction);
        s.Zone(x, 3f, MessagesWidth, Height - 6f, new BarTarget(BarPart.Messages), BarColours.None, hasChat ? BarColours.HoverWash : null);
        Icons.Envelope(s.At(x + (MessagesWidth - Icons.EnvelopeWidth) / 2f, 8f), chatOn);
        x += MessagesWidth + Gap;

        AddSeparator(s, x, 3f, Height - 6f);
        x += 2f + Gap;

        // Traffic filters, blue while shown.
        for (int i = 0; i < Filters.Count; i++)
        {
            (TrafficFilter filter, string label) = Filters[i];
            bool shown = settings is not null && IsShown(settings, filter);
            AddFilterButton(s, x, filter, label, shown, settings is not null);
            x += FilterWidth + (i < Filters.Count - 1 ? FilterGap : Gap);
        }

        // Level filter: lower and upper, each half its own field.
        AddLevelFilter(s, x, settings, popup);
        owners[PopupKind.LowerLevel] = new Rect(x, LevelTop, LevelWidth / 2f, LevelHeight);
        owners[PopupKind.UpperLevel] = new Rect(x + LevelWidth / 2f, LevelTop, LevelWidth / 2f, LevelHeight);
        x += LevelWidth + SmallGap;

        bool canRestore = state.CanRestoreLevels;
        s.Fill(x, 5f, DefaultWidth, 20f, BarColours.ButtonFace);
        s.Stroke(x + 0.5f, 5.5f, DefaultWidth - 1f, 19f, canRestore ? BarColours.FieldFrame : BarColours.MutedFrame);
        s.Zone(x, 5f, DefaultWidth, 20f, new BarTarget(BarPart.Default), BarColours.None, canRestore ? BarColours.HoverWash : null);
        s.Text(x, 5f, DefaultWidth, 20f, "Default", canRestore ? BarColours.Text : BarColours.Muted, 12f, TextAlign.Center);
        x += DefaultWidth + SmallGap;

        AddSeeAll(s, x, state.IsOn(TopBarActions.QuickLookAction));
        x += SeeAllWidth + SmallGap;

        // Speed vector: the value field and its drop-down.
        bool svOpen = popup?.Kind == PopupKind.SpeedVector;
        s.Fill(x, 5f, SpeedVectorWidth, 20f, BarColours.Field);
        s.Zone(x, 5f, SpeedVectorWidth, 20f, new BarTarget(BarPart.SpeedVector), svOpen ? BarColours.Current : BarColours.None,
            settings is null ? null : BarColours.HoverWash);
        s.Stroke(x + 0.5f, 5.5f, SpeedVectorWidth - 1f, 19f, BarColours.FieldFrame);
        s.Text(x, 5f, SpeedVectorWidth, 20f, SpeedVectorText(settings), settings is null ? BarColours.Muted : BarColours.Text, 12f, TextAlign.Center);
        float drop = x + SpeedVectorWidth;
        s.Fill(drop, 5f, DropWidth, 20f, BarColours.ButtonFace);
        s.Zone(drop, 5f, DropWidth, 20f, new BarTarget(BarPart.SpeedVectorDrop), svOpen ? BarColours.Current : BarColours.None,
            settings is null ? null : BarColours.HoverWash);
        s.Stroke(drop - 0.5f, 5.5f, DropWidth, 19f, BarColours.FieldFrame);
        Icons.Chevron(s.At(drop + 4f, 13f), settings is null ? BarColours.Muted : BarColours.Text);
        owners[PopupKind.SpeedVector] = new Rect(x, 5f, SpeedVectorWidth + DropWidth, 20f);

        return owners;
    }

    private static void AddFilterButton(ShapeList s, float x, TrafficFilter filter, string label, bool shown, bool enabled)
    {
        AddBevel(s, x, 1f, FilterWidth, Height - 2f, sunken: shown);
        s.Zone(x, 1f, FilterWidth, Height - 2f, new BarTarget(BarPart.Filter, Filter: filter), BarColours.None,
            enabled ? BarColours.HoverWash : null);
        ShapeList icon = s.At(x + 3f, 3f);
        switch (filter)
        {
            case TrafficFilter.Vfr:
                Icons.LightAircraft(icon, shown);
                break;
            case TrafficFilter.Ground:
                Icons.GroundAircraft(icon, shown);
                break;
            default:
                Icons.PrimaryPlot(icon, shown);
                break;
        }

        s.Text(x + 26f, 15f, FilterWidth - 29f, 13f, label, shown ? BarColours.ShownEdge : BarColours.HiddenEdge, SmallFontSize, TextAlign.Right);
    }

    // The level filter: two halves, each its own field, and 4-Flight's slanted band across the divider. The band is
    // blue between the lower and upper level lines, grey beyond them; a filter left open runs blue to that end.
    private static void AddLevelFilter(ShapeList s, float x, DisplaySettings? settings, OpenPopup? popup)
    {
        float half = LevelWidth / 2f;
        s.Fill(x, LevelTop, LevelWidth, LevelHeight, BarColours.FieldGrey);
        RgbaColor? hover = settings is null ? null : BarColours.HoverWash;
        s.Zone(x, LevelTop, half, LevelHeight, new BarTarget(BarPart.LowerLevel),
            popup?.Kind == PopupKind.LowerLevel ? BarColours.Current : BarColours.None, hover);
        s.Zone(x + half, LevelTop, half, LevelHeight, new BarTarget(BarPart.UpperLevel),
            popup?.Kind == PopupKind.UpperLevel ? BarColours.Current : BarColours.None, hover);
        s.Stroke(x + 0.5f, LevelTop + 0.5f, LevelWidth - 1f, LevelHeight - 1f, BarColours.FieldFrame);
        s.Fill(x + half - 1f, LevelTop + 1f, 2f, LevelHeight - 2f, BarColours.FieldFrame);

        int rows = (int)LevelHeight - 2;
        int? upperRow = settings is null ? null : LevelLineRow(settings.UpperLevel, upper: true);
        int? lowerRow = settings is null ? null : LevelLineRow(settings.LowerLevel, upper: false);
        float top = LevelTop + 1f;
        for (int row = 0; row < rows; row++)
        {
            bool blue = settings is not null && (upperRow is null || row > upperRow) && (lowerRow is null || row < lowerRow);
            float left = BandLeft(x + half, row, rows);
            s.Fill(left, top + row, BandWidth, 1f, BarColours.BandEdge);
            s.Fill(left + 1f, top + row, BandWidth - 2f, 1f, blue ? BarColours.Shown : BarColours.Band);
        }

        if (upperRow is int up) AddLevelLine(s, BandLeft(x + half, up, rows) + BandWidth / 2f, top + up);
        if (lowerRow is int low) AddLevelLine(s, BandLeft(x + half, low, rows) + BandWidth / 2f, top + low);

        RgbaColor colour = settings is null ? BarColours.Muted : settings.LevelFiltersCleared ? BarColours.Accent : BarColours.Text;
        string lower = settings is null ? PositionText.NotArmed : BarValues.FilterText(settings.LowerLevel, upper: false);
        string upper = settings is null ? PositionText.NotArmed : BarValues.FilterText(settings.UpperLevel, upper: true);
        s.Text(x + 6f, LevelTop + 6f, 40f, LevelHeight - 6f, lower, colour, 15f, TextAlign.Left);
        s.Text(x + LevelWidth - 46f, LevelTop, 40f, LevelHeight - 6f, upper, colour, 15f, TextAlign.Right);
    }

    // The band's left edge on a row: it leans right going up, crossing the divider at mid-height.
    private static float BandLeft(float centre, int row, int rows) =>
        MathF.Round(centre + BandSlope * (rows / 2f - row - 0.5f) - BandWidth / 2f);

    // A level line's row inside the field, 0 at the top; null for a filter left open (GND or UNL).
    private static int? LevelLineRow(int? level, bool upper)
    {
        if (level is not int hundreds) return null;
        float share = Math.Clamp(hundreds, 0, LevelScaleTop) / (float)LevelScaleTop;
        return upper ? 3 + (int)MathF.Round(6f * (1f - share)) : (int)LevelHeight - 8 - (int)MathF.Round(6f * share);
    }

    // A dashed level line, 3 on and 1 off, centred on the band.
    private static void AddLevelLine(ShapeList s, float centre, float y)
    {
        float left = MathF.Round(centre - LevelLineLength / 2f);
        for (float dash = 0f; dash < LevelLineLength; dash += 4f)
        {
            s.Fill(left + dash, y, MathF.Min(3f, LevelLineLength - dash), 1f, BarColours.Text);
        }
    }

    private static void AddSeeAll(ShapeList s, float x, bool on)
    {
        AddBevel(s, x, 3f, SeeAllWidth, 24f, sunken: on);
        s.Zone(x, 3f, SeeAllWidth, 24f, new BarTarget(BarPart.SeeAll), BarColours.None, BarColours.HoverWash);
        RgbaColor ink = on ? BarColours.ShownInk : BarColours.Text;
        Icons.Eye(s.At(x + 4f, 8f), ink);
        s.Text(x + 36f, 4f, SeeAllWidth - 37f, 11f, "See", on ? BarColours.ShownEdge : ink, SmallFontSize, TextAlign.Center);
        s.Text(x + 36f, 14f, SeeAllWidth - 37f, 12f, "ALL", on ? BarColours.ShownEdge : ink, SmallFontSize, TextAlign.Center);
    }

    // A pressed face is darker at the top under a dark edge; a raised one lit from the top left.
    private static void AddBevel(ShapeList s, float x, float y, float width, float height, bool sunken)
    {
        Icons.Bands(s, x, y, width, height, sunken ? BarColours.Sunken : BarColours.Raised);

        if (sunken)
        {
            s.Fill(x, y, width, 1f, BarColours.SunkenEdge);
            s.Fill(x, y, 1f, height, BarColours.RaisedEdge);
            return;
        }

        s.Fill(x, y, width, 1f, BarColours.Light);
        s.Fill(x, y, 1f, height, BarColours.Light);
        s.Fill(x, y + height - 1f, width, 1f, BarColours.RaisedEdge);
        s.Fill(x + width - 1f, y, 1f, height, BarColours.RaisedEdge);
    }

    private static void AddSeparator(ShapeList s, float x, float top, float height)
    {
        s.Fill(x, top, 1f, height, BarColours.Line);
        s.Fill(x + 1f, top, 1f, height, BarColours.Light);
    }

    private static void AddMenuPanel(
        ShapeList s,
        Rect title,
        MenuDefinition menu,
        OpenPopup popup,
        float width,
        float height,
        Func<string, float, float> measure)
    {
        if (menu.Entries.Count == 0) return;

        Rect panel = AddPanel(s, title.X, Height - 1f, menu.Entries, popup.Menu, -1, popup.Submenu, width, height, measure, out List<Rect> rows);
        if (popup.Submenu < 0 || popup.Submenu >= menu.Entries.Count) return;

        MenuEntry parent = menu.Entries[popup.Submenu];
        if (parent.Kind != EntryKind.Submenu || parent.Children.Count == 0) return;

        Rect row = rows[popup.Submenu];
        float subWidth = PanelWidth(parent.Children, height, row.Y, measure);
        float subLeft = row.Right + 1f + subWidth <= width ? row.Right + 1f : panel.X - subWidth + 1f;
        AddPanel(s, subLeft, row.Y - 1f, parent.Children, popup.Menu, popup.Submenu, -1, width, height, measure, out _);
    }

    // Rows run down then across, so a long submenu (the transition altitudes) wraps into columns instead of leaving the screen.
    private static Rect AddPanel(
        ShapeList s,
        float left,
        float top,
        IReadOnlyList<MenuEntry> entries,
        int menu,
        int parentRow,
        int openRow,
        float width,
        float height,
        Func<string, float, float> measure,
        out List<Rect> rows)
    {
        float column = ColumnWidth(entries, measure);
        int perColumn = RowsPerColumn(entries, height, top);
        int columns = (entries.Count + perColumn - 1) / perColumn;
        float panelHeight = 0f;
        float columnHeight = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            if (i % perColumn == 0) columnHeight = 0f;
            columnHeight += RowHeight(entries[i]);
            panelHeight = Math.Max(panelHeight, columnHeight);
        }

        panelHeight += 2f;

        float panelWidth = columns * column + 2f;
        left = Math.Clamp(left, 0f, Math.Max(0f, width - panelWidth));
        top = Math.Max(Height - 1f, Math.Min(top, height - panelHeight - 2f));
        s.Zone(left, top, panelWidth, panelHeight, new BarTarget(BarPart.Panel), BarColours.Panel, null);
        s.Stroke(left + 0.5f, top + 0.5f, panelWidth - 1f, panelHeight - 1f, BarColours.FieldFrame);

        rows = [];
        float y = top + 1f;
        for (int i = 0; i < entries.Count; i++)
        {
            if (i > 0 && i % perColumn == 0) y = top + 1f;
            float x = left + 1f + (i / perColumn) * column;
            MenuEntry entry = entries[i];
            float rowHeight = RowHeight(entry);
            rows.Add(new Rect(x, y, column, rowHeight));
            if (entry.Kind == EntryKind.Separator)
            {
                s.Fill(x + 6f, y + 3f, column - 12f, 1f, BarColours.Separator);
                y += rowHeight;
                continue;
            }

            BarTarget target = parentRow < 0
                ? new BarTarget(BarPart.MenuRow, Menu: menu, Row: i)
                : new BarTarget(BarPart.MenuRow, Menu: menu, Row: parentRow, SubRow: i);
            bool open = i == openRow;
            s.Zone(x, y, column, rowHeight, target, open ? BarColours.Current : BarColours.None, open ? null : BarColours.Hover);
            if (entry.On) Icons.Tick(s.At(x + 8f, y + 7f), BarColours.Text);
            s.Text(x + TickGutter, y, column - TickGutter - ArrowGutter, rowHeight, entry.Label, BarColours.Text, FontSize, TextAlign.Left);
            if (entry.Kind == EntryKind.Submenu) Icons.SubmenuArrow(s.At(x + column - 14f, y + 8f), BarColours.Text);
            y += rowHeight;
        }

        return new Rect(left, top, panelWidth, panelHeight);
    }

    private static float PanelWidth(IReadOnlyList<MenuEntry> entries, float height, float top, Func<string, float, float> measure)
    {
        int perColumn = RowsPerColumn(entries, height, top);
        int columns = (entries.Count + perColumn - 1) / perColumn;
        return columns * ColumnWidth(entries, measure) + 2f;
    }

    private static float ColumnWidth(IReadOnlyList<MenuEntry> entries, Func<string, float, float> measure)
    {
        float widest = 0f;
        foreach (MenuEntry entry in entries)
        {
            widest = Math.Max(widest, measure(entry.Label, FontSize));
        }

        return MathF.Ceiling(Math.Max(NarrowestPanel, widest + TickGutter + ArrowGutter + 8f));
    }

    private static int RowsPerColumn(IReadOnlyList<MenuEntry> entries, float height, float top)
    {
        int fits = (int)((height - Math.Max(top, Height) - 6f) / MenuRowHeight);
        return Math.Clamp(Math.Max(fits, 1), 1, Math.Max(1, entries.Count));
    }

    private static float RowHeight(MenuEntry entry) => entry.Kind == EntryKind.Separator ? SeparatorHeight : MenuRowHeight;

    private static int AddList(ShapeList s, Rect owner, OpenPopup popup, BarState state, float width, float height)
    {
        IReadOnlyList<BarChoice> choices = ChoicesFor(popup.Kind, state);
        if (choices.Count == 0 || state.Settings is not DisplaySettings settings) return 0;

        IReadOnlyList<BarChoice> units = popup.Kind == PopupKind.SpeedVector
            ? [new BarChoice("NM", null, SpeedVectorUnit.NauticalMiles), new BarChoice("MIN", null, SpeedVectorUnit.Minutes)]
            : [];
        float listWidth = Math.Max(owner.Width, NarrowestList);
        float top = Height + 1f;
        float header = units.Count * ListRowHeight + (units.Count > 0 ? SeparatorHeight : 0f);
        int fits = (int)((height - top - header - 6f) / ListRowHeight);
        int rows = Math.Clamp(Math.Min(choices.Count, MostListRows), 1, Math.Max(1, fits));
        int? current = CurrentOf(popup.Kind, state);
        int currentIndex = Math.Max(0, BarValues.IndexOf(choices, current));
        int scroll = popup.Scroll < 0 ? currentIndex - rows / 2 : popup.Scroll;
        scroll = Math.Clamp(scroll, 0, choices.Count - rows);

        float left = Math.Clamp(owner.X, 2f, Math.Max(2f, width - listWidth - 2f));
        float listHeight = header + rows * ListRowHeight + 2f;
        s.Zone(left, top, listWidth, listHeight, new BarTarget(BarPart.Panel), BarColours.Field, null);
        s.Stroke(left + 0.5f, top + 0.5f, listWidth - 1f, listHeight - 1f, BarColours.FieldFrame);

        float y = top + 1f;
        foreach (BarChoice unit in units)
        {
            bool isCurrent = unit.Unit == settings.SpeedVectorUnit;
            AddListRow(s, left, y, listWidth, unit, isCurrent);
            y += ListRowHeight;
        }

        if (units.Count > 0)
        {
            s.Fill(left + 4f, y + 3f, listWidth - 8f, 1f, BarColours.Separator);
            y += SeparatorHeight;
        }

        for (int row = 0; row < rows; row++)
        {
            BarChoice choice = choices[scroll + row];
            AddListRow(s, left, y, listWidth, choice, choice.Value == current);
            y += ListRowHeight;
        }

        return scroll;
    }

    private static void AddListRow(ShapeList s, float left, float y, float listWidth, BarChoice choice, bool isCurrent)
    {
        s.Zone(left + 1f, y, listWidth - 2f, ListRowHeight, new BarTarget(BarPart.ListItem, Value: choice.Value, Unit: choice.Unit),
            isCurrent ? BarColours.Current : BarColours.None, isCurrent ? null : BarColours.Hover);
        s.Text(left + 1f, y, listWidth - 2f, ListRowHeight, choice.Label, BarColours.Text, FontSize, TextAlign.Center);
    }

    private static bool IsShown(DisplaySettings settings, TrafficFilter filter) => filter switch
    {
        TrafficFilter.Vfr => settings.VfrShown,
        TrafficFilter.Ground => settings.GroundShown,
        _ => settings.PrimaryShown,
    };

    private static string Fit(string text, float maxWidth, float fontSize, Func<string, float, float> measure)
    {
        if (measure(text, fontSize) <= maxWidth) return text;

        for (int length = text.Length - 1; length > 0; length--)
        {
            string cut = text[..length].TrimEnd() + Ellipsis;
            if (measure(cut, fontSize) <= maxWidth) return cut;
        }

        return Ellipsis;
    }
}
