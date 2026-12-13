using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CoFranceLight.Tests.Fakes;
using CoFranceLight.TopBar;
using NeoRadar.PluginSdk.Rendering;
using Xunit;

namespace CoFranceLight.Tests.TopBar;

public sealed class TopBarRendererTests
{
    private static readonly Vector2 s_size = new(1600f, 900f);

    private readonly FakeDisplayApi _display = new() { Settings = BarFixtures.Settings() };
    private readonly FakeActionApi _actions = new();
    private readonly RecordingGraphics _graphics = new() { ScreenSize = s_size };
    private readonly TopBarRenderer _renderer;

    public TopBarRendererTests()
    {
        _renderer = new TopBarRenderer(new TopBarActions(_display, _actions));
        _renderer.Attach(_graphics);
        _renderer.Show(BarFixtures.State(settings: _display.Settings));
        _renderer.SetClock("12:00:00");
        Frame();
    }

    [Fact]
    public void AFrameWithNothingChanged_TouchesNothing()
    {
        _graphics.ResetMutations();

        Frame();

        Assert.Equal(0, _graphics.Mutations);
    }

    [Fact]
    public void ANewSecond_SetsOnlyTheChangedDigit_InBothOfItsCopies()
    {
        _graphics.ResetMutations();
        _renderer.SetClock("12:00:01");

        Frame();

        Assert.Equal(2, _graphics.Mutations);
        Assert.Equal(2, _graphics.LiveTexts().Count(t => t == "1") - 2);
    }

    [Fact]
    public void NewSettings_RebuildTheBarOnce()
    {
        int clears = _graphics.Clears;
        _renderer.Show(BarFixtures.State(settings: BarFixtures.Settings(upper: 145)));

        Frame();
        Frame();

        Assert.Equal(clears + 1, _graphics.Clears);
        Assert.Contains("145", _graphics.LiveTexts());
    }

    [Fact]
    public void APressBelowTheBar_HitsNothing_AndIsNotConsumed()
    {
        Assert.Null(_graphics.HitAt(new Vector2(800f, 400f)));
        Assert.False(_renderer.OnPointerPressed(PressAt(new Vector2(800f, 400f))));
    }

    [Fact]
    public void APressOnTheVfrButton_ShowsVfr_AndIsConsumed()
    {
        Assert.True(_renderer.OnPointerPressed(PressAt(CentreOf("VFR"))));

        Assert.Equal(["SetFilter Vfr True"], _display.Calls);
    }

    [Fact]
    public void APressOnTheBarItself_IsConsumed_SoItNeverReachesTheRadarBeneath()
    {
        Assert.True(_renderer.OnPointerPressed(PressAt(new Vector2(800f, 14f))));
        Assert.Empty(_display.Calls);
    }

    [Fact]
    public void AMenu_OpensOnItsTitle_RunsARow_AndAPressOutsideClosesItWithoutConsumingIt()
    {
        Assert.True(_renderer.OnPointerPressed(PressAt(CentreOf("Flight data"))));
        Frame();
        Assert.Equal(PopupKind.Menu, _renderer.Popup?.Kind);

        Assert.True(_renderer.OnPointerPressed(PressAt(CentreOf("Measure distance"))));
        Frame();
        Assert.Equal(["measureDistance"], _actions.Runs);
        Assert.Null(_renderer.Popup);

        _renderer.OnPointerPressed(PressAt(CentreOf("Tools")));
        Frame();
        Assert.False(_renderer.OnPointerPressed(PressAt(new Vector2(900f, 600f))));
        Frame();
        Assert.Null(_renderer.Popup);
        Assert.Null(_graphics.HitAt(new Vector2(900f, 600f)));
    }

