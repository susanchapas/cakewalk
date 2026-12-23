"""TreatLoader sprites: the treat that spins, the paper "Fetching" tag with room for the dots, and one dot. Prints the dot positions."""
import json, os, sys
from PIL import ImageFont

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from sticker import *

SVG_DIR = f"{ROOT}/Design/loading/sprites"
PNG_DIR = f"{ROOT}/Assets/UI Images/Loading"

ICON = 112
SIZE, TRACK, PAD_X, PAD_Y, LINE_H, STROKE, RADIUS = 22, 22 * .03, 12, 4, 28, 2, 12
LABEL = "FETCHING"

font = ImageFont.truetype(f"{ROOT}/Assets/Fonts/AlbertSans-Bold.ttf", SIZE)
label_w = font.getlength(LABEL) + TRACK * len(LABEL)
dot_w = font.getlength(".") + TRACK
dot_r = SIZE * .1

M = 8
inner_w, inner_h = PAD_X * 2 + label_w + dot_w * 3, PAD_Y * 2 + LINE_H
W, H = inner_w + STROKE * 2 + M * 2, inner_h + STROKE * 2 + M * 2 + 4


def tag_svg():
    x, y, w, h = M, M, inner_w + STROKE * 2, inner_h + STROKE * 2
    defs = blur("ts", 4) + gloss("tg", y, h)
    base = y + STROKE + PAD_Y + LINE_H * .74
    body = (f'<rect x="{x}" y="{y + 4}" width="{w}" height="{h}" rx="{RADIUS + 3}" fill="{CINN}" fill-opacity=".18" filter="url(#ts)"/>'
            f'<rect x="{x - 3}" y="{y - 3}" width="{w + 6}" height="{h + 6}" rx="{RADIUS + 3}" fill="{WHITE}"/>'
            f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{RADIUS}" fill="{CINN}"/>'
            f'<rect x="{x + STROKE}" y="{y + STROKE}" width="{w - STROKE * 2}" height="{h - STROKE * 2}" rx="{RADIUS - STROKE}" fill="{WHITE}"/>'
            f'<rect x="{x + STROKE}" y="{y + h - STROKE - 3}" width="{w - STROKE * 2}" height="3" rx="1.5" fill="{MOCHA}" fill-opacity=".14"/>'
            + text(x + STROKE + PAD_X, base, LABEL, "Albert Sans", 700, SIZE, anchor="start", extra=f'letter-spacing="{TRACK}"'))
    return doc("fetching-tag", W, H, defs, body, fonts=("albert700",)), base


def dot_svg():
    s = dot_r * 2 + 2
    return doc("fetching-dot", s, s, "", f'<circle cx="{s / 2}" cy="{s / 2}" r="{dot_r}" fill="{MOCHA}"/>')


def treat_svg():
    s = ICON / 64 * .8
    off = (ICON - 64 * s) / 2
    d, b = treat_icon("ld", off, off, s)
    return doc("treat-loader", ICON, ICON, d, b)


svg, base = tag_svg()
render(SVG_DIR, PNG_DIR, "fetching-tag", svg)
render(SVG_DIR, PNG_DIR, "fetching-dot", dot_svg())
render(SVG_DIR, PNG_DIR, "treat-loader", treat_svg())

x0 = M + STROKE + PAD_X + label_w
dots = [round(x0 + dot_w * (i + .5) - TRACK / 2 - W / 2, 1) for i in range(3)]
print(json.dumps({"tag": [round(W, 1), round(H, 1)], "dot_x": dots, "dot_y": round(H / 2 - (base - dot_r), 1)}))
