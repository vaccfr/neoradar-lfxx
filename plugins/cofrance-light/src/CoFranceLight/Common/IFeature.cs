using NeoRadar.PluginSdk.Actions;
using NeoRadar.PluginSdk.Coordination;
using NeoRadar.PluginSdk.Display;
using NeoRadar.PluginSdk.Fsd;
using NeoRadar.PluginSdk.Menu;
using NeoRadar.PluginSdk.Settings;
using NeoRadar.PluginSdk.Timer;

namespace CoFranceLight.Common;

/// <summary>One part of the plugin; it hears only the events it overrides.</summary>
internal interface IFeature
{
    string Name { get; }

    void Initialize();

    void Shutdown();

    void OnDisplaySettingsChanged(DisplaySettingsChangedEvent evt) { }

    void OnOpenProfilesChanged(OpenProfilesChangedEvent evt) { }

    void OnActiveProfileChanged(ActiveProfileChangedEvent evt) { }

    void OnActionStateChanged(ActionStateChangedEvent evt) { }

    void OnFsdConnected(FsdConnectedEvent evt) { }

    void OnFsdDisconnected(FsdDisconnectedEvent evt) { }

    void OnFsdConnectionModelUpdated(FsdConnectionModelUpdatedEvent evt) { }

    void OnCoordinationProposalReceived(CoordinationProposalReceivedEvent evt) { }

    void OnCoordinationProposalAnswered(CoordinationProposalAnsweredEvent evt) { }

    void OnTimer(TimerEvent evt) { }

    void OnMenuItemClicked(MenuItemClickedEvent evt) { }
}
