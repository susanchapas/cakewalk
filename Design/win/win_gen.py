import base64, math, random, os, subprocess, json

ROOT = "/Users/susanchapas/code/cakewalk"
SVG_DIR = f"{ROOT}/Design/win/sprites"
PNG_DIR = f"{ROOT}/Assets/UI Images/Win"
os.makedirs(SVG_DIR, exist_ok=True)
os.makedirs(PNG_DIR, exist_ok=True)

MOCHA, CINN, COCOA, CREAM, WHITE = "#4A3028", "#7A5446", "#634539", "#FFF8F1", "#FFFFFF"
CHOC, SUN, LIME, PEONY, AIR, TOMATO, CHERRY = "#5C3B2E", "#FFD84A", "#C9DB5A", "#FF9AAA", "#7FB2F0", "#F0845C", "#E8473F"
GUM, LAV = "#FF8EC4", "#C3B6F2"
CONFETTI = [SUN, LIME, PEONY, AIR, TOMATO, GUM, LAV, "#B5BA62", WHITE]


def font(family, weight, file):
    data = base64.b64encode(open(f"{ROOT}/Assets/Fonts/{file}", "rb").read()).decode()
    return f'@font-face{{font-family:"{family}";font-weight:{weight};src:url(data:font/ttf;base64,{data}) format("truetype")}}'


FONTS = {
    "dyna700": font("DynaPuff", 700, "DynaPuff-Bold.ttf"),
    "dyna600": font("DynaPuff", 600, "DynaPuff-SemiBold.ttf"),
    "quick700": font("Quicksand", 700, "Quicksand-Bold.ttf"),
    "quick600": font("Quicksand", 600, "Quicksand-SemiBold.ttf"),
}


def doc(name, w, h, defs, body, fonts=()):
    style = f"<style>{''.join(FONTS[f] for f in fonts)}</style>" if fonts else ""
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">\n'
            f'<title>{name}</title>\n<defs>{style}{defs}</defs>\n{body}\n</svg>')


def blur(id, sd):
    return f'<filter id="{id}" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="{sd}"/></filter>'


def gloss(id, y, h):
    return (f'<linearGradient id="{id}" x1="0" y1="{y}" x2="0" y2="{y + h}" gradientUnits="userSpaceOnUse">'
            '<stop offset="0" stop-color="#FFF" stop-opacity=".5"/><stop offset=".46" stop-color="#FFF" stop-opacity=".15"/>'
            '<stop offset=".54" stop-color="#FFF" stop-opacity="0"/><stop offset="1" stop-color="#4A3028" stop-opacity=".07"/></linearGradient>')


def jelly_pill(uid, x, y, w, h, fill, rim=8, shadow=8, shadow_dy=8, shadow_op=.22):
    """A glossy sticker pill: soft cinnamon shadow, white rim, cinnamon outline, fill, gloss and highlight."""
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


def sticker(uid, shapes, fill_svg, rim=13, line=4, shadow_blur=4, shadow_dy=4):
    """Die-cut sticker: blurred cinnamon shadow, white rim, cinnamon outline, then the art."""
    defs = blur(f"s{uid}", shadow_blur)
    body = (f'<g filter="url(#s{uid})" opacity=".2" transform="translate(0 {shadow_dy})" fill="{CINN}" stroke="{CINN}" stroke-width="{rim}" stroke-linejoin="round">{shapes}</g>'
            f'<g fill="{WHITE}" stroke="{WHITE}" stroke-width="{rim}" stroke-linejoin="round">{shapes}</g>'
            f'<g fill="{CINN}" stroke="{CINN}" stroke-width="{line}" stroke-linejoin="round">{shapes}</g>{fill_svg}')
    return defs, body


def text(x, y, s, family, weight, size, fill=MOCHA, anchor="middle", extra=""):
    return f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-family="{family}" font-weight="{weight}" font-size="{size}" fill="{fill}" {extra}>{s}</text>'


