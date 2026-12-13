using System;
using System.Collections.Generic;
using NeoRadar.PluginSdk.Actions;
using NeoRadar.PluginSdk.Display;

namespace CoFranceLight.TopBar;

/// <summary>
/// The Global Menu's text menus, curated from the client's actions by name: a row whose action the client lacks is left
/// out, and so is a separator that would end up first, last or doubled.
/// </summary>
internal static class MenuCatalogue
{
    public const string SurveillanceTitle = "Surveillance";
    public const string NoProfile = "---";

    private static readonly IReadOnlyList<(string Title, Row[] Rows)> s_menus =
    [
        (SurveillanceTitle,
        [
            Row.Profiles,
            Row.Gap,
            Row.Run("Next profile", "nextProfile"),
            Row.Run("Previous profile", "prevProfile"),
            Row.Run("Quick select profile", "profileQuickSelect"),
            Row.Run("Find profile", "focusProfileDropdown"),
            Row.Run("New profile", "showNewProfile"),
            Row.Gap,
            Row.Run("Open inset", "openInset"),
            Row.Run("Close all insets", "closeAllInsets"),
        ]),
        ("Setup",
        [
            Row.Run("General settings", "showGeneralSettings"),
            Row.Run("Hotkeys", "showHotkeySettings"),
            Row.Run("Plugins", "showPluginSettings"),
            Row.Run("Packages", "showPackageSettings"),
            Row.Gap,
            Row.TransitionAltitudes,
            Row.Gap,
            Row.Run("Always on top", "toggleAlwaysOnTop"),
            Row.Run("Check for ASR updates", "checkAsrUpdates"),
        ]),
        ("OPSUP",
        [
            Row.Run("Connect", "toggleConnectWindow"),
            Row.Run("Disconnect", "disconnect"),
            Row.Gap,
            Row.Run("Position ownership", "togglePositionOwnership"),
            Row.Run("Active airports", "toggleActiveAirports"),
        ]),
        ("Flight data",
        [
            Row.Run("Selection detail", "toggleSelectionDetail"),
            Row.Run("Clear focus", "clearCurrentFocus"),
            Row.Gap,
            Row.Run("Measure distance", "measureDistance"),
            Row.Run("RADARSEP", "radarSeparation"),
            Row.Run("Clear RADARSEP", "clearRadarSeparation"),
            Row.Run("FPLSEP", "flightPlanSeparation"),
            Row.Run("Clear FPLSEP", "clearFlightPlanSeparation"),
            Row.Gap,
            Row.Run("Visibility point", "setVisibility"),
        ]),
        ("Tools",
        [
            Row.Each("Flight Lists", "toggleList"),
            Row.Run("Timer", "toggleTimer"),
            Row.Run("Chat", "toggleChat"),
        ]),
        ("Status",
        [
            Row.Each("Radar filters", "toggleFilter"),
            Row.Run("Clear altitude filters", "temporaryClearFilters"),
            Row.Run("Quick look", "toggleQuickLook"),
            Row.Gap,
            Row.Run("Debug overlay", "toggleDebugOverlay"),
            Row.Run("About NeoRadar", "showAbout"),
        ]),
    ];

    /// <summary>The menus in bar order; the first is the surveillance menu, titled with the active profile.</summary>
    public static IReadOnlyList<MenuDefinition> Build(BarState state)
    {
        Dictionary<string, ClientAction> actions = new(StringComparer.Ordinal);
        foreach (ClientAction action in state.Actions)
        {
            actions.TryAdd(action.Name, action);
        }

        List<MenuDefinition> menus = [];
        foreach ((string title, Row[] rows) in s_menus)
        {
            List<MenuEntry> entries = [];
            foreach (Row row in rows)
            {
                AddRow(entries, row, actions, state);
            }

            menus.Add(new MenuDefinition(title == SurveillanceTitle ? SurveillanceText(state) : title, Tidy(entries)));
        }

        return menus;
    }

    public static string SurveillanceText(BarState state)
    {
        foreach (OpenProfile profile in state.Profiles)
        {
            if (profile.IsActive) return $"{SurveillanceTitle}: {profile.Name}";
        }

        return $"{SurveillanceTitle}: {state.Settings?.ProfileName ?? NoProfile}";
    }

    private static void AddRow(List<MenuEntry> entries, Row row, Dictionary<string, ClientAction> actions, BarState state)
    {
        switch (row.Kind)
        {
            case RowKind.Gap:
                entries.Add(MenuEntry.Line);
                break;
            case RowKind.Profiles:
                foreach (OpenProfile profile in state.Profiles)
                {
                    entries.Add(new MenuEntry(EntryKind.Profile, profile.Name, On: profile.IsActive));
                }

                break;
            case RowKind.TransitionAltitudes when state.Settings is DisplaySettings settings:
                List<MenuEntry> altitudes = [];
                foreach (BarChoice choice in BarValues.TransitionChoices(settings.TransitionAltitudeFeet))
                {
                    altitudes.Add(new MenuEntry(EntryKind.TransitionAltitude, $"TA {choice.Label}", Value: choice.Value,
                        IsToggle: true, On: choice.Value == settings.TransitionAltitudeFeet));
                }

                entries.Add(new MenuEntry(EntryKind.Submenu, $"Transition altitude ({BarValues.TransitionText(settings.TransitionAltitudeFeet)})")
                {
                    Children = altitudes,
                });
                break;
            case RowKind.Run when actions.TryGetValue(row.Name, out ClientAction? action):
                entries.Add(Entry(row.Label, action.Name, action.IsToggle, state));
                break;
            case RowKind.Each when actions.TryGetValue(row.Name, out ClientAction? each) && each.Arguments.Count > 0:
                List<MenuEntry> children = [];
                foreach (string argument in each.Arguments)
                {
                    children.Add(Entry(argument, $"{each.Name}:{argument}", each.IsToggle, state));
                }

                entries.Add(new MenuEntry(EntryKind.Submenu, row.Label) { Children = children });
                break;
        }
    }

    private static MenuEntry Entry(string label, string reference, bool isToggle, BarState state) =>
        new(EntryKind.Action, label, reference, isToggle, isToggle && state.IsOn(reference));

    private static List<MenuEntry> Tidy(List<MenuEntry> entries)
    {
        List<MenuEntry> tidy = [];
        foreach (MenuEntry entry in entries)
        {
            bool separator = entry.Kind == EntryKind.Separator;
            if (separator && (tidy.Count == 0 || tidy[^1].Kind == EntryKind.Separator)) continue;
            tidy.Add(entry);
        }

        if (tidy.Count > 0 && tidy[^1].Kind == EntryKind.Separator) tidy.RemoveAt(tidy.Count - 1);
        return tidy;
    }

    private enum RowKind
    {
        Run,
        Each,
        Profiles,
        TransitionAltitudes,
        Gap,
    }

    private sealed record Row(RowKind Kind, string Label, string Name)
    {
        public static Row Gap { get; } = new(RowKind.Gap, string.Empty, string.Empty);

        public static Row Profiles { get; } = new(RowKind.Profiles, string.Empty, string.Empty);

        public static Row TransitionAltitudes { get; } = new(RowKind.TransitionAltitudes, string.Empty, string.Empty);

        public static Row Run(string label, string name) => new(RowKind.Run, label, name);

        /// <summary>A submenu with one row per argument the action takes now.</summary>
        public static Row Each(string label, string name) => new(RowKind.Each, label, name);
    }
}
