"""Renders the ten safety-plate icons to Assets/Resources/UiIcons/*.png (issue #21, ledger D2).
Drawings come from build_ui_panel_layouts.py; text inside them uses the game's monogram font; 2x of the on-screen size at 1080 tall.
Run: python docs/plans/src/export_ui_icons.py"""
import subprocess, sys, tempfile
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_ui_panel_layouts as b

ROOT = b.ROOT
OUT = ROOT / "Assets/Resources/UiIcons"
FONT_URL = (ROOT / "Assets/Art/monogram.ttf").as_uri()
CHROME = "C:/Program Files/Google/Chrome/Application/chrome.exe"
UNIT = 3  # px per drawing unit in the file; the plate shows them at 1.5 px per unit (2x export)
PAD_X, PAD_Y, H = 3, 5, 32  # drawings reach about 3 units outside their box (prohibition ring)
INK = b.INK

# file name -> picto kind (furnace and miner fuel rows reuse "fuel")
ICONS = {"fuel": "fuel", "sell": "sell", "nofuel": "empty", "orefuel": "orefuel", "back": "back", "side": "side", "deposit": "deposit", "offdeposit": "offdeposit"}


def wrap(body, w, h):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{w*UNIT}" height="{h*UNIT}" viewBox="0 0 {w} {h}" font-family="MonoIco">'
            f'<style>@font-face{{font-family:MonoIco;src:url("{FONT_URL}")}}</style>{body}</svg>')


def tag(ok):
    c, mark = ("#1f7a3a", '<polyline points="3,6.5 5.2,9 9.2,3.5" fill="none" stroke="#fff" stroke-width="1.8"/>') if ok else \
        ("#ff5a4a", '<path d="M3.2,3.2 L8.8,8.8 M8.8,3.2 L3.2,8.8" stroke="#fff" stroke-width="1.8"/>')
    return wrap(f'<rect width="12" height="12" fill="{c}"/>{mark}', 12, 12)


def shot(name, svg):
    d = Path(tempfile.mkdtemp()); f = d / f"{name}.svg"; f.write_text(svg, encoding="utf-8")
    m = svg.split('width="')[1].split('"')[0], svg.split('height="')[1].split('"')[0]
    out = OUT / f"{name}.png"
    subprocess.run([CHROME, "--headless", f"--screenshot={out}", f"--window-size={m[0]},{m[1]}", "--default-background-color=00000000",
                    "--hide-scrollbars", "--allow-file-access-from-files", f.as_uri()], check=True, timeout=60, capture_output=True)
    print("wrote", out)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for name, kind in ICONS.items():
        g, w = b.pictos(kind, 0, 0, INK)
        shot(name, wrap(f'<g transform="translate({PAD_X},{PAD_Y})">{g}</g>', w + 2 * PAD_X, H))
    shot("tick", tag(True)); shot("cross", tag(False))
    # warning triangle for the band: yellow on the black band, black "!" in monogram
    shot("warn", wrap(f'<polygon points="10,1 19,17 1,17" fill="{b.SAFETY_Y}"/><text x="10" y="15.5" font-size="14" fill="{INK}" text-anchor="middle">!</text>', 20, 18))
    # hazard stripe tile (tileable): 32 px, yellow/black diagonals, 2x of a 16 px tile on screen
    from PIL import Image
    N = 32; im = Image.new("RGB", (N, N)); y_, k_ = (0xF2, 0xC2, 0x00), (0x11, 0x11, 0x11)
    im.putdata([k_ if (x + y) % N < N // 2 else y_ for y in range(N) for x in range(N)]); im.save(OUT / "stripe.png"); print("wrote stripe")
