"""Generate the meadow surface tiles and matching Workshop HUD art in RGBA."""
import math
import struct
import sys
import zlib
from pathlib import Path

import numpy as np

ROOT = Path(sys.argv[sys.argv.index("--") + 1])
UI = ROOT / "Assets/Runtime/Resources/WorkshopUI"
GROUND = ROOT / "Assets/Runtime/Resources/Workshop"
UI.mkdir(parents=True, exist_ok=True)

def png(path, pixels):
    rows = b"".join(b"\0" + row.tobytes() for row in pixels)
    height, width = pixels.shape[:2]
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    path.write_bytes(b"\x89PNG\r\n\x1a\n" +
        chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)) +
        chunk(b"IDAT", zlib.compress(rows, 8)) + chunk(b"IEND", b""))

def rgb(color):
    hex = color.lstrip("#")
    return np.array([int(hex[i:i+2], 16) for i in (0,2,4)], dtype=float) / 255

class Icon:
    def __init__(self, size=128):
        self.size = size
        self.y, self.x = np.mgrid[:size*2, :size*2] / 2
        self.canvas = np.zeros((size*2,size*2,4))
    def draw(self, distance, color, alpha=1):
        cover = np.clip(0.5-distance*2, 0, 1) * alpha
        if isinstance(color, str):
            color=rgb(color)
        self.canvas[:,:,:3] = color * cover[:,:,None] + self.canvas[:,:,:3] * (1-cover[:,:,None])
        self.canvas[:,:,3] = cover + self.canvas[:,:,3] * (1-cover)
    def round(self, x,y,w,h,r,color,alpha=1):
        a=np.abs(self.x-x)-w/2+r
        b=np.abs(self.y-y)-h/2+r
        self.draw(np.hypot(np.maximum(a,0),np.maximum(b,0))+np.minimum(np.maximum(a,b),0)-r, color, alpha)
    def ellipse(self,x,y,w,h,color,alpha=1,turn=0):
        dx,dy=self.x-x,self.y-y
        a,b=math.cos(turn),math.sin(turn)
        u,v=dx*a+dy*b,dy*a-dx*b
        self.draw((np.hypot(u/(w/2),v/(h/2))-1)*min(w,h)*.5,color,alpha)
    def polygon(self, vertices, color, alpha=1):
        inside=np.zeros_like(self.x,dtype=bool)
        distance=np.full_like(self.x,np.inf)
        for i,(ax,ay) in enumerate(vertices):
            bx,by=vertices[(i+1)%len(vertices)]
            u,v=bx-ax,by-ay
            t=np.clip(((self.x-ax)*u+(self.y-ay)*v)/(u*u+v*v),0,1)
            distance=np.minimum(distance,np.hypot(self.x-ax-u*t,self.y-ay-v*t))
            if v:
                inside^=((ay>self.y)!=(by>self.y)) & (self.x<ax+(self.y-ay)*u/v)
        self.draw(np.where(inside,-distance,distance),color,alpha)
    def write(self,name):
        frame = self.canvas.reshape(self.size,2,self.size,2,4).mean(axis=(1,3))
        frame[:,:,:3] /= np.maximum(.0001,frame[:,:,3:])
        png(UI / (name+".png"), np.round(np.clip(frame,0,1)*255).astype(np.uint8))

ink="253B40"
cream="FFF1CF"
gold="E8A846"
jade="529587"
mint="99D8BD"

def panel(name, border, top, bottom, opacity, radius):
    i=Icon(96)
    i.round(48,50,94,88,radius+1,"101B24",.30)
    i.round(48,47,92,88,radius,border,.89)
    t=np.clip((i.y-6)/82,0,1)[:,:,None]
    i.round(48,47,89,85,radius-2,rgb(top)*(1-t)+rgb(bottom)*t,opacity)
    i.write(name)

panel("Panel","547472","233E43","142A33",1,24)
panel("Slot","365752","2A4546","213A3D",1,19)
panel("SelectedSlot","92DFC3","386D65","2B514F",1,19)
panel("Toast","D78C70","633E3F","503339",1,24)

for name, base, rim in (("GaugeTrack","314E52","406467"),("HealthBar","F07D8A","FFD0B4"),("StaminaBar","7CD8BA","BBF7CD")):
    i=Icon(96)
    i.round(48,48,95,84,35,rim)
    i.round(48,50,90,70,30,base)
    i.round(48,29,74,16,8,"FFFFFF",.13)
    i.write(name)

