using System;
using System.Collections.Generic;
using System.Linq;
using CoFranceLight.TopBar;
using NeoRadar.PluginSdk.Display;
using NeoRadar.PluginSdk.Rendering;
using Xunit;

namespace CoFranceLight.Tests.TopBar;

public sealed class BarLayoutTests
{
    private const float Width = 1600f;
    private const float ScreenHeight = 900f;

    [Fact]
    public void TheBar_SpansTheWidth_AndTheClockIsEightEqualCells_EachDrawnTwiceForBold()
    {
        BarScene scene = Build(BarFixtures.State());

        Shape background = Zones(scene, BarPart.Background).Single();
        Assert.Equal(new Rect(0f, 0f, Width, BarLayout.Height), background.Bounds);
        List<Shape> clock = scene.Shapes.Where(s => s.ClockCell >= 0).ToList();
        Assert.Equal(16, clock.Count);
        Assert.Equal("12:34:56", string.Concat(clock.Where((_, i) => i % 2 == 0).Select(s => s.Text)));
        Assert.Single(clock.Select(s => s.Bounds.Width).Distinct());
        Assert.Equal(0.6f, clock[1].Bounds.X - clock[0].Bounds.X, 3);
        Assert.All(clock, s => Assert.Equal(BarColours.Clock, s.Colour));
    }

    [Fact]
    public void TheMenus_Follow4FlightsOrder_AfterTheClock()
    {
        BarScene scene = Build(BarFixtures.State());

        List<Shape> titles = Zones(scene, BarPart.Menu);
        Assert.Equal(["Surveillance: Profile 0", "Setup", "OPSUP", "Flight data", "Tools", "Status"], scene.Menus.Select(m => m.Title));
        Assert.Equal(6, titles.Count);
        Assert.True(titles[0].Bounds.X > scene.Shapes.Where(s => s.ClockCell >= 0).Max(s => s.Bounds.Right));
        Assert.Equal(titles.OrderBy(t => t.Bounds.X), titles);
        Assert.All(titles, t => Assert.Equal(BarColours.Hover, t.Hover));
    }

    [Fact]
    public void TheRightGroup_ReadsAsTheGlobalMenu_AndEndsAtTheRightMargin()
    {
        BarScene scene = Build(BarFixtures.State());

        BarPart[] order =
        [
            BarPart.Position, BarPart.Coordinations, BarPart.Messages, BarPart.Filter, BarPart.LowerLevel, BarPart.UpperLevel,
            BarPart.Default, BarPart.SeeAll, BarPart.SpeedVector, BarPart.SpeedVectorDrop,
        ];
        List<float> lefts = order.Select(p => Zones(scene, p).Min(z => z.Bounds.X)).ToList();
        Assert.Equal(lefts.OrderBy(x => x), lefts);
        Assert.Equal(Width - BarLayout.RightMargin, Zones(scene, BarPart.SpeedVectorDrop).Single().Bounds.Right, 3);
        Assert.Equal(Width - BarLayout.RightMargin - BarLayout.RightGroupWidth, Zones(scene, BarPart.Position).Min(z => z.Bounds.X), 3);
        Assert.Equal([TrafficFilter.Vfr, TrafficFilter.Ground, TrafficFilter.Primary], Zones(scene, BarPart.Filter).Select(z => z.Target!.Filter));
    }

    [Fact]
    public void AShownFilter_DrawsItsIconBlue_AndAHiddenOneGrey()
    {
        BarScene scene = Build(BarFixtures.State(settings: BarFixtures.Settings()));

        Assert.DoesNotContain(ShapesOver(scene, TrafficFilter.Vfr), s => s.Colour == BarColours.ShownInk);
        Assert.Contains(ShapesOver(scene, TrafficFilter.Ground), s => s.Colour == BarColours.ShownInk);
        Assert.Contains(ShapesOver(scene, TrafficFilter.Primary), s => s.Colour == BarColours.ShownInk);
        Assert.Contains(ShapesOver(scene, TrafficFilter.Vfr), s => s.Kind == ShapeKind.Text && s.Text == "VFR");
    }

