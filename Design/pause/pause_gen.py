import json, os, sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from sticker import *

SVG_DIR = f"{ROOT}/Design/pause/sprites"
PNG_DIR = f"{ROOT}/Assets/UI Images/Pause"
os.makedirs(SVG_DIR, exist_ok=True)
os.makedirs(PNG_DIR, exist_ok=True)

CONTROLS = [
    (["W", "A", "S", "D"], "Move"),
    (["Space"], "Hop"),
    (["Shift"], "Bark"),
    (["Esc"], "Pause"),
]

K, SKIRT, GAP = 56, 8, 10
KH = K + SKIRT
KEY_W = {"Space": 200, "Shift": 136, "Esc": 84}

W, FX, FY, FW, FH, FR = 1300, 50, 70, 1200, 760, 40
H = FY + FH + 60
P = 56
LX, LW = FX + P, 420
RW = 604
RX, RY, RH = FX + FW - P - RW, FY + P, FH - 2 * P
KEY_CX, LABEL_X = RX + 150, RX + 292
RULE_Y = RY + 82
BTN_H, BTN_GAP = 80, 40
TITLE_H, SUB_GAP, BTN_TOP_GAP = 80, 44, 66


def key_width(label):
    return KEY_W.get(label, K)


def keycap(uid, x, y, label):
    """A chunky keyboard key sticker: mocha skirt, chocolate top with gloss, cream DynaPuff glyph."""
    w = key_width(label)
    tx, ty, tw, th = x + 4, y + 2, w - 8, K - 4
    size = 28 if len(label) == 1 else 24
    defs = (blur(f"k{uid}", 4) + f'<clipPath id="kc{uid}"><rect x="{tx}" y="{ty}" width="{tw}" height="{th}" rx="11"/></clipPath>'
            + gloss(f"kg{uid}", ty, th))
    body = (f'<rect x="{x - 5}" y="{y - 5 + 5}" width="{w + 10}" height="{KH + 10}" rx="19" fill="{CINN}" fill-opacity=".24" filter="url(#k{uid})"/>'
            f'<rect x="{x - 5}" y="{y - 5}" width="{w + 10}" height="{KH + 10}" rx="19" fill="{WHITE}"/>'
            f'<rect x="{x - 3}" y="{y - 3}" width="{w + 6}" height="{KH + 6}" rx="17" fill="{CINN}"/>'
            f'<rect x="{x}" y="{y}" width="{w}" height="{KH}" rx="14" fill="{MOCHA}"/>'
            f'<rect x="{tx}" y="{ty}" width="{tw}" height="{th}" rx="11" fill="{CHOC}"/>'
            f'<g clip-path="url(#kc{uid})"><rect x="{tx}" y="{ty}" width="{tw}" height="{th}" fill="url(#kg{uid})" opacity=".55"/>'
            f'<rect x="{tx + 8}" y="{ty + 6}" width="12" height="4.4" rx="2.2" fill="#FFF" fill-opacity=".7" transform="rotate(-6 {tx + 14} {ty + 8})"/>'
            f'<circle cx="{tx + 25}" cy="{ty + 7.5}" r="2.2" fill="#FFF" fill-opacity=".7"/></g>'
            + text(x + w / 2, ty + th / 2 + size * .36, label, "DynaPuff", 700, size, CREAM))
    return defs, body


def key_group(uid, labels, cx, top):
    """One key, or a WASD inverted-T cluster, centered on cx. Returns defs, body, face center y."""
    if labels == ["W", "A", "S", "D"]:
        x0 = cx - (3 * K + 2 * GAP) / 2
        spots = [("W", x0 + K + GAP, top), ("A", x0, top + KH + GAP), ("S", x0 + K + GAP, top + KH + GAP), ("D", x0 + 2 * (K + GAP), top + KH + GAP)]
        h = 2 * KH + GAP
    else:
        spots = [(labels[0], cx - key_width(labels[0]) / 2, top)]
        h = KH
    defs, body = "", ""
    for i, (lab, x, y) in enumerate(spots):
        d, b = keycap(f"{uid}{i}", x, y, lab)
        defs, body = defs + d, body + b
    return defs, body, top + h / 2, h


