"""Treat meter sprites: bone icon, tick track, white fill pill, ZOOMIES tag, and a preview of the meter states."""
import base64, os, sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from sticker import ROOT, CINN, CHOC, WHITE, MOCHA, TOMATO, doc, blur, render, text, treat_icon

SVG_DIR = f"{ROOT}/Design/hud/sprites"
PNG_DIR = f"{ROOT}/Assets/UI Images/HUD"
TREATS = 10
NEON = "#A6F53C"
FILL_X, FILL_Y, FILL_W, FILL_H = 23, 20, 324, 28


def bone_svg():
    s = .95
    d, b = treat_icon("tm", 32 - 32 * s, 32 - 32 * s, s)
    return doc("treat-meter-bone", 64, 64, d, b)


def track_svg():
    dots = "".join(f'<circle cx="{x}" cy="{y}" r="2"/>' for x in range(25, 352, 14) for y in (20, 34, 48))
    ticks = "".join(f'<rect x="{FILL_X + FILL_W * i / TREATS - 1.25}" y="{FILL_Y + 7}" width="2.5" height="14" rx="1.25"/>' for i in range(1, TREATS))
    defs = blur("blur16", 8) + '<clipPath id="track"><rect x="18" y="15" width="334" height="38" rx="19"/></clipPath>'
    body = (f'<rect x="10" y="15" width="350" height="54" rx="27" fill="{CINN}" fill-opacity=".2" filter="url(#blur16)"/>'
            f'<rect x="10" y="7" width="350" height="54" rx="27" fill="{WHITE}"/>'
            f'<rect x="15" y="12" width="340" height="44" rx="22" fill="{CINN}"/>'
            f'<rect x="18" y="15" width="334" height="38" rx="19" fill="{CHOC}"/>'
            f'<g clip-path="url(#track)" fill="{WHITE}"><g fill-opacity=".14">{dots}</g><g fill-opacity=".3">{ticks}</g></g>')
    return doc("treat-meter-track", 370, 80, defs, body)


def fill_svg():
    return doc("treat-meter-fill", 64, FILL_H, "", f'<rect width="64" height="{FILL_H}" rx="{FILL_H / 2}" fill="{WHITE}"/>')


def tag_svg(fill):
    defs = (blur("b", 4) + '<clipPath id="face"><rect x="10" y="8" width="112" height="32" rx="10"/></clipPath>'
            '<linearGradient id="sheen" x1="0" y1="6" x2="0" y2="42" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#FFF" stop-opacity=".5"/><stop offset=".5" stop-color="#FFF" stop-opacity="0"/></linearGradient>')
    body = (f'<rect x="5" y="7" width="122" height="42" rx="15" fill="{CINN}" fill-opacity=".18" filter="url(#b)"/>'
            f'<rect x="5" y="3" width="122" height="42" rx="15" fill="{WHITE}"/>'
            f'<rect x="8" y="6" width="116" height="36" rx="12" fill="{CINN}"/>'
            f'<rect x="10" y="8" width="112" height="32" rx="10" fill="{fill}"/>'
            '<g clip-path="url(#face)"><rect x="8" y="6" width="116" height="36" fill="url(#sheen)"/>'
            '<rect x="10" y="8" width="112" height="3" fill="#FFFFFF" fill-opacity=".6"/>'
            f'<rect x="10" y="35" width="112" height="5" fill="{MOCHA}" fill-opacity=".14"/></g>'
            '<rect x="15" y="12" width="9" height="3.4" rx="1.7" fill="#FFFFFF" fill-opacity=".85" transform="rotate(-12 19 14)"/>'
            '<circle cx="27.5" cy="12.6" r="1.4" fill="#FFFFFF" fill-opacity=".85"/>')
    return doc("zoomies-tag", 132, 56, defs, body)


def preview_svg(sprites):
    def img(name, x, y, w, h):
        data = base64.b64encode(open(f"{PNG_DIR}/{name}.png", "rb").read()).decode()
        return f'<image href="data:image/png;base64,{data}" x="{x}" y="{y}" width="{w}" height="{h}" preserveAspectRatio="none"/>'

    def card(x, y, w, face):
        return (f'<rect x="{x + 19}" y="{y + 23}" width="{w - 38}" height="88" rx="44" fill="{CINN}" fill-opacity=".22" filter="url(#blur16)"/>'
                f'<rect x="{x + 19}" y="{y + 15}" width="{w - 38}" height="88" rx="44" fill="{WHITE}"/>'
                f'<rect x="{x + 24}" y="{y + 20}" width="{w - 48}" height="78" rx="39" fill="{CINN}"/>'
                f'<rect x="{x + 27}" y="{y + 23}" width="{w - 54}" height="72" rx="36" fill="{face}"/>')

    def meter(y, amount, zoomies, label):
        w = 494
        fw = max(FILL_H, FILL_W * amount) if amount > 0 else 0
        color = NEON if zoomies else TOMATO
        sprinkle = "".join(img("cake-sprinkles", 138 + i * 64, y + 45, 64, 32) for i in range(6))
        clip = f'<clipPath id="f{y}"><rect x="138" y="{y + 45}" width="{fw}" height="{FILL_H}" rx="{FILL_H / 2}"/></clipPath>'
        return (clip + card(24, y, w, "#E4FBC4" if zoomies else WHITE) + img("treat-meter-bone", 72, y + 36, 46, 46)
                + img("treat-meter-track", 115, y + 25, 370, 80)
                + (f'<g clip-path="url(#f{y})"><rect x="138" y="{y + 45}" width="{fw}" height="{FILL_H}" fill="{color}"/>{sprinkle}</g>' if fw else "")
                + (img("zoomies-tag", 502, y + 35, 132, 56)
                   + text(568, y + 66, "ZOOMIES", "Albert Sans", 700, 22, extra='letter-spacing=".66"') if zoomies else "")
                + text(w + 180, y + 66, label, "Albert Sans", 600, 20, anchor="start"))

    rows = [(0, False, "0 / 10"), (.4, False, "4 / 10"), (.9, False, "9 / 10"), (1, True, "full: ZOOMIES"), (.35, True, "draining")]
    body = f'<rect width="900" height="{40 + 110 * len(rows)}" fill="#FFF8F1"/>' + "".join(meter(20 + i * 110, a, z, l) for i, (a, z, l) in enumerate(rows))
    return doc("treat-meter-preview", 900, 40 + 110 * len(rows), blur("blur16", 8), body, fonts=("albert700", "albert600"))


render(SVG_DIR, PNG_DIR, "treat-meter-bone", bone_svg())
render(SVG_DIR, PNG_DIR, "treat-meter-track", track_svg())
render(SVG_DIR, PNG_DIR, "treat-meter-fill", fill_svg())
render(SVG_DIR, PNG_DIR, "zoomies-tag", tag_svg(NEON))
render(f"{ROOT}/Design/hud", f"{ROOT}/Design/hud", "treat-meter-preview", preview_svg(None))
