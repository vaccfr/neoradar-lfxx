using System.Collections.Generic;
using CoFranceLight.Tests.Fakes;
using CoFranceLight.TopBar;
using NeoRadar.PluginSdk.Display;
using Xunit;

namespace CoFranceLight.Tests.TopBar;

public sealed class TopBarActionsTests
{
    private readonly FakeDisplayApi _display = new();
    private readonly FakeActionApi _client = new();
    private readonly TopBarActions _actions;
    private readonly BarState _state = BarFixtures.State();
    private readonly IReadOnlyList<MenuDefinition> _menus;

    public TopBarActionsTests()
    {
        _actions = new TopBarActions(_display, _client);
        _menus = MenuCatalogue.Build(_state);
    }

    [Fact]
    public void AFilterPress_FlipsThatFilter()
    {
        BarInput input = Press(new BarTarget(BarPart.Filter, Filter: TrafficFilter.Vfr));

        Assert.True(input.Consumed);
        Assert.Equal(["SetFilter Vfr True"], _display.Calls);
    }

    [Fact]
    public void AMenuTitle_OpensItsMenu_AndASecondPressClosesIt()
    {
        BarInput open = Press(new BarTarget(BarPart.Menu, Menu: 2));
        BarInput closed = Press(new BarTarget(BarPart.Menu, Menu: 2), open.Popup);

        Assert.Equal(new OpenPopup(PopupKind.Menu, 2), open.Popup);
        Assert.Null(closed.Popup);
        Assert.True(closed.Consumed);
    }

    [Fact]
    public void AnActionRow_RunsItsAction_AndClosesTheMenu()
    {
        int row = IndexOf(3, "measureDistance");

        BarInput input = Press(new BarTarget(BarPart.MenuRow, Menu: 3, Row: row), new OpenPopup(PopupKind.Menu, 3));

        Assert.Equal(["measureDistance"], _client.Runs);
        Assert.Null(input.Popup);
    }

    [Fact]
    public void ASubmenuRow_OpensItsSubmenu_AndAChildRunsItsArgument()
    {
        BarInput opened = Press(new BarTarget(BarPart.MenuRow, Menu: 4, Row: 0), new OpenPopup(PopupKind.Menu, 4));
        BarInput ran = Press(new BarTarget(BarPart.MenuRow, Menu: 4, Row: 0, SubRow: 1), opened.Popup);

        Assert.Equal(new OpenPopup(PopupKind.Menu, 4, 0), opened.Popup);
        Assert.Equal(["toggleList:ARR"], _client.Runs);
        Assert.Null(ran.Popup);
    }

    [Fact]
    public void AProfileRow_SelectsThatProfile_UnlessItIsActive()
    {
        Press(new BarTarget(BarPart.MenuRow, Menu: 0, Row: 0), new OpenPopup(PopupKind.Menu, 0));
        Press(new BarTarget(BarPart.MenuRow, Menu: 0, Row: 2), new OpenPopup(PopupKind.Menu, 0));

        Assert.Equal(["SelectProfile Profile 2"], _display.Calls);
    }

    [Fact]
    public void ATransitionAltitudeRow_SetsIt()
    {
        MenuEntry submenu = _menus[1].Entries[5];
        int row = -1;
        for (int i = 0; i < submenu.Children.Count; i++)
        {
            if (submenu.Children[i].Value == 6000) row = i;
        }

        Press(new BarTarget(BarPart.MenuRow, Menu: 1, Row: 5, SubRow: row), new OpenPopup(PopupKind.Menu, 1, 5));

        Assert.Equal(["SetTransitionAltitude 6000"], _display.Calls);
    }

    [Fact]
    public void WithAMenuOpen_HoveringAnotherTitleOpensIt_AndASubmenuRowOpensItsSubmenu()
    {
        OpenPopup open = new(PopupKind.Menu, 2);

        Assert.Equal(new OpenPopup(PopupKind.Menu, 4), TopBarActions.Hover(new BarTarget(BarPart.Menu, Menu: 4), open, _menus));
        Assert.Equal(new OpenPopup(PopupKind.Menu, 4, 0), TopBarActions.Hover(new BarTarget(BarPart.MenuRow, Menu: 4, Row: 0), new OpenPopup(PopupKind.Menu, 4), _menus));
        Assert.Equal(new OpenPopup(PopupKind.Menu, 4), TopBarActions.Hover(new BarTarget(BarPart.MenuRow, Menu: 4, Row: 1), new OpenPopup(PopupKind.Menu, 4, 0), _menus));
        Assert.Null(TopBarActions.Hover(new BarTarget(BarPart.Menu, Menu: 4), null, _menus));
    }