def rim_text(x, y, s, size, uid):
    """Display title with the white die-cut rim and soft cinnamon shadow (same recipe as Splat!)."""
    offs = [(3, 0), (-3, 0), (0, 3), (0, -3), (2, 2), (-2, 2), (2, -2), (-2, -2)]
    letter = -size * .02
    return (blur(f"t{uid}", 5),
            f'<g font-family="DynaPuff" font-weight="700" font-size="{size}" letter-spacing="{letter}" text-anchor="middle">'
            f'<g fill="{CINN}" opacity=".4" filter="url(#t{uid})" transform="translate(0 7)"><text x="{x}" y="{y}">{s}</text></g>'
            f'<g fill="#FFF">{"".join(f"<text x=\"{x + dx}\" y=\"{y + dy}\">{s}</text>" for dx, dy in offs)}</g>'
            f'<text x="{x}" y="{y}" fill="{MOCHA}">{s}</text></g>')


def star_path(cx, cy, R, ratio=.5):
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        rr = R if i % 2 == 0 else R * ratio
        pts.append(f"{cx + rr * math.cos(a):.1f} {cy + rr * math.sin(a):.1f}")
    return "M" + "L".join(pts) + "Z"


def sparkle_path(cx, cy, r):
    k = r * .28
    return f"M{cx} {cy - r}Q{cx + k} {cy - k} {cx + r} {cy}Q{cx + k} {cy + k} {cx} {cy + r}Q{cx - k} {cy + k} {cx - r} {cy}Q{cx - k} {cy - k} {cx} {cy - r}Z"


def star_svg(name, earned):
    W = H = 160
    cx, cy, R = 80, 82, 54
    p = star_path(cx, cy, R)
    shape = f'<path d="{p}"/>'
    face = SUN if earned else "#E9DFD6"
    inner = (f'<clipPath id="sc"><path d="{p}"/></clipPath>' + gloss("sg", cy - R, 2 * R))
    if earned:
        eyes = (f'<ellipse cx="{cx - 13}" cy="{cy + 2}" rx="4.2" ry="5.4" fill="{MOCHA}"/><ellipse cx="{cx + 13}" cy="{cy + 2}" rx="4.2" ry="5.4" fill="{MOCHA}"/>'
                f'<circle cx="{cx - 14.3}" cy="{cy - .4}" r="1.7" fill="#FFF"/><circle cx="{cx + 11.7}" cy="{cy - .4}" r="1.7" fill="#FFF"/>'
                f'<path d="M{cx - 5} {cy + 10}Q{cx} {cy + 15} {cx + 5} {cy + 10}" fill="none" stroke="{MOCHA}" stroke-width="2.6" stroke-linecap="round"/>')
        blush = PEONY
    else:
        eyes = (f'<path d="M{cx - 18} {cy + 3}Q{cx - 13} {cy + 7} {cx - 8} {cy + 3}M{cx + 8} {cy + 3}Q{cx + 13} {cy + 7} {cx + 18} {cy + 3}" fill="none" stroke="{COCOA}" stroke-width="2.6" stroke-linecap="round"/>'
                f'<path d="M{cx - 3} {cy + 12}H{cx + 3}" stroke="{COCOA}" stroke-width="2.4" stroke-linecap="round"/>')
        blush = "#E3C9C2"
    art = (f'<path d="{p}" fill="{face}" stroke="{face}" stroke-width="2" stroke-linejoin="round"/>'
           f'<g clip-path="url(#sc)"><rect x="0" y="0" width="{W}" height="{H}" fill="url(#sg)"/>'
           f'<path d="M0 0H160V160H0ZM{star_path(cx, cy + 5, R)[1:]}" fill="{MOCHA}" fill-opacity=".12" fill-rule="evenodd"/></g>'
           f'<ellipse cx="{cx - 20}" cy="{cy - 22}" rx="9" ry="4.6" fill="#FFF" fill-opacity=".85" transform="rotate(-38 {cx - 20} {cy - 22})"/>'
           f'<circle cx="{cx - 9}" cy="{cy - 30}" r="2.8" fill="#FFF" fill-opacity=".85"/>'
           f'<ellipse cx="{cx - 23}" cy="{cy + 10}" rx="6" ry="3.4" fill="{blush}"/><ellipse cx="{cx + 23}" cy="{cy + 10}" rx="6" ry="3.4" fill="{blush}"/>{eyes}')
    sd, sb = sticker("st", shape, art, rim=16, line=5, shadow_blur=5, shadow_dy=6)
    twinkle = ""
    if earned:
        twinkle = "".join(f'<path d="{sparkle_path(x, y, r)}" fill="#FFF" stroke="{CINN}" stroke-width="1.6" stroke-linejoin="round"/>'
                          for x, y, r in [(136, 30, 10), (24, 128, 7), (146, 112, 5)])
    body = sb + twinkle
    if not earned:
        body = f'<g opacity=".45">{body}</g>'
    return doc(name, W, H, inner + sd, body)


