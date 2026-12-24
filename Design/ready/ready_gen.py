"""Bakery send-off: the "Ready?" title in the wordmark style and the "Let's Go!" button (rest, selected, pressed)."""
import os, sys

DESIGN = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path[:0] = [DESIGN, f"{DESIGN}/pause"]
from sticker import ROOT, CINN, PEONY, WHITE, blur, doc, render
from pause_gen import BTN_W, BTN_CANVAS_H, button_svg

SVG_DIR = f"{ROOT}/Design/ready/sprites"
PNG_DIR = f"{ROOT}/Assets/UI Images/Ready"
os.makedirs(SVG_DIR, exist_ok=True)
os.makedirs(PNG_DIR, exist_ok=True)

WORDMARK_PINK = "#FFB3BE"
ROTATE = [-4, 3, -2, 4, -3, 2]
NUDGE = [0, -6, 2, -8, 0, -4]


def title_svg(word="Ready?", size=150):
    """The wordmark recipe: DynaPuff Bold, each letter tilted and nudged, soft shadow, 30 px white rim, 9 px cinnamon outline, pink fill."""
    w, h = 640, 260
    dy = " ".join(str(b - a) for a, b in zip([0] + NUDGE, NUDGE))
    attrs = (f'x="{w / 2}" y="{h / 2 + size * .36}" text-anchor="middle" font-family="DynaPuff" font-weight="700" font-size="{size}" '
             f'letter-spacing="4" rotate="{" ".join(map(str, ROTATE))}" dy="{dy}" stroke-linejoin="round" paint-order="stroke"')
    body = (f'<g filter="url(#sh)" opacity=".3" transform="translate(0 8)"><text {attrs} fill="{CINN}" stroke="{CINN}" stroke-width="30">{word}</text></g>'
            f'<text {attrs} fill="{WHITE}" stroke="{WHITE}" stroke-width="30">{word}</text>'
            f'<text {attrs} fill="{WORDMARK_PINK}" stroke="{CINN}" stroke-width="9">{word}</text>')
    return doc("ready-title", w, h, blur("sh", 6), body, fonts=("dyna700",))


render(SVG_DIR, PNG_DIR, "ready-title", title_svg())
for state in ("rest", "selected", "pressed"):
    name = f"lets-go-button-{state}"
    render(SVG_DIR, PNG_DIR, name, button_svg(name, "Let's Go!", PEONY, state))
print({"title": [640, 260], "button": [BTN_W, BTN_CANVAS_H]})
