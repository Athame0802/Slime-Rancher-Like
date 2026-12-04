"""Game icons as vector art in a sticker style (see ArtReference/SR2_IconReference.png): a thick white
border around the whole silhouette, thin inner outlines in a darker shade of each part's own colour,
flat colour blocks with a shadow side and glossy white highlights. 256x256 artboard, transparent.
Buildings follow the in-game 3D models (3/4 view). Each icon is written as an SVG that Illustrator opens
as native vector paths."""
import os

OUT = "#2e2346"   # dark features: eyes, mouths, small details
W = 5             # inner outline width (px at 256)
STICKER = 18      # white border width around the silhouette
HERE = os.path.dirname(os.path.abspath(__file__))
SVG_DIR = os.path.join(HERE, "svg")
os.makedirs(SVG_DIR, exist_ok=True)


def mix(a, b, t):
    a = [int(a[i:i + 2], 16) for i in (1, 3, 5)]
    b = [int(b[i:i + 2], 16) for i in (1, 3, 5)]
    return "#" + "".join(f"{round(x + (y - x) * t):02x}" for x, y in zip(a, b))


def lighten(c, t=0.35):
    return mix(c, "#ffffff", t)


def darken(c, t=0.25):
    return mix(c, "#1a1030", t)


class Icon:
    def __init__(self, name, sticker=True):
        self.name = name
        self.defs, self.body = [], []
        self.n = 0
        self.sticker = sticker
        self.silhouette = []
        self.lines = []

    def _id(self, prefix):
        self.n += 1
        return f"{prefix}{self.n}"

    def gradient(self, top, bottom, horizontal=False):
        gid = self._id("g")
        x2, y2 = ("1", "0") if horizontal else ("0", "1")
        self.defs.append(f'<linearGradient id="{gid}" x1="0" y1="0" x2="{x2}" y2="{y2}">'
                         f'<stop offset="0" stop-color="{top}"/><stop offset="1" stop-color="{bottom}"/></linearGradient>')
        return f"url(#{gid})"

    def part(self, d, base, shades=(), highlights=(), transform="", width=W, flat=True, outline=True, line=None):
        """Filled shape: flat base colour, shading and highlights clipped inside, and a thin outline in a
        darker shade of the same colour drawn last."""
        t = f' transform="{transform}"' if transform else ""
        self.silhouette.append((d, t))
        fill = base if flat or base.startswith("url") else self.gradient(lighten(base, 0.18), base)
        edge = line or (darken(base, 0.5) if base.startswith("#") else OUT)
        cid = self._id("c")
        self.defs.append(f'<clipPath id="{cid}"><path d="{d}"{t}/></clipPath>')
        out = [f'<path d="{d}" fill="{fill}"{t}/>']
        if shades or highlights:
            out.append(f'<g clip-path="url(#{cid})">')
            for sd, sc in shades:
                out.append(f'<path d="{sd}" fill="{sc}"{t}/>')
            for hd, hc in highlights:
                out.append(f'<path d="{hd}" fill="{hc}"{t}/>')
            out.append("</g>")
        if outline:
            out.append(f'<path d="{d}" fill="none" stroke="{edge}" stroke-width="{width}" '
                       f'stroke-linejoin="round" stroke-linecap="round"{t}/>')
        self.body.append("".join(out))

    def raw(self, s):
        self.body.append(s)

    def line(self, d, color=OUT, width=W):
        """A stroked line that also gets the white sticker border."""
        self.lines.append((d, width))
        self.body.append(stroke(d, color, width))

    def save(self):
        sticker = ""
        if self.sticker:
            sticker = '<g id="sticker">' + "".join(
                f'<path d="{d}"{t} fill="#ffffff" stroke="#ffffff" stroke-width="{STICKER}" stroke-linejoin="round"/>'
                for d, t in self.silhouette) + "".join(
                f'<path d="{d}" fill="none" stroke="#ffffff" stroke-width="{w + STICKER}" stroke-linecap="round" stroke-linejoin="round"/>'
                for d, w in self.lines) + "</g>"
        svg = ('<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">'
               f'<defs>{"".join(self.defs)}</defs><g id="{self.name}">{sticker}{"".join(self.body)}</g></svg>')
        with open(os.path.join(SVG_DIR, self.name + ".svg"), "w", encoding="utf-8") as f:
            f.write(svg)


def E(cx, cy, rx, ry):
    return f"M {cx - rx} {cy} A {rx} {ry} 0 1 0 {cx + rx} {cy} A {rx} {ry} 0 1 0 {cx - rx} {cy} Z"


