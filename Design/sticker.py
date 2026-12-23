"""Shared Cakewalk sticker drawing helpers: tokens, fonts, jelly pills, die-cut stickers and the Chrome PNG renderer."""
import base64, math, subprocess

ROOT = "/Users/susanchapas/code/cakewalk"
CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"

MOCHA, CINN, COCOA, CREAM, WHITE = "#4A3028", "#7A5446", "#634539", "#FFF8F1", "#FFFFFF"
PARCH, LATTE, CHOC = "#FFF1D6", "#F3E3D7", "#5C3B2E"
SUN, LIME, PEONY, AIR, TOMATO, BERRY = "#FFD84A", "#C9DB5A", "#FF9AAA", "#7FB2F0", "#F0845C", "#CF4F86"


def _font(family, weight, file):
    data = base64.b64encode(open(f"{ROOT}/Assets/Fonts/{file}", "rb").read()).decode()
    return f'@font-face{{font-family:"{family}";font-weight:{weight};src:url(data:font/ttf;base64,{data}) format("truetype")}}'


FONTS = {
    "dyna700": _font("DynaPuff", 700, "DynaPuff-Bold.ttf"),
    "dyna600": _font("DynaPuff", 600, "DynaPuff-SemiBold.ttf"),
    "albert700": _font("Albert Sans", 700, "AlbertSans-Bold.ttf"),
    "albert600": _font("Albert Sans", 600, "AlbertSans-SemiBold.ttf"),
}


def doc(name, w, h, defs, body, fonts=()):
    style = f"<style>{''.join(FONTS[f] for f in fonts)}</style>" if fonts else ""
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">\n'
            f'<title>{name}</title>\n<defs>{style}{defs}</defs>\n{body}\n</svg>')


def blur(id, sd):
    return f'<filter id="{id}" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="{sd}"/></filter>'


def grain(id):
    return (f'<filter id="{id}" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".85" numOctaves="2" stitchTiles="stitch"/>'
            '<feColorMatrix values="0 0 0 0 .29  0 0 0 0 .19  0 0 0 0 .16  0 0 0 -1.2 1.05"/></filter>')


def gloss(id, y, h):
    return (f'<linearGradient id="{id}" x1="0" y1="{y}" x2="0" y2="{y + h}" gradientUnits="userSpaceOnUse">'
            '<stop offset="0" stop-color="#FFF" stop-opacity=".5"/><stop offset=".46" stop-color="#FFF" stop-opacity=".15"/>'
            '<stop offset=".54" stop-color="#FFF" stop-opacity="0"/><stop offset="1" stop-color="#4A3028" stop-opacity=".07"/></linearGradient>')


def jelly_pill(uid, x, y, w, h, fill, rim=8, shadow=8, shadow_dy=8, shadow_op=.22):
    """A glossy sticker pill (a circle when w == h): soft cinnamon shadow, white rim, cinnamon outline, fill, gloss and highlight."""
    r = h / 2
    defs = blur(f"b{uid}", shadow) + f'<clipPath id="c{uid}"><rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}"/></clipPath>' + gloss(f"g{uid}", y, h)

    def ring(dy):
        return f"M{x - 20} {y - 20}h{w + 40}v{h + 40}h-{w + 40}ZM{x + r} {y + dy}H{x + w - r}A{r} {r} 0 0 1 {x + w - r} {y + h + dy}H{x + r}A{r} {r} 0 0 1 {x + r} {y + dy}Z"

    hw, hh = h * .22, h * .105
    body = (f'<rect x="{x - rim}" y="{y - rim + shadow_dy}" width="{w + 2 * rim}" height="{h + 2 * rim}" rx="{r + rim}" fill="{CINN}" fill-opacity="{shadow_op}" filter="url(#b{uid})"/>'
            f'<rect x="{x - rim}" y="{y - rim}" width="{w + 2 * rim}" height="{h + 2 * rim}" rx="{r + rim}" fill="{WHITE}"/>'
            f'<rect x="{x - 3}" y="{y - 3}" width="{w + 6}" height="{h + 6}" rx="{r + 3}" fill="{CINN}"/>'
            f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}"/>'
            f'<g clip-path="url(#c{uid})"><rect x="{x}" y="{y}" width="{w}" height="{h}" fill="url(#g{uid})"/>'
            f'<path d="{ring(-5)}" fill="{MOCHA}" fill-opacity=".14" fill-rule="evenodd"/>'
            f'<path d="{ring(3)}" fill="#FFF" fill-opacity=".65" fill-rule="evenodd"/>'
            f'<rect x="{x + r * .45}" y="{y + h * .13}" width="{hw}" height="{hh}" rx="{hh / 2}" fill="#FFF" fill-opacity=".85" transform="rotate(-6 {x + r * .45 + hw / 2} {y + h * .13 + hh / 2})"/>'
            f'<circle cx="{x + r * .45 + hw * 1.6}" cy="{y + h * .17}" r="{hh / 2}" fill="#FFF" fill-opacity=".85"/></g>')
    return defs, body