i=Icon()
i.ellipse(63,65,113,113,"65452F")
i.ellipse(61,61,106,106,"FFE5A0")
i.ellipse(61,61,96,96,"C58231")
i.ellipse(61,61,88,88,"F1AE4B")
i.ellipse(61,61,77,77,"FFC866")
i.polygon([(34,65),(66,41),(88,49),(88,66),(59,84),(35,76)],"C58739")
i.polygon([(33,63),(65,43),(88,50),(60,70)],"FFE5A2")
i.ellipse(34,28,12,6,"FFF5C3",turn=-.5)
i.write("Coin")

def gem_icon(name,colors,ingot=False):
    dark, mid, light=colors
    i=Icon()
    i.ellipse(64,100,94,22,ink,.35)
    if ingot:
        i.polygon([(16,84),(29,48),(84,32),(112,61),(101,89),(47,103)],dark)
        i.polygon([(16,84),(45,94),(101,80),(101,89),(47,103)],mid)
        i.polygon([(29,48),(84,32),(108,58),(53,77)],light)
        i.polygon([(35,49),(81,37),(92,42),(48,56)],cream,.5)
    else:
        i.polygon([(14,77),(29,45),(63,29),(102,41),(115,76),(92,101),(42,109)],dark)
        i.polygon([(29,45),(63,29),(74,62),(47,87),(14,77)],mid)
        i.polygon([(63,29),(102,41),(115,76),(74,62)],light)
        i.polygon([(31,60),(40,39),(54,50),(47,70)],light)
        i.polygon([(77,55),(82,39),(96,47),(93,67)],cream,.55)
    i.write(name)

gem_icon("Ore",("74515B","AF7061","F5A980"))
gem_icon("IronOre",("536679","7891A6","C1D3E1"))
gem_icon("Ingot",("9F5B45","DD8A64","FFC090"),True)
gem_icon("IronIngot",("647789","9BB1C8","D8E8F4"),True)

i=Icon()
i.ellipse(36,91,37,22,ink,.24)
i.ellipse(75,31,17,39,"91BA65",turn=.67)
i.ellipse(95,42,16,37,"63A06A",turn=1.0)
i.ellipse(60,31,16,35,"ADD17C",turn=.11)
i.polygon([(39,104),(24,97),(31,74),(48,43),(67,34),(82,48),(79,68),(56,92)],"D76B48")
i.ellipse(56,66,37,66,"F6A04C",turn=.60)
i.ellipse(60,52,13,26,"FFD18A",.85,.7)
i.ellipse(42,72,14,3,"C97A50",.8,.52)
i.ellipse(54,81,13,3,"C97A50",.8,.52)
i.write("Carrot")

i=Icon()
i.ellipse(65,105,79,18,ink,.26)
i.ellipse(57,30,19,36,"7DAE6C",turn=-.48)
i.ellipse(76,26,19,38,"9FC77E",turn=.40)
i.ellipse(64,78,76,65,"B982C7")
i.ellipse(64,85,68,48,"F8E8E4")
i.ellipse(49,65,17,12,"FFFFFF",.70,-.40)
i.ellipse(65,105,18,11,"F8E8E4",.92)
i.write("Turnip")

for name, colors in (("Pink",("DD78A0","FFA7C2")),("Clear",("86A7D9","D7EDFF")),
    ("Water",("65BCD6","B5F0EC")),("Rock",("A583CC","DFC6F7")),("Fire",("E87C63","FFC099"))):
    dark,light=colors
    i=Icon()
    i.ellipse(64,100,102,20,ink,.35)
    if name=="Rock":
        i.polygon([(39,40),(36,25),(50,18),(63,27),(67,11),(85,27),(87,47)],"846EB6")
    if name=="Water":
        i.polygon([(53,41),(54,29),(67,15),(78,26),(81,45)],"8CE3EA")
    if name=="Fire":
        i.polygon([(54,43),(48,31),(55,19),(56,10),(69,20),(79,29),(77,47)],"FFC363")
    if name=="Pink":
        i.ellipse(36,37,19,26,dark,turn=-.38)
        i.ellipse(94,37,19,26,dark,turn=.38)
    i.ellipse(64,68,102,75,dark)
    i.ellipse(61,63,92,63,light)
    i.ellipse(39,49,21,10,"FFFFFF",.84,-.65)
    i.ellipse(50,42,8,5,"FFFFFF",.77,-.64)
    i.ellipse(48,72,10,11,"382842")
    i.ellipse(78,72,10,11,"382842")
    i.ellipse(46,70,3,3,"FFFFFF")
    i.ellipse(76,70,3,3,"FFFFFF")
    i.ellipse(42,81,12,6,"EF848D",.64)
    i.ellipse(84,81,12,6,"EF848D",.64)
    i.ellipse(63,79,13,8,"6B3A53")
    i.ellipse(63,81,7,3,"EF8DA3")
    i.write("Slime"+name)

