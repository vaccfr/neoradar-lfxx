"""Convert the French vSMR fork's AVISO files into NeoRadar map layers.

The AVISO displays (vSMR radar displays, `PLUGIN:vSMR:Airport:<ICAO>`) draw what the vSMR fork
ships in LFXX/Plugins/vSMR/vSMR_Data/AVISO/<ICAO>.geojson: the airport's surfaces, guidance lines,
labels and, at LFPG, the runway-configuration arrows. Those files hold more than the sector file
(aprons, buildings, helipads, extra gates), so the AVISO profiles draw them rather than the
sector file's AVISO items.

One airport becomes one layer (datasets/maps/aviso-<icao>.geojson) whose items are what an
AVISO profile lists:
  <ICAO> background      the palette's background colour under the whole airport, drawn first
  <ICAO> ground layout   every surface and line, in the file's paint order
  <ICAO> <label kind>    one item per label category (Gates, Taxiways, TORA...)
  <ICAO> <group>         one item per vSMR group (East Arrows...). A group named for a direction
                         draws only while a runway end facing that way is active, as a drawing
                         showWhen, so it shows only where its item is listed (that AVISO).
                         The profile lists the groups vSMR starts visible, plus every group
                         drawn only with labels (LFPG's gate and taxiway names), as it lists
                         labels outside groups
  <ICAO> temporary closures  works areas and their boundaries, taken from the airport's variant
                         files (LFPO_Work.geojson), drawn over the ground layout and groups

Colours are the palette the airport's AVISO ASR picks (PLUGIN:vSMR:AvisoColorPalette, "real" at the
major airports), else the file's default_color_palette ("dark"). Label zoom levels become
minPixelsPerNm on CoFrance's zoom scale (cofrance.zoom_px_per_nm): a label of level 9 draws from
160 px/nm, half the AVISO's opening scale, so labels show when the AVISO opens and hide only once
it is zoomed well out.
"""
from __future__ import annotations

import json
import re
from dataclasses import dataclass, field
from pathlib import Path

from cofrance import project, slug, to_mercator, zoom_px_per_nm

BACKGROUND_MARGIN_DEG = 0.3
DIRECTIONS = {"north": 0, "east": 90, "south": 180, "west": 270}


@dataclass
class Report:
    warnings: list[str] = field(default_factory=list)
    layers: int = 0
    items: int = 0
    drawings: int = 0


def color(value) -> list[int] | None:
    if not isinstance(value, str):
        return None
    m = re.fullmatch(r"#?([0-9a-fA-F]{6})", value.strip())
    if not m:
        return None
    h = m.group(1)
    return [int(h[i:i + 2], 16) for i in (0, 2, 4)]


def paint_of(style: dict, palette: str) -> dict:
    paint = dict(style.get("paint") or {})
    overrides = (paint.pop("palette-overrides", None) or {}).get(palette) or {}
    paint.update(overrides)
    return paint


def opacity(value) -> float | None:
    return max(0.0, min(1.0, float(value))) if isinstance(value, (int, float)) else None


def clean_name(text: str) -> str:
    """Category names in the files carry a mis-decoded dash ("arrows � green")."""
    return re.sub(r"\s+", " ", re.sub(r"[^\w\s()/+.-]", " ", text)).strip()


def item_uuid(icao: str, part: str) -> str:
    return f"aviso-{icao.lower()}-{slug(part)}"


def runway_condition(icao: str, direction: str, runways: list[dict]) -> list | None:
    """Any runway end facing `direction` (within 90 degrees) active for arrivals or departures."""
    target = DIRECTIONS[direction]
    ends = []
    for rwy in runways:
        for end, heading in zip(rwy.get("ends", []), rwy.get("headings", [])):
            delta = abs((float(heading) - target + 180) % 360 - 180)
            if delta < 90:
                ends.append(str(end))
    alts = [["has", key, f"{icao}{end}"] for end in sorted(set(ends)) for key in ("arrivalRunways", "departureRunways")]
    if not alts:
        return None
    return alts[0] if len(alts) == 1 else ["OR", alts]


def group_direction(group: dict) -> str | None:
    words = re.findall(r"[a-z]+", f"{group.get('id', '')} {group.get('name', '')}".lower())
    found = [w for w in words if w in DIRECTIONS]
    return found[0] if len(set(found)) == 1 else None


