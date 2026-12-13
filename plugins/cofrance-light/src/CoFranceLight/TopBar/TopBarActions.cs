using System;
using System.Collections.Generic;
using NeoRadar.PluginSdk.Actions;
using NeoRadar.PluginSdk.Display;

namespace CoFranceLight.TopBar;

/// <summary>What a press or a wheel did: whether it took the input from the radar, and the popup left open.</summary>
internal readonly record struct BarInput(bool Consumed, OpenPopup? Popup);

/// <summary>Turns a press, a wheel or a hover on the bar into the client call it stands for and the popup left open; any thread.</summary>
internal sealed class TopBarActions
{
    public const string QuickLookAction = "toggleQuickLook";
    public const string ChatAction = "toggleChat";
    public const string ConnectAction = "toggleConnectWindow";

    private readonly IDisplayApi _display;
    private readonly IActionApi _actions;

    public TopBarActions(IDisplayApi display, IActionApi actions)
    {
        _display = display;
        _actions = actions;
    }

    public BarInput Press(BarTarget target, BarState state, OpenPopup? popup, IReadOnlyList<MenuDefinition> menus)
    {
        DisplaySettings? settings = state.Settings;
        switch (target.Part)
        {
            case BarPart.Dismiss:
                return new BarInput(false, null);
            case BarPart.Panel or BarPart.Coordinations:
                return new BarInput(true, popup);
            case BarPart.Menu:
                return new BarInput(true, popup is { Kind: PopupKind.Menu } && popup.Menu == target.Menu ? null : new OpenPopup(PopupKind.Menu, target.Menu));
            case BarPart.MenuRow:
                return PressRow(target, state, popup, menus);
            case BarPart.Position:
                RunIfPresent(state, ConnectAction);
                return new BarInput(true, null);
            case BarPart.Messages:
                RunIfPresent(state, ChatAction);
                return new BarInput(true, null);
            case BarPart.SeeAll:
                _actions.Run(QuickLookAction);
                return new BarInput(true, null);
            case BarPart.Filter when settings is not null:
                _display.SetFilter(target.Filter, !IsShown(settings, target.Filter));
                return new BarInput(true, null);
            case BarPart.LowerLevel when settings is not null:
                return new BarInput(true, Toggled(popup, PopupKind.LowerLevel));
            case BarPart.UpperLevel when settings is not null:
                return new BarInput(true, Toggled(popup, PopupKind.UpperLevel));
            case BarPart.SpeedVector or BarPart.SpeedVectorDrop when settings is not null:
                return new BarInput(true, Toggled(popup, PopupKind.SpeedVector));
            case BarPart.Default when state.CanRestoreLevels && state.DefaultLevels is LevelPair levels:
                _display.SetLowerLevel(levels.Lower);
                _display.SetUpperLevel(levels.Upper);
                return new BarInput(true, null);
            case BarPart.ListItem when popup is not null && settings is not null:
                Choose(popup.Kind, target, settings);
                return new BarInput(true, null);
            default:
                return new BarInput(true, null);
        }
    }

    /// <param name="direction">+1 for a notch up, which raises a value and scrolls a list up; -1 for a notch down.</param>
    /// <param name="scroll">The open list's first row as last drawn.</param>
    public BarInput Wheel(BarTarget target, BarState state, OpenPopup? popup, int direction, int scroll)
    {
        if (target.Part == BarPart.Dismiss) return new BarInput(false, popup);
        if (direction == 0) return new BarInput(true, popup);

        if (target.Part is BarPart.Panel or BarPart.ListItem && popup is not null && popup.Kind != PopupKind.Menu)
        {
            return new BarInput(true, popup with { Scroll = Math.Max(0, scroll) - direction });
        }

        PopupKind? field = target.Part switch
        {
            BarPart.LowerLevel => PopupKind.LowerLevel,
            BarPart.UpperLevel => PopupKind.UpperLevel,
            BarPart.SpeedVector or BarPart.SpeedVectorDrop => PopupKind.SpeedVector,
            _ => null,
        };
        if (field is PopupKind kind && state.Settings is DisplaySettings settings)
        {
            BarChoice? next = BarValues.Step(BarLayout.ChoicesFor(kind, state), BarLayout.CurrentOf(kind, state), direction);
            if (next is BarChoice choice) Set(kind, choice.Value, settings);
        }

        return new BarInput(true, popup);
    }

