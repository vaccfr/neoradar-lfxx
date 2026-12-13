using System;
using System.Collections.Generic;
using CoFranceLight.TopBar;
using NeoRadar.PluginSdk.Actions;
using NeoRadar.PluginSdk.Display;
using NeoRadar.PluginSdk.Fsd;

namespace CoFranceLight.Tests.TopBar;

internal static class BarFixtures
{
    // The client's action catalogue as the plugin SDK lists it, with the arguments a package of three lists would give.
    private static readonly (string Name, bool Toggle, string[] Arguments)[] s_catalogue =
    [
        ("toggleConnectWindow", true, []), ("disconnect", false, []), ("toggleSelectionDetail", true, []), ("openInset", false, []),
        ("focusChatInput", false, []), ("showGeneralSettings", false, []), ("showHotkeySettings", false, []),
        ("showPluginSettings", false, []), ("showPackageSettings", false, []), ("showAbout", false, []),
        ("toggleActiveAirports", true, []), ("togglePositionOwnership", true, []), ("toggleTimer", true, []), ("toggleChat", true, []),
        ("toggleAlwaysOnTop", true, []), ("closeAllInsets", false, []), ("openMapContextMenu", false, []),
        ("toggleList", true, ["DEP", "ARR", "INBOUND"]), ("nextProfile", false, []), ("prevProfile", false, []),
        ("profileQuickSelect", false, []), ("focusProfileDropdown", false, []), ("showNewProfile", false, []),
        ("checkAsrUpdates", false, []), ("temporaryClearFilters", true, []), ("toggleQuickLook", true, []),
        ("toggleFilter", true, ["primary", "vfr", "ground"]), ("toggleDebugOverlay", true, []), ("setVisibility", false, []),
        ("measureDistance", false, []), ("radarSeparation", false, []), ("clearRadarSeparation", false, []),
        ("flightPlanSeparation", false, []), ("clearFlightPlanSeparation", false, []), ("clearCurrentFocus", false, []),
        ("assumeAircraft", false, []), ("releaseAircraft", false, []), ("deleteScratchpad", false, []), ("resetFlightLevel", false, []),
        ("contactMe", false, []), ("requestAircraftInfo", false, []), ("routeDraw", false, []),
    ];

    public static DisplaySettings Settings(int? lower = null, int? upper = 245, int ta = 5000, int length = 2, SpeedVectorUnit unit = SpeedVectorUnit.Minutes, bool cleared = false) => new()
    {
        ProfileName = "Profile 0",
        SpeedVectorUnit = unit,
        SpeedVectorLength = length,
        LowerLevel = lower,
        UpperLevel = upper,
        LevelFiltersCleared = cleared,
        TransitionAltitudeFeet = ta,
        PrimaryShown = true,
        VfrShown = false,
        GroundShown = true,
    };

    public static List<OpenProfile> Profiles(int count, int active = 0)
    {
        List<OpenProfile> profiles = [];
        for (int i = 0; i < count; i++)
        {
            profiles.Add(new OpenProfile { Name = $"Profile {i}", IsActive = i == active, IsMain = i == 0 });
        }

        return profiles;
    }

    public static List<ClientAction> Actions()
    {
        List<ClientAction> actions = [];
        foreach ((string name, bool toggle, string[] arguments) in s_catalogue)
        {
            actions.Add(new ClientAction { Name = name, Title = name, IsToggle = toggle, Arguments = arguments });
        }

        return actions;
    }

    public static IReadOnlyList<string> ActionNames()
    {
        List<string> names = [];
        foreach ((string name, bool _, string[] _) in s_catalogue)
        {
            names.Add(name);
        }

        return names;
    }

    public static ConnectionInfo Connection(string callsign = "LFPG_APP", ServerType server = ServerType.Live, bool atc = true, int frequency = 118150) =>
        new(callsign, 1234567, "Test", NetworkRating.C1, atc, atc ? NetworkFacility.APP : NetworkFacility.OBS, server, true, [], [frequency]);

    public static BarState State(int profiles = 3, DisplaySettings? settings = null, Dictionary<string, bool>? toggles = null, LevelPair? defaults = null) => new()
    {
        Settings = settings ?? Settings(),
        Profiles = Profiles(profiles),
        Actions = Actions(),
        Toggles = toggles ?? new Dictionary<string, bool>(StringComparer.Ordinal),
        DefaultLevels = defaults,
    };

    public static float Measure(string text, float fontSize) => text.Length * fontSize * 0.6f;
}