    [Fact]
    public void MenusThatDoNotFit_AreLeftOut_AndNeverReachTheRightGroup()
    {
        BarScene scene = BarLayout.Build(1100f, ScreenHeight, BarFixtures.State(), null, "12:34:56", BarFixtures.Measure);

        List<Shape> titles = Zones(scene, BarPart.Menu);
        float rightGroup = Zones(scene, BarPart.Position).Min(z => z.Bounds.X);
        Assert.InRange(titles.Count, 1, 5);
        Assert.All(titles, t => Assert.True(t.Bounds.Right < rightGroup));
    }

    [Fact]
    public void AnOpenMenu_HangsUnderItsTitle_OneRowPerEntry_TickingTheTogglesThatAreOn()
    {
        Dictionary<string, bool> toggles = new() { ["toggleQuickLook"] = true };
        BarScene scene = Build(BarFixtures.State(toggles: toggles), new OpenPopup(PopupKind.Menu, 5));

        Shape title = Zones(scene, BarPart.Menu)[5];
        Assert.Equal(BarColours.Current, title.Colour);
        Assert.Null(title.Hover);
        Shape panel = Zones(scene, BarPart.Panel).Single();
        Assert.Equal(title.Bounds.X, panel.Bounds.X);
        Assert.Equal(BarLayout.Height - 1f, panel.Bounds.Y);
        MenuDefinition status = scene.Menus[5];
        List<Shape> rows = Zones(scene, BarPart.MenuRow);
        Assert.Equal(status.Entries.Count(e => e.Kind != EntryKind.Separator), rows.Count);
        int quickLook = status.Entries.ToList().FindIndex(e => e.Reference == "toggleQuickLook");
        Shape row = rows.Single(r => r.Target!.Row == quickLook);
        Assert.Contains(scene.Shapes, s => s.Kind == ShapeKind.Line && s.Points.All(p => p.Y >= row.Bounds.Y && p.Y <= row.Bounds.Bottom));
        Assert.Equal(BarPart.Dismiss, scene.Shapes[0].Target!.Part);
    }

    [Fact]
    public void ASubmenu_OpensBesideItsRow_AndItsRowStaysLit()
    {
        BarScene scene = Build(BarFixtures.State(), new OpenPopup(PopupKind.Menu, 4, Submenu: 0));

        List<Shape> panels = Zones(scene, BarPart.Panel);
        Assert.Equal(2, panels.Count);
        List<Shape> children = Zones(scene, BarPart.MenuRow).Where(r => r.Target!.SubRow >= 0).ToList();
        Assert.Equal(["DEP", "ARR", "INBOUND"], children.Select(c => TextOver(scene, c)));
        Assert.All(children, c => Assert.True(c.Bounds.X >= panels[0].Bounds.Right - 1f));
        Assert.Equal(BarColours.Current, Zones(scene, BarPart.MenuRow).Single(r => r.Target is { Row: 0, SubRow: -1 }).Colour);
    }

    [Fact]
    public void ALongSubmenu_WrapsIntoColumns_InsteadOfLeavingTheScreen()
    {
        BarScene scene = BarLayout.Build(Width, 500f, BarFixtures.State(), new OpenPopup(PopupKind.Menu, 1, Submenu: 5), "12:34:56", BarFixtures.Measure);

        MenuEntry transition = scene.Menus[1].Entries[5];
        Assert.Equal(EntryKind.Submenu, transition.Kind);
        List<Shape> children = Zones(scene, BarPart.MenuRow).Where(r => r.Target!.SubRow >= 0).ToList();
        Assert.Equal(transition.Children.Count, children.Count);
        Assert.All(children, c => Assert.True(c.Bounds.Bottom <= 500f));
        Assert.True(children.Select(c => c.Bounds.X).Distinct().Count() > 1);
        Assert.All(children, c => Assert.True(c.Bounds.Right <= Width));
    }

