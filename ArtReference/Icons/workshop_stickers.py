"""Draw craft materials, finished goods, and workshop menu icons."""

from sticker import GLINT, Sticker, eyes, oval, round_rect


def minerals():
    sand = Sticker("Sand")
    sand.part("M 25 169 Q 30 150 56 143 Q 84 132 100 102 Q 118 73 142 98 Q 175 146 205 150 Q 231 156 231 177 Q 225 199 129 205 Q 54 205 25 183 Z",
              "#edca90", "#9c725d")
    sand.fill("M 28 176 Q 94 193 146 183 Q 196 177 228 172 Q 239 196 132 202 Q 54 203 28 182 Z", "#d9aa75")
    sand.line("M 55 155 Q 90 146 109 115 Q 127 93 137 111", "#fbe1a6", 10)
    for x, y, rx in ((76, 169, 6), (119, 148, 5), (147, 160, 7), (175, 176, 5), (98, 181, 4), (156, 134, 4), (114, 167, 4)):
        sand.dot(x, y, rx, rx*.6, "#bc9269")

    clay = Sticker("Clay")
    clay.part("M 52 123 L 62 88 Q 80 65 117 71 L 153 94 L 162 134 L 126 158 L 73 151 Z",
              "#d88f7a", "#885961")
    clay.fill("M 65 91 L 112 76 L 149 96 L 118 119 L 62 111 Z", "#f0ad8d")
    clay.line("M 74 109 L 115 120 L 133 107", "#b46c68", 6)
    clay.part("M 26 167 L 46 130 L 91 121 L 130 144 L 132 193 L 91 211 L 48 202 Z", "#c77f74", "#885961")
    clay.fill("M 47 133 L 90 125 L 125 146 L 89 162 L 39 155 Z", "#e4a18b")
    clay.line("M 63 184 Q 76 191 93 185", "#a96669", 6)
    clay.part("M 127 150 L 170 118 L 207 133 L 230 174 L 208 204 L 159 208 L 126 185 Z", "#d28b77", "#885961")
    clay.fill("M 131 150 L 171 122 L 205 136 L 213 151 L 175 166 Z", "#eeb196")
    clay.fill("M 175 168 L 213 153 L 226 175 L 206 201 L 160 205 Z", "#bf766d")
    clay.line("M 145 153 L 174 167 L 198 156", "#a35f60", 5)

    salt = Sticker("RockSalt")
    salt.part("M 91 80 L 125 54 L 163 69 L 179 105 L 150 143 L 107 136 Z", "#fcf0e9", "#9f8296")
    salt.fill("M 96 80 L 125 59 L 159 73 L 143 97 L 109 103 Z", "#fff9f1")
    salt.fill("M 112 106 L 144 97 L 173 108 L 149 139 L 108 133 Z", "#e0c9db")
    salt.part("M 29 140 L 65 105 L 110 120 L 125 168 L 89 200 L 45 184 Z", "#f5dfeb", "#9b7d91")
    salt.fill("M 34 141 L 67 110 L 104 122 L 79 153 L 38 156 Z", "#fff0f3")
    salt.line("M 79 155 L 90 193", "#c5a7bd", 6)
    salt.part("M 122 142 L 172 108 L 216 133 L 228 177 L 201 205 L 146 199 L 115 171 Z", "#f8e4e7", "#9b7d91")
    salt.fill("M 122 144 L 173 112 L 211 135 L 178 161 L 121 168 Z", "#fff3ec")
    salt.fill("M 178 161 L 212 137 L 225 177 L 199 201 L 181 180 Z", "#ddc3d3")
    salt.line("M 121 169 L 178 163 L 201 198", "#be9eb5", 6)
    salt.sparkle(189, 82, 13, "#ffe0a9", rim=True)

    glass = Sticker("Glass")
    glass.part("M 42 138 L 103 98 L 225 119 L 225 139 L 174 181 L 42 160 Z", "#9bc8d1", "#528196")
    glass.fill("M 44 142 L 172 161 L 220 126 L 220 138 L 173 177 L 45 156 Z", "#6ca7ba")
    glass.part("M 28 111 L 98 63 L 215 86 L 217 104 L 158 153 L 29 131 Z", "#c3e8e3", "#528196")
    glass.part("M 28 111 L 98 63 L 215 86 L 158 134 Z", "#dff3e9", "#6fa6b3", rim=False)
    glass.fill("M 29 115 L 158 137 L 214 91 L 215 103 L 157 149 L 32 128 Z", "#a0d5d6")
    glass.fill("M 71 111 L 125 73 L 144 77 L 94 116 Z M 142 124 L 190 83 L 204 86 L 155 129 Z", GLINT)
    glass.sparkle(198, 53, 14, "#ffe5a0", rim=True)

    fired = Sticker("FiredClay")
    fired.part("M 39 130 L 99 102 L 223 127 L 220 170 L 166 202 L 37 175 Z", "#cc8169", "#905863")
    fired.fill("M 165 157 L 220 130 L 217 168 L 166 198 Z", "#b86a5f")
    fired.part("M 31 92 L 95 62 L 215 85 L 213 129 L 155 158 L 30 136 Z", "#e29a77", "#905863")
    fired.part("M 31 92 L 95 62 L 215 85 L 153 116 Z", "#f1b58b", "#9a6261", rim=False)
    fired.fill("M 154 119 L 211 90 L 209 127 L 155 154 Z", "#ca785e")
    fired.line("M 45 105 L 141 125 M 54 150 L 146 168", "#f3bc92", 7)
    fired.dot(112, 137, 6, 3, "#bc745d")
    fired.dot(101, 170, 5, 3, "#a95f5e")
    return sand, clay, salt, glass, fired


