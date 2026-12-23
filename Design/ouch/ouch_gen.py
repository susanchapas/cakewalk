import os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from sticker import ROOT, WHITE, doc, text, render

SVG_DIR = f"{ROOT}/Design/ouch/sprites"
PNG_DIR = f"{ROOT}/Assets/UI Images/Ouch"
os.makedirs(SVG_DIR, exist_ok=True)
os.makedirs(PNG_DIR, exist_ok=True)

W, H, h = 180, 76, 64
cx = W / 2
body = (f'<rect width="{W}" height="{h}" rx="{h / 2}" fill="#2E2C2B" fill-opacity=".55"/>'
        f'<path d="M{cx - 9} {h}L{cx} {H}L{cx + 9} {h}Z" fill="#2E2C2B" fill-opacity=".55"/>'
        + text(cx, h / 2 + 11, "Ouch!", "Quicksand", 700, 32, WHITE))
render(SVG_DIR, PNG_DIR, "ouch-bubble", doc("ouch-bubble", W, H, "", body, fonts=("quick700",)))