def cake_icon(tx, ty, s):
    """Happy cake with a tiny princess crown, 64-unit box."""
    shapes = ('<path d="M14 34Q14 30 18 30H46Q50 30 50 34V50Q50 54 46 54H18Q14 54 14 50Z"/><path d="M18 22Q18 18 22 18H42Q46 18 46 22V30H18Z"/>'
              '<path d="M22 16L24 4L29 10L32 2L35 10L40 4L42 16Z"/>')
    art = (f'<path d="M14 34Q14 30 18 30H46Q50 30 50 34V50Q50 54 46 54H18Q14 54 14 50Z" fill="#FFE08A"/><path d="M18 22Q18 18 22 18H42Q46 18 46 22V30H18Z" fill="#FFE08A"/>'
           f'<path d="M14 34Q14 30 18 30H46Q50 30 50 34V38Q47 42 44 38Q41 43 37 38Q34 42 31 38Q28 43 24 38Q21 42 18 38Q16 41 14 38Z" fill="{PEONY}"/>'
           f'<path d="M18 22Q18 18 22 18H42Q46 18 46 22V25Q43 29 40 25Q37 29 34 25Q31 29 28 25Q25 29 22 25Q20 28 18 25Z" fill="{PEONY}"/>'
           f'<path d="M18 30H46" stroke="{CINN}" stroke-width="2.5"/>'
           f'<path d="M22 16L24 4L29 10L32 2L35 10L40 4L42 16Z" fill="{SUN}" stroke="{CINN}" stroke-width="2" stroke-linejoin="round"/>'
           f'<circle cx="32" cy="11" r="1.8" fill="{PEONY}"/><circle cx="26" cy="12.5" r="1.2" fill="{AIR}"/><circle cx="38" cy="12.5" r="1.2" fill="{AIR}"/>'
           f'<path d="M23.5 45Q26 42.5 28.5 45M35.5 45Q38 42.5 40.5 45" fill="none" stroke="{MOCHA}" stroke-width="1.8" stroke-linecap="round"/>'
           f'<path d="M29 48Q32 51.5 35 48" fill="{MOCHA}" stroke="{MOCHA}" stroke-width="1.4" stroke-linejoin="round"/>'
           f'<ellipse cx="22" cy="48.5" rx="2.6" ry="1.5" fill="{PEONY}"/><ellipse cx="42" cy="48.5" rx="2.6" ry="1.5" fill="{PEONY}"/>'
           f'<rect x="19" y="33" width="6" height="2.6" rx="1.3" fill="#FFF" fill-opacity=".85" transform="rotate(-12 22 34)"/>'
           f'<circle cx="24" cy="20.5" r=".9" fill="#FFF"/><circle cx="36" cy="21" r=".9" fill="{AIR}"/><circle cx="41" cy="20" r=".9" fill="{LIME}"/><circle cx="30" cy="21.5" r=".9" fill="{SUN}"/>')
    d, b = sticker(f"ck{tx}", shapes, art, rim=11, line=5, shadow_blur=2, shadow_dy=3)
    return d, f'<g transform="translate({tx} {ty}) scale({s})">{b}</g>'


