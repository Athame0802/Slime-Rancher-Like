"""Export the editable WorkshopUI sticker artwork as transparent 256 px SVGs.

Use --out to put the SVGs in a staging directory before rasterizing them.
The PNG counterparts under Assets/Runtime/Resources/WorkshopUI are loaded by Unity.
"""
import argparse
from pathlib import Path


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


def slimes():
    pink = Sticker("SlimePink")
    pink.part(
        "M 38 153 C 42 131 54 107 59 96 L 55 44 Q 55 34 65 39 L 105 69 "
        "Q 125 63 145 69 L 187 48 Q 199 42 197 56 L 193 103 "
        "C 203 122 220 146 223 177 C 228 207 208 224 148 226 C 87 231 32 219 33 190 Q 32 172 38 153 Z",
        "#fa668f", "#85264b",
    )
    pink.fill("M 34 187 C 62 205 136 219 177 193 C 203 177 209 137 193 105 C 208 128 219 153 221 177 C 226 205 205 222 148 224 C 88 229 34 216 34 190 Z", "#dc3d74")
    pink.fill("M 62 51 L 92 74 Q 77 80 65 92 Z M 184 58 L 151 74 Q 172 79 187 94 Z", "#fca3b5")
    pink.line("M 69 135 Q 79 113 103 104", "#ffd0d1", 11)
    eyes(pink, ((100, 151), (161, 142)), "#651e43")
    pink.line("M 118 169 Q 132 180 144 163", "#651e43", 7)
    pink.dot(82, 169, 12, 6, "#ff9fb1")
    pink.dot(181, 158, 11, 6, "#ff9fb1")

    clear = Sticker("SlimeClear")
    clear.part("M 39 174 C 38 121 75 63 126 62 C 171 60 210 115 219 165 C 231 213 192 222 128 223 C 75 224 37 214 39 174 Z", "#c8edfa", "#416d9c")
    clear.fill("M 43 178 Q 59 207 125 205 C 173 203 200 183 200 139 Q 214 155 216 171 C 225 210 190 219 128 220 C 73 221 45 212 43 184 Z", "#83c3ee")
    clear.fill("M 62 164 C 69 117 99 84 134 78 C 104 95 89 115 84 147 Q 75 167 62 164 Z", "#eafeff")
    clear.line("M 67 193 Q 95 203 118 198", GLINT, 7)
    clear.dot(174, 104, 10, 13, "#edfaff")
    clear.dot(190, 125, 5, 6, "#edfaff")
    eyes(clear, ((111, 147), (157, 150)), "#345582")
    clear.dot(134, 172, 7, 8, "#345582")
    clear.sparkle(123, 101, 11, GLINT)

    rock = Sticker("SlimeRock")
    rock.part("M 39 161 L 30 112 L 65 81 L 97 88 L 116 47 L 153 57 L 167 79 L 197 68 L 225 113 L 216 158 Z", "#9b88cf", "#453b71")
    rock.fill("M 30 112 L 65 81 L 79 114 L 54 136 Z M 116 47 L 153 57 L 141 98 L 103 99 Z M 197 68 L 225 113 L 194 121 L 179 98 Z", "#c0b4ed")
    rock.line("M 65 81 L 79 114 M 153 57 L 141 98 M 197 68 L 179 98", "#6b5b9a", 5)
    rock.part("M 39 163 L 63 130 Q 73 117 91 119 L 162 114 Q 185 112 197 134 L 219 171 L 209 201 L 182 218 L 75 220 L 42 202 Z", "#8863c9", "#453071")
    rock.fill("M 42 178 L 72 200 L 172 198 L 202 168 L 216 175 L 206 199 L 181 215 L 76 217 L 45 200 Z", "#694ba7")
    rock.fill("M 51 156 L 72 135 L 100 130 L 87 149 L 61 163 Z", "#b99fe3")
    rock.line("M 82 157 L 109 162 M 149 162 L 174 154 M 114 183 L 142 182", "#392455", 8)
    rock.dot(69, 180, 11, 6, "#a98add")
    rock.dot(184, 177, 10, 6, "#a98add")

    fire = Sticker("SlimeFire")
    fire.part("M 41 161 C 43 130 60 109 57 74 Q 83 87 91 111 C 88 71 123 62 115 28 C 151 39 167 68 164 101 Q 188 91 193 67 C 219 94 211 122 223 151 C 248 206 204 227 143 230 C 80 233 49 217 42 190 Q 38 177 41 161 Z", "#f88c37", "#8e3838")
    fire.fill("M 47 152 Q 62 125 63 95 Q 89 115 91 135 C 117 103 107 80 128 57 Q 153 72 151 113 Q 177 112 194 88 C 202 121 203 137 221 164 Q 214 190 183 187 L 70 198 Z", "#ffcb5b")
    fire.part("M 58 184 C 62 157 83 135 109 134 Q 131 134 145 117 Q 165 143 187 151 C 207 162 215 183 207 200 C 194 220 75 227 59 204 Q 54 196 58 184 Z", "#fa6550", "#9d3338", width=4, rim=False)
    fire.fill("M 59 192 C 88 210 167 213 205 188 L 205 200 C 187 218 78 224 61 204 Z", "#da4e42")
    fire.line("M 76 168 Q 85 155 98 153", "#ffad7f", 8)
    eyes(fire, ((109, 176), (161, 172)), "#69283b")
    fire.fill("M 119 188 Q 136 194 152 185 Q 148 207 133 205 Q 122 203 119 188 Z", "#702b3b")
    fire.fill("M 127 201 Q 134 195 145 199 Q 136 206 127 201 Z", "#ff9b81")

    water = Sticker("SlimeWater")
    water.part("M 31 182 C 34 151 68 146 77 108 C 87 73 108 63 131 45 C 143 35 150 29 152 23 C 170 54 165 71 158 89 C 179 88 217 117 220 152 C 223 178 235 177 230 201 C 225 222 171 228 129 228 C 73 228 25 221 31 182 Z", "#48d6d6", "#226d92")
    water.fill("M 35 183 C 68 191 94 208 132 208 C 178 208 209 181 214 150 Q 219 175 227 185 L 227 200 C 223 218 171 225 129 225 C 68 224 26 217 35 183 Z", "#239cbd")
    water.fill("M 80 113 Q 95 77 139 53 Q 145 48 151 40 C 151 65 130 96 147 107 Q 122 104 109 121 Q 97 132 80 113 Z", "#a0f4de")
    water.line("M 60 184 Q 72 192 89 192", "#8df3e3", 8)
    water.dot(181, 128, 6, 9, "#b1faef")
    eyes(water, ((109, 157), (161, 153)), "#214b70")
    water.line("M 121 177 Q 137 188 149 173", "#214b70", 7)
    pod = Sticker("SlimeRainbowPod")
    pod.part("M 38 174 C 40 119 77 62 124 61 C 175 59 212 114 220 168 C 229 211 199 225 129 225 C 62 226 36 210 38 174 Z",
             "#c4a0ee", "#69498f")
    pod.fill("M 42 177 Q 73 204 127 204 Q 182 202 212 172 L 216 188 Q 214 223 128 222 Q 61 223 42 190 Z", "#9675cc")
    pod.line("M 72 128 Q 86 102 107 95", "#eee2fc", 11)
    pod.part("M 77 177 Q 84 160 104 167 Q 116 177 102 190 Q 83 195 77 177 Z", "#ffcd76", "#b58665", width=4, rim=False)
    pod.part("M 149 180 Q 153 163 173 167 Q 189 172 181 187 Q 167 199 149 180 Z", "#a4db86", "#648c6f", width=4, rim=False)
    eyes(pod, ((101, 137), (159, 136)), "#50306c")
    pod.line("M 121 154 Q 130 163 140 152", "#50306c", 7)
    pod.sparkle(176, 108, 9, "#f5e7ff")
    return pink, rock, clear, fire, water, pod, *meadow_slimes(), *coast_slimes(), *emberglass_slimes(), *echolime_slimes()