    /// <summary>
    /// The popup after the pointer moves onto <paramref name="target"/>: with a menu open, another title opens its menu,
    /// and a row opens its submenu or closes the one open.
    /// </summary>
    public static OpenPopup? Hover(BarTarget? target, OpenPopup? popup, IReadOnlyList<MenuDefinition> menus)
    {
        if (popup is not { Kind: PopupKind.Menu } || target is null) return popup;

        if (target.Part == BarPart.Menu && target.Menu != popup.Menu) return new OpenPopup(PopupKind.Menu, target.Menu);
        if (target.Part != BarPart.MenuRow || target.Menu != popup.Menu || target.SubRow >= 0) return popup;

        MenuEntry? entry = EntryAt(menus, target.Menu, target.Row, -1);
        int submenu = entry?.Kind == EntryKind.Submenu ? target.Row : -1;
        return submenu == popup.Submenu ? popup : popup with { Submenu = submenu };
    }

    public static MenuEntry? EntryAt(IReadOnlyList<MenuDefinition> menus, int menu, int row, int subRow)
    {
        if (menu < 0 || menu >= menus.Count) return null;

        IReadOnlyList<MenuEntry> entries = menus[menu].Entries;
        if (row < 0 || row >= entries.Count) return null;
        if (subRow < 0) return entries[row];

        IReadOnlyList<MenuEntry> children = entries[row].Children;
        return subRow < children.Count ? children[subRow] : null;
    }

    private BarInput PressRow(BarTarget target, BarState state, OpenPopup? popup, IReadOnlyList<MenuDefinition> menus)
    {
        MenuEntry? entry = EntryAt(menus, target.Menu, target.Row, target.SubRow);
        if (entry is null) return new BarInput(true, popup);

        switch (entry.Kind)
        {
            case EntryKind.Submenu:
                return new BarInput(true, new OpenPopup(PopupKind.Menu, target.Menu, target.Row));
            case EntryKind.Separator:
                return new BarInput(true, popup);
            case EntryKind.Profile:
                if (!entry.On) _display.SelectProfile(entry.Label);
                break;
            case EntryKind.TransitionAltitude when entry.Value is int feet && state.Settings is not null:
                _display.SetTransitionAltitude(feet);
                break;
            case EntryKind.Action when entry.Reference is string reference:
                _actions.Run(reference);
                break;
        }

        return new BarInput(true, null);
    }

    private void RunIfPresent(BarState state, string name)
    {
        if (state.HasAction(name)) _actions.Run(name);
    }

    private void Choose(PopupKind kind, BarTarget row, DisplaySettings settings)
    {
        if (row.Unit is SpeedVectorUnit unit)
        {
            if (unit != settings.SpeedVectorUnit) _display.SetSpeedVector(unit, settings.SpeedVectorLength);
            return;
        }

        Set(kind, row.Value, settings);
    }

    private void Set(PopupKind kind, int? value, DisplaySettings settings)
    {
        switch (kind)
        {
            case PopupKind.LowerLevel:
                _display.SetLowerLevel(value);
                break;
            case PopupKind.UpperLevel:
                _display.SetUpperLevel(value);
                break;
            case PopupKind.SpeedVector when value is int length:
                _display.SetSpeedVector(settings.SpeedVectorUnit, length);
                break;
        }
    }

    private static OpenPopup? Toggled(OpenPopup? popup, PopupKind kind) => popup?.Kind == kind ? null : new OpenPopup(kind);

    private static bool IsShown(DisplaySettings settings, TrafficFilter filter) => filter switch
    {
        TrafficFilter.Vfr => settings.VfrShown,
        TrafficFilter.Ground => settings.GroundShown,
        _ => settings.PrimaryShown,
    };
}
