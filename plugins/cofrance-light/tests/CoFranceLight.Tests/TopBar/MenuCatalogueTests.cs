using System.Collections.Generic;
using System.Linq;
using CoFranceLight.TopBar;
using NeoRadar.PluginSdk.Actions;
using Xunit;

namespace CoFranceLight.Tests.TopBar;

public sealed class MenuCatalogueTests
{
    [Fact]
    public void EveryCuratedAction_IsInTheClientsCatalogue()
    {
        IReadOnlyList<MenuDefinition> menus = MenuCatalogue.Build(BarFixtures.State());

        IEnumerable<string> names = All(menus).Where(e => e.Reference is not null).Select(e => e.Reference!.Split(':')[0]);
        Assert.All(names, n => Assert.Contains(n, BarFixtures.ActionNames()));
        Assert.Equal(31, All(menus).Count(e => e.Kind == EntryKind.Action && !e.Reference!.Contains(':')));
    }

    [Fact]
    public void AnActionTheClientLacks_IsLeftOut_WithTheSeparatorItWouldStrand()
    {
        BarState state = BarFixtures.State() with
        {
            Actions = BarFixtures.Actions().Where(a => a.Name is not ("openInset" or "closeAllInsets")).ToList(),
        };

        MenuDefinition surveillance = MenuCatalogue.Build(state)[0];

        Assert.NotEqual(EntryKind.Separator, surveillance.Entries[^1].Kind);
        Assert.DoesNotContain(surveillance.Entries, e => e.Reference == "openInset");
    }

    [Fact]
    public void TheSurveillanceMenu_IsTitledWithTheActiveProfile_AndListsTheOpenOnesFirst()
    {
        MenuDefinition surveillance = MenuCatalogue.Build(BarFixtures.State(profiles: 2))[0];

        Assert.Equal("Surveillance: Profile 0", surveillance.Title);
        Assert.Equal([EntryKind.Profile, EntryKind.Profile, EntryKind.Separator], surveillance.Entries.Take(3).Select(e => e.Kind));
        Assert.True(surveillance.Entries[0].On);
        Assert.False(surveillance.Entries[1].On);
    }

    [Fact]
    public void AToggleRow_CarriesItsState_AndAnArgumentSubmenuOneRowPerArgument()
    {
        Dictionary<string, bool> toggles = new() { ["toggleList:ARR"] = true, ["toggleTimer"] = true };
        MenuDefinition tools = MenuCatalogue.Build(BarFixtures.State(toggles: toggles))[4];

        MenuEntry lists = tools.Entries[0];
        Assert.Equal(EntryKind.Submenu, lists.Kind);
        Assert.Equal(["toggleList:DEP", "toggleList:ARR", "toggleList:INBOUND"], lists.Children.Select(c => c.Reference));
        Assert.Equal([false, true, false], lists.Children.Select(c => c.On));
        Assert.True(tools.Entries.Single(e => e.Reference == "toggleTimer").On);
        Assert.False(tools.Entries.Single(e => e.Reference == "toggleChat").On);
    }

    [Fact]
    public void AnActionWithNoArgumentsNow_GivesNoEmptySubmenu()
    {
        BarState state = BarFixtures.State() with
        {
            Actions = BarFixtures.Actions().Select(a => a.Name == "toggleList" ? a with { Arguments = [] } : a).ToList(),
        };

        Assert.DoesNotContain(MenuCatalogue.Build(state)[4].Entries, e => e.Kind == EntryKind.Submenu);
    }

    [Fact]
    public void TheTransitionAltitudes_AreASetupSubmenu_TickingTheCurrentOne()
    {
        MenuEntry transition = MenuCatalogue.Build(BarFixtures.State())[1].Entries.Single(e => e.Kind == EntryKind.Submenu);

        Assert.Equal("Transition altitude (050)", transition.Label);
        Assert.Equal(49, transition.Children.Count);
        Assert.Equal(5000, transition.Children.Single(c => c.On).Value);
    }

    [Fact]
    public void WithNoActionsYet_EveryMenuIsStillTitled()
    {
        IReadOnlyList<MenuDefinition> menus = MenuCatalogue.Build(BarFixtures.State() with { Actions = new List<ClientAction>(), Profiles = [] });

        Assert.Equal(6, menus.Count);
        Assert.Equal("Surveillance: Profile 0", menus[0].Title);
        Assert.Empty(menus[2].Entries);
    }

    private static IEnumerable<MenuEntry> All(IReadOnlyList<MenuDefinition> menus) =>
        menus.SelectMany(m => m.Entries).SelectMany(e => e.Children.Count > 0 ? e.Children : [e]);
}
