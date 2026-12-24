"""HUD bark hint: the Shift keycap and "Bark!" on a peony-bundle danger pill, shown top center while a cat or bird hunts the cake."""
import os, sys

DESIGN = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path[:0] = [DESIGN, f"{DESIGN}/pause"]
from sticker import ROOT, PEONY, render, doc, text, jelly_pill
from pause_gen import KH, key_group, key_width

RIM, KEY_TOP, INSET, LABEL_GAP, LABEL_W, END = 6, 16, 10, 20, 84, 30
PILL_X, PILL_Y = RIM + 4, KEY_TOP - INSET
PILL_H = KH + 2 * INSET
KEY_W = key_width("Shift")
KEY_X = PILL_X + 22 + KEY_W / 2
LABEL_X = KEY_X + KEY_W / 2 + LABEL_GAP
PILL_W = LABEL_X + LABEL_W + END - PILL_X

defs, body = jelly_pill("bh", PILL_X, PILL_Y, PILL_W, PILL_H, PEONY, rim=RIM, shadow=6, shadow_dy=6)
d, b, cy, _ = key_group("b", ["Shift"], KEY_X, KEY_TOP)
defs, body = defs + d, body + b + text(LABEL_X, cy + 11, "Bark!", "Albert Sans", 700, 34, anchor="start")
w, h = PILL_X + PILL_W + RIM + 4, PILL_Y + PILL_H + RIM + 18

render(f"{ROOT}/Design/hud/sprites", f"{ROOT}/Assets/UI Images/HUD", "bark-hint",
       doc("bark-hint", w, h, defs, body, fonts=("dyna700", "albert700")))
print({"size": [w, h]})
