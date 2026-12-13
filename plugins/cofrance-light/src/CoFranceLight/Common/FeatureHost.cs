using System;
using System.Collections.Generic;
using NeoRadar.PluginSdk.Actions;
using NeoRadar.PluginSdk.Coordination;
using NeoRadar.PluginSdk.Display;
using NeoRadar.PluginSdk.Fsd;
using NeoRadar.PluginSdk.Logger;
using NeoRadar.PluginSdk.Menu;
using NeoRadar.PluginSdk.Settings;
using NeoRadar.PluginSdk.Timer;

namespace CoFranceLight.Common;

/// <summary>Runs every call into a feature inside its own try, so one feature's fault never reaches the client or the others.</summary>
internal sealed class FeatureHost
{
    private readonly ILoggerApi _logger;
    private readonly IReadOnlyList<IFeature> _features;
    private bool _initialized;

    public FeatureHost(ILoggerApi logger, IReadOnlyList<IFeature> features)
    {
        _logger = logger;
        _features = features;
    }

    public void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        Each(nameof(Initialize), f => f.Initialize());
    }

    // In reverse, so a feature shuts down before the ones it was built after.
    public void Shutdown()
    {
        if (!_initialized) return;
        _initialized = false;
        for (int i = _features.Count - 1; i >= 0; i--)
        {
            Run(_features[i], nameof(Shutdown), f => f.Shutdown());
        }
    }

    public void OnDisplaySettingsChanged(DisplaySettingsChangedEvent evt) => Each(nameof(OnDisplaySettingsChanged), f => f.OnDisplaySettingsChanged(evt));

    public void OnOpenProfilesChanged(OpenProfilesChangedEvent evt) => Each(nameof(OnOpenProfilesChanged), f => f.OnOpenProfilesChanged(evt));

    public void OnActiveProfileChanged(ActiveProfileChangedEvent evt) => Each(nameof(OnActiveProfileChanged), f => f.OnActiveProfileChanged(evt));

    public void OnActionStateChanged(ActionStateChangedEvent evt) => Each(nameof(OnActionStateChanged), f => f.OnActionStateChanged(evt));

    public void OnFsdConnected(FsdConnectedEvent evt) => Each(nameof(OnFsdConnected), f => f.OnFsdConnected(evt));

    public void OnFsdDisconnected(FsdDisconnectedEvent evt) => Each(nameof(OnFsdDisconnected), f => f.OnFsdDisconnected(evt));

    public void OnFsdConnectionModelUpdated(FsdConnectionModelUpdatedEvent evt) => Each(nameof(OnFsdConnectionModelUpdated), f => f.OnFsdConnectionModelUpdated(evt));

    public void OnCoordinationProposalReceived(CoordinationProposalReceivedEvent evt) =>
        Each(nameof(OnCoordinationProposalReceived), f => f.OnCoordinationProposalReceived(evt));

    public void OnCoordinationProposalAnswered(CoordinationProposalAnsweredEvent evt) =>
        Each(nameof(OnCoordinationProposalAnswered), f => f.OnCoordinationProposalAnswered(evt));

    public void OnTimer(TimerEvent evt) => Each(nameof(OnTimer), f => f.OnTimer(evt));

    public void OnMenuItemClicked(MenuItemClickedEvent evt) => Each(nameof(OnMenuItemClicked), f => f.OnMenuItemClicked(evt));

    private void Each(string call, Action<IFeature> work)
    {
        if (!_initialized) return;
        foreach (IFeature feature in _features)
        {
            Run(feature, call, work);
        }
    }

    private void Run(IFeature feature, string call, Action<IFeature> work)
    {
        try
        {
            work(feature);
        }
        catch (Exception ex)
        {
            _logger.Error($"{feature.Name}: {call} failed: {ex.GetType().Name}: {ex.Message}");
        }
    }
}