def drawn(name):
    i=Icon()
    if name=="Heart":
        i.polygon([(15,48),(30,28),(51,25),(64,39),(79,25),(100,29),(112,49),(106,73),(64,108),(22,73)],"A54E66")
        i.ellipse(45,51,50,50,"FA92A0");i.ellipse(81,51,50,50,"FA92A0")
        i.polygon([(24,61),(43,47),(65,53),(91,46),(105,63),(64,101)],"FA92A0")
        i.ellipse(39,40,18,7,"FFD1B8",.9,-.55)
    elif name=="Energy":
        i.polygon([(63,12),(29,70),(57,70),(50,115),(102,52),(71,52),(81,12)],"368573")
        i.polygon([(64,18),(37,64),(65,64),(59,101),(91,56),(67,56),(75,18)],"A8F0C6")
    elif name=="Jump":
        for y in (44,80):
            i.polygon([(20,y+15),(62,y-24),(107,y+15),(93,y+28),(62,y+2),(34,y+28)],"438D84")
            i.polygon([(25,y+13),(62,y-20),(101,y+13),(93,y+18),(62,y-5),(34,y+19)],"A2E1C9")
    elif name=="Shell":
        i.ellipse(63,75,105,70,"B66E75")
        for x,y,a in ((40,65,-.55),(60,57,-.13),(79,58,.19),(97,71,.55)):
            i.ellipse(x,y,33,60,"F1AD9D",turn=a)
        i.round(64,100,43,14,6,"F4C5A8")
    elif name=="Flame":
        i.polygon([(23,75),(27,50),(48,28),(53,10),(75,22),(91,44),(91,58),(102,48),(111,70),(104,98),(77,114),(48,111),(29,97)],"E47956")
        i.ellipse(65,79,73,59,"F29362")
        i.polygon([(43,88),(47,64),(61,48),(69,37),(81,63),(86,87),(81,104),(63,109),(49,103)],"FFD18A")
        i.ellipse(63,90,20,28,"FFF0BA")
    elif name in ("Laundry","CleanLaundry"):
        color=("B69BC7","E7C6D4") if name=="Laundry" else ("82B8C8","DBEEF2")
        i.round(66,90,94,25,10,color[0])
        i.round(62,68,96,28,10,color[1])
        i.round(67,46,91,30,10,color[0])
        i.round(67,42,88,23,9,color[1])
        i.round(67,38,63,4,2,"FFFFFF",.54)
    elif name=="Bowl":
        i.ellipse(64,69,100,70,"D79945")
        i.ellipse(64,59,96,52,"FFC66A")
        i.ellipse(64,51,96,37,cream)
        i.ellipse(64,51,81,24,"84524B")
        i.ellipse(67,55,66,11,"C7855E")
        i.round(65,102,52,12,6,gold)
    elif name=="Crate":
        i.round(65,68,100,77,12,"A86B47")
        i.round(65,67,92,68,10,"D59A69")
        i.round(65,67,74,55,5,"B37755")
        for x in (38,91):
            i.round(x,68,13,70,5,"E4A878")
        i.round(63,59,96,11,4,"EDD09C")
        i.round(65,68,24,22,5,gold)
    elif name=="Hammer":
        i.ellipse(64,64,118,118,"684548",.80)
        i.ellipse(64,63,112,112,"F5AB77")
        i.ellipse(64,63,101,101,"603B40",.96)
        i.polygon([(32,91),(62,55),(72,64),(43,102)],"FFCE8A")
        i.polygon([(56,44),(69,31),(101,53),(88,68)],"FFE6B0")
        i.polygon([(66,36),(73,28),(104,51),(96,57)],"FFF4CF")
    elif name=="Notice":
        i.ellipse(64,64,115,115,"F2BE94")
        i.round(64,53,13,48,6,"573B42")
        i.ellipse(64,89,13,13,"573B42")
    elif name=="Reticle":
        i.ellipse(64,64,112,112,"263B40",.95)
        i.ellipse(64,64,64,64,"FFF8E7")
    i.write(name)

for name in ("Heart","Energy","Jump","Shell","Flame","Laundry","CleanLaundry","Bowl","Crate","Hammer","Notice","Reticle"):
    drawn(name)