def R(x, y, w, h, r=0):
    if r <= 0:
        return f"M {x} {y} L {x + w} {y} L {x + w} {y + h} L {x} {y + h} Z"
    return (f"M {x + r} {y} L {x + w - r} {y} Q {x + w} {y} {x + w} {y + r} L {x + w} {y + h - r} "
            f"Q {x + w} {y + h} {x + w - r} {y + h} L {x + r} {y + h} Q {x} {y + h} {x} {y + h - r} "
            f"L {x} {y + r} Q {x} {y} {x + r} {y} Z")


def stroke(d, color=OUT, width=W):
    return f'<path d="{d}" stroke="{color}" stroke-width="{width}" stroke-linecap="round" stroke-linejoin="round" fill="none"/>'


def dot(cx, cy, r, color, opacity=1):
    o = f' opacity="{opacity}"' if opacity < 1 else ""
    return f'<path d="{E(cx, cy, r, r)}" fill="{color}"{o}/>'


def sparkle(cx, cy, r, color="#ffffff"):
    k = r * 0.26
    return (f'<path d="M {cx} {cy - r} Q {cx + k} {cy - k} {cx + r} {cy} Q {cx + k} {cy + k} {cx} {cy + r} '
            f'Q {cx - k} {cy + k} {cx - r} {cy} Q {cx - k} {cy - k} {cx} {cy - r} Z" fill="{color}"/>')


SHADE_RIGHT = "M 150 0 L 256 0 L 256 256 L 150 256 Z"


# ================================================================ items
def carrot():
    i = Icon("Carrot")
    rot = "rotate(-24 128 140)"
    for d in ("M 124 98 C 100 82 78 58 84 30 C 108 40 124 66 128 96 Z",
              "M 132 98 C 146 70 166 50 192 50 C 186 76 162 94 134 100 Z",
              "M 128 98 C 118 70 116 40 132 16 C 148 40 142 72 132 98 Z"):
        i.part(d, "#5fbf45", shades=[("M 128 0 L 256 0 L 256 256 L 128 256 Z", "#3f9a35")],
               highlights=[(E(116, 52, 5, 13), "#b4ec92")], transform=rot)
    body = "M 90 104 C 90 88 166 88 166 104 C 166 146 142 200 132 234 C 128 244 124 244 122 234 C 112 198 90 146 90 104 Z"
    i.part(body, "#ff8126",
           shades=[("M 140 80 L 200 80 L 200 250 L 128 250 C 150 190 158 140 140 80 Z", "#df5a17")],
           highlights=[("M 104 112 C 102 140 110 170 118 196 C 106 172 98 140 100 112 Z", "#ffd09a")], transform=rot)
    for y, x1, x2 in ((132, 100, 120), (160, 140, 156), (186, 112, 128)):
        i.raw(f'<g transform="{rot}">' + stroke(f"M {x1} {y} L {x2} {y + 4}", "#b4440d", 5) + "</g>")
    i.save()


def turnip():
    i = Icon("Turnip")
    for d in ("M 124 92 C 104 70 92 44 102 22 C 120 34 130 62 128 90 Z",
              "M 132 92 C 140 64 158 40 182 38 C 180 66 160 86 134 94 Z",
              "M 128 94 C 120 66 122 38 138 18 C 152 42 146 70 132 94 Z"):
        i.part(d, "#5fbf45", shades=[("M 132 0 L 256 0 L 256 256 L 132 256 Z", "#3f9a35")])
    bulb = ("M 128 92 C 186 92 204 140 196 172 C 188 206 156 226 136 232 L 128 250 L 120 232 "
            "C 100 226 68 206 60 172 C 52 140 70 92 128 92 Z")
    i.part(bulb, "#fdf6ee",
           shades=[("M 0 0 L 256 0 L 256 150 C 210 136 170 132 128 134 C 86 132 46 136 0 150 Z", "#b064dc"),
                   ("M 150 0 L 256 0 L 256 150 C 230 142 200 138 180 138 L 150 132 Z", "#8a44bf"),
                   ("M 160 150 C 186 160 196 176 190 196 C 176 220 150 230 136 232 C 168 206 176 180 160 150 Z", "#e6d8cf")],
           highlights=[(E(92, 118, 9, 15), "#dcb0f5"), (E(96, 178, 7, 13), "#ffffff")])
    i.save()


def ore(name, base, light, dark, gem, gem_light):
    i = Icon(name)
    rock = "M 56 176 L 44 132 L 74 82 L 122 62 L 172 72 L 210 108 L 218 158 L 192 200 L 132 214 L 82 206 Z"
    i.part(rock, base,
           shades=[("M 132 214 L 192 200 L 218 158 L 210 108 L 160 140 L 140 214 Z", dark),
                   ("M 44 132 L 74 82 L 122 62 L 112 112 Z", light),
                   ("M 112 112 L 122 62 L 172 72 L 210 108 L 160 140 Z", lighten(base, 0.2))])
    i.raw(stroke("M 112 112 L 160 140 L 210 108 M 112 112 L 122 62 M 160 140 L 140 212 M 112 112 L 56 176", OUT, 4))
    for cx, cy, r in ((96, 146, 13), (152, 102, 10), (178, 166, 12), (124, 178, 8)):
        i.part(f"M {cx} {cy - r * 1.2} L {cx + r} {cy} L {cx} {cy + r} L {cx - r} {cy} Z", gem,
               highlights=[(f"M {cx} {cy - r * 1.2} L {cx + r * 0.3} {cy - r * 0.1} L {cx - r * 0.5} {cy} Z", gem_light)], width=4)
    i.raw(sparkle(188, 56, 14))
    i.save()


