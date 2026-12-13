using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using NeoRadar.PluginSdk.Rendering;

namespace CoFranceLight.TopBar;

/// <summary>
/// Draws the Global Menu. Events and input write the state, the clock, the popup and the hovered target from any thread and
/// ask for a frame; the frame rebuilds the scene only when the state, the popup or the size changed, and otherwise sets at
/// most the clock characters that changed and two colours for a hover.
/// </summary>
internal sealed class TopBarRenderer : IPluginScreenRenderer
{
    private readonly TopBarActions _actions;
    private BarState _state = BarState.Empty;
    private string _clock = string.Empty;
    private int _stateVersion;
    private OpenPopup? _popup;
    private int _popupVersion;
    private BarTarget? _hovered;
    private Drawn _drawn = Drawn.Nothing;
    private IPluginGraphics? _graphics;

    // Render thread only.
    private readonly GraphicsObjectRef[] _clockCells = new GraphicsObjectRef[16];
    private readonly Dictionary<BarTarget, (GraphicsObjectRef Ref, RgbaColor Normal, RgbaColor Hover)> _hoverable = [];
    private int _drawnState = -1;
    private int _drawnPopup = -1;
    private Vector2 _drawnSize;
    private string _drawnClock = string.Empty;
    private BarTarget? _drawnHover;
    private bool _measuredByEstimate;

    public TopBarRenderer(TopBarActions actions)
    {
        _actions = actions;
    }

    public BarState State => Volatile.Read(ref _state);

    public OpenPopup? Popup => Volatile.Read(ref _popup);

    /// <summary>Takes the screen's graphics, so a change from another thread can ask for a frame.</summary>
    public void Attach(IPluginGraphics? graphics) => Volatile.Write(ref _graphics, graphics);

    public void Show(BarState state)
    {
        Volatile.Write(ref _state, state);
        Interlocked.Increment(ref _stateVersion);
        RequestRedraw();
    }

    public void SetClock(string clock)
    {
        Volatile.Write(ref _clock, clock);
        RequestRedraw();
    }

    public void OnFrameUpdate(IPluginGraphics g, FrameInfo info)
    {
        int stateVersion = Volatile.Read(ref _stateVersion);
        int popupVersion = Volatile.Read(ref _popupVersion);
        string clock = Volatile.Read(ref _clock);
        if (stateVersion != _drawnState || popupVersion != _drawnPopup || info.ScreenSize != _drawnSize || _measuredByEstimate)
        {
            Rebuild(g, info.ScreenSize, Volatile.Read(ref _state), Volatile.Read(ref _popup), clock);
            _drawnState = stateVersion;
            _drawnPopup = popupVersion;
            _drawnSize = info.ScreenSize;
        }
        else if (!ReferenceEquals(clock, _drawnClock))
        {
            SetClockCells(g, clock);
        }

        ApplyHover(g, Volatile.Read(ref _hovered));
    }

    public bool OnPointerPressed(PointerEvent e)
    {
        if (e.Button != PointerButton.Left || TargetOf(e.Hit) is not BarTarget target) return false;

        Drawn drawn = Volatile.Read(ref _drawn);
        BarInput input = _actions.Press(target, State, Popup, drawn.Menus);
        SetPopup(input.Popup);
        return input.Consumed;
    }

    public void OnPointerMoved(PointerEvent e)
    {
        BarTarget? target = TargetOf(e.Hit);
        if (target != Volatile.Read(ref _hovered))
        {
            Volatile.Write(ref _hovered, target);
            RequestRedraw();
        }

        SetPopup(TopBarActions.Hover(target, Popup, Volatile.Read(ref _drawn).Menus));
    }

    public bool OnPointerWheel(PointerWheelEvent e)
    {
        if (TargetOf(e.Hit) is not BarTarget target) return false;

        Drawn drawn = Volatile.Read(ref _drawn);
        BarInput input = _actions.Wheel(target, State, Popup, Math.Sign(e.Delta.Y), drawn.ListScroll);
        SetPopup(input.Popup);
        return input.Consumed;
    }

    private BarTarget? TargetOf(GraphicsObjectRef? hit) =>
        hit is GraphicsObjectRef r && Volatile.Read(ref _drawn).Targets.TryGetValue(r, out BarTarget? target) ? target : null;

