using System.Collections.Generic;
using System.Numerics;
using NeoRadar.PluginSdk.Rendering;

namespace CoFranceLight.Tests.Fakes;

// Keeps every live object, its box and its text, so a test can count what a renderer drew and press where the host would.
internal sealed class RecordingGraphics : IPluginGraphics
{
    private ulong _next;

    public Dictionary<GraphicsObjectRef, RgbaColor> Live { get; } = new();

    public int Mutations { get; private set; }

    public HashSet<GraphicsObjectRef> NotHitTestable { get; } = new();

    public Dictionary<GraphicsObjectRef, Rect> Boxes { get; } = new();

    public Dictionary<GraphicsObjectRef, string> Texts { get; } = new();

    public Dictionary<GraphicsObjectRef, Rect> TextBoxes { get; } = new();

    public Dictionary<GraphicsObjectRef, IReadOnlyList<Vector2>> Lines { get; } = new();

    public List<GraphicsObjectRef> Order { get; } = new();

    public int RedrawRequests { get; private set; }

    public int Clears { get; private set; }

    /// <summary>The topmost hit-testable box under a point, as the host picks the object a press names.</summary>
    public GraphicsObjectRef? HitAt(Vector2 point)
    {
        for (int i = Order.Count - 1; i >= 0; i--)
        {
            GraphicsObjectRef r = Order[i];
            if (!Live.ContainsKey(r) || NotHitTestable.Contains(r) || !Boxes.TryGetValue(r, out Rect box)) continue;
            if (point.X >= box.X && point.X < box.Right && point.Y >= box.Y && point.Y < box.Bottom) return r;
        }

        return null;
    }

    /// <summary>The text objects drawn now, in drawing order.</summary>
    public List<string> LiveTexts()
    {
        List<string> texts = new();
        foreach (GraphicsObjectRef r in Order)
        {
            if (Live.ContainsKey(r) && Texts.TryGetValue(r, out string? text)) texts.Add(text);
        }

        return texts;
    }

    public Vector2 ScreenSize { get; set; } = new(800, 600);

    public ViewportInfo? Viewport => null;

    public bool HasCapture { get; private set; }

    public GraphicsObjectRef AddWorldLine(IReadOnlyList<Vector2> points, RgbaColor color, float width = 1.4f) => Add(color);

    public GraphicsObjectRef AddWorldPolyline(IReadOnlyList<IReadOnlyList<Vector2>> polylines, RgbaColor color, float width = 1.4f) => Add(color);

    public GraphicsObjectRef AddWorldPolygon(IReadOnlyList<IReadOnlyList<Vector2>> rings, RgbaColor color) => Add(color);

    public GraphicsObjectRef AddWorldPoint(Vector2 worldPos, PointSymbol symbol, RgbaColor color) => Add(color);

    public GraphicsObjectRef AddWorldText(Vector2 worldPos, string text, RgbaColor color, float fontSize = 12f, TextAlign align = TextAlign.Left) => Add(color);

    public GraphicsObjectRef AddScreenLine(IReadOnlyList<Vector2> points, RgbaColor color, float width = 1.4f)
    {
        GraphicsObjectRef r = Add(color);
        Lines[r] = points;
        return r;
    }

    public GraphicsObjectRef AddScreenRect(Rect bounds, RgbaColor fillColor) => Box(Add(fillColor), bounds);

    public GraphicsObjectRef AddScreenStrokeRect(Rect bounds, RgbaColor color, float width = 1f) => Box(Add(color), bounds);

    public GraphicsObjectRef AddScreenPoint(Vector2 screenPos, PointSymbol symbol, RgbaColor color) => Add(color);

    public GraphicsObjectRef AddScreenText(Vector2 anchor, string text, RgbaColor color, float fontSize = 12f, TextAlign align = TextAlign.Left) => Text(Add(color), text);

    public GraphicsObjectRef AddScreenTextInRect(Rect bounds, string text, RgbaColor color, float fontSize = 12f, TextAlign align = TextAlign.Center, TextVerticalAlign verticalAlign = TextVerticalAlign.Middle)
    {
        GraphicsObjectRef r = Text(Add(color), text);
        TextBoxes[r] = bounds;
        NotHitTestable.Add(r);
        return r;
    }

    public Vector2 MeasureScreenText(string text, float fontSize) => new(text.Length * fontSize * 0.6f, fontSize);

    public bool SetVisible(GraphicsObjectRef r, bool visible) => Mutate(r);

    public bool SetColor(GraphicsObjectRef r, RgbaColor color)
    {
        if (!Live.ContainsKey(r)) return false;
        Live[r] = color;
        return Mutate(r);
    }

    public bool SetTransform(GraphicsObjectRef r, Transform2D transform) => Mutate(r);

    public bool SetMinZoom(GraphicsObjectRef r, float minZoom) => Mutate(r);

    public bool SetHitTestVisible(GraphicsObjectRef r, bool hittable)
    {
        if (hittable) NotHitTestable.Remove(r);
        else NotHitTestable.Add(r);
        return Mutate(r);
    }

    public bool SetText(GraphicsObjectRef r, string text)
    {
        if (Live.ContainsKey(r)) Texts[r] = text;
        return Mutate(r);
    }

    public bool SetScreenAnchor(GraphicsObjectRef r, Vector2 anchor) => Mutate(r);

    public bool SetScreenPoints(GraphicsObjectRef r, IReadOnlyList<Vector2> points) => Mutate(r);

    public bool SetScreenSize(GraphicsObjectRef r, float width, float height) => Mutate(r);

    public bool BringToFront(GraphicsObjectRef r) => Mutate(r);

    public bool SendToBack(GraphicsObjectRef r) => Mutate(r);

    public bool Remove(GraphicsObjectRef r)
    {
        Mutations++;
        return Live.Remove(r);
    }

    public void Clear()
    {
        Clears++;
        Live.Clear();
    }

    public void CapturePointer() => HasCapture = true;

    public void ReleasePointer() => HasCapture = false;

    public void RequestRedraw() => RedrawRequests++;

    public Vector2 LatLonToWorld(double latDeg, double lonDeg) => new((float)lonDeg * 111_000f, (float)latDeg * 111_000f);

    public (double Lat, double Lon) WorldToLatLon(Vector2 world) => (world.Y / 111_000.0, world.X / 111_000.0);

    public Vector2 ScreenToWorld(Vector2 screen) => screen;

    public Vector2 WorldToScreen(Vector2 world) => world;

    public void ResetMutations() => Mutations = 0;

    private GraphicsObjectRef Add(RgbaColor color)
    {
        Mutations++;
        GraphicsObjectRef r = new(1UL, ++_next);
        Live[r] = color;
        Order.Add(r);
        return r;
    }

    private GraphicsObjectRef Box(GraphicsObjectRef r, Rect bounds)
    {
        Boxes[r] = bounds;
        return r;
    }

    private GraphicsObjectRef Text(GraphicsObjectRef r, string text)
    {
        Texts[r] = text;
        return r;
    }

    private bool Mutate(GraphicsObjectRef r)
    {
        Mutations++;
        return Live.ContainsKey(r);
    }
}