def ingot(name, base, side, glint):
    i = Icon(name)
    i.part("M 70 102 L 186 102 L 222 150 L 34 150 Z", lighten(base, 0.3),
           highlights=[("M 84 110 L 172 110 L 182 122 L 76 122 Z", glint)])
    i.part("M 34 150 L 222 150 L 222 198 L 34 198 Z", base,
           shades=[("M 150 150 L 222 150 L 222 198 L 150 198 Z", side)],
           highlights=[("M 46 160 L 120 160 L 120 167 L 46 167 Z", glint)])
    i.part("M 108 114 L 148 114 L 154 125 L 102 125 Z", side, width=4)
    i.raw(sparkle(198, 84, 16) + sparkle(56, 90, 9))
    i.save()


def laundry(name, clean):
    i = Icon(name)
    top = "#bde6ff" if clean else "#d6b2e8"
    bottom = "#ffffff" if clean else "#f2b3c1"
    i.part(R(40, 140, 178, 74, 20), bottom, shades=[("M 0 188 L 256 188 L 256 256 L 0 256 Z", darken(bottom, 0.12))],
           highlights=[("M 56 152 L 150 152 L 150 159 L 56 159 Z", "#ffffff")])
    i.part(R(52, 92, 154, 66, 20), top, shades=[("M 0 136 L 256 136 L 256 256 L 0 256 Z", darken(top, 0.12))],
           highlights=[("M 68 104 L 160 104 L 160 111 L 68 111 Z", "#ffffff")])
    i.raw(stroke("M 128 96 L 128 154", OUT, 4))
    if clean:
        for cx, cy, r in ((206, 70, 16), (180, 44, 10), (60, 72, 12)):
            i.part(E(cx, cy, r, r), "#e6f7ff", highlights=[(E(cx - r * .35, cy - r * .35, r * .3, r * .3), "#ffffff")], width=4)
        i.raw(sparkle(34, 112, 13, "#fff4a8") + sparkle(224, 118, 11, "#fff4a8"))
    else:
        for cx, cy, r in ((92, 122, 9), (166, 180, 11), (182, 120, 7), (82, 190, 7)):
            i.raw(dot(cx, cy, r, "#8a6a52"))
        i.raw(stroke("M 196 70 C 204 58 214 66 208 76 C 202 86 214 92 220 82", "#8c8c9a", 4))
        i.raw(stroke("M 60 70 C 52 58 64 52 68 62 C 72 72 60 78 56 70", "#8c8c9a", 4))
    i.save()


# ================================================================ slimes (current models: pudding dome)
SLIME = ("M 40 202 C 34 150 70 84 128 84 C 186 84 222 150 216 202 C 214 220 196 226 128 226 "
         "C 60 226 42 220 40 202 Z")


def slime(name, base, face, crown=None, clear=False):
    i = Icon(name)
    if crown:
        crown(i)
    shade = darken(base, 0.22)
    i.part(SLIME, base,
           shades=[("M 0 196 C 60 210 196 210 256 196 L 256 256 L 0 256 Z", shade),
                   ("M 178 70 C 232 120 236 190 196 240 L 256 240 L 256 60 Z", mix(base, shade, 0.6))],
           highlights=[(E(84, 118, 17, 27), lighten(base, 0.75)), (E(106, 98, 7, 7), "#ffffff"), (E(176, 196, 10, 5), lighten(base, 0.35))])
    if clear:
        i.raw(f'<path d="{E(128, 198, 60, 13)}" fill="#ffffff" opacity="0.4"/>')
    face(i)
    i.save()


def eye(cx, cy, r=12):
    return (f'<path d="{E(cx, cy, r * 0.85, r * 1.15)}" fill="{OUT}"/>' + dot(cx - r * .28, cy - r * .45, r * .36, "#ffffff")
            + dot(cx + r * .3, cy + r * .4, r * .15, "#ffffff"))


def blush(cx, cy, c="#ff9fbc"):
    return f'<path d="{E(cx, cy, 13, 8)}" fill="{c}" opacity="0.8"/>'