def echolime_slimes():
    def jelly(icon, shape, palette, eye_y):
        color, dark, edge, light, blush = palette
        if shape == "low":
            silhouette = "M 33 174 C 38 136 77 105 127 104 C 176 102 215 129 224 169 C 233 202 212 216 131 219 C 69 222 25 209 33 174 Z"
            shade = "M 36 173 Q 51 197 118 199 Q 187 202 222 170 C 230 201 210 213 131 216 C 68 219 31 205 36 173 Z"
            shine = "M 59 151 Q 74 134 101 129"
        elif shape == "tall":
            silhouette = "M 40 169 C 49 123 82 65 125 63 C 168 61 202 109 215 156 C 234 203 203 220 129 222 C 65 225 32 206 40 169 Z"
            shade = "M 44 168 C 70 190 103 197 138 197 C 174 197 199 181 214 158 C 230 202 201 217 129 219 C 68 222 36 204 44 168 Z"
            shine = "M 66 130 Q 82 102 102 95"
        else:
            silhouette = "M 37 172 C 45 129 83 74 125 73 C 168 71 204 115 218 163 C 232 205 207 220 130 222 C 65 225 29 208 37 172 Z"
            shade = "M 41 167 C 67 189 99 196 136 197 Q 191 197 216 163 C 228 202 205 217 130 219 C 68 222 35 206 41 167 Z"
            shine = "M 64 134 Q 82 111 103 104"
        icon.part(silhouette, color, edge)
        icon.fill(shade, dark)
        icon.line(shine, light, 10)
        icon.dot(56 if shape == "low" else 61, 161 if shape == "low" else 146, 4.5, 4.3, light)
        icon.dot(83, eye_y + 14, 10, 5, blush)
        icon.dot(174, eye_y + 14, 10, 5, blush)
        eyes(icon, ((100, eye_y), (156, eye_y - 1)), INK)
        icon.line(f"M 117 {eye_y + 17} Q 128 {eye_y + 28} 140 {eye_y + 16}", INK, 6)

    slate = Sticker("SlimeSlateMap")
    jelly(slate, "regular", ("#7788aa", "#566184", "#3f4869", "#d3deef", "#ac8eae"), 157)
    slate.line("M 58 118 C 88 127 124 129 148 121 Q 174 108 194 112 M 48 133 C 79 147 127 148 157 137 Q 179 125 203 126", "#f5c678", 6)
    slate.line("M 41 188 C 77 190 94 207 135 207 Q 181 207 215 186", "#ffd491", 6)

    slab = Sticker("SlimeStepStone")
    slab.part("M 46 189 L 75 180 L 181 179 L 211 187 L 224 206 L 214 223 L 171 230 L 83 231 L 40 223 L 32 208 Z", "#665b77", "#39364f")
    slab.fill("M 39 213 L 83 222 L 172 222 L 218 209 L 214 220 L 171 227 L 82 228 L 41 220 Z", "#48465e")
    slab.line("M 55 215 L 80 220 M 179 221 L 199 216", "#af9ca9", 5)
    jelly(slab, "low", ("#a699b1", "#796981", "#594d69", "#e9dbe9", "#c79ab2"), 170)

    chalk = Sticker("SlimeChalkGrain")
    jelly(chalk, "tall", ("#bda9cf", "#947bb1", "#66527c", "#eee4f8", "#e2a7c0"), 158)
    chalk.line("M 121 111 L 137 124 L 163 113 L 182 124 M 163 113 L 157 91 M 66 191 L 88 183 L 103 196", "#fff2ef", 7)

    wheel = Sticker("SlimeWheelGel")
    for x in (44, 211):
        wheel.part(oval(x, 160, 21, 39), "#744454", "#513140")
        wheel.fill(oval(x, 160, 14, 30), "#97616b")
        wheel.fill(oval(x, 161, 9, 17), "#4c435a")
        wheel.fill(oval(x, 159, 5, 10), "#c3967e")
        wheel.line(f"M {x-10} 136 L {x-6} 130 M {x-14} 147 L {x-10} 142 M {x-14} 181 L {x-10} 185", "#ba7e82", 3.5)
    jelly(wheel, "regular", ("#c3909a", "#a5647b", "#753f5a", "#f4c9cb", "#eda5b0"), 163)
    wheel.part("M 223 145 C 230 146 232 154 232 164 Q 231 175 225 177 L 224 170 Q 228 162 224 153 Z",
               "#c3967e", "#513140", width=3.5, rim=False)

    sieve = Sticker("SlimeCrystalSieve")
    jelly(sieve, "regular", ("#a48bca", "#7e64a9", "#604889", "#e4d4ff", "#d4a4d2"), 159)
    sieve.part("M 78 61 L 90 43 L 108 46 L 119 30 L 138 32 L 149 47 L 167 42 L 182 61 L 178 78 Q 164 94 131 97 Q 92 97 80 81 Z", "#8467ba", "#523a81")
    sieve.fill("M 87 62 L 103 53 L 121 54 L 132 44 L 151 57 L 167 54 L 175 62 L 161 75 L 104 77 Z", "#4e396e")
    sieve.line("M 105 59 L 113 73 M 124 53 L 131 75 M 144 52 L 150 72 M 104 67 L 161 63", "#d3b4ee", 4.5)
    sieve.fill("M 92 49 L 100 44 L 110 55 L 93 59 Z M 119 40 L 126 32 L 136 34 L 141 44 Z M 151 50 L 165 44 L 174 55 Z", "#c6a7ed")
    sieve.line("M 88 77 Q 115 96 166 79", "#bfa3e1", 4.5)

    magnet = Sticker("SlimeMagnetPendant")
    jelly(magnet, "tall", ("#8a9fba", "#62718e", "#4e5977", "#d7e5ef", "#bda1b8"), 151)
    magnet.line("M 112 173 Q 132 196 153 175", "#554a5d", 4.5)
    magnet.part("M 113 207 C 104 195 117 179 130 180 C 146 177 161 191 157 205 L 150 218 L 140 210 L 146 202 Q 151 192 138 189 Q 123 187 122 200 L 126 205 L 117 214 Z",
                "#c77877", "#5b445a", width=4, rim=False)
    magnet.fill("M 117 186 Q 123 181 134 182 L 138 191 Q 125 188 123 198 L 126 205 L 117 214 L 113 207 Q 105 197 117 186 Z", "#6589ad")
    magnet.fill("M 112 205 L 122 201 L 126 205 L 117 214 Z M 145 203 L 156 207 L 150 216 L 140 210 Z", "#ddcfca")

    cotton = Sticker("SlimeCushionCotton")
    jelly(cotton, "regular", ("#85cdb7", "#5da99d", "#447b7a", "#ddf9eb", "#bbdfc2"), 159)
    cotton.part("M 78 93 C 72 79 85 67 97 68 C 91 53 105 40 120 44 C 133 25 158 36 160 53 C 178 50 191 65 184 79 C 195 89 185 101 170 101 C 155 113 135 103 129 101 C 107 111 89 106 78 93 Z", "#c7eddb", "#61978f")
    cotton.fill("M 82 90 Q 90 83 104 88 C 111 73 129 72 139 85 Q 158 74 169 86 Q 175 94 186 87 C 188 98 179 100 170 99 Q 153 110 130 100 Q 107 109 90 102 Z", "#a2cec6")
    cotton.line("M 107 61 Q 112 52 121 53 M 137 47 Q 146 45 150 52", "#f3fff8", 5)

    hammer = Sticker("SlimeEchoHammer")
    jelly(hammer, "regular", ("#c4987b", "#a26c62", "#815b64", "#efd6c0", "#eab29c"), 158)
    hammer.part("M 76 75 L 89 49 L 112 31 L 151 34 L 173 52 L 184 75 L 172 91 L 96 94 Z", "#e7ae63", "#8f603e")
    hammer.fill("M 90 51 L 113 34 L 145 36 L 125 60 L 97 66 Z M 145 36 L 169 53 L 157 60 L 125 60 Z", "#ffe09e")
    hammer.fill("M 125 60 L 158 61 L 178 75 L 170 88 L 133 91 Z M 80 76 L 98 68 L 103 92 L 94 91 Z", "#bf804c")
    hammer.line("M 113 37 L 126 60 L 132 85 M 101 67 L 124 60 L 157 61", "#ce9252", 4)

    bell = Sticker("SlimeWhiteVeinBell")
    jelly(bell, "tall", ("#a699cb", "#7a6ca8", "#605386", "#dfd7fa", "#cea2cb"), 159)
    bell.line("M 68 181 L 82 149 L 95 126 L 109 100 M 82 149 L 62 136 M 95 126 L 121 132 M 46 196 Q 74 207 130 208 Q 168 204 208 190", "#fff3f5", 6)
    bell.part("M 84 68 L 104 52 Q 113 44 117 33 L 123 25 L 136 28 L 144 46 L 172 68 L 174 79 L 162 88 Q 132 95 100 88 L 85 81 Z", "#d9d8eb", "#70698f")
    bell.fill("M 111 54 L 124 31 L 131 30 L 135 54 L 151 68 L 116 73 L 97 70 Z", "#fff4eb")
    bell.fill("M 135 54 L 143 47 L 171 70 L 170 79 L 148 83 Z", "#aaa3c4")
    bell.line("M 92 79 Q 126 90 166 77", "#8b81a7", 5)

    flower = Sticker("SlimeCompassFlower")
    flower.part("M 126 75 L 141 75 L 140 103 L 122 109 Z", "#70adae", "#497d88")
    jelly(flower, "regular", ("#82b9bf", "#5e929f", "#426f83", "#d8f2f0", "#b1acca"), 159)
    flower.part("M 119 72 L 60 43 L 46 23 L 70 30 L 123 56 L 101 21 L 112 17 L 135 50 L 160 28 L 180 23 L 172 43 L 151 57 L 203 45 L 217 49 L 206 63 L 144 83 L 126 89 Z", "#82c9c2", "#456780")
    flower.fill("M 58 31 L 126 64 L 119 70 L 66 49 Z M 109 23 L 136 56 L 128 58 Z M 174 29 L 141 62 L 138 55 Z M 207 51 L 140 76 L 151 61 Z", "#c9eae0")
    flower.fill("M 70 43 L 125 64 L 129 73 L 84 55 Z M 153 65 L 200 57 L 143 81 Z", "#908abb")
    flower.part(oval(131, 67, 14, 12), "#dfb278", "#715c73", width=4, rim=False)
    flower.dot(127, 63, 5, 3, "#fff0d4")

    return slate, slab, chalk, wheel, sieve, magnet, cotton, hammer, bell, flower


def echolime_food():
    berry = Sticker("EchoBerry")
    berry.part("M 122 66 Q 118 47 138 30 L 151 36 L 141 70 Z", "#698475", "#4c625e")
    berry.part("M 133 52 Q 161 29 200 41 Q 186 73 142 74 Z", "#78b29d", "#497d73")
    berry.line("M 150 62 Q 168 51 187 48", "#c1dfad", 5)
    berry.part("M 64 97 C 84 63 139 58 175 75 C 204 89 222 128 211 164 C 203 205 169 225 121 223 C 77 221 44 194 43 156 C 41 138 49 115 64 97 Z", "#aa619f", "#60376e")
    berry.fill("M 46 150 Q 62 189 121 197 Q 175 199 209 156 C 207 200 168 220 121 220 C 78 218 45 193 46 150 Z", "#81457f")
    berry.line("M 52 126 Q 123 162 207 121 M 46 147 Q 110 181 211 142 M 55 174 Q 117 207 202 168", "#efacd6", 8)
    berry.line("M 80 105 Q 96 86 120 84", "#f3c0e4", 11)

    fish = Sticker("GlassLoach")
    fish.part("M 85 121 Q 49 92 29 94 Q 39 113 47 129 Q 35 148 27 161 Q 57 161 86 147 Z", "#596f9e", "#405376")
    fish.part("M 115 128 Q 119 90 150 65 Q 169 67 174 99 L 159 127 Z", "#667eae", "#41557f")
    fish.part("M 65 125 C 92 112 117 115 144 102 C 167 89 196 91 217 107 C 235 126 222 150 196 159 C 158 181 95 178 68 154 Q 54 141 65 125 Z", "#8bcbde", "#426a90")
    fish.fill("M 64 137 Q 127 160 184 136 Q 209 125 222 119 C 229 132 219 146 196 156 C 149 179 94 174 70 152 Z", "#6ca6c6")
    fish.line("M 81 132 Q 121 144 164 121 Q 174 114 186 113", "#d9f6f3", 7)
    fish.part("M 169 141 Q 153 148 150 176 Q 166 177 188 149 Z", "#667ba5", "#455780", width=4, rim=False)
    fish.dot(203, 119, 6, 7, INK)
    fish.dot(202, 117, 2, 2.5, GLINT)

    mushroom = Sticker("WhiteVeinMushroom")
    mushroom.part("M 155 160 L 183 150 Q 180 179 197 202 Q 190 218 166 213 Q 153 207 155 160 Z", "#dbc9cb", "#796986")
    mushroom.part("M 129 156 C 132 132 163 116 181 125 C 201 131 218 152 215 172 Q 204 191 174 185 Q 138 185 129 169 Z", "#9886ad", "#64537c")
    mushroom.line("M 161 133 L 178 148 L 194 155 M 178 148 L 185 135", "#f4ebe8", 5)
    mushroom.part("M 86 140 L 132 140 Q 125 177 144 206 Q 143 226 111 229 Q 73 226 74 209 Q 85 184 86 140 Z", "#e8d5d4", "#7c6b88")
    mushroom.fill("M 120 153 Q 116 181 137 210 Q 128 222 110 225 L 100 225 Q 111 198 109 156 Z", "#bdabc3")
    mushroom.part("M 40 137 C 41 104 76 64 108 63 C 143 61 180 99 181 131 Q 186 148 174 158 C 149 180 76 178 48 156 Q 40 149 40 137 Z", "#9b8db9", "#64537e")
    mushroom.fill("M 44 136 C 69 151 92 155 120 154 Q 158 153 177 132 Q 185 147 169 158 C 143 175 78 172 49 154 Z", "#796990")
    mushroom.line("M 77 127 L 99 104 L 107 81 M 99 104 L 74 98 M 99 104 L 128 112 L 149 136 M 128 112 L 139 98", "#fff2ed", 7)
    return berry, fish, mushroom


def meadow_slimes():
    styles = (
        ("Dewseed", "#56d3b7", "#367674", "#b9fae2",
         "M 118 73 C 103 56 124 41 131 26 C 139 44 158 53 149 68 Q 136 83 118 73 Z", "#96eef3"),
        ("LeafParasol", "#a4d66e", "#4f7751", "#d8f6a0",
         "M 67 67 C 91 27 152 32 190 43 C 179 73 119 89 67 67 Z", "#52a552"),
        ("FurrowPencil", "#ac92c5", "#634b75", "#e3cdee",
         "M 175 178 L 223 142 Q 233 139 237 151 L 239 162 L 204 191 Z", "#fff0d8"),
        ("ApplePeel", "#f5bb69", "#913f39", "#ffe4a4",
         "M 52 156 Q 80 191 170 174 Q 203 168 209 146 L 222 163 Q 210 204 126 212 Q 64 216 43 177 Z", "#d84e58"),
        ("FlowerClock", "#f6c66b", "#8b583c", "#fff0a9",
         "M 119 53 Q 96 37 112 30 Q 125 23 134 45 Q 148 18 162 33 Q 172 47 151 55 Q 176 64 164 77 Q 151 87 135 69 Q 128 94 114 84 Q 108 77 119 64 Q 89 74 88 60 Q 89 47 119 53 Z", "#f58562"),
        ("StrawPillow", "#eaa765", "#855637", "#ffe0a1",
         "M 87 72 Q 81 53 100 44 Q 113 38 124 51 Q 137 35 151 43 Q 171 49 167 70 Z", "#eed08a"),
        ("SeedMirror", "#a7bfd6", "#506881", "#e5f6fc",
         "M 112 62 L 114 43 L 135 27 L 156 34 L 167 56 L 154 79 L 130 84 Z", "#d5efff"),
        ("Windseed", "#9ad4bd", "#507b6c", "#ecffdc",
         "M 122 73 Q 83 64 82 45 Q 89 40 116 56 Q 101 38 108 25 Q 116 22 132 53 Q 132 25 143 24 Q 150 27 148 54 Q 165 31 174 39 Q 177 49 150 70 Z", "#f7f5df"),
    )
    for name, body, edge, light, shape, color in styles:
        icon = Sticker("Slime" + name)
        if name == "FurrowPencil":
            icon.part(shape, color, edge)
        icon.part("M 40 175 C 42 124 78 77 125 74 C 174 72 209 115 218 166 C 228 207 199 225 127 225 C 63 226 37 209 40 175 Z", body, edge)
        icon.line("M 69 133 Q 79 109 101 102", light, 10)
        if name != "FurrowPencil":
            icon.part(shape, color, edge, width=4, rim=name != "ApplePeel")
        if name == "FlowerClock":
            icon.dot(134, 58, 10, 10, "#ffe6a0")
            icon.line("M 134 50 V 58 L 140 62", edge, 3)
        if name == "LeafParasol":
            icon.line("M 93 65 Q 138 55 168 49", light, 5)
        if name == "SeedMirror":
            icon.sparkle(139, 53, 10, "#ffffff")
        eyes(icon, ((101, 142), (157, 139)), edge)
        icon.line("M 119 161 Q 132 173 143 159", edge, 7)
        yield icon