def in_palette(feature: dict, palette: str) -> bool:
    """A file in geometry_mode "palette_specific" (LFPG since vSMR 2.0.7) holds one geometry set per
    palette: each feature names the palettes it is drawn in (geometry_palettes). Drawing them all
    stacks the dark and real layouts and doubles every label."""
    palettes = (feature.get("properties") or {}).get("geometry_palettes")
    return not isinstance(palettes, list) or palette in palettes


def is_closure(feature: dict) -> bool:
    """A temporary closure (works area or its boundary), which the vSMR fork keeps in <ICAO>_Work.geojson."""
    category = str((feature.get("properties") or {}).get("category") or "")
    return category.lower().startswith("temporary closure")


def convert_airport(path: Path, report: Report, palettes: dict[str, str],
                    extra: tuple[list[dict], dict] | None = None,
                    looks: dict[str, dict] | None = None) -> tuple[str, list[dict], list[dict], list[str]]:
    """Returns (ICAO, items, drawings, uuids the AVISO profile lists). `extra` adds features (and
    their styles) from the airport's variant files: its temporary closures. `looks` (build.py's
    AVISO_LOOK) draws an airport with another palette's layout and its own background colour."""
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    meta = data.get("metadata") or {}
    # vSMR loads <ICAO>.geojson for PLUGIN:vSMR:Airport:<ICAO>, so the file name is the airport.
    icao = path.stem.upper()
    if meta.get("airport") and str(meta["airport"]).upper() != icao:
        report.warnings.append(f"AVISO {path.name}: metadata says airport {meta['airport']}; drawn as {icao}, its file name")
    default = str(meta.get("default_color_palette") or "dark")
    palette = palettes.get(icao) or default
    if palette not in (meta.get("color_palettes") or [default]):
        report.warnings.append(f"AVISO {icao}: the ASR asks for palette {palette!r}, the file has {meta.get('color_palettes')}; using {default!r}")
        palette = default
    styles = dict(data.get("styles") or {})
    extra_features = []
    if extra:
        extra_features, extra_styles = extra
        for k, v in extra_styles.items():
            styles.setdefault(k, v)
    runways = meta.get("runways") or []

    look = (looks or {}).get(icao) or {}
    layout = palette
    if look:
        if meta.get("geometry_mode") == "palette_specific" and look.get("layout") in (meta.get("color_palettes") or []):
            layout = look["layout"]
            report.warnings.append(
                f"AVISO {icao}: drawn with the {layout} layout in {palette} colours on {look.get('background')} "
                f"rather than its {palette} palette ({look.get('why')}); remove {icao} from AVISO_LOOK in "
                f"scripts/build.py once Sector-Files LFXX/Plugins/vSMR/vSMR_Data/AVISO/{icao}.geojson fixes it")
        else:
            look = {}
            report.warnings.append(
                f"AVISO {icao}: AVISO_LOOK in scripts/build.py asks for the {(looks or {})[icao].get('layout')!r} layout, "
                f"which the file no longer has (geometry_mode {meta.get('geometry_mode')!r}, palettes "
                f"{meta.get('color_palettes')}); drawn in its {palette} palette, remove {icao} from AVISO_LOOK")
    features = [f for f in (data.get("features") or []) + extra_features if in_palette(f, layout)]

    items: list[dict] = []
    drawings: list[dict] = []
    listed: list[str] = []

    def add_item(part: str, name: str, order: int | None = None, listed_by_profile: bool = True) -> str:
        uuid = item_uuid(icao, part)
        if not any(i["uuid"] == uuid for i in items):
            item = {"uuid": uuid, "name": name}
            if order is not None:
                item["order"] = order
            items.append(item)
            if listed_by_profile:
                listed.append(uuid)
        return uuid

    # Background: the palette's colour well past the airport, so the AVISO reads as in vSMR.
    bg = color(look.get("background")) or color(((meta.get("background_colors") or {}).get(palette)))
    bbox = data.get("bbox") or meta.get("bbox")
    if bg and isinstance(bbox, list) and len(bbox) == 4:
        m = BACKGROUND_MARGIN_DEG
        w, s, e, n = bbox[0] - m, bbox[1] - m, bbox[2] + m, bbox[3] + m
        uuid = add_item("background", f"{icao} background", order=0)
        drawings.append({"type": "Feature", "properties": {"uuid": uuid, "type": "AVISO", "fillStyle": {"color": bg}},
                         "geometry": {"type": "Polygon", "coordinates": [project([[w, s], [e, s], [e, n], [w, n], [w, s]])]}})

    groups = {g.get("id"): g for g in data.get("vsmr_groups") or []}

    # A group drawn only with labels (a feature counts for the first group it names, as below).
    # Labels outside any group are always listed, and LFPG's gate, taxiway, building and TORA names
    # were such labels until its file moved them into groups vSMR starts hidden; a label-only group
    # is listed the same way, so the AVISO still opens with its names.
    kinds_by_group: dict[str, set] = {}
    for feature in features:
        props = feature.get("properties") or {}
        first = next((g for g in props.get("vsmr_group_ids") or [] if g in groups), None)
        if first is not None and feature.get("geometry"):
            kind = props.get("object_type") or (styles.get(props.get("style_id")) or {}).get("object_type")
            kinds_by_group.setdefault(first, set()).add(kind)
    label_only = {gid for gid, kinds in kinds_by_group.items() if kinds == {"Label"}}

    group_items: dict[str, tuple[str, list | None]] = {}
    shown_anyway: list[str] = []
    for gid, group in groups.items():
        direction = group_direction(group)
        cond = runway_condition(icao, direction, runways) if direction else None
        if direction and cond is None:
            report.warnings.append(f"AVISO {icao}: group {group.get('name')!r} faces {direction} but no runway end does; drawn whenever listed")
        visible = group.get("visible", True) is not False
        if not visible and gid in label_only:
            shown_anyway.append(str(group.get("name") or gid))
        uuid = add_item(f"group-{gid}", f"{icao} {clean_name(str(group.get('name') or gid))}", order=2,
                        listed_by_profile=visible or gid in label_only)
        group_items[gid] = (uuid, cond)
    if shown_anyway:
        report.warnings.append(
            f"AVISO {icao}: label groups the vSMR file starts hidden are shown, as labels outside groups are: "
            f"{', '.join(shown_anyway)} (set them visible in Sector-Files LFXX/Plugins/vSMR/vSMR_Data/AVISO/{icao}.geojson "
            f"to silence this, or change the label-only rule in scripts/aviso.py to hide them)")

    layout_uuid = None
    for feature in features:
        props = feature.get("properties") or {}
        geometry = feature.get("geometry")
        if not geometry:
            continue
        style = styles.get(props.get("style_id"))
        if style is None:
            report.warnings.append(f"AVISO {icao}: feature {props.get('name')!r} has no style {props.get('style_id')!r}, skipped")
            continue
        paint = paint_of(style, palette)
        kind = props.get("object_type") or style.get("object_type")
        base: dict = {"type": "AVISO"}
        if props.get("name"):
            base["name"] = str(props["name"])

        group_ids = [g for g in props.get("vsmr_group_ids") or [] if g in group_items]
        if group_ids:
            uuid, cond = group_items[group_ids[0]]
            base["uuid"] = uuid
            if cond:
                base["showWhen"] = cond
        elif is_closure(feature):
            # Above the ground layout (1) and the runway-direction groups (2).
            base["uuid"] = add_item("temporary-closures", f"{icao} temporary closures", order=3)
        elif kind == "Label":
            category = clean_name(str(props.get("category") or style.get("name") or "Labels"))
            base["uuid"] = add_item(f"labels-{category}", f"{icao} {category}")
        else:
            if layout_uuid is None:
                layout_uuid = add_item("ground-layout", f"{icao} ground layout", order=1)
            base["uuid"] = layout_uuid

        gtype = geometry["type"]
        if kind == "Label":
            text = props.get("text-field") or props.get("name")
            if not text or gtype != "Point":
                continue
            text_style = {}
            if color(paint.get("text-color")):
                text_style["color"] = color(paint.get("text-color"))
            if isinstance(paint.get("text-size"), (int, float)) and paint["text-size"] > 0:
                text_style["fontSize"] = paint["text-size"]
            d = {**base, "text": str(text), "textStyle": text_style}
            zoom = paint.get("zoomLevel")
            if zoom_px_per_nm(zoom):
                d["minPixelsPerNm"] = zoom_px_per_nm(zoom)
            drawings.append({"type": "Feature", "properties": d, "geometry": {"type": "Point", "coordinates": to_mercator(*geometry["coordinates"][:2])}})
            continue

        d = dict(base)
        stroke = color(paint.get("stroke"))
        if stroke:
            line = {"color": stroke}
            if isinstance(paint.get("stroke-width"), (int, float)) and paint["stroke-width"] > 0:
                line["width"] = paint["stroke-width"]
            if opacity(paint.get("stroke-opacity")) is not None:
                line["opacity"] = opacity(paint.get("stroke-opacity"))
            d["lineStyle"] = line
        fill = color(paint.get("fill"))
        if fill and gtype in ("Polygon", "MultiPolygon"):
            fs = {"color": fill}
            if opacity(paint.get("fill-opacity")) is not None:
                fs["opacity"] = opacity(paint.get("fill-opacity"))
            d["fillStyle"] = fs
        if "lineStyle" not in d and "fillStyle" not in d:
            report.warnings.append(f"AVISO {icao}: {gtype} {props.get('name')!r} with no usable paint, skipped")
            continue
        drawings.append({"type": "Feature", "properties": d, "geometry": {"type": gtype, "coordinates": project(geometry["coordinates"])}})

    used = {d["properties"]["uuid"] for d in drawings}
    items = [i for i in items if i["uuid"] in used]
    listed = [u for u in listed if u in used]
    return icao, items, drawings, listed


