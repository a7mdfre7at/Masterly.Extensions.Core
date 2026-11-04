# Branding

Source files for the Masterly.Extensions.Core logo, README banner, social card and NuGet icon.
The SVGs in `website/static/img/` are hand-written and are the masters. The PNGs are rendered from the HTML
files in this folder.

## The mark

`T.()` — a white block marked `T` (the type you already have, `this T`), an amber member-access dot, and a pair of
pale-teal parentheses: the shape of an extension-method call. It sits on the Masterly family tile (256 viewBox,
`rx` 56, 135° two-stop gradient of one hue, flat, round-capped strokes). Masterly.BusinessRules owns indigo; this
package owns teal, so the two read apart in a NuGet search list.

| File | Size | Use |
|------|------|-----|
| `static/img/logo.svg` | 256×256 | Full tile. Website navbar, docs, anywhere ≥ 48 px. |
| `static/img/favicon.svg` | 32×32 | Simplified tile for 16–32 px: no `T`, heavier dot and parens. |
| `static/img/logo-horizontal.svg` | 400×128 | Lockup for light backgrounds. Text converted to outlines. |
| `static/img/logo-horizontal-dark.svg` | 400×128 | Lockup for dark backgrounds. Text converted to outlines. |
| `static/img/readme-banner.png` | 1200×300 | Top of `README.md`. Rounded corners on a transparent background, so it sits well on GitHub light and dark themes. |
| `static/img/social-card.png` | 1200×630 | Open Graph / Twitter card for the docs site and the GitHub repo social preview. |
| `../repo_image.png` | 512×512 | NuGet package icon (`<PackageIcon>` in the library `.csproj`). Transparent outside the tile. |

## Palette

| Hex | Role |
|-----|------|
| `#14A396` | Tile gradient, light stop (top-left). |
| `#115E59` | Tile gradient, deep stop (bottom-right). Kept lighter than teal-900 so the tile edge stays visible on `#0d1117`. |
| `#FFFFFF` | Primary glyph: the receiver block. Wordmark "Masterly" on dark. |
| `#0D9488` | The `T` inside the white block. |
| `#99F6E4` | Tint: the parentheses (secondary strokes). |
| `#FBBF24` | The single accent: the member-access dot. Also string/number literals on the social card. |
| `#042F2E` | Wordmark "Masterly" on light. |
| `#0F766E` | Product word "Extensions.Core" on light. Banner/card gradient end. |
| `#5EEAD4` | Product word on dark; method names on the social card. |
| `#CCFBF1` | Monospace tagline on dark; keywords (`await`) on the social card. |
| `#6FB8AF` | `//` comments on the social card. |
| `#0A3634` → `#0B3F3C` → `#0F766E` | Banner and social-card background, 135°. The start stop is no darker than `#0A3634`, so the banner's top-left corner stays visible on GitHub dark (`#0d1117`). |

## Type

- Wordmark: **IBM Plex Sans** 600 ("Masterly") over IBM Plex Sans 500 ("Extensions.Core").
- Tagline and code: **JetBrains Mono** 500. Tagline: `extension methods that feel built in`.

The HTML files load both from Google Fonts with `display=block`, so rendering needs a network connection.
The lockup SVGs carry the wordmark as outlines (paths), because an SVG shown through `<img>` (GitHub, NuGet, a
browser tab) cannot load web fonts and would fall back to Segoe UI or system-ui. To change the words, regenerate the
two `<path>` elements: "Masterly" is IBM Plex Sans SemiBold 46 px at (152, 60), letter-spacing −1; "Extensions.Core"
is IBM Plex Sans Medium 32 px at (152, 102), letter-spacing −0.5. Fill colors: `#042F2E` / `#0F766E` (light),
`#FFFFFF` / `#5EEAD4` (dark). Shape with HarfBuzz so kerning matches the browser:

```python
# pip install fonttools uharfbuzz; static TTFs from Google Fonts (IBM Plex Sans 500 and 600)
import uharfbuzz as hb
from fontTools.ttLib import TTFont
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen

def outline(ttf, text, size, x, y, spacing):
    font = TTFont(ttf); glyphs = font.getGlyphSet(); order = font.getGlyphOrder()
    scale = size / font["head"].unitsPerEm
    buf = hb.Buffer(); buf.add_str(text); buf.guess_segment_properties()
    hb.shape(hb.Font(hb.Face(hb.Blob.from_file_path(ttf))), buf, {"kern": True})
    pen = SVGPathPen(glyphs); cursor = x
    for info, pos in zip(buf.glyph_infos, buf.glyph_positions):
        glyphs[order[info.codepoint]].draw(TransformPen(pen, (scale, 0, 0, -scale, cursor, y)))
        cursor += pos.x_advance * scale + spacing
    return pen.getCommands()  # the path's d attribute

print(outline("IBMPlexSans-SemiBold.ttf", "Masterly", 46, 152, 60, -1))
```

The social card draws its sparkline (`▁▅▃█▂`) as SVG bars, because the Google Fonts subsets of JetBrains Mono do not
include the U+2581–2588 block glyphs.

## Regenerating the PNGs

Render with headless Chrome at device scale 1. From the repository root, in Git Bash:

```bash
chrome="/c/Program Files/Google/Chrome/Application/chrome.exe"
render() { # <in.html> <out.png> <width> <height> <background: ffffffff | 00000000>
  "$chrome" --headless=new --disable-gpu --hide-scrollbars --force-device-scale-factor=1 \
    --default-background-color="$5" --virtual-time-budget=4000 --window-size="$3,$4" \
    --screenshot="$(cygpath -w "$(realpath -m "$2")")" "file:///$(cygpath -m "$(realpath "$1")")"
}

render website/branding/readme-banner.html website/static/img/readme-banner.png 1200 300 00000000
render website/branding/social-card.html   website/static/img/social-card.png   1200 630 ffffffff
render website/branding/icon.html          repo_image.png                        512 512 00000000
```

On macOS or Linux, use the Chrome or Chromium binary there and plain paths in place of `cygpath`.
`00000000` keeps the area outside the rounded tile/banner transparent.

If you change the mark, edit `static/img/logo.svg` first, then copy the same shapes into `favicon.svg` (simplified),
both lockups, and the inline `<svg>` in each HTML file here, and render again.
