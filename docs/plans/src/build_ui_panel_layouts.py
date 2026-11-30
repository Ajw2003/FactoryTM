"""Builds docs/plans/ui-panel-layouts.html from the approved page template (docs/plans/ui-look.html).

Mockups are SVGs drawn in the UiTheme colours (Assets/Resources/UiTheme.asset); "before" pictures are the
step 6 captures in docs/qa/factory-computer-look/step6/. Run: python docs/plans/src/build_ui_panel_layouts.py
"""
import base64, io, json, re, urllib.parse
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
TEMPLATE = ROOT / "docs/plans/ui-look.html"
OUT = ROOT / "docs/plans/ui-panel-layouts.html"
SHOTS = ROOT / "docs/qa/factory-computer-look/step6"
# Review state for the stamp: round 1 found 15 problems, all applied, not re-reviewed, so open risks remain.
REVIEW = ("open-risks", 1)
PLUGIN_SCRIPTS = Path.home() / "AppData/Local/Claude-Data/claude_pzs8sxrjxfjjc/rpm/1ba9e440/ded29c94/plugin_014vGFxXwrWPGd4WmFN6DvkZ/scripts"  # shortcut: machine-local plugin path; set REVIEW = None on another machine

# UiTheme.asset values
AMB, DET, PRS, RED, BG, FRM = "#ffb000", "#c48600", "#ffd866", "#ff5a4a", "#120c02", "#5a5a52"
W, H = 480, 270  # same 16:9 shape as the 1920x1080 captures, so before/after line up
FONT = 'font-family="Courier New, monospace" font-weight="bold"'


def esc(t):
    return t.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


def svg(body, w=W, h=H):
    s = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}" {FONT}>'
         f'<defs><pattern id="scan" width="4" height="3" patternUnits="userSpaceOnUse">'
         f'<rect width="4" height="1" fill="#000" opacity="0.18"/></pattern></defs>{body}</svg>')
    return "data:image/svg+xml," + urllib.parse.quote(s)


def shot(name):
    im = Image.open(SHOTS / name).convert("RGB").resize((640, 360), Image.LANCZOS)
    b = io.BytesIO(); im.save(b, "JPEG", quality=78)
    return "data:image/jpeg;base64," + base64.b64encode(b.getvalue()).decode()


def text(x, y, t, size=9, fill=AMB, anchor="start"):
    return f'<text x="{x}" y="{y}" font-size="{size}" fill="{fill}" text-anchor="{anchor}">{esc(t)}</text>'


def world(dim=0.0):
    """A flat stand-in for the map: grass, dirt patches, the player."""
    b = f'<rect width="{W}" height="{H}" fill="#3b6b2a"/>'
    for x, y, w, h in [(20, 40, 90, 60), (150, 20, 70, 110), (60, 150, 120, 70), (250, 90, 110, 80), (380, 30, 80, 90), (330, 190, 120, 60)]:
        b += f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="#8a5a32"/>'
    b += '<circle cx="200" cy="135" r="7" fill="#2b3550"/>'
    if dim:
        b += f'<rect width="{W}" height="{H}" fill="#000" opacity="{dim}"/>'
    return b


def hud():
    return text(6, 14, "$120", 10) + text(6, 28, "30 / 30", 9) + \
        f'<rect x="150" y="4" width="180" height="14" fill="{BG}" opacity="0.9"/>' + text(156, 14, "> Mine Coal (0/5)", 8)