def treat_icon(tx, ty, s):
    """Dog treat bone with a face, peachy jam, 64-unit box."""
    bone = "M18 24A7 7 0 1 1 22 15A7 7 0 0 1 28 22H36A7 7 0 0 1 42 15A7 7 0 1 1 46 24A7 7 0 1 1 46 40A7 7 0 1 1 42 49A7 7 0 0 1 36 42H28A7 7 0 0 1 22 49A7 7 0 1 1 18 40A7 7 0 1 1 18 24Z"
    shape = f'<path d="{bone}" transform="rotate(-18 32 32)"/>'
    art = (f'<g transform="rotate(-18 32 32)"><path d="{bone}" fill="#FFB07C"/>'
           f'<path d="M14 34Q32 40 50 34V40A7 7 0 1 1 46 40A7 7 0 1 1 42 49A7 7 0 0 1 36 42H28A7 7 0 0 1 22 49A7 7 0 1 1 18 40Z" fill="{TOMATO}" fill-opacity=".55"/>'
           f'<ellipse cx="18" cy="22" rx="3.4" ry="1.8" fill="#FFF" fill-opacity=".85" transform="rotate(-30 18 22)"/>'
           f'<circle cx="27" cy="30" r="1.9" fill="{MOCHA}"/><circle cx="37" cy="30" r="1.9" fill="{MOCHA}"/>'
           f'<path d="M29.5 34Q32 36.5 34.5 34" fill="none" stroke="{MOCHA}" stroke-width="1.6" stroke-linecap="round"/>'
           f'<ellipse cx="23.5" cy="34" rx="2.3" ry="1.3" fill="{PEONY}"/><ellipse cx="40.5" cy="34" rx="2.3" ry="1.3" fill="{PEONY}"/></g>')
    d, b = sticker(f"tr{tx}", shape, art, rim=11, line=5, shadow_blur=2, shadow_dy=3)
    return d, f'<g transform="translate({tx} {ty}) scale({s})">{b}</g>'


def heart_path(cx, cy, s):
    return (f"M{cx} {cy + 14 * s}C{cx - 4 * s} {cy + 10 * s} {cx - 18 * s} {cy + 2 * s} {cx - 18 * s} {cy - 7 * s}"
            f"C{cx - 18 * s} {cy - 15 * s} {cx - 8 * s} {cy - 19 * s} {cx} {cy - 10 * s}"
            f"C{cx + 8 * s} {cy - 19 * s} {cx + 18 * s} {cy - 15 * s} {cx + 18 * s} {cy - 7 * s}"
            f"C{cx + 18 * s} {cy + 2 * s} {cx + 4 * s} {cy + 10 * s} {cx} {cy + 14 * s}Z")


def corner_stickers(rng):
    """Princess crown, two hearts and a tiny cake ribbon on the card edge. Returns defs, body, keep-out boxes."""
    crown = "M0 30L-4 0L14 14L28 -6L42 14L60 0L56 30Z"
    crown_t = "translate(132 150) rotate(-20) translate(-28 -12)"
    crown_shape = f'<path d="{crown}" transform="{crown_t}"/>'
    crown_art = (f'<g transform="{crown_t}"><path d="{crown}" fill="{SUN}"/><path d="M0 30L-1 22H57L56 30Z" fill="#F2B93B"/>'
                 f'<circle cx="28" cy="14" r="5" fill="{PEONY}" stroke="{CINN}" stroke-width="2"/><circle cx="11" cy="22" r="3" fill="{AIR}" stroke="{CINN}" stroke-width="1.6"/>'
                 f'<circle cx="45" cy="22" r="3" fill="{LIME}" stroke="{CINN}" stroke-width="1.6"/><circle cx="-4" cy="0" r="4" fill="{SUN}" stroke="{CINN}" stroke-width="2"/>'
                 f'<circle cx="28" cy="-6" r="4" fill="{SUN}" stroke="{CINN}" stroke-width="2"/><circle cx="60" cy="0" r="4" fill="{SUN}" stroke="{CINN}" stroke-width="2"/>'
                 f'<rect x="4" y="6" width="9" height="3.6" rx="1.8" fill="#FFF" fill-opacity=".85" transform="rotate(30 8 8)"/></g>')
    h1, h2 = heart_path(746, 160, 1.7), heart_path(786, 214, .8)
    hearts_shape = f'<path d="{h1}"/><path d="{h2}"/>'
    hearts_art = (f'<path d="{h1}" fill="{PEONY}"/><path d="{h2}" fill="{PEONY}"/>'
                  f'<ellipse cx="733" cy="150" rx="6" ry="3.2" fill="#FFF" fill-opacity=".85" transform="rotate(-35 733 150)"/>'
                  f'<path d="M738 166Q746 172 754 166" fill="none" stroke="{MOCHA}" stroke-width="2.4" stroke-linecap="round"/>'
                  f'<circle cx="736" cy="160" r="2.4" fill="{MOCHA}"/><circle cx="756" cy="160" r="2.4" fill="{MOCHA}"/>')
    h3 = heart_path(118, 806, 1.1)
    small_shape = f'<path d="{h3}"/>'
    small_art = f'<path d="{h3}" fill="{PEONY}"/><ellipse cx="110" cy="800" rx="4" ry="2.2" fill="#FFF" fill-opacity=".85" transform="rotate(-35 110 800)"/>'
    out_d, out_b = "", ""
    for uid, sh, art in [("cr", crown_shape, crown_art), ("ht", hearts_shape, hearts_art), ("hs", small_shape, small_art)]:
        d, b = sticker(uid, sh, art, rim=13, line=4)
        out_d += d
        out_b += b
    keep = [(78, 100, 200, 200), (700, 112, 810, 240), (84, 770, 152, 840)]
    return out_d, out_b, keep


