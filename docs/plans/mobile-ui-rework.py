"""Writes mobile-ui-rework.json (the proposal page content) with its inline SVG mockups."""
import json
import sys
import urllib.parse

out = sys.argv[1]


def svg(body):
    s = ('<svg xmlns="http://www.w3.org/2000/svg" width="360" height="170" '
         'font-family="sans-serif" font-size="11">' + body + '</svg>')
    return "data:image/svg+xml," + urllib.parse.quote(s)


G, D, B, T = '#3b7d3b', '#0b3d0b', '#cfcfcf', '#111'


def btn(x, y, label, r=13):
    return (f'<circle cx="{x}" cy="{y}" r="{r}" fill="{B}" stroke="#888"/>'
            f'<text x="{x}" y="{y + 3}" text-anchor="middle" font-size="7" fill="{T}">{label}</text>')


def stick(x, y):
    return f'<circle cx="{x}" cy="{y}" r="20" fill="#bbb" stroke="#888"/><circle cx="{x}" cy="{y}" r="10" fill="#eee"/>'


def frame(x, label, inner):
    return (f'<g transform="translate({x},0)"><rect x="0" y="14" width="170" height="150" fill="{G}" stroke="#222"/>'
            f'{inner}<text x="85" y="10" text-anchor="middle" fill="#333">{label}</text></g>')


sheet = (f'<rect x="0" y="80" width="170" height="84" fill="{D}"/>'
         '<text x="6" y="94" fill="#8f8" font-size="8">IDT REACTOR</text>'
         '<rect x="90" y="100" width="34" height="50" fill="#1a5a1a" stroke="#8f8"/>'
         '<rect x="128" y="100" width="34" height="50" fill="#1a5a1a" stroke="#8f8"/>')
combat = stick(30, 135) + stick(145, 135) + btn(30, 96, "WPN") + btn(60, 96, "AMMO") + btn(125, 96, "HEAL") + btn(152, 96, "DODGE") + btn(115, 140, "USE")
close = '<rect x="146" y="84" width="20" height="14" fill="#2a2" stroke="#8f8"/><text x="156" y="94" text-anchor="middle" fill="#fff" font-size="9">X</text>'
hot = ''.join(f'<rect x="{50 + i * 14}" y="146" width="12" height="12" fill="#ccc" stroke="#888"/>' for i in range(2))
ghost = '<rect x="80" y="50" width="12" height="12" fill="none" stroke="#ff0" stroke-dasharray="2"/>'


def grid(n):
    w, h = 158 / n, 138 / n
    return ''.join(f'<rect x="{6 + (i % n) * w}" y="{20 + (i // n) * h}" width="{w - 2}" height="{h - 2}" fill="#7a5a30" opacity=".5"/>'
                   for i in range(n * n))


p1 = svg(frame(5, "Today", sheet + combat) + frame(185, "After", sheet + close))
p2 = svg(frame(5, "Combat", combat + hot) + frame(185, "Build", stick(30, 135) + btn(30, 96, "WPN") + btn(115, 140, "ROT") + btn(150, 140, "DEL") + hot + ghost))
p3 = svg(frame(5, "Today: whole zone", grid(8) + '<circle cx="85" cy="89" r="3" fill="#fff"/>')
         + frame(185, "After: closer, follows you", grid(5) + '<circle cx="85" cy="89" r="5" fill="#fff"/>'))