def pause_icon(cx, cy, s=1.0):
    """The pause sticker: Airplane View disc with mocha bars."""
    r = 30 * s
    d, b = jelly_pill(f"pi{int(cx)}", cx - r, cy - r, 2 * r, 2 * r, AIR, rim=5 * s, shadow=4, shadow_dy=4)
    bw, bh, gap = 9 * s, 26 * s, 7 * s
    b += "".join(f'<rect x="{x}" y="{cy - bh / 2}" width="{bw}" height="{bh}" rx="{bw / 2}" fill="{MOCHA}"/>' for x in (cx - gap / 2 - bw, cx + gap / 2))
    return d, b


def washi(uid, cx, cy, angle, col):
    w, h = 116, 32
    defs = (f'<pattern id="w{uid}" width="16" height="16" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">'
            f'<rect width="16" height="16" fill="#FFF" fill-opacity=".75"/><rect width="8" height="16" fill="{col}" fill-opacity=".8"/></pattern>')
    a, b = w / 2, h / 2
    pts = [(a - (4 if i % 2 else 0), -b + i * h / 4) for i in range(5)]
    pts += [(-x, y) for x, y in reversed(pts)]
    d = "M" + "L".join(f"{x:.1f} {y:.1f}" for x, y in pts) + "Z"
    body = (f'<g transform="translate({cx} {cy}) rotate({angle})">'
            f'<path d="{d}" fill="url(#w{uid})" stroke="{CINN}" stroke-opacity=".25" stroke-width="1.5"/></g>')
    return defs, body


def left_layout():
    block = TITLE_H + SUB_GAP + BTN_TOP_GAP + 2 * BTN_H + BTN_GAP
    top = FY + (FH - block) / 2
    title_cy = top + TITLE_H / 2
    sub_y = top + TITLE_H + SUB_GAP
    b1 = sub_y + BTN_TOP_GAP
    return title_cy, sub_y, b1, b1 + BTN_H + BTN_GAP


def card_svg():
    defs = blur("bp", 12) + f'<clipPath id="cp"><rect x="{FX}" y="{FY}" width="{FW}" height="{FH}" rx="{FR}"/></clipPath>' + grain("gr")
    body = (f'<rect x="{FX - 10}" y="{FY + 2}" width="{FW + 20}" height="{FH + 20}" rx="{FR + 10}" fill="{CINN}" fill-opacity=".2" filter="url(#bp)"/>'
            f'<rect x="{FX - 10}" y="{FY - 10}" width="{FW + 20}" height="{FH + 20}" rx="{FR + 10}" fill="{WHITE}"/>'
            f'<rect x="{FX - 4}" y="{FY - 4}" width="{FW + 8}" height="{FH + 8}" rx="{FR + 4}" fill="{CINN}"/>'
            f'<rect x="{FX}" y="{FY}" width="{FW}" height="{FH}" rx="{FR}" fill="{WHITE}"/>'
            f'<g clip-path="url(#cp)" opacity=".09"><rect x="{FX}" y="{FY}" width="{FW}" height="{FH}" filter="url(#gr)"/></g>'
            f'<rect x="{FX + 12}" y="{FY + 12}" width="{FW - 24}" height="{FH - 24}" rx="{FR - 12}" fill="none" stroke="{CINN}" stroke-opacity=".35" stroke-width="2.5" stroke-dasharray="10 7" stroke-linecap="round"/>')

    rw = 300
    d, b = jelly_pill("rb", W / 2 - rw / 2, FY - 22, rw, 42, AIR, rim=5, shadow=5, shadow_dy=4, shadow_op=.18)
    defs += d
    body += b + text(W / 2, FY + 6, "DELIVERY PAUSED", "Albert Sans", 700, 22, extra='letter-spacing=".66"')

    title_cy, sub_y, _, _ = left_layout()
    d, b = pause_icon(LX + 34, title_cy, 1.15)
    defs += d
    body += b
    d, b = rim_text(LX + 92, title_cy + 26, "Paused", 72, "ti", anchor="start")
    defs += d
    body += b + text(LX, sub_y, "The cake can wait. Briefly.", "Albert Sans", 600, 26, COCOA, anchor="start")

    defs += f'<clipPath id="wc"><rect x="{RX}" y="{RY}" width="{RW}" height="{RH}" rx="24"/></clipPath>' + blur("ws", 6)
    body += (f'<rect x="{RX}" y="{RY + 6}" width="{RW}" height="{RH}" rx="24" fill="{CINN}" fill-opacity=".18" filter="url(#ws)"/>'
             f'<rect x="{RX - 3}" y="{RY - 3}" width="{RW + 6}" height="{RH + 6}" rx="27" fill="{CINN}"/>'
             f'<rect x="{RX}" y="{RY}" width="{RW}" height="{RH}" rx="24" fill="{PARCH}"/>'
             f'<g clip-path="url(#wc)" opacity=".12"><rect x="{RX}" y="{RY}" width="{RW}" height="{RH}" filter="url(#gr)"/></g>')
    for uid, cx, ang, col in [("l", RX + 24, -32, PEONY), ("r", RX + RW - 24, 32, AIR)]:
        d, b = washi(uid, cx, RY + 18, ang, col)
        defs += d
        body += b
    body += (text(RX + RW / 2, RY + 58, "CONTROLS", "Albert Sans", 700, 22, extra='letter-spacing=".66"')
             + f'<path d="M{RX + 36} {RULE_Y}H{RX + RW - 36}" stroke="{CINN}" stroke-opacity=".4" stroke-width="2.5" stroke-dasharray="10 7" stroke-linecap="round"/>')

    heights = [2 * KH + GAP if len(keys) == 4 else KH for keys, _ in CONTROLS]
    gap = (RY + RH - RULE_Y - sum(heights)) / (len(CONTROLS) + 1)
    y = RULE_Y + gap
    for i, (keys, label) in enumerate(CONTROLS):
        d, b, cy, h = key_group(f"r{i}", keys, KEY_CX, y)
        defs += d
        body += b + text(LABEL_X, cy + 7, label, "Albert Sans", 700, 30, anchor="start")
        y += h + gap
    return doc("pause-card", W, H, defs, body, fonts=("dyna700", "albert700", "albert600"))


