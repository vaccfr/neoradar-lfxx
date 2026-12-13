using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CoFranceLight.TopBar;
using NeoRadar.PluginSdk.Rendering;
using Xunit;

namespace CoFranceLight.Tests.TopBar;

public sealed class IconsTests
{
    public static TheoryData<string> AllIcons => new() { "vfr", "ground", "primary", "person", "envelope", "eye", "chevron", "arrow", "tick" };

    [Theory]
    [MemberData(nameof(AllIcons))]
    public void AnIcon_StaysInItsBox_FromTheOriginItIsGiven(string icon)
    {
        ShapeList list = new();
        (float width, float height) = Draw(list.At(100f, 40f), icon);

        Assert.NotEmpty(list.Shapes);
        foreach (Shape s in list.Shapes)
        {
            foreach (Vector2 p in Corners(s))
            {
                Assert.InRange(p.X, 100f - 0.01f, 100f + width + 0.01f);
                Assert.InRange(p.Y, 40f - 0.01f, 40f + height + 0.01f);
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllIcons))]
    public void FillsSitOnWholePixels_AndThinStrokesOnHalfPixels(string icon)
    {
        ShapeList list = new();
        Draw(list.At(10f, 2f), icon);

        foreach (Shape s in list.Shapes)
        {
            if (s.Kind == ShapeKind.Fill)
            {
                Assert.True(IsWhole(s.Bounds.X) && IsWhole(s.Bounds.Y) && IsWhole(s.Bounds.Width) && IsWhole(s.Bounds.Height), $"{icon} fill {s.Bounds}");
            }
            else if (s.Kind == ShapeKind.Stroke)
            {
                Assert.True(IsHalf(s.Bounds.X) && IsHalf(s.Bounds.Y), $"{icon} stroke {s.Bounds}");
            }
            else if (s.Kind == ShapeKind.Line && s.Points.Count == 2 && s.Width == 1f && s.Points[0].Y == s.Points[1].Y)
            {
                Assert.True(IsHalf(s.Points[0].Y), $"{icon} line at {s.Points[0].Y}");
            }
        }
    }

    [Fact]
    public void AShownFilterIcon_IsBlue_AndAHiddenOneHasNoBlue()
    {
        ShapeList shown = new();
        ShapeList hidden = new();
        Icons.LightAircraft(shown, shown: true);
        Icons.LightAircraft(hidden, shown: false);

        Assert.Contains(shown.Shapes, s => s.Colour == BarColours.ShownInk);
        Assert.DoesNotContain(hidden.Shapes, s => s.Colour == BarColours.ShownInk || s.Colour == BarColours.ShownEdge);
    }

    [Fact]
    public void ADisc_IsSymmetric_AndWidestInTheMiddle()
    {
        IReadOnlyList<(float Left, float Width)> rows = Icons.DiscRows(4.5f, 9);

        Assert.Equal(9, rows.Count);
        Assert.All(rows, r => Assert.Equal(-r.Left * 2f, r.Width));
        Assert.Equal(rows.Max(r => r.Width), rows[4].Width);
        for (int i = 0; i < rows.Count; i++)
        {
            Assert.Equal(rows[i], rows[rows.Count - 1 - i]);
        }
    }

    private static (float Width, float Height) Draw(ShapeList s, string icon)
    {
        switch (icon)
        {
            case "vfr":
                Icons.LightAircraft(s, true);
                return (Icons.AircraftWidth, Icons.AircraftHeight);
            case "ground":
                Icons.GroundAircraft(s, true);
                return (Icons.AircraftWidth, Icons.AircraftHeight);
            case "primary":
                Icons.PrimaryPlot(s, true);
                return (Icons.AircraftWidth, Icons.AircraftHeight);
            case "person":
                Icons.Person(s, true);
                return (Icons.PersonSize, Icons.PersonSize);
            case "envelope":
                Icons.Envelope(s, false);
                return (Icons.EnvelopeWidth, Icons.EnvelopeHeight);
            case "eye":
                Icons.Eye(s, BarColours.Text);
                return (Icons.EyeWidth, Icons.EyeHeight);
            case "chevron":
                Icons.Chevron(s, BarColours.Text);
                return (8f, 5f);
            case "arrow":
                Icons.SubmenuArrow(s, BarColours.Text);
                return (4f, 7f);
            default:
                Icons.Tick(s, BarColours.Text);
                return (9f, 8f);
        }
    }

    private static IEnumerable<Vector2> Corners(Shape s) => s.Kind == ShapeKind.Line
        ? s.Points
        : [new Vector2(s.Bounds.X, s.Bounds.Y), new Vector2(s.Bounds.Right, s.Bounds.Bottom)];

    private static bool IsWhole(float v) => MathF.Abs(v - MathF.Round(v)) < 0.001f;

    private static bool IsHalf(float v) => MathF.Abs(v - MathF.Floor(v) - 0.5f) < 0.001f;
}
