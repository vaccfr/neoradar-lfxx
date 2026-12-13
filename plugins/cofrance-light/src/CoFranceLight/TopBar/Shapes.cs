using System.Collections.Generic;
using System.Numerics;
using NeoRadar.PluginSdk.Rendering;

namespace CoFranceLight.TopBar;

/// <summary>The four primitives the bar is drawn with.</summary>
internal enum ShapeKind
{
    Fill,
    Stroke,
    Line,
    Text,
}

/// <summary>
/// One primitive. Only a shape with a <see cref="Target"/> takes presses; <see cref="Hover"/> is the colour it turns under
/// the pointer, so hovering costs one colour change.
/// </summary>
internal sealed record Shape(ShapeKind Kind, RgbaColor Colour)
{
    public Rect Bounds { get; init; }

    public IReadOnlyList<Vector2> Points { get; init; } = [];

    public float Width { get; init; } = 1f;

    public string Text { get; init; } = string.Empty;

    public float FontSize { get; init; } = BarLayout.FontSize;

    public TextAlign Align { get; init; } = TextAlign.Left;

    public BarTarget? Target { get; init; }

    public RgbaColor? Hover { get; init; }

    /// <summary>The clock character this text draws, 0 to 7, or -1.</summary>
    public int ClockCell { get; init; } = -1;
}

/// <summary>Collects shapes in drawing order, offset by an origin so an icon is written in its own box.</summary>
internal sealed class ShapeList
{
    private readonly List<Shape> _shapes;

    public ShapeList() : this([], Vector2.Zero)
    {
    }

    private ShapeList(List<Shape> shapes, Vector2 origin)
    {
        _shapes = shapes;
        Origin = origin;
    }

    public Vector2 Origin { get; }

    public IReadOnlyList<Shape> Shapes => _shapes;

    /// <summary>The same list, drawing from <paramref name="x"/>, <paramref name="y"/> in this one's coordinates.</summary>
    public ShapeList At(float x, float y) => new(_shapes, Origin + new Vector2(x, y));

    public Shape Fill(float x, float y, float width, float height, RgbaColor colour) =>
        Add(new Shape(ShapeKind.Fill, colour) { Bounds = Box(x, y, width, height) });

    public Shape Stroke(float x, float y, float width, float height, RgbaColor colour) =>
        Add(new Shape(ShapeKind.Stroke, colour) { Bounds = Box(x, y, width, height) });

    public Shape Line(RgbaColor colour, float width, params Vector2[] points)
    {
        Vector2[] moved = new Vector2[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            moved[i] = points[i] + Origin;
        }

        return Add(new Shape(ShapeKind.Line, colour) { Points = moved, Width = width });
    }

    public Shape Text(float x, float y, float width, float height, string text, RgbaColor colour, float fontSize, TextAlign align) =>
        Add(new Shape(ShapeKind.Text, colour) { Bounds = Box(x, y, width, height), Text = text, FontSize = fontSize, Align = align });

    /// <summary>A press target: a box drawn in <paramref name="colour"/> that turns <paramref name="hover"/> under the pointer.</summary>
    public Shape Zone(float x, float y, float width, float height, BarTarget target, RgbaColor colour, RgbaColor? hover) =>
        Add(new Shape(ShapeKind.Fill, colour) { Bounds = Box(x, y, width, height), Target = target, Hover = hover });

    public Shape Add(Shape shape)
    {
        _shapes.Add(shape);
        return shape;
    }

    private Rect Box(float x, float y, float width, float height) => new(Origin.X + x, Origin.Y + y, width, height);
}