def window(x, y, w, h, title, status=None, frame="screws", close=True, title_fill=AMB):
    """The shared terminal window: bezel, screws, title bar, close key, status line, scan lines."""
    b = ""
    if frame == "screws":
        b += f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="5" fill="{FRM}"/>'
        b += f'<rect x="{x+1}" y="{y+1}" width="{w-2}" height="2" fill="#7a7a70"/>'  # top highlight
        for sx, sy in [(x+5, y+5), (x+w-5, y+5), (x+5, y+h-5), (x+w-5, y+h-5)]:
            b += f'<circle cx="{sx}" cy="{sy}" r="2.4" fill="#2e2e2a"/><line x1="{sx-1.6}" y1="{sy}" x2="{sx+1.6}" y2="{sy}" stroke="#8a8a80" stroke-width="0.8"/>'
        ix, iy, iw, ih = x+9, y+9, w-18, h-18
    else:
        b += f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{FRM}"/>'
        ix, iy, iw, ih = x+3, y+3, w-6, h-6
    b += f'<rect x="{ix}" y="{iy}" width="{iw}" height="{ih}" fill="{BG}"/>'
    # title bar
    b += f'<rect x="{ix}" y="{iy}" width="{iw}" height="20" fill="#241a06"/>'
    b += f'<line x1="{ix}" y1="{iy+20}" x2="{ix+iw}" y2="{iy+20}" stroke="{DET}" stroke-width="1"/>'
    b += text(ix+6, iy+14, title, 10, title_fill)
    if close:
        b += f'<rect x="{ix+iw-19}" y="{iy+2}" width="17" height="16" fill="none" stroke="{AMB}" stroke-width="1.5"/>' + text(ix+iw-10.5, iy+14, "X", 10, AMB, "middle")
    if status:
        b += f'<line x1="{ix}" y1="{iy+ih-14}" x2="{ix+iw}" y2="{iy+ih-14}" stroke="{DET}" stroke-width="0.8"/>'
        b += text(ix+6, iy+ih-4, status, 7, DET)
    b += f'<rect x="{ix}" y="{iy}" width="{iw}" height="{ih}" fill="url(#scan)"/>'
    return b, (ix, iy+22, iw, ih-22-(16 if status else 0))


def key(x, y, w, h, label, selected=False, fill=AMB):
    """A button drawn as a terminal key: outlined, filled only when selected or pressed."""
    if selected:
        return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{fill}"/>' + text(x+8, y+h/2+3.5, "> " + label, 9, BG)
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="none" stroke="{fill}" stroke-width="1.5"/>' + text(x+8, y+h/2+3.5, "  " + label, 9, fill)


def slot(x, y, w, h, label, sub=None):
    b = f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="none" stroke="{AMB}" stroke-width="1.5"/>'
    b += f'<rect x="{x+w/2-9}" y="{y+h/2-14}" width="18" height="18" fill="#3a2a0a"/>'
    b += text(x+w/2, y+h-8, label, 8, AMB, "middle")
    if sub:
        b += text(x+w/2, y+12, sub, 7, DET, "middle")
    return b


def building_contents(cx, cy, cw, ch):
    """IDT contents: FUEL and SELL slots, as today (BuildingUiManager.cs:377-378)."""
    g = 10; sw = (cw - 3*g) / 2
    return text(cx+cw/2, cy+12, "REACTOR INTAKE", 8, DET, "middle") + \
        slot(cx+g, cy+20, sw, ch-28, "FUEL") + slot(cx+2*g+sw, cy+20, sw, ch-28, "SELL")


def bld_docked():
    w, (cx, cy, cw, ch) = window(262, 26, 210, 236, "IDT REACTOR MODULE", "STATUS: ONLINE")
    return svg(world() + hud() + w + building_contents(cx+4, cy+4, cw-8, ch-8))


def bld_centre():
    w, (cx, cy, cw, ch) = window(130, 40, 220, 200, "IDT REACTOR MODULE", "STATUS: ONLINE")
    return svg(world(0.55) + hud() + w + building_contents(cx+4, cy+4, cw-8, ch-8))


def bld_drawer():
    w, (cx, cy, cw, ch) = window(4, 150, 472, 116, "IDT REACTOR MODULE", "STATUS: ONLINE")
    return svg(world() + hud() + w + building_contents(cx+120, cy, cw-240, ch))