def confetti(rng, face, keep, canvas, n=210):
    fx, fy, fw, fh, fr = face
    W, H = canvas
    per = 2 * (fw + fh)
    out = []
    tries = 0
    while len(out) < n and tries < 20000:
        tries += 1
        t = rng.uniform(0, per)
        if t < fw:
            px, py, nx, ny = fx + t, fy, 0, -1
        elif t < fw + fh:
            px, py, nx, ny = fx + fw, fy + t - fw, 1, 0
        elif t < 2 * fw + fh:
            px, py, nx, ny = fx + fw - (t - fw - fh), fy + fh, 0, 1
        else:
            px, py, nx, ny = fx, fy + fh - (t - 2 * fw - fh), -1, 0
        d = rng.choice([rng.uniform(-22, 10), rng.uniform(10, 80), rng.uniform(10, 80)])
        x, y = px + nx * d + rng.uniform(-6, 6), py + ny * d + rng.uniform(-6, 6)
        corner_d = min(math.hypot(x - cx, y - cy) for cx in (fx, fx + fw) for cy in (fy, fy + fh))
        if corner_d < fr * .4 and d < 0:
            continue
        if not (14 < x < W - 14 and 14 < y < H - 14):
            continue
        if any(a - 8 < x < c + 8 and b - 8 < y < e + 8 for a, b, c, e in keep):
            continue
        out.append(piece(rng, x, y))
    return "".join(out)


def piece(rng, x, y):
    col = rng.choice(CONFETTI)
    rot = rng.uniform(0, 360)
    sc = rng.uniform(1, 1.35)
    kind = rng.choices(["rect", "dot", "sprinkle", "mini", "star", "tri", "ribbon"], [3, 2, 4, 2, 2, 1, 2])[0]
    tr = f'transform="translate({x:.1f} {y:.1f}) rotate({rot:.0f}) scale({sc:.2f})"'
    line = f'stroke="{CINN}"'
    if kind == "rect":
        return f'<rect x="-7" y="-11" width="14" height="22" rx="4" fill="{col}" {line} stroke-width="2" {tr}/>'
    if kind == "dot":
        return f'<circle r="8" fill="{col}" {line} stroke-width="2" {tr}/>'
    if kind == "sprinkle":
        return f'<rect x="-3.5" y="-11" width="7" height="22" rx="3.5" fill="{col}" {line} stroke-width="1.5" {tr}/>'
    if kind == "mini":
        return f'<circle r="5" fill="{col}" {tr}/>'
    if kind == "star":
        return f'<path d="{sparkle_path(0, 0, 11)}" fill="{col}" {tr}/>'
    if kind == "tri":
        return f'<path d="M0 -8L9 8H-9Z" fill="{col}" {tr}/>'
    return f'<rect x="-13" y="-5" width="26" height="10" rx="3" fill="{col}" {line} stroke-width="2" {tr}/>'


W, H = 880, 980
FACE = (124, 128, 632, 720, 36)
STARS = [(214, 456, 90), (312, 432, 118), (440, 400, 160), (568, 432, 118), (666, 456, 90)]
PILL_X, PILL_W, PILL_H = 150, 580, 64
CAKE_Y, TREAT_Y = 520, 610
TRACK = (308, 533, 318, 38)
LAYER_W, LAYER_H, LAYER_GAP = 58.4, 28, 4
BUTTON = (440, 760, 324, 140)