def text(x, y, s, family, weight, size, fill=MOCHA, anchor="middle", extra=""):
    return f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-family="{family}" font-weight="{weight}" font-size="{size}" fill="{fill}" {extra}>{s}</text>'


def rim_text(x, y, s, size, uid, anchor="middle"):
    """Display title with the white die-cut rim and soft cinnamon shadow."""
    offs = [(3, 0), (-3, 0), (0, 3), (0, -3), (2, 2), (-2, 2), (2, -2), (-2, -2)]
    rim = "".join(f'<text x="{x + dx}" y="{y + dy}">{s}</text>' for dx, dy in offs)
    return (blur(f"t{uid}", 5),
            f'<g font-family="DynaPuff" font-weight="700" font-size="{size}" letter-spacing="{-size * .015}" text-anchor="{anchor}">'
            f'<g fill="{CINN}" opacity=".4" filter="url(#t{uid})" transform="translate(0 7)"><text x="{x}" y="{y}">{s}</text></g>'
            f'<g fill="#FFF">{rim}</g><text x="{x}" y="{y}" fill="{MOCHA}">{s}</text></g>')


def render(svg_dir, png_dir, name, svg):
    """Write the SVG and screenshot it at 2x with a transparent background."""
    path = f"{svg_dir}/{name}.svg"
    open(path, "w").write(svg)
    w = math.ceil(float(svg.split('width="', 1)[1].split('"')[0]))
    h = math.ceil(float(svg.split('height="', 1)[1].split('"')[0]))
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--default-background-color=00000000",
                    "--force-device-scale-factor=2", f"--window-size={w},{h}", f"--screenshot={png_dir}/{name}.png", f"file://{path}"],
                   check=True, capture_output=True)


def sticker(uid, shapes, fill_svg, rim=13, line=4, shadow_blur=4, shadow_dy=4):
    """Die-cut sticker: blurred cinnamon shadow, white rim, cinnamon outline, then the art."""
    defs = blur(f"s{uid}", shadow_blur)
    body = (f'<g filter="url(#s{uid})" opacity=".2" transform="translate(0 {shadow_dy})" fill="{CINN}" stroke="{CINN}" stroke-width="{rim}" stroke-linejoin="round">{shapes}</g>'
            f'<g fill="{WHITE}" stroke="{WHITE}" stroke-width="{rim}" stroke-linejoin="round">{shapes}</g>'
            f'<g fill="{CINN}" stroke="{CINN}" stroke-width="{line}" stroke-linejoin="round">{shapes}</g>{fill_svg}')
    return defs, body


def treat_icon(uid, tx, ty, s):
    """Dog treat bone with a face, peachy jam, 64-unit box."""
    shapes = ('<rect x="15" y="26" width="34" height="12" rx="3"/><circle cx="15" cy="23" r="8"/><circle cx="15" cy="41" r="8"/>'
              '<circle cx="49" cy="23" r="8"/><circle cx="49" cy="41" r="8"/>')
    tilt = "rotate(-24 32 32)"
    art = (f'<clipPath id="bn{uid}">{shapes}</clipPath>'
           f'<g transform="{tilt}"><g fill="#FFB07C">{shapes}</g>'
           f'<g clip-path="url(#bn{uid})"><rect x="0" y="35" width="64" height="20" fill="{TOMATO}" fill-opacity=".45"/></g>'
           f'<ellipse cx="13" cy="20" rx="3.6" ry="2" fill="#FFF" fill-opacity=".85" transform="rotate(-35 13 20)"/>'
           f'<circle cx="47" cy="20.5" r="1.4" fill="#FFF" fill-opacity=".8"/>'
           f'<circle cx="27.5" cy="30.5" r="1.7" fill="{MOCHA}"/><circle cx="36.5" cy="30.5" r="1.7" fill="{MOCHA}"/>'
           f'<path d="M30 33.5Q32 35.5 34 33.5" fill="none" stroke="{MOCHA}" stroke-width="1.3" stroke-linecap="round"/>'
           f'<ellipse cx="24.5" cy="34" rx="2" ry="1.1" fill="{PEONY}"/><ellipse cx="39.5" cy="34" rx="2" ry="1.1" fill="{PEONY}"/></g>')
    d, b = sticker(f"tr{uid}", f'<g transform="{tilt}">{shapes}</g>', art, rim=11, line=5, shadow_blur=2, shadow_dy=3)
    return d, f'<g transform="translate({tx} {ty}) scale({s})">{b}</g>'