BTN_PAD = 27
BTN_W = LW + 2 * BTN_PAD
BTN_CANVAS_H = BTN_H + 2 * BTN_PAD + 8


def button_svg(name, label, fill, state):
    """Menu button sprite. state: rest, selected (berry ring, lifted shadow) or pressed (0.95, flat)."""
    x, y = BTN_PAD, BTN_PAD
    pressed, selected = state == "pressed", state == "selected"
    d, b = jelly_pill("bt", x, y, LW, BTN_H, fill, rim=8, shadow=8 if not selected else 11, shadow_dy=2 if pressed else 12 if selected else 8,
                      shadow_op=.2 if pressed else .25 if selected else .22)
    cx, base = BTN_W / 2, y + BTN_H / 2 + 11.5
    b += text(cx, base + 1.5, label, "DynaPuff", 600, 32, "#FFF", extra='fill-opacity=".6"') + text(cx, base, label, "DynaPuff", 600, 32)
    if selected:
        o = 3 + 9 + 2
        b = f'<rect x="{x - o}" y="{y - o}" width="{LW + 2 * o}" height="{BTN_H + 2 * o}" rx="{BTN_H / 2 + o}" fill="none" stroke="{BERRY}" stroke-width="4"/>' + b
    if pressed:
        b = f'<g transform="translate({cx} {y + BTN_H / 2 + 2}) scale(.95) translate({-cx} {-(y + BTN_H / 2)})">{b}</g>'
    return doc(name, BTN_W, BTN_CANVAS_H, d, b, fonts=("dyna600",))