def coast_slimes():
    pebble = Sticker("SlimePebbleTowel")
    pebble.part("M 42 162 C 46 110 83 71 133 72 C 181 73 211 117 216 162 C 224 203 195 221 129 221 C 68 221 35 205 42 162 Z",
                "#8cadbc", "#3d6073")
    pebble.fill("M 45 170 Q 76 203 127 200 Q 184 200 209 163 Q 225 215 157 218 Q 71 228 45 194 Z", "#698ca3")
    pebble.part("M 94 68 L 111 46 Q 118 41 128 40 L 154 42 Q 163 43 168 49 L 182 76 L 154 96 L 105 92 Z", "#81949f", "#465b6c")
    pebble.fill("M 99 68 L 117 46 L 155 46 L 145 63 L 123 76 Z", "#bfccd0")
    pebble.part("M 39 124 C 51 94 93 70 127 71 Q 176 71 202 105 L 214 138 Q 210 149 190 151 L 176 111 Q 133 92 102 106 Q 70 118 60 152 L 35 148 Z",
                "#a4dfed", "#447789")
    pebble.line("M 51 121 Q 74 94 111 87 M 42 140 L 52 142 M 192 134 L 204 131", "#eefbfc", 6)
    eyes(pebble, ((101, 148), (157, 147)), "#334e60")
    pebble.line("M 117 169 Q 128 176 141 168", "#334e60", 7)

    coral = Sticker("SlimeCoralPincer")
    coral.part("M 67 119 C 56 96 36 89 35 66 Q 34 51 46 51 Q 48 69 64 73 Q 66 52 57 40 Q 70 29 82 50 Q 92 71 84 89 L 100 109 Z",
               "#f7a077", "#9b4e4c")
    coral.part("M 153 105 Q 170 87 167 63 Q 165 42 177 33 Q 186 32 189 42 Q 181 55 188 68 Q 204 59 209 43 Q 223 42 222 55 Q 215 90 194 101 L 178 125 Z",
               "#ffb392", "#9b4e4c")
    coral.line("M 48 72 Q 54 88 69 95 M 179 61 Q 184 83 200 75", "#ffdbc0", 6)
    coral.part("M 38 166 C 43 119 78 85 124 84 C 170 82 211 116 218 168 C 226 206 193 222 130 222 C 72 222 33 208 38 166 Z",
               "#ed9e8b", "#9b4e4c")
    coral.fill("M 42 180 Q 78 202 121 202 Q 189 203 212 161 L 216 180 Q 222 220 130 220 Q 46 222 42 180 Z", "#d37977")
    coral.line("M 72 130 Q 86 108 109 105", "#ffe2c9", 10)
    eyes(coral, ((97, 149), (156, 143)), "#70394c")
    coral.fill("M 114 161 Q 129 167 144 157 Q 143 178 128 178 Q 117 177 114 161 Z", "#70394c")
    coral.dot(80, 164, 9, 5, "#fbbea8")
    coral.dot(174, 158, 9, 5, "#fbbea8")

    soap = Sticker("SlimeSoapCrest")
    soap.part("M 38 174 C 38 139 59 107 85 91 Q 129 62 171 91 C 193 106 214 143 220 170 Q 226 192 212 204 Q 195 219 168 218 Q 146 229 120 220 Q 93 225 76 216 Q 41 217 38 193 Z",
              "#a6dfce", "#417872")
    soap.fill("M 42 183 Q 65 198 96 194 Q 119 209 146 199 Q 198 204 215 178 L 214 197 Q 190 220 167 215 Q 146 225 118 217 Q 83 220 49 204 Z", "#74b9af")
    soap.line("M 68 129 Q 76 114 96 103", "#e3fced", 11)
    eyes(soap, ((103, 138), (154, 138)), "#356962")
    soap.line("M 119 155 Q 128 162 139 154", "#356962", 6)
    soap.part("M 128 166 L 136 176 L 151 177 L 141 187 L 143 200 L 129 194 L 115 200 L 118 186 L 108 177 L 122 175 Z",
              "#fbfff0", "#5f9d94", width=4, rim=False)
    soap.part(oval(184, 182, 13, 12), "#d8f4e9", "#529992", width=4, rim=False)
    soap.part(oval(202, 161, 8, 8), "#ecfff4", "#529992", width=4, rim=False)

    salt = Sticker("SlimeSaltStar")
    salt.part("M 41 170 C 45 123 75 76 124 75 C 176 75 211 119 219 169 C 227 211 198 222 129 222 C 68 223 33 210 41 170 Z",
              "#a4c7e9", "#486f9a")
    salt.fill("M 43 175 Q 74 201 124 201 Q 188 200 213 170 L 216 187 Q 220 222 129 220 Q 47 223 43 186 Z", "#7e9fcc")
    salt.part("M 59 82 L 68 57 L 88 64 L 97 89 L 78 101 Z M 169 75 L 188 63 L 202 77 L 197 98 L 179 103 Z",
              "#d6f1f8", "#608bb7", width=4)
    salt.part("M 117 33 L 136 53 L 161 48 L 157 73 L 178 89 L 153 101 L 147 124 L 126 109 L 105 123 L 103 97 L 79 83 L 103 70 L 98 48 Z",
              "#e8f9fd", "#537da4")
    salt.fill("M 117 37 L 128 79 L 106 72 L 103 53 Z M 158 52 L 128 79 L 137 57 Z M 175 90 L 128 79 L 146 119 L 151 99 Z M 84 83 L 128 79 L 108 117 L 106 95 Z", "#b8dded")
    eyes(salt, ((94, 151), (153, 151)), "#385780")
    salt.dot(123, 173, 7, 8, "#385780")
    salt.line("M 62 138 Q 67 125 76 120", "#e9f7ff", 7)

    drum = Sticker("SlimeWaveDrum")
    drum.part("M 33 166 C 33 113 76 69 126 67 C 178 67 218 111 222 163 C 231 209 193 222 128 222 C 59 222 31 207 33 166 Z",
              "#77b4d7", "#3a6586")
    drum.fill("M 37 151 Q 66 178 125 176 Q 193 174 215 149 L 219 185 Q 214 221 128 219 Q 41 220 37 183 Z", "#528caf")
    drum.line("M 61 123 Q 74 98 102 91", "#ccefff", 11)
    drum.part("M 35 160 Q 75 178 130 177 Q 189 177 222 158 L 223 188 Q 196 207 130 209 Q 65 208 35 189 Z", "#ebd2a5", "#805a55")
    drum.line("M 40 163 Q 77 182 128 180 Q 186 180 218 161 M 42 188 Q 76 206 128 206 Q 183 205 217 188", "#b98762", 7)
    drum.line("M 63 182 Q 74 176 84 186 T 106 190 Q 119 183 132 190 T 156 190 Q 167 180 179 185 L 193 181", "#388a9f", 6)
    eyes(drum, ((98, 130), (155, 128)), "#31526e")
    drum.line("M 115 148 Q 126 159 141 145", "#31526e", 7)

    horn = Sticker("SlimeShellHorn")
    horn.part("M 40 169 C 40 120 77 77 123 76 C 180 74 215 119 218 170 C 224 208 197 222 127 222 C 63 222 35 207 40 169 Z",
              "#bca5d9", "#654e81")
    horn.fill("M 43 174 Q 73 199 133 201 Q 186 199 213 171 L 215 187 Q 216 221 127 219 Q 58 223 43 191 Z", "#967eb8")
    horn.part("M 66 93 Q 51 58 84 41 Q 98 32 118 40 Q 147 21 175 34 C 203 50 191 85 166 92 Q 141 110 115 97 Q 85 112 66 93 Z", "#c8a7d8", "#73568c")
    horn.line("M 112 46 Q 154 32 170 55 Q 181 79 153 83 Q 137 85 134 73 Q 133 65 144 62", "#9674b0", 7)
    horn.part("M 65 49 C 43 56 44 82 63 95 C 86 111 112 95 112 73 C 112 48 87 38 65 49 Z", "#f4d6e9", "#795a90")
    horn.fill("M 66 58 C 53 62 55 81 69 88 C 86 97 103 87 102 72 C 102 58 84 48 66 58 Z", "#705782")
    horn.line("M 64 67 Q 76 54 91 61", "#c096bd", 5)
    eyes(horn, ((103, 145), (159, 140)), "#513969")
    horn.line("M 119 163 Q 132 173 143 159", "#513969", 7)

    kelp = Sticker("SlimeKelpKnot")
    kelp.part("M 39 166 C 41 116 82 73 127 73 C 173 73 210 110 217 162 C 228 206 200 223 128 222 C 65 223 35 209 39 166 Z",
              "#78bfa6", "#3a7163")
    kelp.fill("M 42 174 Q 72 197 129 200 Q 184 197 213 169 L 216 187 Q 214 221 127 219 Q 49 222 42 190 Z", "#539b89")
    kelp.line("M 67 123 Q 81 100 105 98", "#bbebcc", 10)
    eyes(kelp, ((100, 135), (155, 135)), "#305d54")
    kelp.line("M 118 152 Q 129 160 140 151", "#305d54", 6)
    kelp.part("M 42 172 Q 69 181 111 178 L 139 175 Q 193 180 215 161 L 215 176 Q 184 197 136 189 Q 81 200 42 182 Z",
              "#4b9b80", "#397968", width=4, rim=False)
    kelp.part("M 128 181 Q 106 145 78 157 Q 61 170 82 186 Q 99 198 121 185 L 100 213 Q 103 224 117 222 Q 133 207 134 185 Q 146 216 167 223 Q 182 219 169 206 L 143 183 Q 173 194 188 176 Q 201 158 180 152 Q 155 146 128 181 Z",
              "#7bcca0", "#387866", width=5)
    kelp.line("M 85 169 Q 102 161 117 178 M 152 174 Q 170 161 181 162", "#c5eed3", 5)
    kelp.part(oval(132, 182, 15, 11), "#b5dda4", "#438571", width=4, rim=False)

    water_clock = Sticker("SlimeWaterClock")
    water_clock.part("M 47 174 C 45 118 76 61 125 60 C 175 59 205 114 211 170 C 217 211 196 223 129 224 C 70 225 46 209 47 174 Z",
                     "#c3eaf2", "#4d809b")
    water_clock.fill("M 54 158 Q 62 136 83 143 Q 120 154 146 141 Q 177 127 204 151 L 208 178 Q 214 220 130 220 Q 51 222 51 181 Z", "#65cbd4")
    water_clock.fill("M 53 177 Q 83 201 128 201 Q 184 201 205 165 L 208 182 Q 208 219 130 221 Q 53 222 53 184 Z", "#4fa5bd")
    water_clock.line("M 63 138 Q 72 102 97 87 M 154 154 H 177 M 163 167 H 180 M 155 182 H 179", "#f0fff5", 6)
    water_clock.part(oval(127, 59, 22, 23), "#c4eadf", "#568f91")
    water_clock.dot(122, 52, 8, 8, "#f3fff5")
    eyes(water_clock, ((89, 135), (138, 128)), "#3d6e87")
    water_clock.line("M 102 153 Q 112 161 125 150", "#3d6e87", 7)
    water_clock.dot(82, 177, 7, 8, "#a5e9e7")
    water_clock.dot(94, 189, 4, 4, "#b9f3e9")

    foam = Sticker("SlimeFoamStamp")
    foam.part("M 39 180 C 41 123 74 65 125 61 C 177 58 209 116 216 174 Q 230 187 222 199 Q 217 216 198 215 Q 187 230 162 223 Q 142 230 122 223 Q 100 228 84 222 Q 44 226 36 202 Q 32 191 39 180 Z",
              "#65b4b5", "#326f7e")
    foam.fill("M 41 183 Q 74 203 126 204 Q 188 201 214 178 Q 230 187 219 200 Q 210 215 197 212 Q 187 226 162 220 Q 134 225 123 220 Q 100 227 83 219 Q 41 222 40 196 Z", "#4a94a4")
    foam.part(oval(128, 105, 34, 32), "#f7d78b", "#8e7049", width=5, rim=False)
    foam.part(oval(128, 105, 24, 22), "#4d9ba9", "#496f76", width=4, rim=False)
    foam.fill("M 110 106 Q 112 98 119 99 Q 119 89 128 89 Q 136 89 138 98 Q 148 98 148 107 Q 143 115 128 116 Q 111 115 110 106 Z", "#e8f8e4")
    foam.line("M 69 132 Q 76 110 87 102 M 66 198 Q 79 204 93 202", "#a9eddf", 7)
    eyes(foam, ((96, 155), (159, 154)), "#275766")
    foam.line("M 116 172 Q 129 182 143 171", "#275766", 7)
    foam.dot(176, 183, 7, 6, "#b6efe0")
    foam.dot(191, 171, 5, 5, "#c9f6e7")

    ink = Sticker("SlimeFootprintInk")
    ink.part("M 156 192 C 170 178 192 181 193 158 C 193 141 189 125 201 114 C 212 104 228 112 232 124 C 237 136 230 149 219 154 Q 214 173 207 184 Q 190 207 159 211 Z",
             "#566487", "#343750")
    ink.fill("M 202 119 Q 216 111 226 121 Q 237 141 218 150 Q 209 139 202 119 Z", "#29324f")
    ink.line("M 178 190 Q 195 180 200 163", "#8594b6", 6)
    ink.part("M 31 173 C 35 125 68 74 112 74 C 164 73 195 126 199 173 C 204 209 177 223 117 223 C 61 224 27 210 31 173 Z",
             "#788daf", "#3e496a")
    ink.fill("M 34 173 Q 67 201 117 201 Q 170 200 196 169 L 195 191 Q 193 218 117 220 Q 36 222 34 184 Z", "#566b92")
    ink.line("M 55 135 Q 63 116 80 107", "#bfcbe7", 9)
    ink.fill("M 86 104 Q 93 94 103 98 Q 111 96 115 105 Q 115 114 103 115 Q 88 114 86 104 Z", "#b2bada")
    ink.dot(90, 93, 4.5, 5.5, "#c6cfee")
    ink.dot(101, 89, 4.5, 5.5, "#c6cfee")
    ink.dot(112, 93, 4.5, 5.5, "#c6cfee")
    eyes(ink, ((77, 147), (126, 145)), "#2d3657")
    ink.line("M 90 166 Q 101 175 112 164", "#2d3657", 7)
    return pebble, coral, soap, salt, drum, horn, kelp, water_clock, foam, ink