    private void SetPopup(OpenPopup? popup)
    {
        if (popup == Volatile.Read(ref _popup)) return;

        Volatile.Write(ref _popup, popup);
        Interlocked.Increment(ref _popupVersion);
        RequestRedraw();
    }

    private void RequestRedraw() => Volatile.Read(ref _graphics)?.RequestRedraw();

    private void Rebuild(IPluginGraphics g, Vector2 size, BarState state, OpenPopup? popup, string clock)
    {
        g.Clear();
        _hoverable.Clear();
        Array.Fill(_clockCells, GraphicsObjectRef.Invalid);
        _drawnHover = null;

        bool estimated = false;
        BarScene scene = BarLayout.Build(size.X, size.Y, state, popup, clock, (text, fontSize) =>
        {
            float width = g.MeasureScreenText(text, fontSize).X;
            if (width > 0f) return width;

            // The client measures nothing until its font is ready; a rough width stands in, and the next frame measures again.
            estimated = true;
            return text.Length * fontSize * 0.6f;
        });
        _measuredByEstimate = estimated;

        Dictionary<GraphicsObjectRef, BarTarget> targets = [];
        int clockCopies = 0;
        foreach (Shape shape in scene.Shapes)
        {
            GraphicsObjectRef r = Draw(g, shape);
            if (shape.Target is BarTarget target)
            {
                targets[r] = target;
                if (shape.Hover is RgbaColor hover) _hoverable.TryAdd(target, (r, shape.Colour, hover));
            }
            else
            {
                g.SetHitTestVisible(r, false);
            }

            if (shape.ClockCell >= 0 && clockCopies < _clockCells.Length) _clockCells[clockCopies++] = r;
        }

        Volatile.Write(ref _drawn, new Drawn(targets, scene.Menus, scene.ListScroll));
        _drawnClock = clock;
    }

    private static GraphicsObjectRef Draw(IPluginGraphics g, Shape shape) => shape.Kind switch
    {
        ShapeKind.Fill => g.AddScreenRect(shape.Bounds, shape.Colour),
        ShapeKind.Stroke => g.AddScreenStrokeRect(shape.Bounds, shape.Colour, shape.Width),
        ShapeKind.Line => g.AddScreenLine(shape.Points, shape.Colour, shape.Width),
        _ => g.AddScreenTextInRect(shape.Bounds, shape.Text, shape.Colour, shape.FontSize, shape.Align),
    };

    // Each character is drawn twice (the bold copy), in cell order, so cell i is refs 2i and 2i+1.
    private void SetClockCells(IPluginGraphics g, string clock)
    {
        for (int i = 0; i < _clockCells.Length / 2; i++)
        {
            char now = i < clock.Length ? clock[i] : ' ';
            char was = i < _drawnClock.Length ? _drawnClock[i] : ' ';
            if (now == was) continue;

            string glyph = now.ToString();
            g.SetText(_clockCells[2 * i], glyph);
            g.SetText(_clockCells[2 * i + 1], glyph);
        }

        _drawnClock = clock;
    }

    private void ApplyHover(IPluginGraphics g, BarTarget? hovered)
    {
        if (hovered == _drawnHover) return;

        if (_drawnHover is BarTarget old && _hoverable.TryGetValue(old, out (GraphicsObjectRef Ref, RgbaColor Normal, RgbaColor Hover) was))
        {
            g.SetColor(was.Ref, was.Normal);
        }

        if (hovered is BarTarget now && _hoverable.TryGetValue(now, out (GraphicsObjectRef Ref, RgbaColor Normal, RgbaColor Hover) zone))
        {
            g.SetColor(zone.Ref, zone.Hover);
        }

        _drawnHover = hovered;
    }

    /// <summary>What the last frame drew, published whole for the input threads.</summary>
    private sealed record Drawn(IReadOnlyDictionary<GraphicsObjectRef, BarTarget> Targets, IReadOnlyList<MenuDefinition> Menus, int ListScroll)
    {
        public static Drawn Nothing { get; } = new(new Dictionary<GraphicsObjectRef, BarTarget>(), [], -1);
    }
}