PB = 80
PB_CANVAS = 128
PB_EDGE = (48 - (PB_CANVAS - PB) // 2, 48 - ((PB_CANVAS - PB) // 2 - 4))


def pause_button_svg(name, state):
    """HUD IconButton: 80px Airplane View disc with the mocha ink pause bars."""
    o = (PB_CANVAS - PB) / 2
    pressed, selected = state == "pressed", state == "selected"
    d, b = jelly_pill("pb", o, o - 4, PB, PB, AIR, rim=5, shadow=8, shadow_dy=2 if pressed else 12 if selected else 8, shadow_op=.2 if pressed else .25)
    c = PB_CANVAS / 2
    bw, bh, gap = 12, 34, 10
    b += "".join(f'<rect x="{x}" y="{c - 4 - bh / 2}" width="{bw}" height="{bh}" rx="{bw / 2}" fill="{MOCHA}"/>' for x in (c - gap / 2 - bw, c + gap / 2))
    if selected:
        b = f'<circle cx="{c}" cy="{c - 4}" r="{PB / 2 + 14}" fill="none" stroke="{BERRY}" stroke-width="4"/>' + b
    if pressed:
        b = f'<g transform="translate({c} {c - 2}) scale(.95) translate({-c} {-(c - 4)})">{b}</g>'
    return doc(name, PB_CANVAS, PB_CANVAS, d, b)


def key_svg(label):
    w = key_width(label)
    d, b = keycap("k", 12, 10, label)
    return doc(f"key-{label.lower()}", w + 24, KH + 30, d, b, fonts=("dyna700",))


def preview_svg():
    pw, ph = 1920, 1080
    png = f"file://{PNG_DIR.replace(' ', '%20')}"
    cx0, cy0 = (pw - W) / 2, (ph - H) / 2
    _, _, b1, b2 = left_layout()
    bx = cx0 + LX - BTN_PAD
    defs = (f'<linearGradient id="gm" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{AIR}"/>'
            f'<stop offset=".55" stop-color="{CREAM}"/><stop offset=".56" stop-color="{LIME}"/><stop offset="1" stop-color="#9DB04A"/></linearGradient>')
    body = (f'<rect width="{pw}" height="{ph}" fill="url(#gm)"/>'
            f'<image href="{png}/pause-button-rest.png" x="{pw - PB_EDGE[0] - PB_CANVAS}" y="{PB_EDGE[1]}" width="{PB_CANVAS}" height="{PB_CANVAS}"/>'
            f'<rect width="{pw}" height="{ph}" fill="{MOCHA}" fill-opacity=".45"/>'
            f'<image href="{png}/pause-card.png" x="{cx0}" y="{cy0}" width="{W}" height="{H}"/>'
            f'<image href="{png}/resume-button-selected.png" x="{bx}" y="{cy0 + b1 - BTN_PAD}" width="{BTN_W}" height="{BTN_CANVAS_H}"/>'
            f'<image href="{png}/restart-button-rest.png" x="{bx}" y="{cy0 + b2 - BTN_PAD}" width="{BTN_W}" height="{BTN_CANVAS_H}"/>')
    return doc("pause-menu-preview", pw, ph, defs, body)


def emit(name, svg):
    render(SVG_DIR, PNG_DIR, name, svg)


def ui(x, y):
    return round(x - W / 2, 1), round(H / 2 - y, 1)


if __name__ == "__main__":
    emit("pause-card", card_svg())
    for lab, fill in [("Resume", PEONY), ("Restart", SUN)]:
        for st in ("rest", "selected", "pressed"):
            n = f"{lab.lower()}-button-{st}"
            emit(n, button_svg(n, lab, fill, st))
    for st in ("rest", "selected", "pressed"):
        emit(f"pause-button-{st}", pause_button_svg(f"pause-button-{st}", st))
    for lab in sorted({k for keys, _ in CONTROLS for k in keys}):
        emit(f"key-{lab.lower()}", key_svg(lab))
    render(SVG_DIR, f"{ROOT}/Design/pause", "pause-menu-preview", preview_svg())

    _, _, b1, b2 = left_layout()

    print(json.dumps({
        "card_size": [W, H],
        "resume_button": {"pos": ui(LX + LW / 2, b1 + BTN_H / 2 + 4), "size": [BTN_W, BTN_CANVAS_H]},
        "restart_button": {"pos": ui(LX + LW / 2, b2 + BTN_H / 2 + 4), "size": [BTN_W, BTN_CANVAS_H]},
        "pause_button": {"anchor_top_right_pos": [-PB_EDGE[0], -PB_EDGE[1]], "size": [PB_CANVAS, PB_CANVAS]},
    }, indent=1))