def emberglass_slimes():
    melt = Sticker("SlimeMoltenThermometer")
    melt.part("M 39 165 C 42 125 66 78 112 61 C 138 51 159 64 176 83 C 196 104 214 140 219 173 C 229 207 204 224 126 225 C 67 226 32 208 39 165 Z",
              "#e76e62", "#83414c")
    melt.fill("M 42 172 C 69 197 102 202 142 199 C 183 195 204 178 213 151 Q 226 187 212 204 C 197 221 163 221 126 222 C 69 224 38 207 42 172 Z", "#be4d58")
    melt.fill("M 66 122 C 80 86 104 69 126 72 C 135 73 136 83 127 86 C 105 93 91 106 83 126 Q 73 140 66 122 Z", "#fbad88")
    melt.line("M 158 91 L 174 98 M 157 113 L 188 120 M 172 136 L 196 142", "#ffe3a6", 10)
    eyes(melt, ((83, 147), (130, 150)), "#6a2c42")
    melt.line("M 95 171 Q 105 184 119 172", "#6a2c42", 7)
    melt.dot(162, 183, 11, 5, "#f58a70")

    chimney = Sticker("SlimeChimneyFlute")
    chimney.part("M 117 46 C 109 41 111 33 118 30 C 118 21 132 16 142 22 C 153 17 171 22 172 32 C 179 36 174 47 166 50 C 151 56 131 56 117 46 Z",
                 "#bbb6cc", "#68596f")
    chimney.fill("M 121 29 Q 131 23 140 29 Q 154 25 164 32 C 160 39 149 39 145 37 C 135 41 128 37 121 29 Z", "#e9d9dc")
    chimney.part("M 114 97 L 113 70 Q 119 58 141 62 L 151 94 Z", "#a87073", "#684651")
    chimney.part("M 109 64 C 110 56 146 50 151 60 L 153 70 C 145 79 112 79 109 70 Z", "#d9a28a", "#684651")
    chimney.fill(oval(131, 63, 16, 5), "#694451")
    chimney.part("M 35 172 C 38 125 75 88 120 89 C 171 82 209 124 218 171 C 228 210 190 225 128 225 C 76 225 26 209 35 172 Z",
                 "#d39b85", "#80545b")
    chimney.fill("M 38 180 Q 73 199 129 200 C 175 200 201 179 212 154 Q 230 201 197 212 C 172 224 98 229 54 209 Q 35 201 38 180 Z", "#aa6d6e")
    chimney.line("M 62 135 Q 76 112 100 107", "#ffd9b6", 9)
    chimney.dot(172, 176, 18, 7, "#e7a797")
    eyes(chimney, ((93, 149), (152, 146)), "#63424f")
    chimney.dot(124, 170, 8, 8, "#694552")

    furnace = Sticker("SlimeFurnaceSpatula")
    furnace.part("M 69 146 C 51 142 41 130 28 120 Q 23 116 19 123 L 14 146 Q 14 159 23 169 C 37 182 58 188 79 184 Z",
                 "#f6c261", "#9e643e")
    furnace.part("M 184 145 Q 202 136 219 121 Q 230 114 234 126 L 240 146 Q 244 160 232 171 C 220 183 199 189 177 183 Z",
                 "#f6c261", "#9e643e")
    furnace.fill("M 21 147 Q 42 163 70 168 L 73 181 Q 38 181 24 165 Z M 187 169 Q 214 164 239 145 Q 240 157 229 166 Q 211 180 186 181 Z", "#d38d45")
    furnace.line("M 29 132 L 50 145 M 209 145 L 224 130", "#ffe4a0", 6)
    furnace.part("M 50 157 C 54 129 86 108 123 108 Q 172 104 195 141 C 212 166 215 194 194 206 C 165 221 81 222 53 207 C 35 199 36 176 50 157 Z",
                 "#e9905c", "#884f4f")
    furnace.fill("M 43 180 Q 77 207 125 199 C 167 199 186 184 205 164 Q 219 200 187 209 Q 128 228 58 207 Q 36 199 43 180 Z", "#c76455")
    furnace.line("M 66 154 Q 84 133 103 130", "#ffd499", 9)
    eyes(furnace, ((92, 163), (151, 158)), "#663746")
    furnace.line("M 111 181 Q 126 192 140 178", "#663746", 7)

    ash = Sticker("SlimeAshInsulator")
    ash.part("M 36 174 C 37 139 55 121 64 98 C 76 75 108 57 135 60 C 156 60 163 73 179 81 C 203 95 217 137 222 171 C 232 210 197 227 129 225 C 63 225 32 210 36 174 Z",
             "#827487", "#4c4359")
    ash.fill("M 40 174 Q 78 200 134 202 Q 194 201 218 167 C 226 198 209 211 190 217 Q 159 228 91 219 Q 41 215 40 174 Z", "#65586f")
    ash.part("M 68 148 L 82 126 L 99 123 L 112 100 L 130 112 L 145 99 L 150 119 L 170 121 L 188 144 L 182 173 L 160 190 L 140 188 L 119 199 L 91 190 L 71 177 Z",
             "#ffc56b", "#66516b", width=5, rim=False)
    ash.fill("M 77 148 L 103 133 L 115 119 L 130 128 L 146 116 L 154 131 L 171 131 L 182 146 L 174 166 Q 131 139 83 177 Z", "#ffe9a0")
    ash.line("M 74 101 Q 94 78 114 77 M 170 96 L 184 105", "#b1a0ac", 8)
    ash.fill("M 55 179 L 67 180 L 75 193 L 62 201 L 52 191 Z M 186 177 L 197 161 L 210 159 L 213 174 L 205 186 Z", "#a092a5")
    eyes(ash, ((105, 152), (153, 150)), "#67444c")
    ash.line("M 116 172 Q 129 181 140 170", "#67444c", 6)

    cobalt = Sticker("SlimeGlassFilm")
    cobalt.part("M 43 166 C 46 121 74 69 119 55 C 151 45 177 69 196 99 C 211 123 215 147 219 176 C 227 206 196 226 127 226 C 68 227 40 209 43 166 Z",
                "#6998e0", "#385581")
    cobalt.fill("M 51 153 C 65 115 82 85 111 71 Q 137 56 155 72 Q 123 85 101 103 C 77 126 72 165 68 185 Z", "#9ed7f0")
    cobalt.fill("M 48 169 C 62 209 132 215 174 197 Q 207 180 212 146 Q 220 173 216 190 C 209 215 183 223 126 223 C 72 224 49 204 48 169 Z", "#4b67b7")
    cobalt.part("M 102 191 C 94 179 103 168 113 158 Q 119 150 120 143 Q 136 154 137 166 Q 144 161 147 158 C 164 182 150 204 132 206 Q 113 208 102 191 Z",
                "#f7a45d", "#685a8c", width=4, rim=False)
    cobalt.fill("M 122 184 Q 131 174 132 163 Q 144 178 141 189 Q 133 200 122 192 Z", "#ffe5a2")
    cobalt.line("M 69 129 Q 81 103 101 91 M 168 86 Q 180 91 187 105", "#e8faff", 7)
    eyes(cobalt, ((101, 127), (154, 124)), "#2a4274")
    cobalt.line("M 122 140 Q 129 145 138 138", "#2a4274", 6)
    cobalt.sparkle(187, 155, 10, "#c5f4ff")

    coins = Sticker("SlimeCoinBox")
    coins.part("M 37 162 C 35 120 45 89 70 72 Q 94 57 142 61 C 180 65 207 79 215 115 L 222 173 Q 227 197 207 211 C 190 224 151 224 114 223 Q 53 223 41 201 Q 34 189 37 162 Z",
               "#6675a3", "#374464")
    coins.fill("M 47 185 C 90 199 146 204 177 189 Q 208 177 214 153 Q 220 176 216 192 Q 210 214 161 219 C 122 224 59 219 48 202 Z", "#4d5b8e")
    coins.line("M 53 110 Q 65 89 86 82 M 184 95 L 196 108", "#a6b8d6", 8)
    coins.part("M 80 105 L 168 103 Q 178 105 176 115 L 172 129 Q 171 135 164 136 L 87 137 Q 77 137 75 130 L 72 117 Q 71 109 80 105 Z",
               "#f3ca77", "#8a6651", width=5, rim=False)
    coins.part(round_rect(88, 114, 73, 9, 4), "#614757", "#a67b57", width=3, rim=False)
    coins.line("M 83 108 L 153 106", "#fff0ad", 5)
    eyes(coins, ((98, 161), (158, 161)), "#2b3455")
    coins.line("M 121 179 Q 130 189 141 176", "#2b3455", 7)
    coins.dot(188, 170, 9, 5, "#9a9fc9")

    scale = Sticker("SlimeScaleBelly")
    scale.part("M 40 165 C 42 115 79 59 124 61 C 159 60 185 81 199 111 Q 215 136 220 168 C 228 208 202 225 127 225 C 60 227 35 209 40 165 Z",
               "#b288b5", "#675079")
    scale.fill("M 43 166 Q 77 198 125 199 C 177 198 200 179 215 159 C 232 206 196 225 122 221 C 68 222 40 207 43 166 Z", "#886696")
    scale.line("M 71 112 Q 89 85 110 81", "#e2c5df", 9)
    scale.part("M 82 178 Q 80 166 94 158 L 164 139 Q 178 135 183 150 L 191 177 Q 195 188 180 192 L 108 208 Q 94 211 90 198 Z",
               "#f2d9af", "#775675", width=5, rim=False)
    scale.line("M 105 191 Q 126 157 171 160 M 111 181 L 116 186 M 125 170 L 130 175 M 160 158 L 161 165", "#bd986e", 5)
    scale.line("M 139 187 L 158 164", "#d47269", 7)
    scale.dot(138, 187, 5, 5, "#9a5a6d")
    eyes(scale, ((96, 127), (151, 116)), "#564064")
    scale.line("M 114 142 Q 124 152 135 140", "#564064", 6)

    visor = Sticker("SlimeHeatShieldGlass")
    visor.part("M 23 163 C 28 97 77 48 127 48 C 185 48 231 96 234 160 Q 236 181 216 195 Q 176 211 128 211 Q 65 211 34 190 Q 22 182 23 163 Z",
               "#f6ba77", "#975d57")
    visor.fill("M 30 165 C 35 110 70 64 123 58 C 173 54 210 94 225 141 Q 202 99 176 90 Q 127 68 81 92 Q 48 115 39 164 Z", "#ffdf9c")
    visor.part("M 53 171 C 59 131 83 96 124 94 C 169 92 192 133 202 170 C 212 205 178 219 126 220 C 75 219 45 205 53 171 Z",
               "#d37f70", "#935754")
    visor.fill("M 55 171 Q 90 199 128 198 Q 180 195 199 168 C 209 207 176 217 127 217 C 78 216 47 204 55 171 Z", "#b26061")
    visor.fill("M 32 148 C 46 91 81 64 122 64 C 178 65 201 95 217 139 C 177 111 145 89 109 110 Q 74 122 54 160 Q 42 161 32 148 Z", "#ffc783")
    visor.line("M 43 137 Q 63 92 94 84 M 151 74 Q 180 78 195 98", "#fff2bd", 8)
    visor.line("M 32 169 Q 38 180 59 186 M 198 185 Q 215 179 225 164", "#f6a361", 8)
    eyes(visor, ((100, 149), (158, 147)), "#6e434d")
    visor.line("M 115 171 Q 129 185 142 168", "#6e434d", 7)

    dusk = Sticker("SlimeSunsetWick")
    dusk.part("M 127 73 C 126 56 138 45 145 34 Q 150 27 156 31 Q 160 35 155 43 C 145 54 143 62 143 75 Z",
              "#79516b", "#5c3f57", width=4)
    dusk.part("M 144 28 Q 146 19 155 19 Q 166 20 166 28 Q 167 36 157 37 Q 148 39 144 28 Z",
              "#ffc968", "#b6754c", width=4, rim=False)
    dusk.fill(oval(155, 27, 5, 4), "#fff2ae")
    dusk.part("M 35 174 C 40 127 78 75 114 67 C 150 57 176 70 198 109 Q 220 149 222 173 C 230 212 191 225 129 224 C 65 226 31 208 35 174 Z",
              "#ed8e5f", "#884555")
    dusk.fill("M 46 149 C 58 114 89 79 117 71 C 149 64 172 78 187 103 C 173 94 162 91 151 99 C 130 115 115 109 96 109 C 76 112 69 136 46 149 Z", "#ffd273")
    dusk.fill("M 42 168 C 64 151 78 176 113 177 C 153 179 180 166 211 149 Q 222 171 219 191 C 211 214 182 221 129 221 C 76 224 37 211 42 168 Z", "#cd575d")
    dusk.line("M 63 127 Q 78 102 99 94", "#fff0a4", 10)
    dusk.sparkle(181, 123, 10, "#ffe290")
    eyes(dusk, ((98, 147), (155, 144)), "#723846")
    dusk.fill("M 114 168 C 124 171 134 170 146 165 Q 148 180 132 186 Q 118 186 114 168 Z", "#773c52")
    dusk.fill("M 123 179 Q 133 173 141 178 Q 133 187 123 179 Z", "#f79d82")

    ears = Sticker("SlimeRockEar")
    ears.part("M 71 112 Q 52 83 20 83 Q 11 83 13 93 L 21 128 L 41 153 L 76 155 L 88 134 Z",
              "#9e8596", "#62516a")
    ears.part("M 180 107 L 203 84 L 232 77 Q 242 76 242 86 L 234 120 L 215 147 L 180 154 L 166 131 Z",
              "#9e8596", "#62516a")
    ears.fill("M 19 89 L 47 98 L 65 119 L 41 124 L 27 117 Z M 202 91 L 235 82 L 226 103 L 211 113 L 185 114 Z", "#d0abb0")
    ears.fill("M 36 139 L 51 128 L 78 130 L 70 151 L 42 148 Z M 193 130 L 215 119 L 232 120 L 214 143 L 184 149 Z", "#7d6890")
    ears.part("M 53 145 C 58 112 89 79 125 77 C 164 75 195 106 201 145 C 220 189 201 215 188 220 Q 159 229 121 225 C 74 225 47 216 43 195 Q 39 170 53 145 Z",
              "#877ba0", "#544669")
    ears.fill("M 47 173 Q 73 203 124 201 C 168 203 191 190 204 166 Q 215 191 194 211 Q 171 226 123 222 C 76 224 43 214 47 173 Z", "#6d6089")
    ears.line("M 68 131 Q 83 104 105 99", "#c8b6d9", 10)
    ears.dot(72, 175, 10, 6, "#bfa2bd")
    ears.dot(182, 174, 10, 6, "#bfa2bd")
    eyes(ears, ((97, 153), (153, 150)), "#4c3a62")
    ears.line("M 115 170 Q 127 183 139 169", "#4c3a62", 7)
    return melt, chimney, furnace, ash, cobalt, coins, scale, visor, dusk, ears