    [Fact]
    public void SeeAll_RunsQuickLook_AndTheEnvelopeTheChat()
    {
        Press(new BarTarget(BarPart.SeeAll));
        Press(new BarTarget(BarPart.Messages));
        Press(new BarTarget(BarPart.Position));

        Assert.Equal(["toggleQuickLook", "toggleChat", "toggleConnectWindow"], _client.Runs);
    }

    [Fact]
    public void Default_RestoresTheProfilesFirstLevels_OnlyWhenTheyChanged()
    {
        BarState moved = BarFixtures.State(defaults: new LevelPair(15, 195));
        BarState still = BarFixtures.State(defaults: new LevelPair(null, 245));

        _actions.Press(new BarTarget(BarPart.Default), still, null, _menus);
        _actions.Press(new BarTarget(BarPart.Default), moved, null, _menus);

        Assert.Equal(["SetLowerLevel 15", "SetUpperLevel 195"], _display.Calls);
    }

    [Fact]
    public void ALevelHalf_OpensItsList_AndARowSetsIt()
    {
        BarInput open = Press(new BarTarget(BarPart.LowerLevel));
        BarInput chosen = Press(new BarTarget(BarPart.ListItem, Value: 55), open.Popup);

        Assert.Equal(new OpenPopup(PopupKind.LowerLevel), open.Popup);
        Assert.Null(chosen.Popup);
        Assert.Equal(["SetLowerLevel 55"], _display.Calls);
    }

    [Fact]
    public void TheSpeedVectorList_SetsALength_OrSwapsTheUnitKeepingTheLength()
    {
        BarInput open = Press(new BarTarget(BarPart.SpeedVectorDrop));
        Press(new BarTarget(BarPart.ListItem, Unit: SpeedVectorUnit.NauticalMiles), open.Popup);
        Press(new BarTarget(BarPart.ListItem, Unit: SpeedVectorUnit.Minutes), open.Popup);
        Press(new BarTarget(BarPart.ListItem, Value: 5), open.Popup);

        Assert.Equal(new OpenPopup(PopupKind.SpeedVector), open.Popup);
        Assert.Equal(["SetSpeedVector NauticalMiles 2", "SetSpeedVector Minutes 5"], _display.Calls);
    }

    [Fact]
    public void APressOutsideTheBarAndItsPopup_ClosesIt_AndIsNotConsumed()
    {
        BarInput input = Press(new BarTarget(BarPart.Dismiss), new OpenPopup(PopupKind.Menu, 1));

        Assert.False(input.Consumed);
        Assert.Null(input.Popup);
    }

    [Fact]
    public void TheWheel_StepsALevelHalf_AndTheSpeedVector_By1000FtAndOne()
    {
        _actions.Wheel(new BarTarget(BarPart.UpperLevel), _state, null, +1, -1);
        _actions.Wheel(new BarTarget(BarPart.LowerLevel), _state, null, +1, -1);
        _actions.Wheel(new BarTarget(BarPart.SpeedVector), _state, null, -1, -1);

        Assert.Equal(["SetUpperLevel 255", "SetLowerLevel 5", "SetSpeedVector Minutes 1"], _display.Calls);
    }

    [Fact]
    public void TheWheelOnAList_Scrolls_AndOutsideItIsNotConsumed()
    {
        OpenPopup open = new(PopupKind.UpperLevel);

        BarInput scrolled = _actions.Wheel(new BarTarget(BarPart.ListItem, Value: 245), _state, open, -1, 10);
        BarInput outside = _actions.Wheel(new BarTarget(BarPart.Dismiss), _state, open, -1, 10);

        Assert.Equal(open with { Scroll = 11 }, scrolled.Popup);
        Assert.False(outside.Consumed);
        Assert.Empty(_display.Calls);
    }

    [Fact]
    public void WithNoProfileOpen_TheFieldsAndFiltersCallNothing()
    {
        BarState empty = _state with { Settings = null };

        _actions.Press(new BarTarget(BarPart.Filter), empty, null, _menus);
        BarInput field = _actions.Press(new BarTarget(BarPart.UpperLevel), empty, null, _menus);
        _actions.Wheel(new BarTarget(BarPart.LowerLevel), empty, null, 1, -1);

        Assert.Null(field.Popup);
        Assert.Empty(_display.Calls);
    }

    private BarInput Press(BarTarget target, OpenPopup? popup = null) => _actions.Press(target, _state, popup, _menus);

    private int IndexOf(int menu, string reference)
    {
        for (int i = 0; i < _menus[menu].Entries.Count; i++)
        {
            if (_menus[menu].Entries[i].Reference == reference) return i;
        }

        throw new Xunit.Sdk.XunitException($"{reference} is not in menu {menu}");
    }
}
