using System;
using NeoRadar.PluginSdk;
using NeoRadar.PluginSdk.Actions;
using NeoRadar.PluginSdk.Coordination;
using NeoRadar.PluginSdk.Display;
using NeoRadar.PluginSdk.Fsd;
using NeoRadar.PluginSdk.Menu;
using NeoRadar.PluginSdk.Settings;
using NeoRadar.PluginSdk.Timer;
using CoFranceLight.Common;
using CoFranceLight.TopBar;

namespace CoFranceLight;

/// <summary>The French vACC's CoFrance features for NeoRadar; it builds the features and forwards every event to them.</summary>
public sealed class CoFranceLightPlugin : BasePlugin
{
    private FeatureHost? _features;

    public override PluginManifest Manifest { get; } = new(
        Name: "CoFrance Light",
        Author: "French vACC",
        Version: "0.2.0",
        SdkMajorVersion: PluginSdkVersion.Major,
        Description: "4-Flight's Global Menu: clock, menus, CWP mode, OEs, coordinations, messages, traffic and level filters, See ALL and speed vector",
        Website: "https://github.com/vaccfr/neoradar-lfxx");

    public override void Initialize(PluginManifest metadata, ICoreApi coreApi, ClientInformation clientInfo)
    {
        try
        {
            _features = new FeatureHost(coreApi.Logger, [new TopBarFeature(coreApi, TimeProvider.System)]);
            _features.Initialize();
        }
        catch (Exception ex)
        {
            coreApi.Logger.Error($"CoFrance Light did not start: {ex.GetType().Name}: {ex.Message}");
        }
    }

    public override void Shutdown()
    {
        _features?.Shutdown();
        _features = null;
    }

    public override void OnDisplaySettingsChanged(DisplaySettingsChangedEvent evt) => _features?.OnDisplaySettingsChanged(evt);

    public override void OnOpenProfilesChanged(OpenProfilesChangedEvent evt) => _features?.OnOpenProfilesChanged(evt);

    public override void OnActiveProfileChanged(ActiveProfileChangedEvent evt) => _features?.OnActiveProfileChanged(evt);

    public override void OnActionStateChanged(ActionStateChangedEvent evt) => _features?.OnActionStateChanged(evt);

    public override void OnFsdConnected(FsdConnectedEvent evt) => _features?.OnFsdConnected(evt);

    public override void OnFsdDisconnected(FsdDisconnectedEvent evt) => _features?.OnFsdDisconnected(evt);

    public override void OnFsdConnectionModelUpdated(FsdConnectionModelUpdatedEvent evt) => _features?.OnFsdConnectionModelUpdated(evt);

    public override void OnCoordinationProposalReceived(CoordinationProposalReceivedEvent evt) => _features?.OnCoordinationProposalReceived(evt);

    public override void OnCoordinationProposalAnswered(CoordinationProposalAnsweredEvent evt) => _features?.OnCoordinationProposalAnswered(evt);

    public override void OnTimer(TimerEvent evt) => _features?.OnTimer(evt);

    public override void OnMenuItemClicked(MenuItemClickedEvent evt) => _features?.OnMenuItemClicked(evt);
}
