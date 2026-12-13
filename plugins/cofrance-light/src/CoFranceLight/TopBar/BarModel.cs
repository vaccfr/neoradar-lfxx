using System.Collections.Generic;
using NeoRadar.PluginSdk.Actions;
using NeoRadar.PluginSdk.Display;
using NeoRadar.PluginSdk.Fsd;

namespace CoFranceLight.TopBar;

/// <summary>The level filter a profile had when the bar first saw it this session, which Default restores.</summary>
internal readonly record struct LevelPair(int? Lower, int? Upper);

/// <summary>What the bar shows, read from the client on its events; immutable, so the render thread reads it whole.</summary>
internal sealed record BarState
{
    public static BarState Empty { get; } = new();

    public DisplaySettings? Settings { get; init; }

    public IReadOnlyList<OpenProfile> Profiles { get; init; } = [];

    /// <summary>The client's actions, from which the menus are built.</summary>
    public IReadOnlyList<ClientAction> Actions { get; init; } = [];

    /// <summary>Every toggle's state by reference (<c>name</c> or <c>name:argument</c>).</summary>
    public IReadOnlyDictionary<string, bool> Toggles { get; init; } = new Dictionary<string, bool>();

    public ConnectionInfo? Connection { get; init; }

    /// <summary>Coordination proposals that wait for the user's answer.</summary>
    public int PendingCoordinations { get; init; }

    public LevelPair? DefaultLevels { get; init; }

    public bool IsOn(string reference) => Toggles.TryGetValue(reference, out bool on) && on;

    public bool HasAction(string name)
    {
        foreach (ClientAction action in Actions)
        {
            if (action.Name == name) return true;
        }

        return false;
    }

    /// <summary>True when the level filter is not the one Default restores.</summary>
    public bool CanRestoreLevels =>
        Settings is DisplaySettings s && DefaultLevels is LevelPair d && (s.LowerLevel != d.Lower || s.UpperLevel != d.Upper);
}

/// <summary>The kinds of thing the bar draws; a press or a wheel acts by the kind it lands on.</summary>
internal enum BarPart
{
    Background,
    Dismiss,
    Menu,
    MenuRow,
    Panel,
    Position,
    Coordinations,
    Messages,
    Filter,
    LowerLevel,
    UpperLevel,
    Default,
    SeeAll,
    SpeedVector,
    SpeedVectorDrop,
    ListItem,
}

/// <summary>What a press names: its kind and, for a menu, a row, a filter or a list row, which one. Compared by value.</summary>
internal sealed record BarTarget(
    BarPart Part,
    int Menu = -1,
    int Row = -1,
    int SubRow = -1,
    TrafficFilter Filter = TrafficFilter.Primary,
    int? Value = null,
    SpeedVectorUnit? Unit = null);

/// <summary>What is open under the bar.</summary>
internal enum PopupKind
{
    Menu,
    LowerLevel,
    UpperLevel,
    SpeedVector,
}

/// <summary>
/// The open popup: a menu with, when <paramref name="Submenu"/> is not negative, that row's submenu; or a value list,
/// whose negative <paramref name="Scroll"/> centres the current value.
/// </summary>
internal sealed record OpenPopup(PopupKind Kind, int Menu = -1, int Submenu = -1, int Scroll = -1);

/// <summary>What a menu row does.</summary>
internal enum EntryKind
{
    Action,
    Profile,
    TransitionAltitude,
    Submenu,
    Separator,
}

/// <summary>One row of a menu; a toggle's row carries a tick while it is on.</summary>
internal sealed record MenuEntry(EntryKind Kind, string Label, string? Reference = null, bool IsToggle = false, bool On = false, int? Value = null)
{
    public static MenuEntry Line { get; } = new(EntryKind.Separator, string.Empty);

    public IReadOnlyList<MenuEntry> Children { get; init; } = [];
}

/// <summary>One of the Global Menu's text menus.</summary>
internal sealed record MenuDefinition(string Title, IReadOnlyList<MenuEntry> Entries);