    [Fact]
    public void AnOpenLevelList_HangsUnderItsHalf_MarksTheCurrentLevel_AndCatchesPressesElsewhere()
    {
        BarScene scene = Build(BarFixtures.State(), new OpenPopup(PopupKind.UpperLevel));

        Shape dismiss = scene.Shapes[0];
        Assert.Equal(new BarTarget(BarPart.Dismiss), dismiss.Target);
        Assert.Equal(new Rect(0f, 0f, Width, ScreenHeight), dismiss.Bounds);
        Shape upper = Zones(scene, BarPart.UpperLevel).Single();
        Assert.Equal(BarColours.Current, upper.Colour);
        List<Shape> items = Zones(scene, BarPart.ListItem);
        Assert.Equal(BarLayout.MostListRows, items.Count);
        Assert.Equal(BarColours.Current, items.Single(i => i.Target!.Value == 245).Colour);
        Assert.InRange(items[0].Bounds.X, upper.Bounds.X - 1f, upper.Bounds.X + 2f);
        Assert.True(scene.ListScroll > 0);
    }

    [Fact]
    public void TheSpeedVectorList_OffersBothUnits_AboveItsLengths()
    {
        BarScene scene = Build(BarFixtures.State(), new OpenPopup(PopupKind.SpeedVector));

        List<Shape> items = Zones(scene, BarPart.ListItem);
        Assert.Equal(SpeedVectorUnit.NauticalMiles, items[0].Target!.Unit);
        Assert.Equal(SpeedVectorUnit.Minutes, items[1].Target!.Unit);
        Assert.Equal(BarColours.Current, items[1].Colour);
        Assert.Equal(BarColours.Current, items.Single(i => i.Target!.Unit is null && i.Target.Value == 2).Colour);
        Assert.Contains("2 MIN", Texts(scene));
    }

    [Fact]
    public void WithNoProfileOpen_TheFieldsShowDashes_AndLightNothing()
    {
        BarScene scene = Build(BarFixtures.State() with { Settings = null });

        Assert.Contains("---", Texts(scene));
        Assert.Null(Zones(scene, BarPart.LowerLevel).Single().Hover);
        Assert.All(Zones(scene, BarPart.Filter), z => Assert.Null(z.Hover));
        Assert.Null(Zones(scene, BarPart.SpeedVector).Single().Hover);
    }

    [Fact]
    public void LiftedLevelFilters_ShowInTheAccent()
    {
        BarScene scene = Build(BarFixtures.State(settings: BarFixtures.Settings(cleared: true)));

        Assert.Equal(BarColours.Accent, scene.Shapes.Single(s => s.Kind == ShapeKind.Text && s.Text == "GND" && s.FontSize == 15f).Colour);
    }

    [Fact]
    public void Default_IsGreyedAtTheProfilesFirstLevels_AndLiveOnceTheyChange()
    {
        BarScene atDefault = Build(BarFixtures.State(defaults: new LevelPair(null, 245)));
        BarScene moved = Build(BarFixtures.State(defaults: new LevelPair(null, 195)));

        Assert.Null(Zones(atDefault, BarPart.Default).Single().Hover);
        Assert.Equal(BarColours.Muted, atDefault.Shapes.Single(s => s.Text == "Default").Colour);
        Assert.NotNull(Zones(moved, BarPart.Default).Single().Hover);
        Assert.Equal(BarColours.Text, moved.Shapes.Single(s => s.Text == "Default").Colour);
    }