def produce():
    carrot = Sticker("Carrot")
    carrot.part("M 148 97 C 121 80 107 53 124 34 C 145 38 155 59 157 76 C 158 47 175 22 198 29 C 206 47 192 68 180 79 C 200 69 219 68 229 80 C 220 99 193 105 172 104 Z", "#72c75e", "#377c52")
    carrot.line("M 161 92 Q 168 59 187 43 M 155 91 Q 138 78 133 57 M 173 94 L 208 86", "#addb65", 6)
    carrot.part("M 175 98 C 191 116 175 143 148 160 C 118 180 74 198 36 219 Q 25 224 28 213 C 40 178 68 132 90 109 C 116 81 154 77 175 98 Z", "#ff9744", "#9d4c39")
    carrot.fill("M 176 105 C 184 120 171 143 146 158 C 112 181 66 202 32 218 C 61 191 107 165 133 143 Q 154 124 158 94 Z", "#eb6737")
    carrot.line("M 88 129 Q 110 104 137 104", "#ffd38a", 9)
    carrot.line("M 93 118 L 103 132 M 121 171 L 113 157 M 54 184 L 63 191", "#b2542f", 6)

    turnip = Sticker("Turnip")
    turnip.part("M 121 105 C 108 87 74 80 70 53 Q 68 40 77 38 C 97 36 119 55 129 77 Q 117 37 143 24 C 161 35 162 61 149 83 Q 179 50 203 60 C 210 79 178 96 154 107 Z", "#71c16c", "#396e59")
    turnip.line("M 137 91 L 143 46 M 124 91 L 91 57 M 153 93 L 181 74", "#c0e287", 6)
    turnip.part("M 130 90 C 177 90 209 112 207 149 C 205 185 177 202 147 209 Q 133 212 133 233 Q 121 231 115 212 C 80 207 53 182 52 146 C 51 112 85 90 130 90 Z", "#fff0e3", "#71496e")
    turnip.fill("M 54 143 C 66 102 95 93 132 93 C 174 93 201 112 204 143 Q 172 151 149 138 Q 117 123 92 144 Q 73 153 54 143 Z", "#b96bd3")
    turnip.fill("M 184 152 L 204 148 C 203 178 177 200 146 207 Q 133 209 132 227 Q 127 214 128 210 C 143 196 172 189 184 152 Z", "#e3c9d8")
    turnip.line("M 79 132 Q 91 116 109 113", "#ecc3ea", 8)
    return carrot, turnip, *regional_food(), *emberglass_food()


def regional_food():
    pear = Sticker("WindPear")
    pear.part("M 128 73 Q 116 50 106 31 Q 126 31 140 51 L 137 79 Z", "#977257", "#6b5240")
    pear.part("M 127 69 Q 88 69 51 46 L 27 21 Q 52 20 67 28 L 81 25 Q 108 34 132 61 Z", "#fff2ce", "#8d9275")
    pear.part("M 137 66 Q 159 43 181 40 L 195 45 L 218 42 Q 201 73 146 81 Z", "#fff2ce", "#8d9275")
    pear.line("M 58 36 Q 89 44 122 66 M 151 69 L 197 52", "#c7cd9f", 5)
    pear.part("M 138 71 C 176 75 164 119 185 144 C 210 172 213 207 175 222 C 150 229 111 229 83 219 C 51 208 48 173 67 150 C 96 119 93 68 138 71 Z", "#c5d971", "#627643")
    pear.fill("M 57 184 Q 90 210 140 208 Q 183 208 199 182 Q 205 216 168 222 Q 81 236 57 199 Z", "#9ab956")
    pear.line("M 101 129 Q 105 106 125 94", "#ecedac", 9)
    pear.dot(150, 166, 3, 3, "#a5b763")
    pear.dot(158, 178, 3, 3, "#a5b763")

    bean = Sticker("WallBean")
    bean.part("M 49 130 Q 25 124 27 98 Q 31 80 42 76 Q 47 89 41 101 Q 38 114 58 122 Z", "#83a35c", "#395c4c")
    bean.part("M 39 129 Q 45 108 76 106 L 98 76 Q 105 67 116 67 L 160 70 L 182 91 L 193 117 Q 213 118 231 126 C 216 171 177 193 136 189 L 95 180 L 66 167 Q 45 161 39 129 Z", "#47785b", "#30584d")
    bean.fill("M 79 114 L 100 80 L 117 73 L 159 76 L 178 96 L 171 110 L 154 117 L 105 119 Z", "#7fa061")
    bean.fill("M 45 145 Q 68 167 100 157 L 155 167 Q 186 167 220 145 Q 200 183 137 184 L 96 174 L 64 164 Z", "#366351")
    bean.line("M 51 133 Q 72 144 91 132 L 112 126 L 155 130 Q 186 153 219 133", "#d1cf85", 7)

    meat = Sticker("FieldRabbitMeat")
    meat.part("M 42 131 C 52 112 81 93 122 103 C 167 91 190 106 214 125 Q 229 143 213 177 Q 195 206 145 209 C 108 207 70 218 44 194 Q 28 180 42 131 Z", "#efa58b", "#9b5f55")
    meat.fill("M 43 149 Q 76 190 130 177 Q 185 177 217 150 L 215 160 Q 184 184 131 188 Q 85 196 41 164 Z", "#ffd9b4")
    meat.line("M 63 139 Q 81 126 110 138 M 166 125 Q 178 128 191 138", "#f9cfb4", 7)
    meat.part("M 107 105 Q 110 79 71 61 Q 103 62 124 81 Q 144 61 178 58 Q 170 89 142 106 C 134 137 150 164 135 210 L 113 209 C 125 171 104 140 107 105 Z", "#80a457", "#516a45", width=5)
    meat.line("M 122 104 Q 133 83 161 70 M 116 92 L 86 67", "#c0c77a", 5)
    meat.dot(123, 103, 11, 9, "#9bb96b")

    fish = Sticker("SilverAnchovy")
    fish.part("M 174 132 Q 191 103 226 83 L 219 135 L 230 187 Q 194 167 172 156 Z", "#759ca8", "#385b73")
    fish.part("M 88 111 Q 112 74 142 91 L 151 120 Z", "#83a8b5", "#385b73")
    fish.part("M 26 150 C 44 110 95 106 138 118 Q 171 126 194 141 Q 165 157 140 170 C 99 183 51 176 26 150 Z", "#b9dcd7", "#3d6176")
    fish.fill("M 34 144 Q 71 110 110 116 Q 155 118 186 139 Q 157 135 126 137 Q 77 130 34 144 Z", "#648ea4")
    fish.line("M 46 153 Q 102 164 172 144", "#edf7de", 7)
    fish.dot(59, 140, 8, 8, "#304b62")
    fish.dot(57, 138, 2, 2, GLINT)

    mushroom = Sticker("ShellcapMushroom")
    mushroom.part("M 78 149 Q 104 151 140 134 Q 128 157 132 174 Q 138 194 118 207 Q 98 221 77 202 Q 69 194 78 149 Z", "#f1d3ab", "#966873")
    mushroom.part("M 45 152 C 68 112 95 116 126 122 Q 150 134 151 156 Q 128 166 89 176 Q 59 180 45 152 Z", "#dc9cab", "#966873")
    mushroom.part("M 99 109 C 127 76 167 66 197 81 Q 220 91 226 112 C 199 140 142 155 103 139 Q 89 128 99 109 Z", "#ebbbc1", "#966873")
    mushroom.fill("M 101 128 Q 159 135 222 108 L 222 117 Q 194 148 143 146 Q 113 148 101 128 Z", "#fbe1ba")
    mushroom.line("M 123 94 Q 156 77 186 90 M 67 143 Q 89 128 114 136", "#f7d1cc", 6)
    return pear, bean, meat, fish, mushroom


