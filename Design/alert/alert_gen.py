import base64, io, math, os, sys
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from sticker import ROOT, doc, render

SVG_DIR = f"{ROOT}/Design/alert/sprites"
PNG_DIR = f"{ROOT}/Assets/UI Images/Enemy Alert"
os.makedirs(SVG_DIR, exist_ok=True)

S, R, INNER, TAIL, SPREAD, FILL = 216, 80, 70, 24, 9, "#2E2C2B"
C = S / 2
ART = {"cat-alert": "Black leaping cat on electric violet.png", "bird-alert": "Swooping Black Crow on Lime Green.png"}

for name, file in ART.items():
    img = Image.open(f"{PNG_DIR}/{file}").convert("RGB").resize((INNER * 4, INNER * 4), Image.LANCZOS)
    buf = io.BytesIO()
    img.save(buf, "PNG")
    data = base64.b64encode(buf.getvalue()).decode()
    defs = f'<clipPath id="art"><circle cx="{C}" cy="{C}" r="{INNER}"/></clipPath>'
    body = (f'<circle cx="{C}" cy="{C}" r="{R}" fill="{FILL}" fill-opacity=".55"/>'
            f'<image href="data:image/png;base64,{data}" x="{C - INNER}" y="{C - INNER}" width="{INNER * 2}" height="{INNER * 2}" clip-path="url(#art)"/>')
    render(SVG_DIR, PNG_DIR, name, doc(name, S, S, defs, body))

s = math.radians(SPREAD)
bx, by = C + R * math.cos(s), R * math.sin(s)
tail = f'<path d="M{C + R + TAIL} {C}L{bx:.2f} {C + by:.2f}A{R} {R} 0 0 0 {bx:.2f} {C - by:.2f}Z" fill="{FILL}" fill-opacity=".55"/>'
render(SVG_DIR, PNG_DIR, "alert-tail", doc("alert-tail", S, S, "", tail))
