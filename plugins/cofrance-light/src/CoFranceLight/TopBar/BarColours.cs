using NeoRadar.PluginSdk.Rendering;

namespace CoFranceLight.TopBar;

/// <summary>4-Flight's Global Menu colours, measured on the VOPS manual's captures.</summary>
internal static class BarColours
{
    public static readonly RgbaColor Bar = Rgb(0xF0, 0xF0, 0xF0);
    public static readonly RgbaColor Text = Rgb(0x3D, 0x3D, 0x3D);
    public static readonly RgbaColor Clock = Rgb(0x00, 0x00, 0x00);
    public static readonly RgbaColor Line = Rgb(0x6E, 0x8C, 0xC5);
    public static readonly RgbaColor Light = Rgb(0xFF, 0xFF, 0xFF);
    public static readonly RgbaColor Bottom = Rgb(0x50, 0x59, 0x5F);

    // A menu title or row under the pointer, and the open one.
    public static readonly RgbaColor Hover = Rgb(0xD7, 0xE1, 0xEC);
    public static readonly RgbaColor Current = Rgb(0xCD, 0xDB, 0xEA);
    public static readonly RgbaColor Panel = Rgb(0xF7, 0xF7, 0xF7);
    public static readonly RgbaColor Separator = Rgb(0xC8, 0xCE, 0xD4);

    public static readonly RgbaColor Field = Rgb(0xFF, 0xFF, 0xFF);
    public static readonly RgbaColor FieldGrey = Rgb(0xEF, 0xEF, 0xEF);
    public static readonly RgbaColor FieldFrame = Rgb(0x84, 0x94, 0xA2);
    public static readonly RgbaColor OeTop = Rgb(0xE9, 0xE9, 0xE9);
    public static readonly RgbaColor Accent = Rgb(0xF2, 0x6F, 0x00);
    public static readonly RgbaColor Muted = Rgb(0xA9, 0xA9, 0xA9);
    public static readonly RgbaColor MutedFrame = Rgb(0xD9, 0xD9, 0xD9);
    public static readonly RgbaColor ButtonFace = Rgb(0xEE, 0xEE, 0xEE);

    // "Bleu = visualise": a shown filter's icon, the slanted bar of the level filter, See ALL when on.
    public static readonly RgbaColor Shown = Rgb(0x37, 0xB3, 0xFF);
    public static readonly RgbaColor ShownEdge = Rgb(0x35, 0x57, 0x94);
    public static readonly RgbaColor ShownInk = Rgb(0x14, 0x72, 0xC8);
    public static readonly RgbaColor HiddenIcon = Rgb(0xB4, 0xB4, 0xB4);
    public static readonly RgbaColor HiddenEdge = Rgb(0x7A, 0x7A, 0x7A);

    // The level filter's slanted band beyond the level lines, and its edges.
    public static readonly RgbaColor Band = Rgb(0xB2, 0xB2, 0xB2);
    public static readonly RgbaColor BandEdge = Rgb(0x4B, 0x4B, 0x4B);

    // A pressed button's face, darker at the top, and a raised one's.
    public static readonly RgbaColor[] Sunken = [Rgb(0xD4, 0xD8, 0xDC), Rgb(0xDE, 0xE2, 0xE6), Rgb(0xE8, 0xEC, 0xF0), Rgb(0xF2, 0xF5, 0xF8)];
    public static readonly RgbaColor[] Raised = [Rgb(0xF7, 0xF7, 0xF7), Rgb(0xF0, 0xF0, 0xF0), Rgb(0xE8, 0xE8, 0xE8), Rgb(0xE0, 0xE0, 0xE0)];
    public static readonly RgbaColor SunkenEdge = Rgb(0x3E, 0x3E, 0x3E);
    public static readonly RgbaColor RaisedEdge = Rgb(0x9A, 0x9A, 0x9A);

    // The CWP tile behind the person icon, light to dark from the bottom.
    public static readonly RgbaColor[] Tile = [Rgb(0xBE, 0xC6, 0xCD), Rgb(0xC6, 0xCE, 0xD6), Rgb(0xCE, 0xD7, 0xDF), Rgb(0xD7, 0xE0, 0xE8)];
    public static readonly RgbaColor Face = Rgb(0xFF, 0xC3, 0x74);
    public static readonly RgbaColor Hair = Rgb(0x6A, 0x4F, 0x22);
    public static readonly RgbaColor Shirt = Rgb(0x4D, 0x4F, 0xE6);
    public static readonly RgbaColor ShirtEdge = Rgb(0x03, 0x1E, 0xB9);

    // Laid over a button or icon under the pointer.
    public static readonly RgbaColor HoverWash = new(0x37 / 255f, 0xB3 / 255f, 1f, 0.22f);

    // Fully transparent: a press target with nothing drawn.
    public static readonly RgbaColor None = new(0f, 0f, 0f, 0f);

    private static RgbaColor Rgb(byte r, byte g, byte b) => RgbaColor.FromBytes(r, g, b);
}