    [Fact]
    public void WithAMenuOpen_HoveringAnotherTitle_OpensItsMenu()
    {
        _renderer.OnPointerPressed(PressAt(CentreOf("Setup")));
        Frame();

        _renderer.OnPointerMoved(MoveAt(CentreOf("Status")));
        Frame();

        Assert.Equal(new OpenPopup(PopupKind.Menu, 5), _renderer.Popup);
        Assert.Contains("About NeoRadar", _graphics.LiveTexts());
    }

    [Fact]
    public void AHover_ChangesOneColourIn_AndOneBackOut_WithoutARebuild()
    {
        int clears = _graphics.Clears;
        Vector2 setup = CentreOf("Setup");
        GraphicsObjectRef zone = _graphics.HitAt(setup)!.Value;
        RgbaColor before = _graphics.Live[zone];

        _graphics.ResetMutations();
        _renderer.OnPointerMoved(MoveAt(setup));
        Frame();
        Assert.Equal(1, _graphics.Mutations);
        Assert.Equal(BarColours.Hover, _graphics.Live[zone]);

        _renderer.OnPointerMoved(MoveAt(new Vector2(900f, 600f)));
        Frame();
        Assert.Equal(before, _graphics.Live[zone]);
        Assert.Equal(clears, _graphics.Clears);
    }

    [Fact]
    public void TheWheelOverTheUpperLevel_StepsIt_AndOverTheRadarIsNotConsumed()
    {
        Assert.True(_renderer.OnPointerWheel(WheelAt(CentreOf("245"), -1)));
        Assert.False(_renderer.OnPointerWheel(WheelAt(new Vector2(800f, 400f), -1)));

        Assert.Equal(["SetUpperLevel 235"], _display.Calls);
    }

    [Fact]
    public void AnOpenLevelList_TakesARowPress()
    {
        _renderer.OnPointerPressed(PressAt(CentreOf("245")));
        Frame();
        Assert.Equal(PopupKind.UpperLevel, _renderer.Popup?.Kind);

        Assert.True(_renderer.OnPointerPressed(PressAt(ListRow("255"))));
        Assert.Equal(["SetUpperLevel 255"], _display.Calls);
    }

    [Fact]
    public void TextAndIconsAreNeverAPressTarget()
    {
        foreach (GraphicsObjectRef r in _graphics.Texts.Keys.Concat(_graphics.Lines.Keys))
        {
            Assert.Contains(r, _graphics.NotHitTestable);
        }
    }

    private void Frame() => _renderer.OnFrameUpdate(_graphics, new FrameInfo(0.016, 1, null, s_size));

    private Vector2 CentreOf(string text)
    {
        foreach ((GraphicsObjectRef r, string t) in _graphics.Texts)
        {
            if (t == text && _graphics.Live.ContainsKey(r))
            {
                Rect box = _graphics.TextBoxes[r];
                return new Vector2(box.X + box.Width / 2f, box.Y + box.Height / 2f);
            }
        }

        throw new Xunit.Sdk.XunitException($"No text {text} on the bar: {string.Join(", ", _graphics.LiveTexts())}");
    }

    private Vector2 ListRow(string text)
    {
        foreach ((GraphicsObjectRef r, string t) in _graphics.Texts)
        {
            if (t == text && _graphics.Live.ContainsKey(r) && _graphics.TextBoxes[r].Y >= BarLayout.Height)
            {
                Rect box = _graphics.TextBoxes[r];
                return new Vector2(box.X + box.Width / 2f, box.Y + box.Height / 2f);
            }
        }

        throw new Xunit.Sdk.XunitException($"No list row {text}");
    }

    private PointerEvent PressAt(Vector2 point) => new(point, null, PointerButton.Left, KeyModifiers.None, 1, _graphics.HitAt(point));

    private PointerEvent MoveAt(Vector2 point) => new(point, null, PointerButton.None, KeyModifiers.None, 0, _graphics.HitAt(point));

    private PointerWheelEvent WheelAt(Vector2 point, int notches) => new(point, null, new Vector2(0f, notches), KeyModifiers.None, _graphics.HitAt(point));
}
