import os, sys
from PIL import ImageFont
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from sticker import ROOT, WHITE, doc, text, render

SVG_DIR = f"{ROOT}/Design/ouch/sprites"
PNG_DIR = f"{ROOT}/Assets/UI Images/Ouch"
os.makedirs(SVG_DIR, exist_ok=True)
os.makedirs(PNG_DIR, exist_ok=True)

SIZE, H, h, PAD, FILL = 32, 76, 64, 38, "#2E2C2B"
FONT = ImageFont.truetype(f"{ROOT}/Assets/Fonts/AlbertSans-Bold.ttf", SIZE)
LINES = {"ouch": "Ouch!", "hey": "Hey!", "watch-it": "Watch it!", "oof": "Oof!", "bad-dog": "Bad dog!"}

for name, line in LINES.items():
    W = max(h * 2, round(FONT.getlength(line)) + PAD * 2)
    cx = W / 2
    body = (f'<rect width="{W}" height="{h}" rx="{h / 2}" fill="{FILL}" fill-opacity=".55"/>'
            f'<path d="M{cx - 9} {h}L{cx} {H}L{cx + 9} {h}Z" fill="{FILL}" fill-opacity=".55"/>'
            + text(cx, h / 2 + 11, line, "Albert Sans", 700, SIZE, WHITE))
    render(SVG_DIR, PNG_DIR, f"{name}-bubble", doc(f"{name}-bubble", W, H, "", body, fonts=("albert700",)))