def card_svg():
    rng = random.Random(8)
    fx, fy, fw, fh, fr = FACE
    defs = (blur("bp", 12) + f'<clipPath id="cp"><rect x="{fx}" y="{fy}" width="{fw}" height="{fh}" rx="{fr}"/></clipPath>'
            '<filter id="grain" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".85" numOctaves="2" stitchTiles="stitch"/>'
            '<feColorMatrix values="0 0 0 0 .29  0 0 0 0 .19  0 0 0 0 .16  0 0 0 -1.2 1.05"/></filter>')
    body = (f'<rect x="{fx - 10}" y="{fy + 2}" width="{fw + 20}" height="{fh + 20}" rx="{fr + 10}" fill="{CINN}" fill-opacity=".2" filter="url(#bp)"/>'
            f'<rect x="{fx - 10}" y="{fy - 10}" width="{fw + 20}" height="{fh + 20}" rx="{fr + 10}" fill="{WHITE}"/>'
            f'<rect x="{fx - 4}" y="{fy - 4}" width="{fw + 8}" height="{fh + 8}" rx="{fr + 4}" fill="{CINN}"/>'
            f'<rect x="{fx}" y="{fy}" width="{fw}" height="{fh}" rx="{fr}" fill="{WHITE}"/>'
            f'<g clip-path="url(#cp)" opacity=".09"><rect x="{fx}" y="{fy}" width="{fw}" height="{fh}" filter="url(#grain)"/></g>'
            f'<rect x="{fx + 8}" y="{fy + 8}" width="{fw - 16}" height="{fh - 16}" rx="{fr - 8}" fill="none" stroke="{CINN}" stroke-opacity=".35" stroke-width="2.5" stroke-dasharray="10 7" stroke-linecap="round"/>')

    keep = [(250, 100, 630, 150)]
    sd, sb, skeep = corner_stickers(rng)
    keep += skeep
    body += confetti(rng, (fx - 10, fy - 10, fw + 20, fh + 20, fr + 10), keep, (W, H))
    defs += sd
    body += sb

    rw = 330
    d, b = jelly_pill("rb", W / 2 - rw / 2, fy - 22, rw, 40, PEONY, rim=5, shadow=5, shadow_dy=4, shadow_op=.18)
    defs += d
    body += b + text(W / 2, fy + 5, "BUTTERHILL · LEVEL 1", "Quicksand", 700, 22, extra='letter-spacing=".66"')

    d, b = rim_text(W / 2, fy + 126, "Delivered!", 96, "ti")
    defs += d
    body += b
    sub_y = fy + 176
    body += text(W / 2, sub_y, "Emma got her magic cake!", "Quicksand", 600, 26, COCOA)
    for hx in (W / 2 - 190, W / 2 + 190):
        body += f'<path d="{heart_path(hx, sub_y - 9, .55)}" fill="{PEONY}" stroke="{CINN}" stroke-width="2" stroke-linejoin="round"/>'

    for uid, y, icon, label in [("ck", CAKE_Y, cake_icon, "Cake"), ("tr", TREAT_Y, treat_icon, "Treats")]:
        d, b = jelly_pill(uid, PILL_X, y, PILL_W, PILL_H, SUN)
        defs += d
        body += b
        d, b = icon(PILL_X + 10, y + 2, .9)
        defs += d
        body += b + text(PILL_X + 76, y + 41, label, "Quicksand", 600, 25, anchor="start")

    tx, ty, tw, th = TRACK
    dots = "".join(f'<circle cx="{x}" cy="{y}" r="2"/>' for x in range(tx + 7, tx + tw, 14) for y in (ty + 5, ty + 19, ty + 33))
    defs += f'<clipPath id="tk"><rect x="{tx}" y="{ty}" width="{tw}" height="{th}" rx="{th / 2}"/></clipPath>'
    body += (f'<rect x="{tx - 3}" y="{ty - 3}" width="{tw + 6}" height="{th + 6}" rx="{th / 2 + 3}" fill="{CINN}"/>'
             f'<rect x="{tx}" y="{ty}" width="{tw}" height="{th}" rx="{th / 2}" fill="{CHOC}"/>'
             f'<g clip-path="url(#tk)" fill="#FFF" fill-opacity=".14">{dots}</g>')
    return doc("win-card", W, H, defs, body, fonts=("dyna700", "quick700", "quick600"))


