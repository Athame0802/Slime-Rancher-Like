"""Shared shapes and outlines for the Workshop UI sticker artwork."""

IVORY = "#fff9ee"
INK = "#342446"
GLINT = "#fffdfa"


def oval(x, y, rx, ry):
    return f"M {x-rx} {y} A {rx} {ry} 0 1 0 {x+rx} {y} A {rx} {ry} 0 1 0 {x-rx} {y} Z"


def round_rect(x, y, w, h, r):
    return (
        f"M {x+r} {y} H {x+w-r} Q {x+w} {y} {x+w} {y+r} V {y+h-r} "
        f"Q {x+w} {y+h} {x+w-r} {y+h} H {x+r} Q {x} {y+h} {x} {y+h-r} "
        f"V {y+r} Q {x} {y} {x+r} {y} Z"
    )


def path(d, fill, stroke=None, width=1):
    edge = (
        f' stroke="{stroke}" stroke-width="{width}" stroke-linejoin="round" stroke-linecap="round"'
        if stroke else ""
    )
    return f'<path d="{d}" fill="{fill}"{edge}/>'


class Sticker:
    def __init__(self, name):
        self.name = name
        self.rim = []
        self.layers = []

    def part(self, d, color, edge=INK, *, width=5, rim=True):
        if rim:
            self.rim.append(path(d, IVORY, IVORY, 20))
        self.layers.append(path(d, color, edge, width))

    def fill(self, d, color):
        self.layers.append(path(d, color))

    def line(self, d, color=INK, width=7):
        self.layers.append(path(d, "none", color, width))

    def dot(self, x, y, rx, ry, color):
        self.fill(oval(x, y, rx, ry), color)

    def sparkle(self, x, y, size, color=GLINT, rim=False):
        r = size / 3
        d = (
            f"M {x} {y-size} Q {x+r} {y-r} {x+size} {y} Q {x+r} {y+r} {x} {y+size} "
            f"Q {x-r} {y+r} {x-size} {y} Q {x-r} {y-r} {x} {y-size} Z"
        )
        if rim:
            self.part(d, color, "#d38c36", width=4)
        else:
            self.fill(d, color)

    def write(self, folder):
        svg = (
            '<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">'
            + '<g id="sticker-rim">' + "".join(self.rim) + "</g>"
            + f'<g id="{self.name}">' + "".join(self.layers) + "</g></svg>\n"
        )
        (folder / f"{self.name}.svg").write_text(svg, encoding="utf-8")


def eyes(icon, points, color=INK):
    for x, y in points:
        icon.dot(x, y, 7, 10, color)
        icon.dot(x - 2, y - 3, 2, 2.7, GLINT)
