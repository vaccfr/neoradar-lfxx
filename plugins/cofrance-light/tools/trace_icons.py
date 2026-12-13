"""Trace the Global Menu icons from the VOPS manual's captures into pixel rectangles for the plugin.

Usage: python -I trace_icons.py <filters.png> <status.png> <out IconArt.cs> [--preview]

<filters.png> is the manual's page 12 capture of the traffic filters, level filter and See ALL (465 x 31);
<status.png> the one of Tools, Status, the CWP tile, the OEs and the messages (499 x 33). Extract both with
PyMuPDF (`page.get_images()` then `Pixmap(doc, xref).save(...)`). Needs PyMuPDF only.

An "ink" icon keeps only its coverage: the plugin draws it in whatever colour the button's state asks for,
at full and half alpha. A "colour" icon keeps its own colours, reduced to a few by k-means.
"""

import sys

import pymupdf

# name: (image, crop x0, y0, x1, y1, excluded box or None, kind, ink colour or colour count)
ICONS = {
    "Vfr": ("filters", 3, 1, 36, 22, (29, 15, 99, 99), "ink", (0x37, 0xB3, 0xFF)),
    "Jet": ("filters", 69, 1, 104, 22, (100, 15, 999, 99), "ink", (0x37, 0xB3, 0xFF)),
    "Eye": ("filters", 345, 3, 381, 21, None, "ink", (0x3D, 0x3D, 0x3D)),
    "Person": ("status", 190, 0, 213, 31, None, "colour", 10),
    "Envelope": ("status", 462, 3, 492, 26, None, "colour", 7),
}

BAR = (0xF0, 0xF0, 0xF0)
FULL = 0.62
HALF = 0.28


def main(argv):
    images = {"filters": load(argv[1]), "status": load(argv[2])}
    preview = "--preview" in argv
    blocks = []
    for name, (image, x0, y0, x1, y1, excluded, kind, arg) in ICONS.items():
        pixels = crop(images[image], x0, y0, x1, y1, excluded)
        layers = ink_layers(pixels, arg) if kind == "ink" else colour_layers(pixels, arg)
        layers, width, height = trim(layers)
        if preview:
            show(name, layers, width, height)
        blocks.append(emit(name, kind == "ink", layers, width, height))
    blocks.append(emit_primary())
    with open(argv[3], "w", encoding="utf-8", newline="\n") as out:
        out.write(HEADER + "\n\n".join(blocks) + "\n}\n")


def load(path):
    pix = pymupdf.Pixmap(path)
    if pix.alpha:
        pix = pymupdf.Pixmap(pix, 0)
    data, n, w = pix.samples, pix.n, pix.width
    return [[tuple(data[(y * w + x) * n:(y * w + x) * n + 3]) for x in range(w)] for y in range(pix.height)]


def crop(img, x0, y0, x1, y1, excluded):
    rows = []
    for y in range(y0, y1):
        row = []
        for x in range(x0, x1):
            out = excluded and excluded[0] <= x < excluded[2] and excluded[1] <= y < excluded[3]
            row.append(None if out else img[y][x])
        rows.append(row)
    return rows