    [Fact]
    public void ThePosition_ShowsTheModeAndOes_AndPendingCoordinationsTurnTheCounterOrange()
    {
        BarScene free = Build(BarFixtures.State());
        BarScene open = Build(BarFixtures.State() with { Connection = BarFixtures.Connection(), PendingCoordinations = 3 });

        Assert.Contains("FREE", Texts(free));
        Assert.Contains("1.  ---", Texts(free));
        Assert.Equal(BarColours.Muted, CounterText(free).Colour);
        Assert.Equal("0", CounterText(free).Text);
        Assert.Contains("APP", Texts(open));
        Assert.Contains("1.  LFPG_APP", Texts(open));
        Assert.Contains("2.  118.150", Texts(open));
        Assert.Contains(open.Shapes, s => s.Kind == ShapeKind.Fill && s.Colour == BarColours.Accent);
        Assert.Equal(BarColours.Text, CounterText(open).Colour);
        Assert.Equal("3", CounterText(open).Text);
    }

    [Fact]
    public void SeeAll_IsBlueWhileQuickLookIsOn()
    {
        BarScene off = Build(BarFixtures.State());
        BarScene on = Build(BarFixtures.State(toggles: new Dictionary<string, bool> { ["toggleQuickLook"] = true }));

        Shape zone = Zones(on, BarPart.SeeAll).Single();
        Assert.Contains(on.Shapes, s => s.Colour == BarColours.ShownInk && s.Bounds.X >= zone.Bounds.X && s.Bounds.X < zone.Bounds.X + zone.Bounds.Width);
        Assert.DoesNotContain(off.Shapes, s => s.Colour == BarColours.ShownInk && s.Bounds.X >= zone.Bounds.X && s.Bounds.X < zone.Bounds.X + zone.Bounds.Width);
    }

    [Fact]
    public void EveryShapeWithAHover_IsAPressTarget()
    {
        BarScene scene = Build(BarFixtures.State(), new OpenPopup(PopupKind.Menu, 0));

        Assert.All(scene.Shapes.Where(s => s.Hover is not null), s => Assert.NotNull(s.Target));
        Assert.All(scene.Shapes.Where(s => s.Kind == ShapeKind.Text), s => Assert.Null(s.Target));
    }

    private static BarScene Build(BarState state, OpenPopup? popup = null) =>
        BarLayout.Build(Width, ScreenHeight, state, popup, "12:34:56", BarFixtures.Measure);

    private static List<Shape> Zones(BarScene scene, BarPart part) => scene.Shapes.Where(s => s.Target?.Part == part).ToList();

    private static List<string> Texts(BarScene scene) => scene.Shapes.Where(s => s.Kind == ShapeKind.Text).Select(s => s.Text).ToList();

    private static Shape CounterText(BarScene scene)
    {
        Rect box = Zones(scene, BarPart.Coordinations).Single().Bounds;
        return scene.Shapes.Single(s => s.Kind == ShapeKind.Text && s.Bounds == box);
    }

    private static string TextOver(BarScene scene, Shape zone) =>
        scene.Shapes.First(s => s.Kind == ShapeKind.Text && s.Bounds.Y == zone.Bounds.Y && s.Bounds.X >= zone.Bounds.X && s.Bounds.X < zone.Bounds.Right).Text;

    // Everything drawn inside a filter button's box.
    private static List<Shape> ShapesOver(BarScene scene, TrafficFilter filter)
    {
        Rect box = Zones(scene, BarPart.Filter).Single(z => z.Target!.Filter == filter).Bounds;
        return scene.Shapes.Where(s => s.Target is null && Inside(s, box)).ToList();
    }

    private static bool Inside(Shape s, Rect box) => s.Kind == ShapeKind.Line
        ? s.Points.All(p => p.X >= box.X && p.X <= box.Right && p.Y >= box.Y && p.Y <= box.Bottom)
        : s.Bounds.X >= box.X && s.Bounds.Right <= box.Right + 0.01f && s.Bounds.Y >= box.Y && s.Bounds.Bottom <= box.Bottom + 0.01f;
}
