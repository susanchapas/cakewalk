"""HUD controls hint: the pause card's keycaps and labels, with no card, shown top left while the dog roams the bakery."""
import os, sys

DESIGN = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path[:0] = [DESIGN, f"{DESIGN}/pause"]
from sticker import ROOT, WHITE, render, doc, text
from pause_gen import GAP, K, KEY_CX, LABEL_X, key_group

CONTROLS = [
    (["W", "A", "S", "D"], "Move"),
    (["Space"], "Hop"),
]
PAD, ROW_GAP, SHOW = 16, 22, .75
KEY_X, LABEL_DX = PAD + 5 + (3 * K + 2 * GAP) / 2, LABEL_X - KEY_CX

defs, body, y = "", "", PAD
for i, (keys, label) in enumerate(CONTROLS):
    d, b, cy, kh = key_group(f"h{i}", keys, KEY_X, y)
    defs += d
    body += b + text(KEY_X + LABEL_DX, cy + 10, label, "Albert Sans", 700, 30, anchor="start",
                     extra=f'stroke="{WHITE}" stroke-width="8" stroke-linejoin="round" paint-order="stroke"')
    y += kh + ROW_GAP
w, h = KEY_X + LABEL_DX + 100, y - ROW_GAP + PAD

render(f"{ROOT}/Design/hud/sprites", f"{ROOT}/Assets/UI Images/HUD", "controls-hint",
       doc("controls-hint", w, h, defs, body, fonts=("dyna700", "albert700")))
print({"show_size": [w * SHOW, h * SHOW], "anchor_top_left_pos": [48 - PAD * SHOW, -(48 - (PAD - 5) * SHOW)]})
