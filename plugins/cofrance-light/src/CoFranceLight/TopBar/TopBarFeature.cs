using System;
using System.Collections.Generic;
using System.Globalization;
using NeoRadar.PluginSdk;
using NeoRadar.PluginSdk.Actions;
using NeoRadar.PluginSdk.Coordination;
using NeoRadar.PluginSdk.Display;
using NeoRadar.PluginSdk.Fsd;
using NeoRadar.PluginSdk.Menu;
using NeoRadar.PluginSdk.Rendering;
using NeoRadar.PluginSdk.Settings;
using NeoRadar.PluginSdk.Timer;
using CoFranceLight.Common;

namespace CoFranceLight.TopBar;

/// <summary>
/// 4-Flight's Global Menu: a screen over the top of the main radar and a menu entry that shows or hides it. It reads the
/// display settings, the open profiles, the actions and their toggles, and the connection on each event that may change
/// them; the clock and the coordinations waiting for an answer on each second.
/// </summary>
internal sealed class TopBarFeature : IFeature
{
    public const string ScreenName = "CoFrance Light top bar";
    public const string MenuName = "TopBar";
    public const string MenuLabel = "CoFrance Light top bar";
    public const string ShownSetting = "topBar.shown";

    // Above the client's layers up to its feedback overlay (90), so a press on the bar never reaches a tag or a tool.
    public const int ZOrder = 95;

    private readonly ICoreApi _core;
    private readonly TimeProvider _time;
    private IRenderingInterface? _rendering;
    private TopBarRenderer? _renderer;
    private ScreenHandle _screen = ScreenHandle.Invalid;
    private string _menuId = string.Empty;
    private readonly CoordinationWatch _coordinations;
    private readonly Dictionary<string, LevelPair> _firstLevels = new(StringComparer.Ordinal);
    private readonly object _gate = new();
    private BarState _state = BarState.Empty;

    public TopBarFeature(ICoreApi core, TimeProvider time)
    {
        _core = core;
        _time = time;
        _coordinations = new CoordinationWatch(core.Coordination);
    }

    public string Name => "Top bar";

    public TopBarRenderer? Renderer => _renderer;

    public ScreenHandle Screen => _screen;

    public string MenuId => _menuId;

    public void Initialize()
    {
        bool shown = _core.Settings.Get(ShownSetting) != "false";
        _renderer = new TopBarRenderer(new TopBarActions(_core.Display, _core.Actions));
        _rendering = _core.Rendering.GetInterface();
        _screen = _rendering.RegisterScreen(
            new ScreenDefinition(ScreenName, ScreenScope.MainScreen, ZOrder, EnabledByDefault: shown, Icon: "panel-top", ShowInList: false)
            {
                BatchFrequency = BatchInvalidationFrequency.OnDemand,
            },
            _renderer);
        if (!_screen.IsValid)
        {
            _core.Logger.Warning("Top bar: the client has no main radar surface for plugins, so the bar is not drawn");
        }
        else
        {
            _rendering.SetScreenEnabled(_screen, shown);
            _renderer.Attach(_rendering.Graphics(_screen));
        }

        _menuId = _core.Menu.RegisterMenuItem(new MenuItemDefinition(MenuName, MenuLabel, Checkable: true, Checked: shown));
        if (_menuId.Length == 0) _core.Logger.Warning("Top bar: the menu entry to show or hide the bar was refused");

        Refresh();
        Tick();
    }

    public void Shutdown()
    {
        if (_screen.IsValid) _rendering?.UnregisterScreen(_screen);
        _screen = ScreenHandle.Invalid;
        if (_menuId.Length > 0) _core.Menu.RemoveMenuItem(_menuId);
        _menuId = string.Empty;
        _renderer?.Attach(null);
    }

    public void OnDisplaySettingsChanged(DisplaySettingsChangedEvent evt) => Refresh();

    public void OnOpenProfilesChanged(OpenProfilesChangedEvent evt) => Refresh();

    public void OnActiveProfileChanged(ActiveProfileChangedEvent evt) => Refresh();

    public void OnActionStateChanged(ActionStateChangedEvent evt) => Refresh();

    public void OnFsdConnected(FsdConnectedEvent evt) => Refresh();

    public void OnFsdDisconnected(FsdDisconnectedEvent evt)
    {
        _coordinations.Clear();
        Refresh();
    }

    public void OnFsdConnectionModelUpdated(FsdConnectionModelUpdatedEvent evt) => Refresh();

    public void OnCoordinationProposalReceived(CoordinationProposalReceivedEvent evt)
    {
        _coordinations.Received(evt.Proposal);
        Recount();
    }

    public void OnCoordinationProposalAnswered(CoordinationProposalAnsweredEvent evt) => Recount();

    public void OnTimer(TimerEvent evt)
    {
        Tick();
        Recount();
    }

    public void OnMenuItemClicked(MenuItemClickedEvent evt)
    {
        if (_menuId.Length == 0 || evt.ItemId != _menuId) return;

        _core.Settings.Set(ShownSetting, evt.Checked ? "true" : "false");
        if (_screen.IsValid) _rendering?.SetScreenEnabled(_screen, evt.Checked);
    }

    /// <summary>The clock as 4-Flight shows it: UTC, hours, minutes and seconds, no Z.</summary>
    public static string FormatClock(DateTimeOffset now) => now.UtcDateTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    private void Refresh()
    {
        lock (_gate)
        {
            DisplaySettings? settings = _core.Display.GetSettings();
            ConnectionInfo? connection = _core.Fsd.GetConnection();
            IReadOnlyList<ClientAction> actions = _core.Actions.GetActions();
            Publish(new BarState
            {
                Settings = settings,
                Profiles = _core.Display.GetOpenProfiles(),
                Actions = actions,
                Toggles = ReadToggles(actions),
                Connection = connection,
                PendingCoordinations = _coordinations.Count(connection?.Callsign),
                DefaultLevels = DefaultLevelsFor(settings),
            });
        }
    }

    private void Recount()
    {
        lock (_gate)
        {
            int pending = _coordinations.Count(_state.Connection?.Callsign);
            if (pending != _state.PendingCoordinations) Publish(_state with { PendingCoordinations = pending });
        }
    }

    private void Publish(BarState state)
    {
        _state = state;
        _renderer?.Show(state);
    }

    private Dictionary<string, bool> ReadToggles(IReadOnlyList<ClientAction> actions)
    {
        Dictionary<string, bool> toggles = new(StringComparer.Ordinal);
        foreach (ClientAction action in actions)
        {
            if (!action.IsToggle) continue;

            if (action.Arguments.Count == 0)
            {
                toggles[action.Name] = _core.Actions.IsOn(action.Name) == true;
                continue;
            }

            foreach (string argument in action.Arguments)
            {
                string reference = $"{action.Name}:{argument}";
                toggles[reference] = _core.Actions.IsOn(reference) == true;
            }
        }

        return toggles;
    }

    // The levels a profile shows the first time the bar sees it, while no temporary clear is lifting them.
    private LevelPair? DefaultLevelsFor(DisplaySettings? settings)
    {
        if (settings is null) return null;

        if (!settings.LevelFiltersCleared) _firstLevels.TryAdd(settings.ProfileName, new LevelPair(settings.LowerLevel, settings.UpperLevel));
        return _firstLevels.TryGetValue(settings.ProfileName, out LevelPair levels) ? levels : null;
    }

    private void Tick() => _renderer?.SetClock(FormatClock(_time.GetUtcNow()));
}