def layer_svg():
    w, h = LAYER_W, LAYER_H
    rng = random.Random(3)
    sprinkles = "".join(
        f'<rect x="-1.4" y="-4" width="2.8" height="8" rx="1.4" fill="{rng.choice([WHITE, SUN, AIR, LIME, "#FFF8F1"])}" transform="translate({x:.1f} {rng.uniform(7, 21):.1f}) rotate({rng.uniform(0, 180):.0f})"/>'
        for x in [7 + i * 6.6 for i in range(7)])
    return doc("win-layer", w, h, f'<clipPath id="l"><rect width="{w}" height="{h}" rx="{h / 2}"/></clipPath>',
               f'<rect width="{w}" height="{h}" rx="{h / 2}" fill="{PEONY}"/><g clip-path="url(#l)">{sprinkles}'
               f'<rect x="8" y="4" width="14" height="4" rx="2" fill="#FFF" fill-opacity=".7"/></g>')


def button_svg(name, label, pressed):
    w, h = BUTTON[2], BUTTON[3]
    fw = w - 54
    d, b = jelly_pill("bt", 27, 27, fw, 78, PEONY, rim=8, shadow=8, shadow_dy=2 if pressed else 8, shadow_op=.2 if pressed else .22)
    b += (text(w / 2, 79, label, "DynaPuff", 600, 32, "#FFF", extra='fill-opacity=".6"') + text(w / 2, 77.5, label, "DynaPuff", 600, 32))
    if pressed:
        b = f'<g transform="translate({w / 2} 68) scale(.95) translate({-w / 2} -66)">{b}</g>'
    return doc(name, w, h, d, b, fonts=("dyna600",))


SPRINKLE_COLORS = {"pink": PEONY, "sun": SUN, "lime": LIME, "blue": AIR, "jam": TOMATO, "gum": GUM, "lavender": LAV, "white": WHITE}


def sprinkle_svg(name, col):
    return doc(name, 16, 36, "", f'<rect x="3" y="3" width="10" height="30" rx="5" fill="{col}" stroke="{CINN}" stroke-width="2"/>'
                              f'<rect x="5.5" y="7" width="2.6" height="9" rx="1.3" fill="#FFF" fill-opacity=".7"/>')


CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"


def render(name, svg):
    path = f"{SVG_DIR}/{name}.svg"
    open(path, "w").write(svg)
    w = svg.split('width="', 1)[1].split('"')[0]
    h = svg.split('height="', 1)[1].split('"')[0]
    w, h = math.ceil(float(w)), math.ceil(float(h))
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--default-background-color=00000000",
                    "--force-device-scale-factor=2", f"--window-size={w},{h}", f"--screenshot={PNG_DIR}/{name}.png", f"file://{path}"],
                   check=True, capture_output=True)


render("win-card", card_svg())
render("star-full", star_svg("star-full", True))
render("star-empty", star_svg("star-empty", False))
render("win-layer", layer_svg())
render("play-again-button-rest", button_svg("play-again-button-rest", "Play again", False))
render("play-again-button-pressed", button_svg("play-again-button-pressed", "Play again", True))
for n, c in SPRINKLE_COLORS.items():
    render(f"sprinkle-{n}", sprinkle_svg(f"sprinkle-{n}", c))


def ui(x, y):
    return round(x - W / 2, 1), round(H / 2 - y, 1)


tx, ty, tw, th = TRACK
pos = {
    "stars": [(ui(x, y), s) for x, y, s in STARS],
    "layers": [ui(tx + 5 + LAYER_W / 2 + i * (LAYER_W + LAYER_GAP), ty + th / 2) for i in range(5)],
    "cake_count": ui(PILL_X + PILL_W - 24, CAKE_Y + PILL_H / 2),
    "treat_count": ui(PILL_X + PILL_W - 24, TREAT_Y + PILL_H / 2),
    "button": ui(BUTTON[0], BUTTON[1]),
}
print(json.dumps(pos, indent=1))