def meadow_grass():
    size = 512
    y, x = np.mgrid[:size, :size] + 0.5
    rng = np.random.default_rng(1879)
    shade = np.tile(rgb("BBE398"), (size, size, 1))

    def ellipse(cx, cy, rx, ry, angle):
        dx = (x - cx + size/2) % size - size/2
        dy = (y - cy + size/2) % size - size/2
        c, s = math.cos(angle), math.sin(angle)
        return (np.hypot((dx*c + dy*s)/rx, (dy*c - dx*s)/ry) - 1) * min(rx, ry)

    def paint(mask, color, opacity, feather):
        weight = np.clip(0.5 - mask/feather, 0, 1)
        weight = (weight*weight*(3 - 2*weight)*opacity)[:, :, None]
        shade[:] += (rgb(color) - shade) * weight

    # Soft scalloped patches built from three rounded lobes, with a continuous tile seam.
    for _ in range(51):
        cx, cy = rng.uniform(0, size, 2)
        radius = rng.uniform(13, 46)
        angle = rng.uniform(0, math.tau)
        mask = ellipse(cx, cy, radius, radius*0.69, angle)
        for side in (-1, 1):
            tip = angle + side*1.03
            lobe = ellipse(cx + math.cos(tip)*radius*.48, cy + math.sin(tip)*radius*.48,
                           radius*.64, radius*.49, tip)
            mask = np.minimum(mask, lobe)
        paint(mask, rng.choice(("D9EDAE", "D5EFA8", "9FDA8C", "A6DFA0")), rng.uniform(.21, .57), 8.5)

    # Small clusters of oval leaves painted into the turf, with no baked directional shadows.
    for row in range(6):
        for col in range(6):
            cx, cy = (np.array((col, row)) + rng.uniform(.16, .88, 2)) * size / 6
            radius = rng.uniform(4.0, 8.6)
            turn = rng.uniform(0, math.tau)
            color = rng.choice(("8BC77C", "9DCB76", "E4F2B7", "DDF3BF"))
            for leaf in range(3):
                angle = turn + leaf*math.tau/3
                mask = ellipse(cx + math.cos(angle)*radius*.85, cy + math.sin(angle)*radius*.85,
                               radius*.96, radius*.57, angle)
                paint(mask, color, .63, 2.1)
            angle = turn + .75
            paint(ellipse(cx + math.cos(angle)*radius*2.5, cy + math.sin(angle)*radius*2.5,
                          radius*.40, radius*.35, turn), "ECF5C5", .56, 1.65)

    pixels = np.full((size, size, 4), 255, dtype=np.uint8)
    pixels[:, :, :3] = np.round(shade*255).astype(np.uint8)
    png(GROUND / "Grass.png", pixels)


def terrain(name,colors,seed):
    size=256
    y,x=np.mgrid[:size,:size]
    r=np.random.default_rng(seed)
    vertices=np.zeros((size,size))
    for scale in (2,3,5,11,19,31):
        a,b=r.random(2)*math.tau
        vertices+=np.sin((x*scale+y*(scale//2+1))/size*math.tau+a)*np.cos(y*(scale+1)/size*math.tau+b)/(1+scale*.14)
    t=np.clip(.50+vertices*.14+r.normal(0,.025,(size,size)),0,1)
    shade=rgb(colors[0])*(1-t[:,:,None])+rgb(colors[1])*t[:,:,None]
    if name=="Paving":
        row=y//64
        xf=(x+row*32)%64
        yf=y%64
        rim=np.minimum(np.minimum(xf,63-xf),np.minimum(yf,63-yf))
        tile=np.repeat(np.repeat(r.uniform(-.04,.04,(4,4)),64,axis=0),64,axis=1)
        shade=np.clip(shade+tile[:,:,None],0,1)
        grout=np.clip((3.8-rim)/3.8,0,1)*.75
        shade=shade*(1-grout[:,:,None])+rgb("BA9E8A")*grout[:,:,None]
    else:
        pattern=np.zeros((size,size))
        for _ in range(360):
            a,b=r.integers(0,size,2)
            length=r.integers(1,5)
            tone=r.uniform(-.36,.38)
            for n in range(length):
                pattern[(b-n)%size,(a+n//3)%size]+=tone*(1-n/length)
        shade=np.clip(shade+pattern[:,:,None]*.25,0,1)
    out=np.ones((size,size,4))
    out[:,:,:3]=shade
    png(GROUND / (name+".png"), np.round(out*255).astype(np.uint8))

meadow_grass()
terrain("Paving",("D5AF98","ECD0AA"),5)
terrain("Yard",("BF9880","DFB69A"),8)
terrain("Sand",("D1AE87","F2DCAF"),9)
terrain("Basalt",("876878","C59588"),12)
terrain("Loam",("A66D4F","BE8B66"),31)