def hardware():
    alloy = Sticker("CopperIronAlloy")
    alloy.part("M 32 144 L 59 90 L 160 65 L 206 85 L 225 133 L 201 161 L 95 191 L 39 171 Z",
               "#c68e53", "#84565a")
    alloy.part("M 32 144 L 59 90 L 160 65 L 206 85 L 192 125 L 88 155 Z", "#f6cc8a", "#936054", rim=False)
    alloy.fill("M 89 157 L 193 128 L 223 133 L 200 157 L 95 187 Z", "#b67d4c")
    alloy.line("M 65 108 L 159 82 L 183 89 M 99 169 L 194 143", "#ffe6ad", 9)
    alloy.line("M 128 107 L 143 115 L 166 109", "#bb8266", 7)
    alloy.sparkle(207, 49, 15, "#ffdc8c", rim=True)

    wire = Sticker("CopperWire")
    wire.part("M 60 68 Q 120 43 178 68 L 177 164 Q 204 170 199 186 Q 193 216 126 218 Q 58 218 49 194 Q 43 181 64 172 Z",
              "#edc190", "#8f605b")
    wire.part(oval(120, 173, 56, 21), "#d19c71", "#8f605b", rim=False)
    wire.part("M 76 77 Q 120 59 167 77 V 163 Q 122 190 76 163 Z", "#c37853", "#8b574d", rim=False)
    for y in (91, 111, 131, 151):
        wire.line(f"M 76 {y} Q 121 {y+27} 166 {y}", "#f1a76b", 10)
    wire.line("M 164 139 Q 202 142 214 121 Q 225 104 209 99", "#8b574d", 17)
    wire.line("M 164 139 Q 202 142 214 121 Q 225 104 209 99", "#efab74", 9)
    wire.part(oval(120, 70, 60, 25), "#ffe0a6", "#8f605b")
    wire.part(oval(120, 69, 21, 9), "#a07465", "#805652", rim=False)
    wire.line("M 73 68 Q 88 57 103 58", "#fff3c3", 6)

    fastener = Sticker("IronFastener")
    fastener.part("M 41 133 L 43 105 L 67 83 L 98 91 L 119 109 L 219 133 L 226 154 L 209 178 L 190 180 L 98 153 L 72 163 L 47 151 Z",
                  "#9cadc4", "#526582")
    fastener.fill("M 96 115 L 219 141 L 223 152 L 206 175 L 193 177 L 91 147 Z", "#718da9")
    fastener.part("M 43 105 L 67 83 L 98 91 L 115 112 L 94 138 L 63 132 Z", "#cfdeeb", "#526582", rim=False)
    fastener.line("M 67 97 L 90 102 L 98 112", "#f4f8f6", 7)
    fastener.line("M 126 112 L 114 151 M 149 117 L 136 157 M 172 123 L 159 164 M 195 128 L 182 170 M 214 134 L 201 174", "#d9e5ed", 8)
    fastener.part("M 31 136 L 46 120 L 72 127 L 86 151 L 76 176 L 51 184 L 30 167 Z", "#84bdad", "#4c777a")
    fastener.part(oval(56, 151, 12, 17), "#475e73", "#4c777a", rim=False)
    fastener.line("M 37 140 L 46 132", "#caf1d8", 6)

    woven = Sticker("WovenWire")
    woven.part("M 36 150 C 22 116 59 76 120 74 C 162 70 200 91 208 114 Q 231 117 231 143 Q 229 169 207 180 Q 184 210 111 210 Q 43 206 36 175 Z",
               "#ddd3ba", "#68777a")
    woven.fill("M 39 158 Q 86 182 167 160 L 207 137 Q 215 193 116 206 Q 52 205 39 174 Z", "#b6b9ab")
    woven.part(oval(123, 128, 76, 41), "#f4ead1", "#77817e", rim=False)
    woven.part(oval(124, 125, 43, 20), "#678283", "#677575", rim=False)
    woven.line("M 45 168 Q 100 201 178 175 M 49 151 Q 118 183 194 150 M 68 111 Q 102 88 139 92", "#f7ecd1", 8)
    woven.part("M 103 87 Q 119 84 134 84 L 135 113 L 136 207 L 111 208 L 109 146 Z", "#70af9e", "#4b807e", rim=False)
    woven.line("M 193 131 Q 211 119 224 132 L 232 146", "#527b82", 14)
    woven.line("M 197 131 Q 217 122 226 135", "#a0c7af", 7)
    woven.line("M 229 141 L 235 151", "#f2a77a", 7)

    part = Sticker("ReinforcedPart")
    part.part("M 28 133 L 89 84 L 209 109 L 225 158 L 173 196 L 46 179 Z", "#6eb5a7", "#486f74")
    part.fill("M 46 162 L 168 176 L 220 146 L 222 157 L 172 193 L 49 176 Z", "#438a83")
    part.part("M 49 126 L 96 94 L 200 117 L 158 152 Z", "#e3c08a", "#8e695c", rim=False)
    part.fill("M 54 124 L 96 99 L 192 119 L 153 145 Z", "#fae0ad")
    part.line("M 75 117 L 156 132", "#fff1c6", 8)
    for x, y in ((66, 132), (103, 104), (160, 140), (188, 121)):
        part.part(oval(x, y, 9, 6), "#adc3c9", "#647a85", width=3, rim=False)
    part.line("M 65 161 L 142 174", "#8bd3b9", 7)

    kit = Sticker("AssemblyKit")
    kit.part("M 94 74 Q 98 41 120 40 L 143 42 Q 165 44 168 77 L 152 83 Q 147 59 139 58 L 122 55 Q 111 56 109 78 Z",
             "#91d0b6", "#507c75")
    kit.part("M 35 111 L 92 68 L 217 88 L 223 166 L 169 205 L 43 180 Z", "#e3b97f", "#8a645c")
    kit.fill("M 170 137 L 215 100 L 219 165 L 170 201 Z", "#d49a61")
    kit.part("M 31 109 L 91 64 L 218 85 L 226 116 L 164 152 L 34 133 Z", "#82c5ad", "#507c75")
    kit.fill("M 37 111 L 93 69 L 215 89 L 159 124 Z", "#ade0bf")
    kit.line("M 51 148 L 156 167", "#f8d496", 7)
    for x, y in ((65, 137), (143, 150)):
        kit.part(round_rect(x-9, y, 18, 26, 5), "#ffdb86", "#a06c51", width=4, rim=False)

    plate = Sticker("IronPlate")
    plate.part("M 40 130 L 106 91 L 225 119 L 223 147 L 174 183 L 42 159 Z", "#8ba3b5", "#526982")
    plate.fill("M 44 148 L 170 168 L 220 137 L 220 145 L 173 180 L 45 155 Z", "#6f89a6")
    plate.part("M 30 113 L 99 70 L 217 97 L 219 120 L 161 155 L 31 133 Z", "#afc3ce", "#526982")
    plate.part("M 30 113 L 99 70 L 217 97 L 158 135 Z", "#d8e4df", "#526982", rim=False)
    plate.line("M 57 108 L 98 82 L 152 93", "#f5f9e7", 8)
    for x, y in ((63, 111), (107, 87), (154, 121), (190, 102)):
        plate.part(oval(x, y, 10, 7), "#c99667", "#867260", width=3, rim=False)

    terminal = Sticker("AlloyTerminal")
    terminal.part("M 29 116 L 67 75 L 210 105 Q 224 109 226 135 L 207 176 Q 202 190 184 188 L 39 163 Z",
                  "#8babae", "#4c707d")
    terminal.part("M 29 116 L 67 75 L 210 105 L 183 147 Z", "#d1dad1", "#5b8088", rim=False)
    terminal.fill("M 33 122 L 182 153 L 182 184 L 42 161 Z", "#97b9b7")
    for x, y in ((66, 98), (114, 108), (162, 117)):
        terminal.part(oval(x, y, 16, 10), "#efc379", "#8b6b56", width=4, rim=False)
        terminal.dot(x-3, y-2, 5, 4, "#fae4a6")
        terminal.part(oval(x-14, y+40, 11, 7), "#f3ca7f", "#8b6b56", width=3, rim=False)
    terminal.line("M 189 155 L 215 120", "#cee3cf", 6)

    drive = Sticker("DriveModule")
    drive.part("M 27 145 L 79 102 L 222 128 L 227 165 L 180 207 L 39 183 Z", "#529d90", "#3c676d")
    drive.fill("M 40 170 L 177 192 L 223 154 L 224 164 L 179 204 L 41 180 Z", "#347c77")
    drive.part("M 65 130 L 76 94 Q 87 72 128 74 Q 175 78 183 103 L 197 139 Q 197 166 135 176 Q 67 173 65 130 Z",
               "#a8bec1", "#587985", rim=False)
    drive.fill("M 69 137 Q 119 167 193 138 Q 191 160 134 172 Q 74 165 69 137 Z", "#7799a6")
    drive.part(oval(128, 98, 54, 28), "#80c0ab", "#507c75", rim=False)
    drive.part(oval(128, 93, 26, 14), "#ebbd73", "#896759", rim=False)
    drive.line("M 107 92 Q 127 82 143 91", "#fff1be", 6)
    for x, y in ((56, 155), (185, 175), (206, 145)):
        drive.dot(x, y, 7, 5, "#efc57f")

    tools = Sticker("PrecisionToolSet")
    tools.part("M 40 112 L 41 60 Q 44 46 57 46 L 202 62 Q 215 64 216 80 L 218 129 L 150 164 Z",
               "#7ebaa8", "#4a756e")
    tools.part("M 50 61 L 205 75 L 205 120 L 149 150 L 52 112 Z", "#cce3cd", "#629589", rim=False)
    tools.part("M 27 150 L 63 105 L 213 126 L 229 156 L 182 205 L 38 189 Z", "#70b3a0", "#467473")
    tools.part("M 37 149 L 67 113 L 210 133 L 218 148 L 177 181 Z", "#f4dfac", "#9b7e62", rim=False)
    tools.line("M 66 132 L 154 143 M 57 151 L 139 162", "#a9aca2", 11)
    tools.line("M 66 132 L 117 138 M 57 151 L 107 157", "#d39163", 10)
    tools.part("M 148 160 L 172 139 L 188 140 L 194 150 L 177 156 L 166 173 Z", "#a8bcc3", "#607989", rim=False)
    tools.line("M 52 181 L 163 193", "#a3d7bd", 6)
    return alloy, wire, fastener, woven, part, kit, plate, terminal, drive, tools