def face_happy(i):
    i.raw(stroke("M 84 156 Q 96 140 108 156", OUT, 7) + stroke("M 148 156 Q 160 140 172 156", OUT, 7))
    i.part("M 106 170 Q 128 170 150 170 Q 148 196 128 196 Q 108 196 106 170 Z", "#7a2c4a",
           highlights=[("M 112 186 Q 128 176 144 186 Q 140 198 128 198 Q 116 198 112 186 Z", "#ff7fa0")], width=5)
    i.raw(blush(74, 174) + blush(182, 174))


def face_bashful(i):
    i.raw(stroke("M 82 152 Q 96 162 110 152", OUT, 7) + stroke("M 146 152 Q 160 162 174 152", OUT, 7))
    i.raw(stroke("M 116 180 Q 122 174 128 180 Q 134 186 140 180", OUT, 5))
    i.raw(blush(78, 172, "#ff8fb2") + blush(178, 172, "#ff8fb2"))
    i.raw(stroke("M 66 168 L 72 176 M 76 166 L 82 174", "#ff6f9c", 3) + stroke("M 176 166 L 182 174 M 186 168 L 192 176", "#ff6f9c", 3))


def face_excited(i):
    i.raw(eye(98, 152, 16) + eye(158, 152, 16))
    i.part("M 102 176 Q 128 178 154 176 Q 150 206 128 206 Q 106 206 102 176 Z", "#7a2c2c",
           highlights=[("M 108 192 Q 128 182 148 192 Q 142 208 128 208 Q 114 208 108 192 Z", "#ff8a7a")], width=5)
    i.raw(sparkle(198, 118, 12, "#fff4a8") + sparkle(58, 126, 9, "#fff4a8") + blush(72, 178) + blush(184, 178))


def face_playful(i):
    i.raw(eye(98, 154, 13) + stroke("M 146 156 Q 158 144 170 156", OUT, 7))
    i.raw(stroke("M 110 178 Q 128 192 146 178", OUT, 6))
    i.part("M 124 184 L 140 184 Q 142 202 132 202 Q 122 202 124 184 Z", "#ff7fa0", width=4)
    i.raw(blush(74, 176) + blush(182, 176))


def face_determined(i):
    i.raw(stroke("M 84 142 L 106 154 L 84 166", OUT, 7) + stroke("M 172 142 L 150 154 L 172 166", OUT, 7))
    i.raw(stroke("M 116 184 Q 128 178 140 184", OUT, 6) + blush(76, 180) + blush(180, 180))


def crown_ears(i):
    for d in ("M 70 120 L 66 66 L 108 92 Z", "M 186 120 L 190 66 L 148 92 Z"):
        i.part(d, "#ff84c3", highlights=[("M 0 0 L 256 0 L 256 84 L 0 84 Z", "#ffb6dc")])


def crown_flame(i):
    i.part("M 112 96 C 100 70 116 50 124 26 C 134 46 150 52 146 74 C 158 66 166 56 166 46 C 180 70 170 92 150 100 Z",
           "#ffac26", highlights=[("M 120 96 C 118 76 128 64 134 52 C 142 66 148 80 140 98 Z", "#ffe56b")])


def crown_drop(i):
    i.part("M 128 96 C 106 92 106 70 128 34 C 150 70 150 92 128 96 Z", "#94e2ff",
           highlights=[(E(120, 70, 5, 10), "#ffffff")], transform="rotate(18 128 70)")


def crown_crystals(i):
    for d, c in (("M 96 100 L 92 58 L 112 40 L 122 96 Z", "#c4adff"), ("M 120 96 L 126 30 L 146 50 L 146 98 Z", "#ddd0ff"),
                 ("M 146 100 L 158 60 L 176 72 L 168 104 Z", "#b098f2")):
        i.part(d, c, shades=[("M 128 0 L 256 0 L 256 256 L 128 256 Z", "#957cdc")])


# ================================================================ buildings (from the 3D models, 3/4 view)
def ground_disc(i, cx, cy, rx, ry, color):
    """The round paved apron several buildings sit on."""
    i.part(E(cx, cy, rx, ry), color, shades=[(f"M 0 {cy + 4} L 256 {cy + 4} L 256 256 L 0 256 Z", darken(color, 0.12))])