def emberglass_food():
    root = Sticker("AshRoot")
    root.part("M 141 112 C 111 91 95 73 94 50 C 114 42 139 60 149 78 C 141 54 157 30 175 27 Q 184 27 186 39 Q 194 61 168 89 C 189 73 209 73 229 80 C 219 106 189 115 161 117 Z",
              "#938b9d", "#635777")
    root.fill("M 102 56 C 120 53 136 70 148 94 C 130 90 111 77 102 56 Z M 160 92 C 155 65 164 47 177 39 C 184 56 174 77 160 92 Z", "#b4a6bf")
    root.line("M 150 103 Q 154 81 170 58 M 143 91 Q 128 82 119 69 M 174 100 L 207 87", "#c5b5c6", 5)
    root.part("M 167 99 C 188 116 171 141 146 161 C 115 185 74 194 51 210 L 29 225 Q 23 229 24 217 C 27 195 47 167 65 144 C 93 112 139 82 167 99 Z",
              "#7c7283", "#4c465d")
    root.fill("M 29 216 C 49 186 69 174 92 164 C 123 148 148 123 152 98 C 165 99 175 106 175 118 Q 174 139 147 158 C 118 179 75 191 50 208 Z", "#62586d")
    root.fill("M 61 159 C 74 131 100 118 119 114 Q 107 129 85 146 Q 74 159 61 159 Z", "#a99ba8")
    root.part("M 140 111 L 134 137 L 115 147 L 105 166 L 77 176 L 43 207 L 66 178 L 94 157 L 102 139 L 123 132 Z",
              "#eb9765", "#705067", width=3, rim=False)
    root.line("M 89 166 L 109 146 L 126 138", "#ffd199", 4)
    root.line("M 82 132 L 92 134 M 54 171 L 60 172 M 126 161 L 133 154", "#544d69", 5)

    quail = Sticker("StonebackQuailMeat")
    quail.part("M 31 148 C 26 116 51 89 89 78 C 132 61 166 62 205 87 C 239 110 234 149 210 179 C 188 203 164 214 115 213 C 67 211 40 201 31 169 Z",
               "#c87f72", "#774f5a")
    quail.fill("M 34 147 C 52 152 65 177 114 185 Q 173 195 219 157 Q 203 186 180 199 C 153 214 98 213 63 200 Q 39 188 35 167 Z", "#ac655f")
    quail.part("M 34 134 C 33 110 52 92 85 84 Q 109 69 146 72 C 179 72 203 84 219 104 C 222 127 197 159 164 172 C 128 187 84 182 55 167 Q 39 153 34 134 Z",
               "#eb9d8b", "#955f67", width=4, rim=False)
    quail.fill("M 66 149 Q 98 172 145 162 Q 188 152 209 125 Q 201 154 164 170 C 126 183 92 178 66 165 Z", "#ffcca5")
    quail.part("M 35 127 C 34 107 59 89 86 79 C 107 70 127 70 150 72 Q 169 78 157 94 Q 132 115 100 120 Q 75 121 59 146 Q 41 151 35 127 Z",
               "#705c6b", "#624a5f", width=5, rim=False)
    quail.fill("M 43 115 L 61 99 L 85 97 L 92 112 L 70 124 L 53 128 Z M 91 83 L 114 77 L 129 81 L 130 96 L 110 105 L 98 96 Z M 134 80 L 149 82 L 151 92 L 134 102 Z", "#9a7a85")
    quail.line("M 110 138 Q 137 123 172 118 M 80 153 Q 104 151 118 143", "#ffd4b5", 7)

    cap = Sticker("EmbercapMushroom")
    cap.part("M 55 130 L 94 136 Q 86 163 89 178 Q 88 194 74 196 Q 58 195 53 182 Q 56 155 55 130 Z",
             "#a5a0ad", "#6e586e")
    cap.part("M 164 127 L 198 127 Q 196 155 207 173 Q 211 188 192 192 Q 170 192 168 179 Q 168 154 164 127 Z",
             "#a5a0ad", "#6e586e")
    cap.part("M 25 128 C 27 103 49 79 71 78 Q 102 79 116 113 C 115 129 98 140 71 144 Q 42 145 25 128 Z",
             "#db795f", "#8b555c")
    cap.part("M 144 110 Q 154 73 184 65 C 210 61 226 78 234 104 Q 235 123 210 134 C 189 139 158 134 144 110 Z",
             "#e98d64", "#8b555c")
    cap.line("M 34 128 Q 64 136 98 126 M 177 117 Q 199 126 225 106", "#efb384", 6)
    cap.dot(57, 103, 8, 5, "#ffcf79")
    cap.dot(181, 86, 8, 5, "#ffce7b")
    cap.dot(210, 94, 6, 5, "#ffe397")
    cap.part("M 107 140 L 152 141 Q 151 170 163 196 Q 163 217 136 221 C 116 223 102 216 99 202 Q 106 184 107 140 Z",
             "#a9a1b1", "#6e586e")
    cap.fill("M 121 164 Q 125 187 113 206 Q 121 216 141 212 Q 156 208 157 198 Q 144 171 146 154 Z", "#868193")
    cap.part("M 62 138 C 72 105 100 82 132 84 Q 182 82 202 126 C 212 146 186 165 138 168 C 104 169 66 163 62 146 Z",
             "#e36f56", "#99525a")
    cap.fill("M 66 137 Q 92 151 129 150 C 161 151 190 137 199 129 Q 208 152 174 158 C 143 170 91 166 74 155 Q 65 153 66 137 Z", "#ba5156")
    cap.line("M 75 148 Q 104 163 141 158 Q 177 155 194 143", "#f4af80", 7)
    cap.line("M 85 121 Q 96 103 117 101", "#f39872", 8)
    cap.dot(128, 103, 10, 6, "#ffe08a")
    cap.dot(154, 112, 7, 5, "#ffcc72")
    cap.dot(113, 126, 7, 5, "#ffd47b")
    cap.dot(176, 125, 9, 5, "#ffd47b")
    return root, quail, cap


def minerals():
    def ore(name, base, edge, light, dark, crystal):
        icon = Sticker(name)
        icon.part("M 29 164 L 44 107 L 82 82 L 113 86 L 157 59 L 194 74 L 226 132 L 212 176 L 179 203 L 80 204 Z", base, edge)
        icon.fill("M 44 108 L 83 85 L 115 90 L 130 120 L 81 142 Z M 118 86 L 158 62 L 192 76 L 164 115 L 131 119 Z", light)
        icon.fill("M 81 142 L 130 121 L 165 118 L 223 132 L 210 174 L 178 200 L 82 201 L 32 163 Z", dark)
        icon.part("M 52 154 L 77 136 L 105 148 L 98 177 L 72 187 Z", crystal, edge, width=4, rim=False)
        icon.part("M 136 129 L 162 104 L 192 114 L 205 142 L 176 165 L 148 154 Z", crystal, edge, width=4, rim=False)
        icon.line("M 62 155 L 77 145 L 90 151 M 149 130 L 166 115 L 183 121", GLINT, 5)
        return icon

    def ingot(name, side, edge, top, shine):
        icon = Sticker(name)
        icon.part("M 28 156 L 62 106 L 144 65 L 222 99 L 226 145 L 141 198 L 45 176 Z", side, edge)
        icon.part("M 28 156 L 62 106 L 144 65 L 222 99 L 139 151 Z", top, edge, width=5, rim=False)
        icon.fill("M 140 153 L 221 103 L 224 143 L 140 194 Z", side)
        icon.line("M 140 154 L 140 193", edge, 5)
        icon.line("M 66 120 L 145 80 L 191 100", shine, 8)
        icon.line("M 59 164 L 116 178", shine, 6)
        icon.sparkle(201, 60, 17, "#fff1a6", rim=True)
        return icon

    copper = ore("Ore", "#a56556", "#713e3f", "#c68969", "#8c5255", "#f1a053")
    iron = ore("IronOre", "#7c8da5", "#455578", "#b2c0d2", "#65718e", "#d3e8ef")
    return copper, iron, ingot("Ingot", "#ca6d52", "#864756", "#f6ae73", "#ffe0a7"), ingot("IronIngot", "#889dbf", "#4f6486", "#c4d9ed", "#f0faff")


def linens():
    dirty = Sticker("Laundry")
    dirty.part("M 30 171 L 44 122 Q 49 103 77 106 L 172 117 Q 202 118 214 138 L 225 173 Q 227 187 208 192 L 69 207 Q 44 209 30 188 Z", "#b67fc2", "#664773")
    dirty.part("M 52 113 L 57 74 Q 60 60 78 62 L 106 65 L 122 49 Q 139 34 154 47 L 179 60 L 201 55 Q 218 55 220 75 L 219 128 Q 219 148 188 151 L 85 147 Q 57 145 52 113 Z", "#ead1d5", "#765470")
    dirty.line("M 73 97 Q 104 103 134 86 M 175 122 Q 196 116 211 124 M 60 178 Q 117 188 163 174", "#a97694", 7)
    dirty.dot(103, 116, 13, 9, "#ad785a")
    dirty.dot(146, 81, 9, 8, "#ad785a")
    dirty.dot(175, 169, 9, 6, "#84628c")

    clean = Sticker("CleanLaundry")
    clean.part("M 31 174 Q 24 151 50 142 L 169 126 Q 206 125 224 151 L 224 176 Q 212 194 172 197 L 60 207 Q 36 207 31 174 Z", "#82c9df", "#446f98")
    clean.part("M 48 134 Q 44 112 70 100 L 175 85 Q 207 86 215 109 L 214 133 Q 207 148 174 151 L 78 165 Q 49 166 48 134 Z", "#c8f1ee", "#446f98")
    clean.line("M 61 136 L 164 121 Q 181 119 182 111", "#76b8cf", 7)
    clean.line("M 45 178 L 159 164 Q 177 162 183 153", "#57a5c4", 7)
    clean.line("M 83 113 L 153 102", GLINT, 9)
    clean.sparkle(169, 62, 23, "#fff6b5", rim=True)
    clean.sparkle(206, 48, 11, "#fff6b5", rim=True)
    return dirty, clean


def badge(name, color, shade, edge):
    icon = Sticker(name)
    icon.part("M 112 25 Q 128 15 144 25 L 213 65 Q 229 74 229 91 V 165 Q 229 182 213 191 L 144 231 Q 128 241 112 231 L 43 191 Q 27 182 27 165 V 91 Q 27 74 43 65 Z", color, edge)
    icon.fill("M 29 155 Q 84 177 130 165 Q 190 149 227 156 V 165 Q 227 180 211 189 L 143 229 Q 128 237 113 229 L 45 189 Q 29 181 29 165 Z", shade)
    return icon