def prepared_goods():
    bottle = Sticker("GlassBottle")
    bottle.part("M 101 67 H 155 L 154 96 Q 153 106 169 114 Q 194 131 198 155 V 186 Q 197 221 128 222 Q 59 222 58 185 V 156 Q 63 132 88 113 Q 101 105 101 96 Z",
                "#a4d9d2", "#527f88")
    bottle.fill("M 61 176 Q 92 194 132 194 Q 178 191 195 173 L 195 187 Q 193 218 128 219 Q 61 218 61 184 Z", "#72b0b6")
    bottle.line("M 81 157 Q 84 138 104 129 M 87 177 Q 93 181 102 182", "#e3f8e5", 9)
    bottle.part(round_rect(97, 57, 62, 22, 8), "#c9e5d7", "#6e9a9b", rim=False)
    bottle.part("M 101 58 L 103 44 Q 109 34 127 34 Q 146 34 153 44 L 156 60 Z", "#d9a371", "#9b6e5b", rim=False)
    bottle.line("M 113 45 Q 126 40 140 45", "#efd19a", 6)
    bottle.sparkle(187, 99, 14, "#fef1b8", rim=True)

    jam = Sticker("FruitJam")
    jam.part("M 63 84 H 191 L 202 177 Q 201 216 128 221 Q 58 219 53 185 Z", "#cb779f", "#874d72")
    jam.fill("M 56 175 Q 139 205 198 171 L 199 184 Q 188 215 128 218 Q 59 216 56 185 Z", "#a85b89")
    jam.part(round_rect(74, 122, 105, 62, 18), "#f8e2b6", "#b97b80", width=4, rim=False)
    jam.part(oval(126, 155, 28, 20), "#da80ac", "#97587d", width=4, rim=False)
    jam.fill("M 126 143 Q 118 129 104 138 Q 111 148 126 143 Z M 125 144 Q 130 130 149 134 Q 145 147 125 144 Z", "#85ba83")
    jam.line("M 110 153 Q 119 149 127 151", "#f7c1c7", 6)
    jam.part("M 51 76 Q 51 47 124 44 Q 194 43 201 74 L 191 103 L 174 99 L 160 111 L 142 103 L 123 113 L 106 104 L 87 110 L 74 100 L 58 103 Z",
             "#e9bd83", "#94645a")
    jam.fill("M 54 75 Q 70 48 124 47 Q 178 46 197 75 Q 165 91 125 88 Q 81 89 54 75 Z", "#ffe2a4")
    jam.line("M 60 96 Q 123 115 191 94", "#a66d69", 7)

    pickle = Sticker("PickledMushrooms")
    pickle.part("M 62 81 H 194 L 205 172 Q 207 218 128 221 Q 53 219 52 184 Z", "#b5c87c", "#668575")
    pickle.fill("M 56 174 Q 130 205 200 173 Q 205 217 128 218 Q 56 216 56 174 Z", "#8ead73")
    pickle.part(round_rect(67, 117, 122, 72, 19), "#e6edbf", "#90a475", width=4, rim=False)
    pickle.part("M 112 144 H 133 L 137 173 Q 123 179 109 171 Z", "#f4ddac", "#9a7264", width=4, rim=False)
    pickle.part("M 88 144 Q 99 120 123 123 Q 149 122 157 147 Q 139 156 117 154 Q 96 153 88 144 Z",
                "#c58373", "#9a625e", width=4, rim=False)
    pickle.dot(121, 137, 5, 4, "#ffdda7")
    pickle.dot(142, 143, 4, 3, "#ffdda7")
    pickle.dot(172, 159, 5, 5, "#a0c095")
    pickle.dot(172, 173, 4, 4, "#a0c095")
    pickle.part("M 53 68 Q 55 44 127 42 Q 198 43 202 67 V 87 Q 198 108 128 109 Q 61 107 53 90 Z",
                "#8fc7bc", "#557f81")
    pickle.part(oval(128, 66, 73, 22), "#c4e2cb", "#6b9a93", rim=False)
    pickle.line("M 71 92 Q 126 106 183 92", "#70a6a5", 6)

    jerky = Sticker("DriedMeat")
    jerky.part("M 64 130 L 161 56 Q 178 44 191 53 L 213 66 Q 223 76 212 94 L 138 185 Q 129 196 114 190 L 72 169 Z",
               "#a96260", "#794954")
    jerky.fill("M 72 133 L 165 60 Q 181 49 193 58 L 211 72 L 130 167 L 116 173 Z", "#cf8070")
    jerky.line("M 119 122 L 179 66 M 148 129 L 195 81", "#efaa89", 7)
    jerky.part("M 26 162 L 108 85 Q 118 75 136 82 L 164 101 Q 174 110 164 123 L 99 208 Q 90 218 76 214 L 37 196 Q 21 188 26 162 Z",
               "#b26a61", "#824c58")
    jerky.fill("M 31 163 L 112 89 Q 124 81 136 88 L 161 104 L 94 188 Q 83 200 70 194 L 32 181 Z", "#d48773")
    jerky.line("M 51 161 L 113 105 M 64 177 L 128 117 M 82 185 L 138 135", "#f2b28e", 7)
    jerky.line("M 97 140 L 112 146 M 123 98 L 140 107", "#aa6260", 5)

    pack = Sticker("ExpeditionPack")
    pack.part("M 38 111 Q 40 90 61 82 L 108 59 L 211 83 Q 228 89 228 113 V 165 L 177 206 L 52 181 Q 36 178 36 160 Z",
              "#9dcabb", "#547b7d")
    pack.part("M 38 109 Q 40 93 61 84 L 109 60 L 212 85 L 171 127 Z", "#cbe4ce", "#6f9991", rim=False)
    pack.fill("M 173 128 L 224 91 L 225 164 L 177 202 Z", "#7aada7")
    pack.part("M 66 89 L 87 72 L 87 189 L 66 185 Z M 147 116 L 170 108 L 171 205 L 149 200 Z", "#e6b785", "#a07a61", rim=False)
    pack.part(round_rect(75, 138, 61, 36, 10), "#f4d9a2", "#ab866a", rim=False)
    pack.line("M 91 156 L 119 161 M 178 118 L 208 97", "#749b8d", 6)
    pack.part("M 93 62 Q 99 42 112 42 L 151 49 Q 166 51 165 73 L 150 70 Q 151 62 143 60 L 114 56 Q 107 56 108 65 Z",
              "#a5cdbc", "#6f9387")
    return bottle, jam, pickle, jerky, pack