def ink_layers(pixels, ink):
    """Coverage of the ink over each row's background, quantised to full and half.

    A coloured ink is measured by its hue alone, so the button's grey shading never reads as ink; a grey ink by
    lightness against the median of the row's pixels far from it.
    """
    full, half = set(), set()
    ink_chroma = chroma(ink)
    ink_norm = sum(c * c for c in ink_chroma)
    for y, row in enumerate(pixels):
        present = sorted((p for p in row if p is not None and distance(p, ink) > 100), key=sum)
        if not present:
            continue
        bg = present[len(present) // 2]
        for x, p in enumerate(row):
            if p is None:
                continue
            if ink_norm > 300:
                cover = sum(a * b for a, b in zip(chroma(p), ink_chroma)) / ink_norm
            else:
                cover = (sum(bg) - sum(p)) / max(1, sum(bg) - sum(ink))
            if cover >= FULL:
                full.add((x, y))
            elif cover >= HALF:
                half.add((x, y))
    return [((255, 255, 255, 255), full), ((255, 255, 255, 128), half)]


def chroma(colour):
    mean = sum(colour) / 3
    return [c - mean for c in colour]


def colour_layers(pixels, count):
    points = [(x, y, p) for y, row in enumerate(pixels) for x, p in enumerate(row) if p is not None and distance(p, BAR) > 12]
    centres = kmeans([p for _, _, p in points], count)
    layers = [((*c, 255), set()) for c in centres]
    for x, y, p in points:
        best = min(range(len(centres)), key=lambda i: distance(p, centres[i]))
        layers[best][1].add((x, y))
    return [layer for layer in layers if layer[1]]


def kmeans(colours, count):
    distinct = sorted(set(colours), key=lambda c: -colours.count(c))
    centres = distinct[:count]
    for _ in range(20):
        groups = [[] for _ in centres]
        for c in colours:
            groups[min(range(len(centres)), key=lambda i: distance(c, centres[i]))].append(c)
        centres = [tuple(round(sum(c[i] for c in g) / len(g)) for i in range(3)) if g else centres[k] for k, g in enumerate(groups)]
    return centres


def distance(a, b):
    return sum((a[i] - b[i]) ** 2 for i in range(3)) ** 0.5


def trim(layers):
    cells = [cell for _, cells in layers for cell in cells]
    left = min(x for x, _ in cells)
    top = min(y for _, y in cells)
    width = max(x for x, _ in cells) - left + 1
    height = max(y for _, y in cells) - top + 1
    return [(colour, {(x - left, y - top) for x, y in cells}) for colour, cells in layers], width, height


def rects(cells):
    """Row runs, then runs of the same span stacked over consecutive rows into one rectangle."""
    runs = []
    for y in sorted({y for _, y in cells}):
        xs = sorted(x for x, cy in cells if cy == y)
        start = prev = xs[0]
        for x in xs[1:] + [None]:
            if x is not None and x == prev + 1:
                prev = x
                continue
            runs.append([start, y, prev - start + 1, 1])
            if x is not None:
                start = prev = x
    merged = []
    for run in runs:
        below = next((m for m in merged if m[0] == run[0] and m[2] == run[2] and m[1] + m[3] == run[1]), None)
        if below:
            below[3] += 1
        else:
            merged.append(run)
    return merged


def emit(name, ink, layers, width, height):
    lines = [f"    public static readonly PixelArt {name} = new({width}, {height}, {'true' if ink else 'false'},", "    ["]
    for (r, g, b, a), cells in layers:
        if not cells:
            continue
        flat = ", ".join(str(v) for rect in rects(cells) for v in rect)
        lines.append(f"        new(0x{r:02X}{g:02X}{b:02X}{a:02X}, [{flat}]),")
    lines.append("    ]);")
    return "\n".join(lines)


def emit_primary():
    """No 4-Flight button shows primaries: a plot and two echo arcs in the traced icons' manner, 4x supersampled."""
    width, height, samples = 24, 18, 4
    cx, cy = 5.0, 9.0
    full, half = set(), set()
    for y in range(height):
        for x in range(width):
            hit = 0
            for sy in range(samples):
                for sx in range(samples):
                    px = x + (sx + 0.5) / samples
                    py = y + (sy + 0.5) / samples
                    hit += 1 if inside_primary(px - cx, py - cy) else 0
            cover = hit / samples ** 2
            if cover >= FULL:
                full.add((x, y))
            elif cover >= HALF:
                half.add((x, y))
    layers = [((255, 255, 255, 255), full), ((255, 255, 255, 128), half)]
    return emit("Primary", True, layers, width, height)


def inside_primary(dx, dy):
    if abs(dx) + abs(dy) <= 3.2:
        return True
    r = (dx * dx + dy * dy) ** 0.5
    if dx <= 0 or abs(dy) > dx * 1.15:
        return False
    return abs(r - 9.0) <= 1.0 or abs(r - 14.5) <= 1.0


def show(name, layers, width, height):
    grid = [[" "] * width for _ in range(height)]
    marks = "#+abcdefghij"
    for i, (_, cells) in enumerate(layers):
        for x, y in cells:
            grid[y][x] = marks[i]
    print(f"{name} {width}x{height}")
    for row in grid:
        print("  |" + "".join(row) + "|")


HEADER = """using System.Collections.Generic;

namespace CoFranceLight.TopBar;

// Generated by tools/trace_icons.py from the VOPS manual's Global Menu captures. Regenerate, never edit.

/// <summary>One colour of a traced icon: 0xRRGGBBAA, and its rectangles as x, y, width, height runs.</summary>
internal sealed record PixelLayer(uint Rgba, IReadOnlyList<int> Rects);

/// <summary>A traced icon. An ink icon's layers carry only an alpha: the caller gives the colour.</summary>
internal sealed record PixelArt(int Width, int Height, bool IsInk, IReadOnlyList<PixelLayer> Layers);

internal static class IconArt
{
"""

if __name__ == "__main__":
    main(sys.argv)