def buildings():
    farm = badge("BuildFarm", "#a3dcc0", "#65b297", "#39766d")
    farm.part("M 52 157 Q 54 136 125 130 Q 194 132 203 155 V 173 Q 193 191 124 195 Q 62 192 52 176 Z", "#a0624d", "#624652", width=5, rim=False)
    farm.fill("M 53 156 Q 65 139 126 135 Q 188 137 199 156 C 173 175 85 178 53 156 Z", "#c08053")
    farm.line("M 72 156 Q 124 144 178 155 M 88 168 Q 127 158 165 164", "#8e544d", 6)
    farm.part("M 76 151 V 97 Q 76 72 103 69 H 153 Q 180 71 180 97 V 151 H 161 V 100 Q 161 88 150 88 H 106 Q 95 88 95 100 V 151 Z", "#437f79", "#2d5f69", rim=False)
    farm.line("M 88 114 V 98 Q 88 81 105 79 H 145", "#73c9ac", 6)
    farm.line("M 129 89 V 107", "#2d5f69", 5)
    farm.part(oval(129, 117, 13, 15), "#fff1a0", "#765846", rim=False)
    farm.fill("M 106 157 Q 105 141 116 142 Q 123 143 125 152 Q 133 137 145 142 Q 145 155 126 160 Z", "#83d46c")

    quarry = badge("BuildQuarry", "#c7b9eb", "#9586c5", "#615288")
    quarry.part("M 49 156 L 73 133 L 99 138 L 113 102 L 136 89 L 158 117 L 166 143 L 184 132 L 207 157 L 205 183 L 63 192 Z", "#877299", "#52466c", rim=False)
    quarry.fill("M 102 144 L 118 104 L 136 92 L 142 133 L 133 154 Z", "#e8c5ff")
    quarry.fill("M 136 92 L 156 119 L 164 145 L 133 154 L 142 133 Z", "#ac7ade")
    quarry.part("M 60 153 V 77 H 175 L 193 99 L 179 111 L 160 96 H 80 V 150 Z", "#4d8f9b", "#3e5a73", rim=False)
    quarry.line("M 79 85 H 165 M 179 105 V 133", "#95d6d9", 6)
    quarry.line("M 179 129 V 145 Q 179 157 188 151", "#563d65", 6)
    quarry.part("M 160 159 L 193 153 L 200 176 L 170 180 Z", "#eda369", "#6f4b69", width=4, rim=False)

    smelter = badge("BuildSmelter", "#fac6a3", "#ec8a76", "#a85b57")
    smelter.part(round_rect(147, 56, 35, 73, 8), "#b65b60", "#71404e", rim=False)
    smelter.part(round_rect(139, 52, 53, 18, 5), "#f5a681", "#71404e", width=4, rim=False)
    smelter.part("M 53 181 V 146 C 53 105 86 86 128 86 C 169 86 202 106 202 146 V 181 Q 201 197 186 197 H 69 Q 53 197 53 181 Z", "#d87560", "#71404e", rim=False)
    smelter.fill("M 163 101 Q 198 118 199 145 V 181 Q 198 194 186 194 H 167 Q 183 144 163 101 Z", "#b75959")
    smelter.line("M 66 135 H 101 M 154 135 H 187 M 68 165 H 88 M 171 165 H 193", "#ad5654", 6)
    smelter.part("M 87 186 V 151 Q 88 122 128 122 Q 168 122 169 151 V 186 Z", "#594058", "#f7ac85", width=8, rim=False)
    smelter.fill("M 101 183 Q 106 159 115 153 Q 120 169 125 165 Q 136 155 135 139 Q 160 161 155 183 Z", "#ff9f43")
    smelter.fill("M 119 183 Q 123 172 134 163 Q 144 172 140 183 Z", "#fff097")

    laundry = badge("BuildLaundry", "#b8e3f3", "#79b4db", "#507fa9")
    laundry.line("M 65 86 Q 128 106 191 86", "#52789f", 5)
    laundry.part("M 87 91 L 118 97 L 110 128 L 84 122 Z M 147 96 L 174 92 L 180 121 L 154 126 Z", "#f6c5df", "#876a9a", width=4, rim=False)
    laundry.part(round_rect(65, 109, 125, 88, 12), "#ecf6fa", "#496b9c", rim=False)
    laundry.fill("M 69 124 Q 69 113 78 112 H 179 Q 186 112 186 124 V 133 H 69 Z", "#8fb8e9")
    laundry.part(oval(127, 161, 28, 28), "#4d82bf", "#425a8b", rim=False)
    laundry.fill("M 101 164 Q 114 150 127 161 Q 142 173 153 158 C 157 186 107 199 101 164 Z", "#7ed8e1")
    laundry.dot(81, 122, 4, 4, "#ffeb92")
    laundry.dot(94, 122, 4, 4, "#e17fad")
    laundry.sparkle(167, 149, 10)

    supply = badge("BuildSupply", "#f5d89e", "#e9ae74", "#a77652")
    supply.part(round_rect(53, 103, 150, 83, 10), "#cd775d", "#7e4d51", rim=False)
    supply.part(round_rect(65, 113, 126, 43, 7), "#6e4751", "#7e4d51", rim=False)
    supply.part("M 50 107 L 67 75 Q 70 69 79 69 H 177 Q 186 69 189 75 L 206 106 Q 199 123 185 115 Q 173 126 154 117 Q 139 126 126 117 Q 113 127 98 117 Q 83 125 70 115 Q 57 122 50 107 Z", "#fff0cf", "#8e5b4e", rim=False)
    supply.fill("M 78 71 H 104 L 93 117 Q 80 122 71 112 Z M 127 71 H 151 L 157 117 Q 140 124 127 114 Z M 175 71 Q 184 71 187 76 L 204 105 Q 199 118 186 113 Z", "#ec8b73")
    supply.part("M 87 139 H 167 Q 159 169 128 169 Q 96 169 87 139 Z", "#72bba1", "#476e66", rim=False)
    supply.line("M 99 146 H 155", "#b8dec2", 6)

    storage = badge("BuildStorage", "#8fded2", "#59afae", "#408689")
    storage.part("M 55 112 L 74 71 L 190 63 L 208 85 L 193 121 Z", "#49828e", "#3e5a70", rim=False)
    storage.fill("M 64 106 L 78 76 L 187 68 L 199 82 Z", "#6fb4b1")
    storage.part("M 48 119 L 67 101 L 190 95 L 207 112 L 198 175 L 178 192 L 64 187 Z", "#367d84", "#3e5a70", rim=False)
    storage.fill("M 68 109 L 189 102 L 196 114 L 71 128 L 53 120 Z", "#214c5d")
    storage.fill("M 71 132 L 200 118 L 196 173 L 177 188 L 73 184 Z", "#53adb0")
    storage.line("M 70 132 L 200 117 M 192 159 L 76 175", "#f1c571", 9)
    storage.part(round_rect(111, 132, 31, 31, 6), "#ffda7c", "#986951", width=4, rim=False)
    storage.dot(126, 147, 4, 5, "#986951")

    shop = badge("BuildShop", "#afd1ee", "#7a9cd2", "#5379aa")
    shop.part(round_rect(56, 101, 148, 87, 9), "#458cba", "#415b8a", rim=False)
    shop.part(round_rect(66, 109, 128, 45, 6), "#39496d", "#415b8a", rim=False)
    shop.part("M 49 103 L 72 73 H 184 L 208 103 Q 207 119 191 121 Q 177 121 173 111 Q 166 124 152 122 Q 139 122 133 112 Q 126 124 112 122 Q 100 122 94 112 Q 86 122 73 121 Q 50 121 49 103 Z", "#e5f4f6", "#526b90", rim=False)
    shop.fill("M 74 76 H 100 L 94 108 Q 86 123 72 117 Q 54 116 53 104 Z M 122 76 H 144 L 152 119 Q 138 119 133 108 Q 126 118 112 119 Z M 167 76 H 182 L 204 103 Q 204 118 191 118 Q 178 117 173 109 Z", "#57b8ca")
    shop.part(round_rect(111, 132, 53, 38, 7), "#f6c367", "#8d665c", width=4, rim=False)
    shop.line("M 124 144 H 150", "#784d53", 7)
    shop.part(oval(127, 61, 13, 13), "#ffce5e", "#8d665c", width=4, rim=False)

    ranch = badge("BuildRanch", "#d2e7ad", "#a0c483", "#638857")
    ranch.part("M 50 181 V 159 Q 52 146 70 143 L 164 143 Q 195 143 207 159 L 203 181 Q 163 199 83 196 Z", "#e6cb96", "#82694c", rim=False)
    ranch.part("M 64 152 V 105 Q 64 84 85 80 H 144 Q 165 82 165 104 V 153 Z", "#f8e9c9", "#48776a", rim=False)
    ranch.part("M 56 103 Q 57 64 96 60 H 124 Q 160 60 173 102 Q 169 113 156 105 Q 145 79 116 78 Q 85 77 72 104 Q 64 111 56 103 Z", "#a6ccbb", "#48776a", rim=False)
    ranch.line("M 69 87 Q 86 64 124 68", "#e3f0d8", 7)
    ranch.part("M 92 152 V 123 Q 92 108 110 108 Q 128 107 128 123 V 154 Z", "#46776b", "#345a56", width=4, rim=False)
    ranch.line("M 99 151 L 92 166 H 125", "#ccac75", 8)
    ranch.part("M 135 146 Q 126 137 132 122 Q 139 115 145 132 Q 148 114 156 117 Q 165 123 156 146 Q 169 156 162 166 Q 156 176 137 172 Q 119 166 135 146 Z", "#fff2d6", "#7b7760", width=4, rim=False)
    ranch.dot(149, 153, 4, 4.5, "#414e4b")
    ranch.line("M 58 171 L 103 180 M 168 175 L 199 165", "#8f6749", 9)
    ranch.line("M 58 158 V 181 M 102 170 V 190 M 169 165 V 186 M 200 154 V 176", "#427d70", 9)
    ranch.line("M 62 170 L 98 178 M 173 174 L 196 166", "#ffd984", 5)

    workshop = badge("BuildCrafting", "#f5d79d", "#dfaa79", "#997452")
    workshop.part("M 65 178 V 101 H 82 V 174 Z M 177 174 V 101 H 191 V 178 Z", "#559989", "#3b6861", width=5, rim=False)
    workshop.part("M 59 104 Q 67 77 93 67 Q 117 57 147 64 Q 180 69 197 101 L 185 114 Q 165 93 137 90 Q 96 85 70 112 Z", "#bad5bc", "#4f7d71", rim=False)
    workshop.line("M 78 92 Q 96 72 120 72 Q 157 69 180 94", "#e5f2d2", 7)
    workshop.part(round_rect(81, 107, 94, 38, 7), "#f0d2a2", "#9d7053", width=4, rim=False)
    workshop.line("M 102 115 V 134 M 136 117 L 130 134 M 151 116 L 167 116", "#99704e", 5)
    workshop.part("M 57 153 L 73 142 H 180 L 201 157 V 171 L 182 182 H 69 L 57 172 Z", "#f0cca0", "#805c50", rim=False)
    workshop.fill("M 60 156 L 76 145 H 179 L 197 157 L 180 168 H 71 Z", "#fae0ac")
    workshop.part("M 85 158 L 96 149 L 132 151 L 125 161 L 90 164 Z", "#8dbeb2", "#567c75", width=4, rim=False)
    workshop.part("M 145 157 L 157 151 Q 155 144 162 138 L 168 145 L 176 143 L 174 151 Q 168 159 161 156 L 151 165 Z", "#6a9ea0", "#456970", width=4, rim=False)
    workshop.line("M 75 179 V 192 M 184 179 V 191", "#3b7068", 9)
    return farm, quarry, smelter, laundry, supply, storage, shop, ranch, workshop


def symbols():
    heart = Sticker("Heart")
    heart.part("M 127 214 C 92 193 36 153 30 112 C 22 60 92 32 127 81 C 158 38 230 55 228 105 C 226 150 169 191 127 214 Z", "#f26c91", "#9a3d63")
    heart.fill("M 127 210 C 154 183 202 137 200 99 Q 199 73 178 62 C 205 64 227 81 225 106 C 223 150 168 188 127 210 Z", "#d94878")
    heart.line("M 52 98 Q 57 77 80 77", "#ffd0d5", 10)

    energy = Sticker("Energy")
    energy.part("M 123 29 H 193 L 154 104 H 206 L 90 228 L 110 143 H 61 Z", "#fada65", "#9a643b")
    energy.fill("M 173 31 H 190 L 151 107 H 199 L 95 219 L 138 128 H 106 Z", "#f0ae44")
    energy.line("M 119 54 L 86 115", "#fff1ac", 9)

    jump = Sticker("Jump")
    jump.part("M 129 30 L 217 111 L 194 141 L 147 106 V 174 H 108 V 106 L 62 140 L 40 111 Z", "#59cbaa", "#337c79")
    jump.fill("M 129 34 L 213 111 L 194 137 L 143 99 V 171 H 128 Z", "#3fb29d")
    jump.line("M 63 112 L 111 67", "#b7f3d4", 9)
    jump.part(round_rect(71, 187, 114, 34, 12), "#9ee1cb", "#337c79")
    jump.line("M 87 200 H 147", "#e4f9e9", 6)

    shell = Sticker("Shell")
    shell.part("M 104 204 C 94 195 75 190 61 175 Q 38 163 42 143 Q 22 126 34 105 Q 37 83 62 78 Q 67 58 91 55 Q 112 41 128 53 Q 150 43 172 58 Q 196 62 201 82 Q 226 91 224 111 Q 236 132 216 147 Q 220 166 196 176 C 178 195 162 194 151 206 Q 128 218 104 204 Z", "#ffb5a4", "#a15368")
    shell.fill("M 109 203 C 155 184 183 155 202 84 Q 224 92 221 113 Q 232 130 214 146 Q 218 165 194 174 C 179 190 162 193 150 203 Q 130 214 109 203 Z", "#e88d8f")
    shell.line("M 118 190 Q 74 146 61 96 M 128 190 Q 119 122 120 73 M 139 190 Q 170 140 178 84", "#d27985", 7)
    shell.line("M 90 113 Q 80 98 85 81", "#ffd8ba", 9)

    flame = Sticker("Flame")
    flame.part("M 130 221 C 77 221 48 191 50 151 C 52 130 67 106 70 82 Q 88 88 99 111 C 111 85 117 57 113 29 C 157 43 183 81 181 115 Q 200 108 206 93 C 230 119 219 160 205 185 Q 179 223 130 221 Z", "#f6764b", "#9d4244")
    flame.fill("M 67 162 Q 83 139 90 119 Q 99 126 106 144 Q 135 100 134 70 Q 168 105 157 144 Q 187 136 198 119 Q 207 156 183 187 Q 163 213 126 215 Q 81 211 67 182 Z", "#ffb746")
    flame.fill("M 104 205 Q 106 186 117 174 Q 128 180 132 151 C 160 174 171 194 154 209 Q 131 218 104 205 Z", "#fff197")

    coin = Sticker("Coin")
    coin.part(oval(134, 131, 87, 93), "#d79541", "#996238")
    coin.part(oval(121, 125, 79, 87), "#ffd86d", "#996238")
    coin.part(oval(121, 125, 59, 67), "#fac354", "#e2a249", width=5, rim=False)
    coin.line("M 64 112 Q 73 74 99 63", "#fff4ad", 8)
    coin.fill("M 87 150 C 80 133 94 99 109 95 Q 120 90 131 102 Q 151 113 156 143 Q 151 155 122 159 Q 96 161 87 150 Z", "#b87239")
    coin.dot(107, 128, 4, 6, "#ffe38d")
    coin.dot(136, 125, 4, 6, "#ffe38d")

    hammer = Sticker("Hammer")
    hammer.part("M 121 91 L 145 108 L 80 207 Q 66 227 48 211 Q 38 200 47 186 Z", "#db9e65", "#82545c")
    hammer.fill("M 132 102 L 142 109 L 78 205 Q 66 220 59 215 Z", "#b97650")
    hammer.line("M 75 170 L 108 124", "#f5bd7c", 7)
    hammer.part("M 96 51 L 127 36 L 183 68 L 213 109 L 193 133 L 156 119 L 119 87 L 95 82 Z", "#94a8ca", "#4e567e")
    hammer.fill("M 118 83 L 158 114 L 192 129 L 209 109 L 192 102 L 169 106 L 132 77 Z", "#7385af")
    hammer.line("M 112 57 L 128 49 L 168 73", "#d7e5f2", 8)
    hammer.sparkle(192, 57, 15, "#fff0b1", rim=True)

    notice = Sticker("Notice")
    notice.part("M 109 39 Q 129 24 148 39 L 143 142 Q 141 155 128 156 Q 115 155 113 142 Z", "#ffab65", "#75384d", width=9)
    notice.part(oval(128, 190, 18, 19), "#ffab65", "#75384d", width=9)

    reticle = Sticker("Reticle")
    cross = "M 36 128 H 86 M 170 128 H 220 M 128 36 V 86 M 128 170 V 220"
    reticle.line(cross, "#30263e", 39)
    reticle.line(cross, GLINT, 23)
    reticle.dot(128, 128, 19, 19, "#30263e")
    reticle.dot(128, 128, 10, 10, GLINT)

    bowl = Sticker("Bowl")
    bowl.part("M 31 127 Q 34 106 56 107 H 200 Q 222 108 224 128 L 212 164 Q 197 198 130 201 Q 61 201 45 166 Z", "#59b5a0", "#3d716f")
    bowl.fill("M 40 143 Q 119 175 211 139 L 209 162 Q 193 195 130 198 Q 67 198 48 164 Z", "#469588")
    bowl.part(oval(128, 123, 90, 30), "#387e76", "#3d716f", rim=False)
    bowl.fill("M 53 126 Q 112 106 197 126 Q 175 146 127 149 Q 79 146 53 126 Z", "#f4b262")
    bowl.line("M 79 166 Q 102 174 131 173", "#a3ddba", 7)
    bowl.line("M 101 70 Q 93 56 103 43 M 132 74 Q 123 56 137 42 M 161 70 Q 155 57 163 49", "#ba795b", 8)

    crate = Sticker("Crate")
    crate.part("M 33 97 L 104 60 L 220 86 L 219 163 L 152 196 L 36 170 Z", "#be7d58", "#80515a")
    crate.part("M 33 97 L 104 60 L 220 86 L 152 124 Z", "#f0b778", "#80515a", rim=False)
    crate.fill("M 39 104 L 149 128 V 191 L 39 167 Z", "#d89567")
    crate.line("M 152 126 V 193 M 44 127 L 148 152 L 216 117 M 47 152 L 148 176 L 216 143", "#a8675b", 6)
    crate.part("M 75 74 L 98 63 L 190 84 L 167 98 Z", "#f5d690", "#a8675b", width=4, rim=False)
    return heart, energy, jump, shell, flame, coin, hammer, notice, reticle, bowl, crate


