#!/usr/bin/env python3
"""Generate the bundled WPF PUA subset. Requires fonttools==4.62.1."""

import argparse
import hashlib
import io
import json
from pathlib import Path
from urllib.request import urlopen

from fontTools import subset
from fontTools.fontBuilder import FontBuilder
from fontTools.ttLib import TTFont

REVISION = "a3de63245b4fa49c30e20d9838593a105affe774"
FAMILY = "Velora Fluent Icons"
HERE = Path(__file__).resolve().parent
FONT_TIMESTAMP = 2082844800  # 1970-01-01, in OpenType seconds since 1904.


def download(path, cache):
    destination = cache / Path(path).name
    if not destination.exists():
        url = f"https://raw.githubusercontent.com/microsoft/fluentui-system-icons/{REVISION}/{path}"
        destination.write_bytes(urlopen(url).read())
    return destination.read_bytes()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--cache", type=Path, required=True)
    args = parser.parse_args()
    args.cache.mkdir(parents=True, exist_ok=True)
    mapping = json.loads((HERE / "icons.json").read_text())
    expected_hashes = json.loads((HERE / "upstream-sha256.json").read_text())
    sources = {}
    hashes = {}
    for style in ("regular", "filled"):
        stem = f"FluentSystemIcons-{style.title()}"
        font_data = download(f"fonts/{stem}.ttf", args.cache)
        index_data = download(f"fonts/{stem}.json", args.cache)
        hashes[stem + ".ttf"] = hashlib.sha256(font_data).hexdigest()
        hashes[stem + ".json"] = hashlib.sha256(index_data).hexdigest()
        sources[style] = (TTFont(io.BytesIO(font_data)), json.loads(index_data))

    if hashes != expected_hashes:
        raise ValueError("Upstream font/index SHA-256 mismatch; remove the cached downloads and retry")

    glyphs = {}
    metrics = {}
    cmap = {}
    for codepoint, source in mapping.items():
        style, icon = source.split(":")
        font, index = sources[style]
        name = f"ic_fluent_{icon}_20_{style}"
        original = font.getBestCmap()[index[name]]
        # Renaming isolates source fonts' glyph names. Upstream icon glyphs
        # are simple outlines, so their coordinates can be copied directly.
        glyph = font["glyf"][original]
        if glyph.isComposite():
            raise ValueError(f"Composite glyph needs flattening: {name}")
        glyph_name = f"{style}_{icon}"
        glyphs[glyph_name] = glyph
        metrics[glyph_name] = font["hmtx"][original]
        cmap[int(codepoint, 16)] = glyph_name

    regular, _ = sources["regular"]
    glyphs[".notdef"] = regular["glyf"][regular.getGlyphOrder()[0]]
    metrics[".notdef"] = regular["hmtx"][regular.getGlyphOrder()[0]]
    order = [".notdef", *sorted(name for name in glyphs if name != ".notdef")]
    builder = FontBuilder(regular["head"].unitsPerEm, isTTF=True)
    builder.setupGlyphOrder(order)
    builder.setupCharacterMap(cmap)
    builder.setupGlyf(glyphs)
    builder.setupHorizontalMetrics(metrics)
    builder.setupHorizontalHeader(
        ascent=regular["hhea"].ascent, descent=regular["hhea"].descent
    )
    builder.setupNameTable({
        "familyName": FAMILY,
        "styleName": "Regular",
        "uniqueFontIdentifier": f"VeloraFluentIcons-{REVISION}",
        "fullName": FAMILY,
        "psName": "VeloraFluentIcons",
        "version": "Version 1.000",
        "copyright": "Copyright (c) 2020 Microsoft Corporation. MIT License.",
        "licenseDescription": "MIT License. See the accompanying LICENSE file.",
    })
    builder.setupOS2(
        sTypoAscender=regular["OS/2"].sTypoAscender,
        sTypoDescender=regular["OS/2"].sTypoDescender,
        usWinAscent=regular["OS/2"].usWinAscent,
        usWinDescent=regular["OS/2"].usWinDescent,
        usWeightClass=400,
    )
    builder.setupPost(keepGlyphNames=False)
    builder.setupMaxp()
    # Strip hinting and metadata beyond this small static subset.
    options = subset.Options()
    options.hinting = False
    options.name_IDs = [0, 1, 2, 3, 4, 5, 6, 13]
    subsetter = subset.Subsetter(options=options)
    subsetter.populate(unicodes=cmap.keys())
    subsetter.subset(builder.font)
    builder.font["head"].created = FONT_TIMESTAMP
    builder.font["head"].modified = FONT_TIMESTAMP
    builder.font.recalcTimestamp = False
    destination = HERE / "VeloraFluentIcons.ttf"
    builder.font.save(destination)
    print(f"{destination.name}: {destination.stat().st_size} bytes, {len(cmap)} PUA mappings")


if __name__ == "__main__":
    main()
