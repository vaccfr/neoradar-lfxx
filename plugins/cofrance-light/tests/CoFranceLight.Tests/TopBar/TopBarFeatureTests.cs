using System;
using CoFranceLight.Tests.Fakes;
using CoFranceLight.TopBar;
using NeoRadar.PluginSdk.Actions;
using NeoRadar.PluginSdk.Coordination;
using NeoRadar.PluginSdk.Display;
using NeoRadar.PluginSdk.Fsd;
using NeoRadar.PluginSdk.Logger;
using NeoRadar.PluginSdk.Menu;
using NeoRadar.PluginSdk.Rendering;
using NeoRadar.PluginSdk.Settings;
using NeoRadar.PluginSdk.Timer;
using Xunit;

namespace CoFranceLight.Tests.TopBar;

public sealed class TopBarFeatureTests
{
    private readonly FakeCoreApi _core = new();
    private readonly FakeTimeProvider _time = new() { Now = new DateTimeOffset(2026, 12, 13, 21, 4, 5, TimeSpan.FromHours(1)) };

    public TopBarFeatureTests()
    {
        _core.DisplayFake.Settings = BarFixtures.Settings();
        _core.DisplayFake.OpenProfiles.AddRange(BarFixtures.Profiles(2));
        _core.ActionsFake.Actions.AddRange(BarFixtures.Actions());
    }

    [Fact]
    public void Initialize_RegistersAHiddenFromTheListMainScreen_AboveTheClientLayers_AndAMenuEntry()
    {
        TopBarFeature feature = Start();

        ScreenDefinition definition = _core.RenderingFake.Interface.Screens[feature.Screen].Definition;
        Assert.Equal(ScreenScope.MainScreen, definition.Scope);
        Assert.Equal(TopBarFeature.ZOrder, definition.ZOrder);
        Assert.False(definition.ShowInList);
        Assert.True(_core.RenderingFake.Interface.Enabled[feature.Screen]);
        MenuItemDefinition entry = _core.MenuFake.Items[feature.MenuId];
        Assert.True(entry.Checkable);
        Assert.True(entry.Checked);
        Assert.Empty(_core.LoggerFake.Lines);
    }

    [Fact]
    public void TheMenuEntry_HidesTheBar_AndTheChoiceIsKeptForTheNextLoad()
    {
        TopBarFeature feature = Start();

        feature.OnMenuItemClicked(new MenuItemClickedEvent(feature.MenuId, false));

        Assert.False(_core.RenderingFake.Interface.Enabled[feature.Screen]);
        Assert.Equal("false", _core.SettingsFake.Global[TopBarFeature.ShownSetting]);
        feature.Shutdown();

        TopBarFeature reloaded = Start();
        Assert.False(_core.RenderingFake.Interface.Enabled[reloaded.Screen]);
        Assert.False(_core.MenuFake.Items[reloaded.MenuId].Checked);
    }

    [Fact]
    public void EachEventThatMayChangeTheBar_ReadsTheClientAgain()
    {
        TopBarFeature feature = Start();

        _core.DisplayFake.Settings = BarFixtures.Settings(upper: 95);
        feature.OnDisplaySettingsChanged(new DisplaySettingsChangedEvent("x"));
        Assert.Equal(95, feature.Renderer!.State.Settings!.UpperLevel);

        _core.DisplayFake.OpenProfiles.AddRange(BarFixtures.Profiles(1));
        feature.OnOpenProfilesChanged(new OpenProfilesChangedEvent(3));
        Assert.Equal(3, feature.Renderer.State.Profiles.Count);

        _core.ActionsFake.Toggles[TopBarActions.QuickLookAction] = true;
        _core.ActionsFake.Toggles["toggleList:ARR"] = true;
        feature.OnActionStateChanged(new ActionStateChangedEvent("toggleQuickLook"));
        Assert.True(feature.Renderer.State.IsOn(TopBarActions.QuickLookAction));
        Assert.True(feature.Renderer.State.IsOn("toggleList:ARR"));
        Assert.False(feature.Renderer.State.IsOn("toggleList:DEP"));

        _core.FsdFake.Connection = BarFixtures.Connection();
        feature.OnFsdConnected(new FsdConnectedEvent("LFPG_APP", "server", 5));
        Assert.Equal("LFPG_APP", feature.Renderer.State.Connection!.Callsign);

        _core.DisplayFake.Settings = null;
        feature.OnActiveProfileChanged(new ActiveProfileChangedEvent(null));
        Assert.Null(feature.Renderer.State.Settings);
    }

    [Fact]
    public void Default_IsTheLevelsAProfileHadWhenFirstSeen_NotWhereTheyWereMovedTo()
    {
        TopBarFeature feature = Start();

        _core.DisplayFake.Settings = BarFixtures.Settings(lower: 55, upper: 195);
        feature.OnDisplaySettingsChanged(new DisplaySettingsChangedEvent("Profile 0"));

        Assert.Equal(new LevelPair(null, 245), feature.Renderer!.State.DefaultLevels);
        Assert.True(feature.Renderer.State.CanRestoreLevels);
    }

    [Fact]
    public void LevelsLiftedByATemporaryClear_AreNeverTakenAsTheDefault()
    {
        _core.DisplayFake.Settings = BarFixtures.Settings(lower: 55, cleared: true);
        TopBarFeature feature = Start();
        Assert.Null(feature.Renderer!.State.DefaultLevels);

        _core.DisplayFake.Settings = BarFixtures.Settings(lower: 35);
        feature.OnDisplaySettingsChanged(new DisplaySettingsChangedEvent("Profile 0"));

        Assert.Equal(new LevelPair(35, 245), feature.Renderer.State.DefaultLevels);
    }

    [Fact]
    public void AReceivedCoordination_CountsUntilItIsAnswered_ReadAgainEachSecond()
    {
        TopBarFeature feature = Start();
        CoordinationProposal proposal = new()
        {
            Callsign = "AFR123",
            ProposalIdentifier = "1",
            ProposedBy = "LFFF_CTR",
            Status = CoordinationProposalStatus.Proposed,
        };
        _core.CoordinationFake.Proposals["AFR123"] = [proposal];

        feature.OnCoordinationProposalReceived(new CoordinationProposalReceivedEvent(proposal));
        Assert.Equal(1, feature.Renderer!.State.PendingCoordinations);

        _core.CoordinationFake.Proposals["AFR123"] = [];
        feature.OnTimer(new TimerEvent(1));
        Assert.Equal(0, feature.Renderer.State.PendingCoordinations);
    }

    [Fact]
    public void TheClock_IsUtc_WithSeconds_AndNoZ()
    {
        Assert.Equal("20:04:05", TopBarFeature.FormatClock(_time.Now));
    }

    [Fact]
    public void Shutdown_LeavesNoScreenOrMenuEntry()
    {
        TopBarFeature feature = Start();

        feature.Shutdown();

        Assert.Empty(_core.RenderingFake.Interface.Screens);
        Assert.Empty(_core.MenuFake.Items);
        Assert.DoesNotContain(_core.LoggerFake.Lines, l => l.Level <= LogLevel.Warning);
    }

    [Fact]
    public void ATimerBeat_RedrawsTheClock()
    {
        TopBarFeature feature = Start();
        int before = _core.RenderingFake.Interface.GraphicsFake.RedrawRequests;

        feature.OnTimer(new TimerEvent(1));

        Assert.Equal(before + 1, _core.RenderingFake.Interface.GraphicsFake.RedrawRequests);
    }

    private TopBarFeature Start()
    {
        TopBarFeature feature = new(_core, _time);
        feature.Initialize();
        return feature;
    }
}