def work_stats():
    magic = Sticker("StatMagic")
    magic.part("M 98 26 C 109 64 124 81 164 94 C 125 105 111 122 99 163 C 88 123 71 106 31 95 C 71 83 86 66 98 26 Z",
               "#ad8ae5", "#694993")
    magic.fill("M 98 52 Q 107 82 137 94 Q 108 103 99 136 Q 90 104 58 94 Q 90 83 98 52 Z", "#f3c9fd")
    magic.fill("M 97 72 Q 103 88 116 94 Q 104 98 99 113 Q 93 100 78 94 Q 92 88 97 72 Z", "#fff2b3")
    magic.part("M 184 118 Q 193 148 226 160 Q 195 171 185 203 Q 174 173 143 161 Q 173 149 184 118 Z",
               "#f6cf68", "#ae7438")
    magic.fill("M 184 136 Q 192 154 207 160 Q 192 166 185 185 Q 177 166 161 160 Q 176 154 184 136 Z", "#fff0a6")
    magic.sparkle(72, 190, 14, "#dac5f0", rim=True)

    fire = Sticker("StatFire")
    fire.part("M 140 28 C 162 48 174 75 172 105 C 185 99 192 89 196 76 C 216 102 224 127 219 155 C 211 196 176 222 130 223 C 84 224 49 205 41 169 C 34 136 52 113 68 92 C 69 114 81 123 87 126 C 84 84 113 62 140 28 Z",
              "#f78255", "#a14848")
    fire.fill("M 140 64 C 155 89 160 117 150 137 C 175 133 191 121 194 109 C 211 143 193 191 160 204 C 126 219 81 205 69 176 C 62 159 72 140 85 130 Q 87 151 100 158 Q 103 115 140 64 Z",
              "#ffbd59")
    fire.fill("M 130 148 Q 131 171 145 176 Q 157 167 157 156 C 176 182 165 205 138 210 C 114 212 102 199 107 180 Q 111 164 130 148 Z", "#fff09e")
    fire.line("M 124 83 Q 112 99 110 113", "#ffac83", 9)

    water = Sticker("StatWater")
    water.part("M 117 29 Q 120 25 125 31 C 145 63 174 91 181 124 C 188 163 161 195 123 196 C 84 196 59 172 60 140 C 61 100 98 67 117 29 Z",
               "#65cce9", "#357aab")
    water.fill("M 159 98 Q 183 129 174 154 C 163 185 125 198 97 183 C 76 174 66 159 65 145 Q 83 161 105 162 C 133 162 158 142 159 98 Z", "#389bd4")
    water.line("M 112 65 Q 95 87 87 107", "#c3f2fc", 10)
    water.part("M 200 122 Q 204 118 208 124 C 225 145 233 161 228 175 C 222 190 205 197 192 190 C 175 183 174 166 181 153 Q 190 137 200 122 Z",
               "#70dbc7", "#3c9d9a")
    water.line("M 82 211 Q 130 225 159 207", "#56b8df", 9)

    mining = Sticker("StatMining")
    mining.part("M 140 82 L 164 102 L 85 214 Q 76 225 61 213 Q 54 206 60 195 Z",
                "#d99b67", "#795362", width=6)
    mining.line("M 76 200 L 136 117", "#f7c590", 8)
    mining.part("M 39 88 C 75 55 121 41 159 55 C 196 68 221 96 225 132 C 225 137 221 138 217 133 C 195 108 175 99 152 93 C 111 81 76 85 43 98 C 37 100 35 93 39 88 Z",
                "#a8b7d3", "#515c84", width=6)
    mining.fill("M 49 87 Q 101 63 151 80 Q 195 91 219 122 C 209 112 185 106 151 95 Q 97 80 48 95 Z",
                "#7389b1")
    mining.line("M 91 66 Q 122 55 146 61", "#e2eef8", 8)
    mining.part("M 166 160 L 191 144 L 217 157 L 229 182 L 215 211 L 178 215 L 156 194 Z",
                "#ac8ddb", "#655080")
    mining.fill("M 165 181 L 189 165 L 213 175 L 226 182 L 214 208 L 178 212 Z", "#906ebc")

    carrying = Sticker("StatCarrying")
    carrying.part("M 35 99 L 93 67 L 197 85 L 214 162 L 155 194 L 47 172 Z",
                  "#d89459", "#80554c", width=6)
    carrying.part("M 35 99 L 93 67 L 197 85 L 146 116 Z", "#f5ca86", "#80554c", rim=False)
    carrying.part("M 146 116 L 197 85 L 214 162 L 155 194 Z", "#bc794a", "#80554c", rim=False)
    carrying.fill("M 39 105 L 143 121 L 151 188 L 50 167 Z", "#e9ac68")
    carrying.line("M 48 143 L 149 160 L 209 130", "#af734f", 6)
    carrying.part("M 105 69 L 132 73 L 76 106 L 82 178 L 58 174 L 52 102 Z", "#78c3ab", "#3c7b72", width=5, rim=False)
    carrying.line("M 33 190 Q 54 204 84 204", "#50a694", 9)
    carrying.part("M 169 53 L 201 43 L 188 31 Q 182 26 190 24 L 231 27 Q 237 27 234 34 L 219 69 Q 216 76 212 69 L 207 57 L 173 67 Z",
                  "#ffcf6b", "#a96b36", width=5)

    crafting = Sticker("StatCrafting")
    crafting.part("M 62 190 L 63 164 C 67 146 82 135 104 134 L 148 133 Q 163 133 163 118 V 103 H 141 V 115 H 102 V 65 Q 103 49 121 49 H 171 C 196 49 212 65 212 90 V 144 Q 212 166 189 178 L 179 190 Z",
                  "#73c5ae", "#3f776e", width=6)
    crafting.fill("M 181 68 Q 202 74 206 96 V 143 Q 201 161 181 173 L 175 187 H 157 L 156 173 Q 183 158 183 134 Z", "#4b9c8a")
    crafting.part("M 117 33 H 142 Q 151 33 151 42 V 54 H 108 V 42 Q 108 33 117 33 Z", "#f3c465", "#936339", rim=False)
    crafting.part("M 115 110 H 141 V 134 H 115 Z M 105 133 H 151 V 147 H 105 Z", "#d9e6ef", "#597184", rim=False)
    crafting.part("M 51 187 H 197 Q 210 187 210 200 V 215 H 38 V 201 Q 38 187 51 187 Z", "#d99961", "#80554d")
    crafting.line("M 54 196 H 179", "#f4c587", 7)
    crafting.sparkle(55, 89, 19, "#ffdfa1", rim=True)
    return magic, fire, water, mining, carrying, crafting


def passes_and_expansion():
    tickets = []
    for name, paper, edge in (
        ("PassShellway", "#b6efe4", "#347f89"),
        ("PassEmberglass", "#f7c1a0", "#9c4f48"),
        ("PassDewwind", "#d9efb6", "#5a8856"),
        ("PassEcholime", "#e4c9f1", "#705588"),
        ("PassWetland", "#bfc9ee", "#56608c"),
    ):
        ticket = Sticker(name)
        ticket.part(
            "M 45 56 Q 45 46 55 46 H 201 Q 211 46 211 56 V 109 "
            "Q 190 111 190 128 Q 190 146 211 148 V 199 Q 211 209 201 209 "
            "H 55 Q 45 209 45 199 V 148 Q 66 146 66 128 Q 66 111 45 109 Z",
            paper, edge, width=7)
        ticket.line("M 70 67 H 186 M 70 188 H 186", edge, 5)
        tickets.append(ticket)

    shore, ember, meadow, cave, marsh = tickets
    shore.part("M 83 110 Q 100 75 124 96 Q 150 74 172 111 Q 177 141 130 165 Q 81 145 83 110 Z",
               "#ffdfb5", "#946757", rim=False)
    shore.line("M 104 108 L 124 148 M 126 105 L 129 152 M 151 107 L 135 149", "#bc866a", 6)
    ember.part("M 74 160 L 108 101 L 145 103 L 183 160 Z", "#87626d", "#581d34", rim=False)
    ember.part("M 122 88 Q 126 70 147 73 Q 137 84 146 93 Q 139 103 129 98 Z",
               "#fb8e4d", "#a33b36", rim=False)
    ember.line("M 108 111 Q 127 122 146 111", "#ffc376", 7)
    meadow.part("M 123 116 L 117 83 Q 145 77 145 100 L 137 122 L 164 115 "
                "Q 174 141 152 146 L 132 135 L 126 161 Q 99 164 99 144 L 115 127 L 90 121 "
                "Q 94 96 110 103 Z", "#71bfa2", "#386e66", rim=False)
    meadow.part(oval(127, 125, 8, 8), "#f9dc87", "#97754a", rim=False)
    cave.part("M 76 157 L 100 124 L 102 94 L 130 80 L 151 104 L 156 132 L 180 157 Z",
              "#846caa", "#4d3f72", rim=False)
    cave.part("M 111 155 L 123 115 L 132 109 L 144 135 L 144 155 Z", "#b6efda", "#5f9992", rim=False)
    cave.line("M 112 97 L 130 88", "#d6acec", 5)
    marsh.part("M 127 87 Q 151 81 170 103 Q 156 113 146 129 Q 169 130 172 146 "
               "Q 137 173 95 155 Q 82 141 91 126 Q 103 113 129 127 Z",
               "#76b6a2", "#376f71", rim=False)
    marsh.line("M 91 166 Q 128 176 164 160", "#6363ab", 6)

    expansion = Sticker("FactoryExpansion")
    expansion.part("M 39 139 L 98 102 L 210 123 L 210 173 L 147 209 L 39 180 Z", "#bb8e70", "#79535b")
    expansion.part("M 39 139 L 98 102 L 210 123 L 148 162 Z", "#ead0a0", "#79535b", rim=False)
    expansion.line("M 148 162 V 205 M 79 124 L 183 146 M 113 115 L 113 151", "#a67c68", 5)
    expansion.part("M 106 70 H 135 V 43 Q 135 38 141 38 H 157 Q 162 38 162 43 V 70 H 191 "
                   "Q 197 70 197 76 V 91 Q 197 96 191 96 H 162 V 126 H 135 V 96 H 106 Z",
                   "#77cdb1", "#427d70", width=6)
    return (*tickets, expansion)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=Path(__file__).resolve().parent / "svg")
    scope = parser.add_mutually_exclusive_group()
    scope.add_argument("--stats-only", action="store_true", help="Export the six codex stat icons by themselves.")
    scope.add_argument("--emberglass-only", action="store_true", help="Export the thirteen Emberglass Canyon icons.")
    scope.add_argument("--echolime-only", action="store_true", help="Export the ten Echolime Cavern slime icons.")
    scope.add_argument("--echolime-food-only", action="store_true", help="Export the three Echolime Cavern food icons.")
    scope.add_argument("--passes-only", action="store_true", help="Export region passes and the factory expansion icon.")
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    if args.stats_only:
        icons = work_stats()
    elif args.emberglass_only:
        icons = (*emberglass_slimes(), *emberglass_food())
    elif args.echolime_only:
        icons = echolime_slimes()
    elif args.echolime_food_only:
        icons = echolime_food()
    elif args.passes_only:
        icons = passes_and_expansion()
    else:
        icons = (*slimes(), *produce(), *echolime_food(), *minerals(), *linens(), *buildings(), *symbols(), *work_stats(),
                 *passes_and_expansion())
    for icon in icons:
        icon.write(args.out)
    print(f"{len(icons)} SVGs written to {args.out}")


if __name__ == "__main__":
    main()
