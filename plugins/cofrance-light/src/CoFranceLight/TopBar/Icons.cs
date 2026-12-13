using System;
using System.Collections.Generic;
using System.Numerics;
using NeoRadar.PluginSdk.Rendering;

namespace CoFranceLight.TopBar;

/// <summary>
/// The Global Menu's icons, drawn in their own box from the list's origin. The pictures are traced from the VOPS
/// manual (<see cref="IconArt"/>); fills sit on whole pixels and 1 px strokes on half pixels.
/// </summary>
internal static class Icons
{
    public const float AircraftWidth = 30f;
    public const float AircraftHeight = 20f;
    public const float PersonSize = 28f;
    public const float EnvelopeWidth = 16f;
    public const float EnvelopeHeight = 15f;
    public const float EyeWidth = 30f;
    public const float EyeHeight = 14f;

    /// <summary>4-Flight's VFR button: a light aircraft, blue while shown.</summary>
    public static void LightAircraft(ShapeList s, bool shown) => DrawInk(s, IconArt.Vfr, 0f, 0f, InkFor(shown));

    /// <summary>The ground traffic filter: 4-Flight's MIL jet over a ground line.</summary>
    public static void GroundAircraft(ShapeList s, bool shown)
    {
        RgbaColor ink = InkFor(shown);
        DrawInk(s, IconArt.Jet, 1f, 0f, ink);
        s.Fill(0f, AircraftHeight - 1f, AircraftWidth, 1f, shown ? BarColours.ShownEdge : BarColours.HiddenEdge);
    }

    /// <summary>A primary plot and its echoes: the primary-only traffic filter.</summary>
    public static void PrimaryPlot(ShapeList s, bool shown) => DrawInk(s, IconArt.Primary, 3f, 0f, InkFor(shown));

    /// <summary>The controller on the CWP tile, in colour while a position is open, grey otherwise.</summary>
    public static void Person(ShapeList s, bool active)
    {
        float left = MathF.Floor((PersonSize - IconArt.Person.Width) / 2f);
        foreach (PixelLayer layer in IconArt.Person.Layers)
        {
            RgbaColor colour = Unpack(layer.Rgba);
            DrawLayer(s, layer, left, 0f, active ? colour : Grey(colour));
        }
    }

    /// <summary>The messages tray, washed blue while the chat is open.</summary>
    public static void Envelope(ShapeList s, bool open)
    {
        if (open) s.Fill(0f, 0f, EnvelopeWidth, EnvelopeHeight, BarColours.Hover);
        foreach (PixelLayer layer in IconArt.Envelope.Layers)
        {
            DrawLayer(s, layer, 0f, 0f, Unpack(layer.Rgba));
        }
    }

    /// <summary>An open eye: See ALL.</summary>
    public static void Eye(ShapeList s, RgbaColor colour) => DrawInk(s, IconArt.Eye, 0f, 0f, colour);

    /// <summary>The drop-down chevron, 8 by 5.</summary>
    public static void Chevron(ShapeList s, RgbaColor colour) =>
        s.Line(colour, 1.5f, new Vector2(0.5f, 0.5f), new Vector2(4f, 4.5f), new Vector2(7.5f, 0.5f));

    /// <summary>A menu row's submenu arrow, 4 by 7.</summary>
    public static void SubmenuArrow(ShapeList s, RgbaColor colour)
    {
        float[] widths = [1f, 2f, 3f, 4f, 3f, 2f, 1f];
        for (int row = 0; row < widths.Length; row++)
        {
            s.Fill(0f, row, widths[row], 1f, colour);
        }
    }

    /// <summary>A menu row's tick, 9 by 8.</summary>
    public static void Tick(ShapeList s, RgbaColor colour) =>
        s.Line(colour, 1.6f, new Vector2(0.5f, 4f), new Vector2(3.2f, 7f), new Vector2(8.5f, 0.5f));

    /// <summary>Horizontal bands of <paramref name="colours"/> filling a box top to bottom, each on whole pixels.</summary>
    public static void Bands(ShapeList s, float x, float y, float width, float height, IReadOnlyList<RgbaColor> colours)
    {
        for (int i = 0; i < colours.Count; i++)
        {
            float top = MathF.Round(height * i / colours.Count);
            float bottom = MathF.Round(height * (i + 1) / colours.Count);
            s.Fill(x, y + top, width, bottom - top, colours[i]);
        }
    }

    /// <summary>
    /// The rows of a filled disc of <paramref name="radius"/>, <paramref name="rows"/> pixels high, as offsets from its
    /// centre column; each row is whole pixels wide.
    /// </summary>
    public static IReadOnlyList<(float Left, float Width)> DiscRows(float radius, int rows)
    {
        List<(float Left, float Width)> result = [];
        for (int row = 0; row < rows; row++)
        {
            float y = row + 0.5f - rows / 2f;
            float half = MathF.Round(MathF.Sqrt(MathF.Max(0f, radius * radius - y * y)));
            half = MathF.Max(1f, half);
            result.Add((-half, 2f * half));
        }

        return result;
    }

    private static RgbaColor InkFor(bool shown) => shown ? BarColours.ShownInk : BarColours.HiddenIcon;

    private static void DrawInk(ShapeList s, PixelArt art, float x, float y, RgbaColor ink)
    {
        foreach (PixelLayer layer in art.Layers)
        {
            float alpha = (layer.Rgba & 0xFF) / 255f;
            DrawLayer(s, layer, x, y, alpha >= 1f ? ink : ink with { A = ink.A * alpha });
        }
    }

    private static void DrawLayer(ShapeList s, PixelLayer layer, float x, float y, RgbaColor colour)
    {
        IReadOnlyList<int> r = layer.Rects;
        for (int i = 0; i + 3 < r.Count; i += 4)
        {
            s.Fill(x + r[i], y + r[i + 1], r[i + 2], r[i + 3], colour);
        }
    }

    private static RgbaColor Unpack(uint rgba) =>
        RgbaColor.FromBytes((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);

    // The same picture in greys, a little faded: a closed position.
    private static RgbaColor Grey(RgbaColor c)
    {
        float luma = 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;
        float faded = luma + (1f - luma) * 0.35f;
        return new RgbaColor(faded, faded, faded, c.A);
    }
}