def b_farm():
    i = Icon("BuildFarm")
    # Round raised bed with brass rim and furrowed loam.
    i.part(E(156, 176, 86, 40), "#e2a64a", shades=[("M 0 180 L 256 180 L 256 256 L 0 256 Z", "#bf8530")])
    i.part(E(156, 170, 72, 30), "#7a4a36",
           shades=[("M 0 176 L 256 176 L 256 256 L 0 256 Z", "#5f3828")])
    for k, y in enumerate((152, 162, 172, 182)):
        half = (66, 72, 70, 60)[k]
        i.raw(stroke(f"M {156 - half} {y} Q 156 {y + 6} {156 + half} {y}", "#5a3424", 4))
        for x in range(int(156 - half + 14), int(156 + half - 6), 24):
            i.raw(dot(x, y + 2, 3.5, "#e8964c"))
    # Lantern arch over the bed.
    arch = "M 112 168 L 112 70 Q 112 52 130 50 L 186 50 Q 204 52 204 70 L 204 168 L 190 168 L 190 74 Q 190 66 182 66 L 134 66 Q 126 66 126 74 L 126 168 Z"
    i.part(arch, "#3a9e9a", shades=[("M 0 0 L 256 0 L 256 62 L 0 62 Z", "#57c0b6")])
    i.raw(stroke("M 158 66 L 158 82", OUT, 4))
    i.part(E(158, 96, 11, 13), "#9cf1ff", highlights=[(E(155, 91, 3.5, 4.5), "#ffffff")], width=5)
    i.raw(sparkle(178, 104, 7, "#c8f8ff") + sparkle(140, 86, 6, "#c8f8ff"))
    # Seed shed with the arched mint roof.
    i.part(R(26, 128, 74, 70, 6), "#eef2f6", shades=[("M 74 0 L 256 0 L 256 256 L 74 256 Z", "#c9d3df")])
    i.part("M 40 198 L 40 170 Q 40 154 56 154 Q 72 154 72 170 L 72 198 Z", "#2c4a5c", width=6)
    i.part("M 18 132 L 18 116 Q 18 84 63 84 Q 108 84 108 116 L 108 132 Z", "#52b7a8",
           shades=[("M 0 120 L 256 120 L 256 256 L 0 256 Z", "#3b9488")],
           highlights=[("M 30 112 Q 34 94 62 92 Q 46 98 40 114 Z", "#9ae4d6")])
    for x in (40, 63, 86):
        i.raw(stroke(f"M {x} 88 L {x} 130", "#3b9488", 3))
    i.part(R(24, 198, 82, 10, 4), "#2c6f78", width=6)
    i.save()


def b_quarry():
    i = Icon("BuildQuarry")
    ground_disc(i, 128, 190, 112, 46, "#d8a79a")
    i.part("M 40 196 C 30 160 70 140 110 142 C 160 132 214 150 216 186 C 218 212 160 222 120 220 C 80 220 46 214 40 196 Z",
           "#9a8db8", shades=[("M 140 120 C 230 150 230 210 150 230 L 256 230 L 256 120 Z", "#7c6e9e")])
    # Hoist frame.
    for x in (78, 172):
        i.part(R(x - 9, 70, 18, 110, 3), "#3f8f8c", shades=[(f"M {x} 0 L 256 0 L 256 256 L {x} 256 Z", "#2f706e")], width=6)
    i.part(R(62, 58, 132, 20, 5), "#7b6aa8", shades=[("M 0 70 L 256 70 L 256 256 L 0 256 Z", "#614f8f")], width=6)
    i.raw(stroke("M 126 78 L 126 112", OUT, 4))
    i.part(R(114, 108, 24, 18, 3), "#e0b04a", width=5)
    # Crystal clusters.
    for cx, cy, c in ((88, 186, "#7fe0ff"), (130, 172, "#b38cff"), (168, 192, "#7fe0ff"), (110, 200, "#b38cff")):
        i.part(f"M {cx} {cy - 26} L {cx + 11} {cy - 2} L {cx} {cy + 8} L {cx - 11} {cy - 2} Z", c,
               highlights=[(f"M {cx} {cy - 26} L {cx + 3} {cy - 4} L {cx - 6} {cy - 2} Z", "#ffffff")], width=5)
    # Ore cart.
    i.part("M 182 196 L 222 196 L 216 214 L 188 214 Z", "#8a6d55", width=5)
    i.raw(dot(192, 218, 5, OUT) + dot(212, 218, 5, OUT) + dot(196, 192, 6, "#ff9a5a") + dot(208, 191, 6, "#9fb4e6"))
    i.save()