def workshop_symbols():
    management = Sticker("BuildManagement")
    management.part("M 117 23 Q 128 17 139 23 L 216 67 Q 227 73 227 86 V 172 Q 227 185 216 191 L 139 235 Q 128 241 117 235 L 40 191 Q 29 185 29 172 V 86 Q 29 73 40 67 Z",
                    "#aacfca", "#507f83", width=6)
    management.part("M 61 113 L 112 85 L 199 105 L 201 126 L 150 159 L 60 137 Z", "#d8ad7d", "#87685f", rim=False)
    management.part("M 61 113 L 112 85 L 199 105 L 148 136 Z", "#f0cf94", "#87685f", rim=False)
    management.line("M 70 140 V 178 M 148 160 V 198 M 192 133 V 169", "#8e6c62", 10)
    management.part("M 78 108 L 115 91 L 175 107 L 141 128 Z", "#f7e7b6", "#b58c70", width=4, rim=False)
    management.line("M 103 110 L 117 104 L 146 111", "#61a294", 6)
    management.dot(103, 110, 5, 5, "#527e83")
    management.dot(145, 111, 5, 5, "#527e83")
    management.sparkle(164, 66, 15, "#f7e3a0")

    inventory = Sticker("InventoryExpansion")
    inventory.part(round_rect(31, 52, 170, 158, 28), "#8dc8b6", "#4b7f78", width=6)
    for x, y in ((53, 75), (120, 75), (53, 137), (120, 137)):
        inventory.part(round_rect(x, y, 48, 47, 9), "#e1f0d1", "#77a599", width=4, rim=False)
    inventory.part("M 174 119 H 193 V 142 H 218 V 161 H 193 V 186 H 174 V 161 H 148 V 142 H 174 Z",
                   "#ffd77e", "#9d7448", width=6)

    shelf = Sticker("OutputShelfExpansion")
    shelf.part("M 40 68 H 62 V 189 H 177 V 68 H 199 V 211 H 40 Z", "#d7a275", "#855965")
    shelf.part("M 61 121 H 181 V 141 H 61 Z M 61 170 H 180 V 191 H 61 Z", "#f4c991", "#93675d", rim=False)
    shelf.part(round_rect(81, 142, 52, 27, 6), "#81c3ac", "#507b74", rim=False)
    shelf.part(round_rect(76, 85, 61, 35, 7), "#8fb9cc", "#56839a", rim=False)
    shelf.part("M 163 67 V 46 H 181 V 67 H 205 V 85 H 181 V 109 H 163 V 85 H 139 V 67 Z",
               "#ffda7f", "#9d7448", width=6)

    smelt = Sticker("AutoSmelt")
    smelt.part("M 55 101 Q 60 66 104 58 L 148 58 V 37 H 179 V 79 Q 195 99 196 124 V 185 Q 183 212 124 212 Q 62 212 55 187 Z",
               "#dc8d72", "#8c5761")
    smelt.part("M 83 163 V 127 Q 84 103 123 102 Q 162 102 162 130 V 166 Z", "#6c4e62", "#895660", rim=False)
    smelt.fill("M 103 165 Q 88 151 108 130 Q 110 146 120 145 Q 113 121 135 111 Q 141 136 150 145 Q 155 164 135 167 Z", "#ffd185")
    smelt.part("M 175 119 Q 207 116 214 145 L 229 145 L 210 172 L 185 152 L 200 150 Q 196 132 175 134 Z",
               "#85cbb2", "#4e8278", width=5)
    smelt.line("M 75 99 Q 82 79 111 76", "#f9bd94", 8)

    missing = Sticker("MaterialsNeeded")
    missing.part("M 33 160 L 61 112 L 147 95 L 187 111 L 202 152 L 179 173 L 87 193 L 41 183 Z",
                 "#b3c9d3", "#5a7187")
    missing.fill("M 38 158 L 63 116 L 146 100 L 180 114 L 154 144 L 83 167 Z", "#dae9e9")
    missing.line("M 56 168 L 84 176 L 172 155", "#7d9daf", 8)
    missing.part("M 161 48 H 200 Q 208 48 208 58 L 202 116 H 170 L 158 60 Q 156 48 161 48 Z",
                 "#f5bb75", "#97614f", width=5)
    missing.part(oval(187, 135, 14, 13), "#f5bb75", "#97614f", width=5)

    full = Sticker("OutputFull")
    full.part("M 32 108 L 92 74 L 220 99 L 221 173 L 165 203 L 33 173 Z", "#e6ab78", "#8b5c5c")
    full.part("M 32 108 L 92 74 L 220 99 L 160 135 Z", "#f4ca92", "#8b5c5c", rim=False)
    full.line("M 36 149 L 164 178 L 216 148 M 162 138 L 164 200", "#ad725e", 6)
    full.part(oval(169, 111, 54, 53), "#e78c89", "#a15b68", width=6)
    full.part(round_rect(135, 100, 68, 22, 9), "#ffedcc", "#b26a71", width=4, rim=False)

    worker = Sticker("WorkerNeeded")
    worker.part("M 38 169 Q 43 127 70 103 Q 95 80 134 87 C 181 87 215 125 226 170 Q 239 212 133 217 Q 31 220 38 169 Z",
                "#9bbec4", "#5a7d8a")
    worker.fill("M 42 176 Q 116 210 221 173 Q 236 216 133 214 Q 35 217 42 176 Z", "#739ba9")
    worker.part("M 62 113 Q 66 63 104 55 L 111 42 H 141 L 149 55 Q 182 64 192 112 L 203 117 L 200 131 Q 128 146 53 129 L 50 117 Z",
                "#edbd75", "#9b6b54")
    worker.line("M 72 113 Q 126 126 186 113 M 108 63 L 104 101 M 147 63 L 153 103", "#d99760", 7)
    eyes(worker, ((102, 161), (155, 157)), "#466873")
    worker.line("M 119 185 Q 129 176 139 184", "#466873", 6)
    return management, inventory, shelf, smelt, missing, full, worker