def convert(aviso_dir: Path, out_dir: Path, release: str | None, palettes: dict[str, str],
            looks: dict[str, dict] | None = None) -> tuple[list[dict], dict[str, list[str]], Report]:
    """Writes datasets/maps/aviso-<icao>.geojson for every AVISO file, in the palette `palettes`
    names for the airport (its ASR's choice) or the file's default; `looks` as in convert_airport.
    Returns (manifest layer entries, {ICAO: item uuids its AVISO profile lists}, Report)."""
    report = Report()
    layers: list[dict] = []
    profile_items: dict[str, list[str]] = {}
    if not aviso_dir.is_dir():
        report.warnings.append(f"{aviso_dir} missing: AVISO displays fall back to the sector file's AVISO items")
        return layers, profile_items, report
    out_dir.mkdir(parents=True, exist_ok=True)
    variants = []
    closures: dict[str, tuple[list[dict], dict]] = {}
    for path in sorted(aviso_dir.glob("*.geojson")):
        m = re.fullmatch(r"([A-Za-z]{4})_.+", path.stem)
        if m:
            # LFPO_Work.geojson and the like: an alternative AVISO no ASR selects (vSMR loads
            # <ICAO>.geojson). Only its temporary closures are taken, into the airport's AVISO.
            data = json.loads(path.read_text(encoding="utf-8-sig"))
            found = [f for f in data.get("features") or [] if is_closure(f)]
            if found:
                feats, sty = closures.setdefault(m.group(1).upper(), ([], {}))
                feats.extend(found)
                for f in found:
                    sid = (f.get("properties") or {}).get("style_id")
                    if sid in (data.get("styles") or {}):
                        sty[sid] = data["styles"][sid]
            else:
                variants.append(path.name)
    for path in sorted(aviso_dir.glob("*.geojson")):
        if not re.fullmatch(r"[A-Za-z]{4}", path.stem):
            continue
        icao, items, drawings, listed = convert_airport(path, report, palettes, closures.pop(path.stem.upper(), None), looks)
        if icao in profile_items:
            raise SystemExit(f"AVISO {icao}: two files for one airport ({path.name})")
        if not drawings:
            report.warnings.append(f"AVISO {icao}: nothing drawable, no layer")
            continue
        name = f"AVISO {icao}"
        origin = {"kind": "authored", "file": "vSMR AVISO"}
        if release:
            origin["version"] = release
        doc = {"type": "FeatureCollection", "name": name, "origin": origin, "items": items, "features": drawings}
        source = f"maps/aviso-{icao.lower()}"
        (out_dir / f"aviso-{icao.lower()}.geojson").write_text(json.dumps(doc, separators=(",", ":"), ensure_ascii=False), encoding="utf-8")
        layers.append({"name": name, "type": "geojson", "source": source, "hasLabels": False, "isLabelLayer": False})
        profile_items[icao] = listed
        report.layers += 1
        report.items += len(items)
        report.drawings += len(drawings)
    if variants:
        report.warnings.append("AVISO files not named by an ICAO code, not converted (alternative AVISOs no ASR selects, with no temporary closure in them): " + ", ".join(variants))
    for icao in closures:
        report.warnings.append(f"AVISO {icao}: temporary closures in a variant file but no {icao}.geojson to draw them in")
    return layers, profile_items, report