def b_smelter():
    i = Icon("BuildSmelter")
    ground_disc(i, 128, 196, 112, 44, "#e5a596")
    for cx, cy in ((70, 214), (104, 224), (156, 224), (190, 214)):
        i.part(R(cx - 10, cy - 5, 20, 10, 2), "#fff3ea", width=3)
    # Chimney.
    i.part(R(110, 34, 36, 54, 4), "#c95f4b", shades=[("M 128 0 L 256 0 L 256 256 L 128 256 Z", "#a84a3a")], width=6)
    i.part(R(104, 24, 48, 16, 6), "#f2efe9", width=6)
    i.part(R(110, 56, 36, 8, 2), "#d9b26a", width=4)
    # Brick dome.
    dome = "M 48 200 L 48 158 C 48 104 84 78 128 78 C 172 78 208 104 208 158 L 208 200 Z"
    i.part(dome, "#df745c", shades=[("M 168 60 C 226 110 232 170 226 210 L 256 210 L 256 60 Z", "#be5843")],
           highlights=[(E(84, 122, 11, 18), "#f6a78f")])
    for y in (112, 138, 164, 188):
        i.raw(stroke(f"M 52 {y} L 204 {y}", "#b4513f", 3))
    for x, y in ((80, 112), (128, 112), (176, 112), (104, 138), (152, 138), (80, 164), (176, 164), (104, 188), (152, 188)):
        i.raw(stroke(f"M {x} {y - 24} L {x} {y}", "#b4513f", 3))
    # White stone arch with the fire inside.
    i.part("M 78 202 L 78 168 C 78 130 178 130 178 168 L 178 202 Z", "#f4efe8", width=7)
    i.part("M 94 202 L 94 172 C 94 146 162 146 162 172 L 162 202 Z", "#3a2430",
           highlights=[("M 104 202 C 106 180 120 172 128 160 C 136 172 150 180 152 202 Z", "#ff9a2e"),
                       ("M 114 202 C 116 188 124 182 128 174 C 134 184 142 190 142 202 Z", "#ffe36a")], width=5)
    i.save()


def b_laundry():
    i = Icon("BuildLaundry")
    i.line("M 36 40 L 36 92 M 220 40 L 220 92", OUT, 5)
    i.line("M 36 46 Q 128 62 220 46", OUT, 4)
    for x, c in ((62, "#b49cdc"), (98, "#8fb6ff"), (134, "#b49cdc"), (170, "#8fb6ff"), (204, "#b49cdc")):
        y = 46 + 16 * (1 - ((x - 128) / 92) ** 2)
        i.part(f"M {x - 12} {y - 2} L {x + 12} {y - 2} L {x + 9} {y + 20} L {x - 9} {y + 20} Z", c, width=4)
    # Foundation.
    i.part("M 20 206 L 236 206 L 228 228 L 28 228 Z", "#7f9ee8", shades=[("M 0 220 L 256 220 L 256 256 L 0 256 Z", "#6585d0")], width=6)
    for x in range(44, 220, 24):
        i.part(R(x, 212, 16, 6, 2), "#e8f0ff", width=2)
    # Three washers.
    for k, x in enumerate((26, 96, 166)):
        i.part(R(x, 100, 64, 106, 8), "#eef3ff", shades=[(f"M {x + 46} 0 L 256 0 L 256 256 L {x + 46} 256 Z", "#ccd8f2")])
        i.part(R(x, 100, 64, 22, 8), "#7fb0ff", width=6)
        i.raw(dot(x + 14, 111, 4, "#ffd66a") + dot(x + 26, 111, 4, "#ff8fb0"))
        i.part(E(x + 32, 158, 22, 22), "#cfe2ff", width=6)
        i.part(E(x + 32, 158, 14, 14), "#5aa6ff", highlights=[(E(x + 27, 153, 4, 4), "#ffffff")], width=4)
        i.part(E(x + 50, 170, 3, 3), "#d9b26a", width=2)
    i.part("M 0 210 L 30 210 L 26 230 L 4 230 Z", "#c69a6a", width=4)
    i.save()


def stall(i, awning_a, awning_b, post, base, base_side, scallop=False):
    """A market stall: posts, striped awning, counter, base (supply stall and shop share this shape)."""
    i.part(R(40, 150, 176, 60, 6), base, shades=[("M 168 0 L 256 0 L 256 256 L 168 256 Z", base_side)])
    i.part(R(30, 136, 196, 20, 6), "#fbf6ee", shades=[("M 0 148 L 256 148 L 256 256 L 0 256 Z", "#e2d9cc")])
    for x in (46, 210):
        i.part(R(x - 7, 70, 14, 70, 3), post, shades=[(f"M {x} 0 L 256 0 L 256 256 L {x} 256 Z", darken(post, 0.2))], width=5)
    if scallop:
        awn = ("M 22 104 L 38 60 L 218 60 L 234 104 Q 220 120 206 104 Q 192 120 178 104 Q 164 120 150 104 "
               "Q 136 120 122 104 Q 108 120 94 104 Q 80 120 66 104 Q 52 120 38 104 Q 30 116 22 104 Z")
    else:
        awn = "M 22 106 L 38 58 L 218 58 L 234 106 Z"
    stripes = [(f"M {38 + 36 * k} 50 L {56 + 36 * k} 50 L {48 + 37 * k + 6} 124 L {22 + 37 * k + 6} 124 Z", awning_b)
               for k in range(0, 6, 2)]
    i.part(awn, awning_a, shades=stripes)