page = {
    "title": "Mobile edition: UI rework, closer camera, hide what you are not using",
    "eyebrow": "Proposal · nothing built yet",
    "pageType": "proposal",
    "approval": "Design approved: mobile UI rework",
    "short": {
        "lead": "Your mobile-test-2 screenshot shows the touch controls drawn over the reactor panel. This proposes hiding the controls you are not using, a closer camera and readable phone panels, and it needs three choices from you.",
        "hint": "Tap a step to see it.",
        "key": [["We work on it", ""], ["You act on it", "you"]],
        "items": [
            ["bulb", "Idea 1", "Panels take over the screen", "",
             "When a panel opens, the sticks and buttons hide, and only the panel and a large close button show. Today they sit on top of the reactor panel and cover its X.",
             "Nothing from you.",
             {"src": p1, "alt": "Before: buttons over the panel. After: the panel alone with a close button.",
              "caption": "Left is your screenshot, simplified; right is the proposal."}],
            ["bulb", "Idea 2", "Show only what the mode uses", "",
             "Combat shows move, aim, weapon, ammo, heal, dodge and USE. Build shows move, Rotate, Remove and the hotbar, with no aim stick, heal or dodge. Empty hotbar slots are hidden.",
             "Nothing from you.",
             {"src": p2, "alt": "Combat and Build layouts side by side.", "caption": "Each mode shows only its own controls."}],
            ["bulb", "Idea 3", "A closer camera", "",
             "Today the camera frames a whole zone, so tiles are small on a phone. The proposal shows fewer tiles and follows the player; pinch still zooms out to the whole zone.",
             "Nothing from you.",
             {"src": p3, "alt": "A whole zone in view next to a closer view around the player.",
              "caption": "Fewer, larger tiles, and the camera moves with you."}],
            ["lock", "Approve", "You approve it", "you", "A line in the decisions log.",
             "Pick an option for each choice, then send the approval line."],
        ],
    },
    "changes": [
        ["change", "Touch controls", "Hidden while a panel is open, and per mode", None,
         "TouchControls.cs already shows or hides the build bar by mode; the same switch extends to every control and to open panels.",
         ["Every control shows all the time (TouchControls.cs)", "Controls grouped by Combat, Build and panel open",
          "Less clutter, and nothing covers a panel"], None],
        ["change", "Camera", "Closer on phones, and follows the player", None,
         "ZoneManager sizes the camera to frame a whole zone (ZoneManager.cs:81) and zooms only in whole-zone steps; it does not follow the player.",
         ["Whole zone in view, fixed position", "A closer view that follows the player, kept inside unlocked zones",
          "Bigger tiles and easier taps; you see less of the map at once"], None],
        ["change", "Building panels", "Readable on a phone", None,
         "The bottom sheets from step 5 keep their layout, but labels such as FUEL and SELL are tiny and dim, and the close button is small.",
         ["Small dim labels and a small X", "Labels of at least 24 px, a 56 px X in the corner, larger slots",
          "Panels read at arm's length"], None],
    ],
    "choices": [
        ["first", "How much of the UI is reworked now?",
         [["A", "Mobile only: the touch layout and phone panels", 1, "Fits this branch; PC stays as it is"],
          ["B", "The whole UI overhaul for PC and phone", 0, "Much larger; the issue 'Pick back up work on the factory game starting with a ui overhaul' has no agreed finish test yet"]],
         "A finishes the phone edition first; the full overhaul stays in its own issue."],
        ["second", "How close should the camera be on a phone?",
         [["A", "About 1.5 times closer, following the player", 1, "Tiles come out near 48 px on your S25, the same as the touch target size"],
          ["B", "About 2 times closer, following the player", 0, "Larger again; you see a quarter of a zone"],
          ["C", "Keep whole-zone framing and only start one step closer", 0, "No follow camera, so the zone edges go off screen"]],
         "A makes tiles easy to tap and still shows most of the zone."],
        ["third", "Where should the objectives list go?",
         [["A", "One line at the top that you tap to open", 1, "Frees the left side for the map"],
          ["B", "Keep the full list, hidden while a panel is open", 0, "The smaller change"]],
         "A gives the map the most room."],
    ],
    "wrapup": {
        "summary": "A proposal to clean up the phone screen after your mobile-test-2 test.",
        "changing": "Touch controls hide while a panel is open and when the mode does not use them; the camera comes closer and follows you; building panels get larger labels and a larger close button.",
        "blocking": "Your three choices and the approval line.",
        "next": "After you approve, the work is planned in a build plan.",
        "todo": ["Read the three ideas.", "Pick an option under each choice.", "Tap <b>Copy my reply</b> and send it."],
    },
}

with open(out, "w", encoding="utf-8") as f:
    json.dump(page, f, indent=1)