def furnace_docked():
    w, (cx, cy, cw, ch) = window(262, 26, 210, 236, "FURNACE", "STATUS: SMELTING")
    b = slot(cx+12, cy+40, 66, 80, "FUEL", "COAL x4") + slot(cx+cw-78, cy+40, 66, 80, "OUTPUT", "IRON x2")
    b += text(cx+cw/2, cy+78, ">>", 12, DET, "middle")
    bx, by, bw = cx+12, cy+140, cw-24
    b += text(bx, by-4, "COOK", 7, DET) + f'<rect x="{bx}" y="{by}" width="{bw}" height="12" fill="none" stroke="{AMB}"/>'
    for i in range(int(bw // 8 * 0.6)):
        b += f'<rect x="{bx+2+i*8}" y="{by+2}" width="6" height="8" fill="{AMB}"/>'
    return svg(world() + hud() + w + b)


def pause_after():
    w, (cx, cy, cw, ch) = window(140, 40, 200, 200, "SYSTEM PAUSED", "DAY 3   $120   ORE 48")
    b = ""
    for i, (l, s) in enumerate([("RESUME", True), ("VIEW STATS", False), ("SETTINGS", False), ("ABORT RUN", False)]):
        b += key(cx+14, cy+14+i*34, cw-28, 26, l, s)
    return svg(world(0.6) + w + b)


def store_list():
    w, (cx, cy, cw, ch) = window(20, 22, 440, 230, "DECK_04 // STORE", "LOG: SYS READY. TYPE COMMAND OR CLICK MODULES.")
    b = key(cx+8, cy+4, 90, 18, "UPGRADES", True) + key(cx+104, cy+4, 90, 18, "SAT MAP")
    b += key(cx+8, cy+ch-28, 40, 24, "<") + text(cx+108, cy+ch-12, "PAGE 1/4", 8, AMB, "middle") + key(cx+168, cy+ch-28, 40, 24, ">")
    rows = [("AMMO PACK x30", "$15"), ("HEALTH PACK x1", "$30"), ("BORDERPATROL", "$150"), ("SOULSLIKE?", "$200")]  # packs: UpgradeShopItem.cs:95-96; the rest: UpgradeAssetGenerator.cs:21-22
    for i, (n, p) in enumerate(rows):
        y = cy+32+i*26; sel = i == 0
        if sel:
            b += f'<rect x="{cx+8}" y="{y}" width="200" height="22" fill="#3a2a0a" stroke="{AMB}"/>'
        b += text(cx+14, y+15, ("> " if sel else "  ") + n, 8, AMB) + text(cx+202, y+15, p, 8, AMB if sel else DET, "end")
    dx = cx+220
    b += f'<line x1="{dx-4}" y1="{cy+28}" x2="{dx-4}" y2="{cy+ch-4}" stroke="{DET}"/>'
    b += text(dx+6, cy+44, "AMMO PACK (x30)", 11, AMB) + text(dx+6, cy+60, "[CONSUMABLE]", 7, DET)
    for i, l in enumerate(["Receive 90 spare rounds", "immediately. Allows purchasing", "ammo packs (30 rounds)", "in the shop."]):
        b += text(dx+6, cy+80+i*12, l, 7.5, AMB)
    b += key(dx+6, cy+ch-36, cw-232, 26, "BUY  $15", True)
    return svg(world(0.7) + w + b)


def store_cards():
    w, (cx, cy, cw, ch) = window(20, 22, 440, 230, "DECK_04 // STORE", "LOG: SYS READY. TYPE COMMAND OR CLICK MODULES.")
    b = key(cx+8, cy+4, 90, 18, "UPGRADES", True) + key(cx+104, cy+4, 90, 18, "SAT MAP")
    b += key(cx+8, cy+ch-28, 40, 24, "<") + text(cx+cw/2, cy+ch-12, "PAGE 1/4", 8, AMB, "middle") + key(cx+cw-48, cy+ch-28, 40, 24, ">")
    for i, (n, p) in enumerate([("AMMO PACK x30", "$15"), ("HEALTH PACK x1", "$30")]):
        x = cx+8+i*(cw/2-4)
        b += f'<rect x="{x}" y="{cy+32}" width="{cw/2-16}" height="{ch-72}" fill="none" stroke="{AMB}" stroke-width="1.5"/>'
        b += text(x+8, cy+50, n, 9, AMB) + text(x+8, cy+64, "[CONSUMABLE]", 7, DET) + text(x+8, cy+80, "Description text...", 7, AMB)
        b += key(x+8, cy+ch-68, cw/2-32, 22, "BUY " + p)
    return svg(world(0.7) + w + b)


def stats_after():
    w, (cx, cy, cw, ch) = window(120, 30, 240, 210, "RUN STATISTICS", "LOG 01 // END OF REPORT")
    b = ""
    for i, (k, v) in enumerate([("MONEY EARNED", "$0"), ("TOTAL KILLS", "0"), ("UPGRADES", "0"), ("DAYS SURVIVED", "0"), ("ORE MINED", "0")]):
        y = cy+22+i*24
        b += text(cx+12, y, k, 9, DET) + text(cx+cw-12, y, v, 10, AMB, "end")
        b += f'<line x1="{cx+12}" y1="{y+6}" x2="{cx+cw-12}" y2="{y+6}" stroke="{DET}" stroke-dasharray="1 3" stroke-width="0.8"/>'
    return svg(world(0.6) + w + b)


def upgrade_after():
    b = world(0.65) + text(W/2, 30, "CHOOSE NEXT RESEARCH PROGRAM", 11, AMB, "middle") + text(W/2, 44, "SELECT AN UPGRADE TO UNLOCK IN THE DOCKED STORE", 7, DET, "middle")
    for i, (n, d) in enumerate([("MACHINE WEAPON", "Swaps your primary"), ("BURST WEAPON", "Swaps your primary"), ("TAXLOOPHOLE", "+25% every dollar")]):
        w, (cx, cy, cw, ch) = window(36+i*140, 54, 128, 200, "RESEARCH", None, close=False)
        b += w + f'<rect x="{cx+cw/2-14}" y="{cy+10}" width="28" height="28" fill="none" stroke="{DET}"/>'
        b += text(cx+cw/2, cy+56, n, 8, AMB, "middle") + text(cx+cw/2, cy+76, d, 6.5, DET, "middle")
        b += key(cx+8, cy+ch-34, cw-16, 24, "INSTALL", i == 0)
    return svg(b)


def gameover_after():
    w, (cx, cy, cw, ch) = window(120, 40, 240, 190, "OPERATOR STATUS", "OPERATOR LOST  //  RUN ENDED", close=False)
    b = text(cx+cw/2, cy+26, "SYSTEM FAILURE", 15, RED, "middle")
    for i, (k, v) in enumerate([("DAYS SURVIVED", "3"), ("ORE MINED", "48"), ("MONEY EARNED", "$120")]):
        y = cy+52+i*18
        b += text(cx+14, y, k, 8, DET) + text(cx+cw-14, y, v, 9, AMB, "end")
    b += key(cx+30, cy+ch-36, cw-60, 26, "TRY AGAIN", True)
    return svg(world(0.75) + w + b)


def gameover_plain():
    w, (cx, cy, cw, ch) = window(150, 95, 180, 90, "RUN ENDED", None, close=False)
    return svg(world(0.75) + w + key(cx+20, cy+(ch-26)/2, cw-40, 26, "TRY AGAIN", True))


def dialogue_after():
    w, (cx, cy, cw, ch) = window(100, 26, 280, 110, "MISSION OBJECTIVES //", "PRESS SPACE TO CONTINUE [#]", close=False)
    b = text(cx+10, cy+18, "- Hover Coal deposits and hold [E] to mine", 8, AMB) + text(cx+10, cy+34, "- Mine Coal (0/5)", 8, AMB)
    return svg(world() + hud() + w + b)


def sheet():
    """Four panels side by side: stats, upgrades, game over, objectives box."""
    parts = [stats_after(), upgrade_after(), gameover_after(), dialogue_after()]
    b = ""
    for i, p in enumerate(parts):
        x, y = (i % 2) * 244, (i // 2) * 140
        b += f'<image href="{esc(p)}" x="{x}" y="{y}" width="236" height="133"/>'
    return svg(b, 480, 274)


def art_pending():
    return svg(world(0.5) + f'<rect x="120" y="35" width="240" height="200" fill="none" stroke="{FRM}" stroke-width="3" stroke-dasharray="8 6"/>' + text(W/2, 140, "FRAME ART NOT DRAWN YET", 10, AMB, "middle"))


def frame_cmp(kind):
    w, (cx, cy, cw, ch) = window(120, 35, 240, 200, "IDT REACTOR MODULE", "STATUS: ONLINE", frame=kind)
    return svg(world(0.5) + w + building_contents(cx+4, cy+4, cw-8, ch-8))


def pic(src, alt, caption):
    return {"src": src, "alt": alt, "caption": caption}


def cmp(before, after, caption, alt_b, alt_a):
    return {"before": {"src": before, "alt": alt_b}, "after": {"src": after, "alt": alt_a}, "caption": caption}


APPROVAL = "Design approved: panel layouts"
TODO = [
    "Open each idea and compare today with the new layout.",
    "Pick an option under each of the four choices.",
    "Tap <b>Copy my reply</b>.",
    f"Send it: \"{APPROVAL}\" with your picks, or say what to change.",
]
NEXT = "After you approve, I turn your picks into a build plan, with one issue for each group (building panels; store; pause, stats and upgrades; objectives box and game over), for you to approve."
EXISTS = ("Step 6 recoloured all seven panels (commit 6c7262f), but each one kept its old layout. The building panel is "
          "still a full-width drawer with an empty left half (BuildingUiManager.cs:160-425).")

PAGE = {
    "title": "Panel layouts: a real redesign, not a recolour",
    "eyebrow": "Proposal · nothing built yet",
    "pageType": "proposal",
    "approval": APPROVAL,
    "short": {
        "lead": "Every panel becomes a terminal window with a title bar, a status line and key-style buttons, laid out for what it holds; you pick where building panels open, the store layout, the frame and the game-over screen.",
        "hint": "Tap an idea to see it.",
        "key": [["We work on it", ""], ["You act on it", "you"]],
        "items": [
            ["bulb", "Idea 1", "Every panel is a terminal window", "",
             ["A metal bezel with four screws, if you pick 3A in choice 3.",
              "A title bar with the panel's name, and the close key inside it.",
              "A new status line along the bottom: the machine's state, such as ONLINE or SMELTING.",
              "Faint scan lines across the screen area."],
             "Nothing from you.",
             cmp(shot("building-1920x1080.png"), bld_docked(),
                 "The reactor panel today (left) and as a window docked on the right (suggested in choice 1). Mockups use a stand-in font; the game keeps Thaleah Fat and monogram.",
                 "Today's reactor panel: a full-width bottom drawer with an empty left half.",
                 "New reactor panel: a framed window on the right with FUEL and SELL slots and a status line.")],
            ["bulb", "Idea 2", "Buttons look like keys, not slabs", "",
             ["Buttons are outlined keys in amber.",
              "Only the selected or pressed key fills in, with a > cursor, so you can see at once what a tap or Enter does.",
              "Menus shrink to a small window instead of bars stretched across the screen."],
             "Nothing from you.",
             cmp(shot("pause-1920x1080.png"), pause_after(),
                 "The pause menu today (left) and as a small window with key rows.",
                 "Today's pause menu: four full-width solid amber bars.",
                 "New pause menu: a small framed window, RESUME selected and filled, the rest outlined.")],
            ["bulb", "Idea 3", "Each screen is laid out for what it holds", "",
             ["Stats become a readout with dotted leaders.",
              "Upgrades become three framed program cards, each with an INSTALL key.",
              "Game over becomes a failure report (choice 4).",
              "The objectives box becomes a dark window instead of a solid amber block.",
              "Every slot, stat and button that exists today stays."],
             "Choice 4 decides the game-over screen.",
             pic(sheet(), "Four mockups: stats readout, upgrade cards, game over report, objectives window.",
                 "Stats, upgrades, game over and the objectives box in the new layout.")],
            ["lock", "Approve", "You approve it", "you",
             "Your reply is recorded as a dated entry in docs/6-decisions/Decisions.md.",
             "Pick an option for each choice, then send the approval line."],
        ],
    },
    "changes": [
        ["chg", "Panel frame", "Flat box to a terminal window", ["Flat frame colour, no title bar", "Bezel, screws, title bar, status line"],
         "One shared window builder replaces each panel's own background and title code, so all seven panels match. If you pick 3A, drawn screws replace the flat frame you chose on 29 November; issue #18 (hand-made frame art) stays open.",
         ["Flat amber-on-black boxes (step 6)", "One window style for all seven panels", "Panels read as machines, not boxes"]],
        ["chg", "Buttons", "Solid bars to outlined keys", ["Every button a solid amber bar", "Outlined keys; fill means selected or pressed"],
         "The pressed colour from step 5 (PressTint) is kept. A key stays at least 56 px tall on the phone.",
         ["Solid bars everywhere", "Outlined keys with one filled", "You can tell what a tap will do"]],
        ["chg", "Building panels", "Bottom drawer to a window (choice 1)", None,
         "The furnace and miner windows show FUEL and OUTPUT side by side, with the cook bar below. The chest shows its grid. Every slot stays where the code puts it today, only re-parented into the window.",
         ["Full-width drawer, empty left half", "A window sized to its slots", "You can see the map while feeding a machine"],
         pic(furnace_docked(), "Furnace window: FUEL slot, cook bar, OUTPUT slot, status SMELTING.", "The furnace window in the same style.")],
        ["chg", "Store", "Card wall to list and detail (choice 2)", None,
         "The console log shrinks to its last line, shown in the status line; its earlier lines are no longer on screen. The tabs and the < and > page keys stay, as full-size keys.",
         ["Two big cards per page beside a mostly empty console", "A list of items with one detail pane", "Four items per page, each price beside its name"]],
        ["keep", "Everything panels hold", "Nothing removed (your choice 2A on the UI rework build plan)", None,
         "Every slot, stat, tab and page button stays; only the store log is cut to its last line. New on screen: a status line on each window, INSTALL keys on upgrade cards, and the game-over heading and stats if you pick 4A.",
         None],
        ["keep", "Colours, fonts and sizes", "From the approved look", None,
         "Amber, Thaleah Fat headings, monogram body at 36, close keys at 56 px, and red only for failures. All of it still comes from UiTheme.",
         None],
    ],
    "choices": [
        ["first", "Where do building panels open?", [
            ["A", "A window docked on the right", 1, "The map stays visible on the left, so you can see the machine you are feeding. This changes the approved 'panels take over the screen' idea and the bottom sheet from issue #8.", pic(bld_docked(), "Reactor window docked on the right.", "A · Docked on the right")],
            ["B", "A centred window over a dimmed map", 0, "The most focused, but it hides the machine.", pic(bld_centre(), "Reactor window centred over a dimmed map.", "B · Centred")],
            ["C", "A framed drawer along the bottom", 0, "Closest to today, wide and short.", pic(bld_drawer(), "Reactor drawer along the bottom.", "C · Bottom drawer")],
        ], "A keeps the world in view, which matters most on a phone held sideways, where a full-width panel covers the machine."],
        ["second", "How is the store laid out?", [
            ["A", "A list on the left, details and BUY on the right", 1, "Four items per page, prices beside names; tap a row to see it. Denser than today, against your low-density wish, but only one item's details show at a time.", pic(store_list(), "Store as a list with a detail pane.", "A · List and detail")],
            ["B", "Today's cards, inside the new window", 0, "Two big cards per page, as now.", pic(store_cards(), "Store with two cards in the new window.", "B · Cards")],
        ], "A shows more at once and fills the space the empty console takes today."],
        ["third", "What frame do panels get?", [
            ["A", "A bezel with screws, drawn by the UI from shapes", 1, "Reverses your 29 November 'flat frame now' choice. The screws are UI shapes, not an art file, so no art spec is needed; issue #18 (hand-made frame art) stays open for later.", pic(frame_cmp("screws"), "Window with grey bezel and four screws.", "A · Bezel and screws")],
            ["B", "Wait for hand-made frame art (issue #18)", 0, "The richest look, but it needs an art spec first and delays the rest.", pic(art_pending(), "Placeholder: the frame art is not drawn yet.", "B · Art not drawn yet")],
            ["C", "A flat frame line, as now", 0, "The plainest option.", pic(frame_cmp("flat"), "Window with a thin flat frame.", "C · Flat")],
        ], "A gives the factory-machine feel now, and it can still be swapped for real art later."],
        ["fourth", "What does game over show?", [
            ["A", "A SYSTEM FAILURE report with the run's stats and TRY AGAIN", 1, "Adds a red heading and three stats the game already tracks.", pic(gameover_after(), "Game over report with red heading, stats and TRY AGAIN.", "A · Failure report")],
            ["B", "Only the TRY AGAIN key, in a small window", 0, "Nothing added.", pic(gameover_plain(), "Small window with only TRY AGAIN.", "B · Key only")],
        ], "Today the screen has no heading at all, so you cannot tell why the game stopped. A says it plainly."],
    ],
    "wrapup": {
        "summary": "A layout redesign for all seven panels: terminal windows with title bars, status lines and key-style buttons.",
        "changing": "The building panels, store, stats, upgrades, pause, objectives box and game over get new layouts and a status line. Their colours and fonts stay the same, and nothing is removed except the store log's older lines.",
        "blocking": "Your four choices and the approval line. The APK and phone test (issue #17) is on hold until the new layouts are built.",
        "next": NEXT,
        "todo": TODO,
    },
}


def build():
    html = TEMPLATE.read_text(encoding="utf-8")
    start = html.index("const PAGE = {")
    end = html.index("// ---- End of PAGE.")
    html = html[:start] + "const PAGE = " + json.dumps(PAGE, indent=1, ensure_ascii=False).replace("</", "<\\/") + ";\n" + html[end:]
    html = re.sub(r"<title>.*?</title>", f"<title>{esc(PAGE['title'])}</title>", html, count=1)
    html = re.sub(r'(<p class="lead" id="lead" data-basic="summary">).*?(</p>)', lambda m: m.group(1) + esc(PAGE["short"]["lead"]) + m.group(2), html, count=1)
    todo = "".join(f"<li><label><input type=\"checkbox\"> {t}</label></li>" for t in TODO)
    html = re.sub(r'(<ol id="todo" data-basic="steps">).*?(</ol>)', lambda m: m.group(1) + todo + m.group(2), html, count=1, flags=re.S)
    html = re.sub(r'(<p data-basic="exists">).*?(</p>)', lambda m: m.group(1) + esc(EXISTS) + m.group(2), html, count=1)
    html = re.sub(r'(<p data-basic="suggested">).*?(</p>)', lambda m: m.group(1) + "1A docked window · 2A list and detail · 3A drawn bezel · 4A failure report" + m.group(2), html, count=1)
    html = re.sub(r'(<span id="nextstep">).*?(</span>)', lambda m: m.group(1) + esc(NEXT) + m.group(2), html, count=1)
    if REVIEW:  # the house-rules review stamp; its hash must cover the final HTML, so it goes in last
        import sys
        sys.path.insert(0, str(PLUGIN_SCRIPTS))
        import page_criteria
        i = html.index("\n", html.index("<meta charset")) + 1
        html = html[:i] + page_criteria.stamp_line(html, *REVIEW) + html[i:]
    OUT.write_text(html, encoding="utf-8", newline="\n")
    print(f"wrote {OUT} ({OUT.stat().st_size} bytes)")
    # every mockup at double size on one page, for checking them by eye
    mocks = [bld_docked, bld_centre, bld_drawer, furnace_docked, pause_after, store_list, store_cards, sheet,
             lambda: frame_cmp("screws"), lambda: frame_cmp("flat"), gameover_after, gameover_plain]
    review = OUT.with_name("ui-panel-layouts-mockups.html")
    review.write_text('<meta charset="utf-8"><meta name="house-rules-page" content="review"><body style="margin:0;background:#888">' + "".join(
        f'<img src="{m()}" width="960" style="display:block;margin:4px">' for m in mocks), encoding="utf-8")
    print(f"wrote {review}")


if __name__ == "__main__":
    build()