def b_supply():
    i = Icon("BuildSupply")
    stall(i, "#fff4ee", "#ff8a8e", "#2f6f6c", "#e8735e", "#c75945")
    for x in range(56, 210, 26):
        i.raw(stroke(f"M {x} 168 L {x + 18} 168", "#c75945", 3))
    i.part("M 92 136 L 164 136 L 158 146 L 98 146 Z", "#3f9e9a", width=5)
    # Bowl sign above the awning.
    i.line("M 128 58 L 128 44", OUT, 5)
    i.part("M 100 26 Q 128 4 156 26 Z", "#ff9f3a", width=5)
    i.part("M 96 26 L 160 26 Q 156 48 128 48 Q 100 48 96 26 Z", "#e6b34c", width=5)
    i.save()


def b_storage():
    i = Icon("BuildStorage")
    i.part(R(30, 188, 196, 22, 6), "#e8836a", shades=[("M 170 0 L 256 0 L 256 256 L 170 256 Z", "#c96a52")], width=6)
    # Open lid tilted back.
    i.part("M 40 92 L 216 92 L 226 62 Q 128 38 30 62 Z", "#2f8a90", shades=[("M 0 82 L 256 82 L 256 256 L 0 256 Z", "#24727a")])
    for x in (70, 128, 186):
        i.raw(stroke(f"M {x} 50 L {x - 2} 90", "#24727a", 3))
    # Box with the inside showing.
    i.part(R(34, 104, 188, 86, 6), "#2f8a90", shades=[("M 168 0 L 256 0 L 256 256 L 168 256 Z", "#24727a")])
    i.part(R(50, 104, 156, 30, 4), "#f2c9a2", width=5)
    for y in (104, 152):
        i.part(R(28, y - 6, 200, 12, 4), "#f0c24a", shades=[(SHADE_RIGHT, "#d6a332")], width=5)
    i.part(R(112, 140, 32, 30, 5), "#f0c24a", width=5)
    i.raw(dot(128, 154, 5, OUT) + sparkle(222, 40, 10))
    i.save()


def b_shop():
    i = Icon("BuildShop")
    stall(i, "#ffffff", "#3fb3c9", "#2a6f86", "#4aa0c8", "#357fa5", scallop=True)
    for x in (64, 120, 176):
        i.part(R(x, 166, 40, 32, 6), "#5cb2d6", width=4)
    # Yellow sales chute on the counter.
    i.part(R(98, 96, 60, 44, 10), "#f2c440", shades=[(SHADE_RIGHT, "#d9a92a")], width=6)
    i.part(R(108, 104, 40, 28, 6), "#2c4458", width=4)
    i.part(R(58, 122, 26, 16, 3), "#c9946a", width=4)
    # Coin sign.
    i.line("M 128 60 L 128 44", OUT, 5)
    i.part(E(128, 30, 17, 17), "#ffcb3a", highlights=[(E(122, 24, 5, 5), "#fff3b0")], width=5)
    i.save()


# ================================================================ shop products & HUD
def heart():
    i = Icon("Heart")
    d = "M 128 214 C 70 172 34 140 34 102 C 34 70 58 52 84 52 C 104 52 120 64 128 82 C 136 64 152 52 172 52 C 198 52 222 70 222 102 C 222 140 186 172 128 214 Z"
    i.part(d, "#ff6a9a", shades=[("M 150 60 C 230 90 230 160 128 230 L 256 230 L 256 40 Z", "#e2457a")],
           highlights=[(E(82, 92, 18, 13), "#ffbfd3"), (E(106, 78, 6, 5), "#ffffff")])
    i.save()


def energy():
    i = Icon("Energy")
    i.part("M 146 24 L 66 140 L 120 140 L 104 232 L 192 106 L 136 106 Z", "#ffdc4a",
           shades=[("M 128 120 L 256 0 L 256 256 L 104 256 Z", "#ffb620")], highlights=[("M 136 44 L 88 128 L 104 128 Z", "#fff6bc")])
    i.raw(sparkle(204, 52, 13) + sparkle(54, 196, 9))
    i.save()


def jump():
    i = Icon("Jump")
    for y, c in ((96, "#74e3c8"), (150, "#4cc9aa")):
        i.part(f"M 48 {y + 34} L 128 {y - 30} L 208 {y + 34} L 178 {y + 54} L 128 {y + 14} L 78 {y + 54} Z", c,
               shades=[("M 128 0 L 256 0 L 256 256 L 128 256 Z", darken(c, 0.15))],
               highlights=[(f"M 64 {y + 34} L 128 {y - 18} L 128 {y - 6} L 74 {y + 38} Z", "#cbfff1")])
    i.part("M 64 222 C 64 206 84 200 96 206 C 104 192 128 194 132 208 C 146 200 164 210 160 222 Z", "#ffffff", width=5)
    i.save()


def shell():
    i = Icon("Shell")
    d = "M 128 222 L 96 210 C 50 196 26 150 36 108 C 50 60 96 36 128 36 C 160 36 206 60 220 108 C 230 150 206 196 160 210 Z"
    i.part(d, "#ffbca2", shades=[("M 150 30 C 240 80 240 190 150 230 L 256 230 L 256 20 Z", "#f3977c")],
           highlights=[(E(86, 92, 12, 18), "#ffe8dc")])
    for x2, y2 in ((60, 120), (86, 76), (128, 58), (170, 76), (196, 120)):
        i.raw(stroke(f"M 128 214 L {x2} {y2}", "#de7a64", 5))
    i.part("M 100 206 L 156 206 L 146 232 L 110 232 Z", "#ffd4c2", width=6)
    i.save()


def flame():
    i = Icon("Flame")
    d = "M 128 230 C 72 230 46 190 54 146 C 60 112 84 96 88 64 C 108 80 112 104 110 120 C 126 96 132 64 120 26 C 172 52 210 104 206 160 C 202 202 172 230 128 230 Z"
    i.part(d, "#ff6438", shades=[("M 160 40 C 230 110 230 200 140 240 L 256 240 L 256 20 Z", "#e2452a")],
           highlights=[("M 128 222 C 98 222 86 198 92 176 C 98 156 116 148 120 128 C 140 146 162 168 160 192 C 158 212 146 222 128 222 Z", "#ffbf36"),
                       ("M 128 216 C 112 216 106 202 110 190 C 114 178 124 172 128 160 C 138 174 148 184 146 198 C 144 210 138 216 128 216 Z", "#fff07c")])
    i.save()


def coin():
    i = Icon("Coin")
    i.part(E(128, 132, 92, 92), "#ffc533", shades=[("M 160 30 C 250 90 240 200 150 236 L 256 236 L 256 20 Z", "#eda11e")],
           highlights=[(E(92, 92, 18, 12), "#fff2ac")])
    i.part(E(128, 132, 66, 66), "#ffd957", shades=[("M 150 60 C 210 100 200 180 140 206 L 256 206 L 256 50 Z", "#f1b028")], width=5)
    i.part("M 92 168 C 88 134 106 102 128 102 C 150 102 168 134 164 168 Z", "#f1a01a",
           highlights=[(E(112, 126, 6, 9), "#ffe27c")], width=5)
    i.raw(dot(116, 146, 5, OUT) + dot(140, 146, 5, OUT))
    i.save()


def notice():
    i = Icon("Notice", sticker=False)
    i.part("M 112 40 L 144 40 L 138 160 L 118 160 Z", "#ffffff", width=7, line=OUT)
    i.part(E(128, 198, 18, 18), "#ffffff", width=7, line=OUT)
    i.save()


def hammer():
    i = Icon("Hammer")
    rot = "rotate(-38 128 128)"
    i.part(R(118, 96, 20, 134, 4), "#c9883f", shades=[("M 128 0 L 256 0 L 256 256 L 128 256 Z", "#a56b31")], transform=rot)
    i.part(R(66, 44, 124, 54, 8), "#b6c1dc", shades=[("M 0 76 L 256 76 L 256 256 L 0 256 Z", "#8b97b6")],
           highlights=[("M 78 54 L 160 54 L 160 61 L 78 61 Z", "#eef2ff")], transform=rot)
    i.raw(sparkle(206, 66, 13))
    i.save()


def reticle():
    i = Icon("Reticle", sticker=False)
    i.raw(f'<path d="{E(128, 128, 70, 70)}" fill="none" stroke="{OUT}" stroke-width="40"/>')
    i.raw(f'<path d="{E(128, 128, 70, 70)}" fill="none" stroke="#ffffff" stroke-width="22"/>')
    i.raw(dot(128, 128, 22, OUT) + dot(128, 128, 13, "#ffffff"))
    i.save()


def main():
    carrot(); turnip()
    ore("Ore", "#c97a4e", "#e6a07a", "#9a5235", "#ff9a4a", "#ffd6a6")
    ore("IronOre", "#7f92ba", "#aabadc", "#56668c", "#d9e3f4", "#ffffff")
    ingot("Ingot", "#e98a50", "#c66532", "#ffe2c8")
    ingot("IronIngot", "#bcc7dd", "#8e9bb8", "#ffffff")
    laundry("Laundry", False); laundry("CleanLaundry", True)
    slime("SlimePink", "#ff84c3", face_happy, crown_ears)
    slime("SlimeClear", "#d8e6f7", face_bashful, clear=True)
    slime("SlimeFire", "#ff5a4a", face_excited, crown_flame)
    slime("SlimeWater", "#4eafff", face_playful, crown_drop)
    slime("SlimeRock", "#8c6edb", face_determined, crown_crystals)
    b_farm(); b_quarry(); b_smelter(); b_laundry(); b_supply(); b_storage(); b_shop()
    heart(); energy(); jump(); shell(); flame(); coin(); notice(); hammer(); reticle()
    print(len(os.listdir(SVG_DIR)), "svgs")


if __name__ == "__main__":
    main()
