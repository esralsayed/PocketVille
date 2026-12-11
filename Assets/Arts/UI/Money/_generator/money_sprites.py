"""Draws the money sprites for PocketVille (coins + the tin 7asala money box).

Run:  OPENBLAS_NUM_THREADS=1 python money_sprites.py <folder with arabic_reshaper>
Needs Pillow, numpy, fontTools and arabic_reshaper (pip install arabic-reshaper).
Writes the PNGs into the folder above this script (Assets/Arts/UI/Money).
PIL here has no text shaping engine, so Arabic is reshaped with arabic_reshaper into
presentation forms. Aref Ruqaa has no presentation forms (letters would not join), so the
coin writing uses Amiri Bold instead.
"""
import sys, os, re, math, unicodedata
if len(sys.argv) > 1: sys.path.insert(0, sys.argv[1])
import arabic_reshaper, numpy as np
from fontTools.ttLib import TTFont
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(HERE)
ROOT = os.path.abspath(os.path.join(OUT, "..", "..", ".."))           # Assets
FONTS = os.path.join(ROOT, "Main Menu Assets", "Fonts")
ARABIC = os.path.join(FONTS, "Amiri-Bold.ttf")
SLAB = os.path.join(FONTS, "AlfaSlabOne-Regular.ttf")
INK = (0x1E, 0x1B, 0x18, 255)
S = 512           # coins are drawn at 512 and saved at 256 (smooth edges)

def hexc(h, a=255): h = h.lstrip("#"); return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)

_cm = {}
def shape(text, fp):
    cm = _cm.setdefault(fp, TTFont(fp).getBestCmap())
    out = []
    for c in arabic_reshaper.reshape(text):
        if ord(c) not in cm:                       # missing joined form -> base letter
            d = unicodedata.decomposition(c).split()
            c = chr(int(d[-1], 16)) if d else c
        out.append(c)
    s = "".join(out)[::-1]                          # PIL draws left to right
    return re.sub(r"\d+", lambda m: m.group(0)[::-1], s)   # numbers keep their order

def strip(text, fp, size, color, arabic=True):
    f = ImageFont.truetype(fp, size); s = shape(text, fp) if arabic else text
    l, t, r, b = f.getbbox(s)
    im = Image.new("RGBA", (r - l + 8, b - t + 8), (0, 0, 0, 0))
    ImageDraw.Draw(im).text((4 - l, 4 - t), s, font=f, fill=color)
    return im

def arc(canvas, st, r_out, span, top=True):
    """bend a text strip along the upper (or lower) rim"""
    a = np.array(st); H, W = a.shape[:2]; out = np.array(canvas); c = S / 2
    ys, xs = np.mgrid[0:S, 0:S].astype(np.float32)
    dx, dy = xs - c, ys - c
    r = np.hypot(dx, dy); th = np.degrees(np.arctan2(dx, -dy))
    if top:
        u = (th + span / 2) / span; v = (r_out - r) / H
    else:
        th2 = (th + 360) % 360 - 180
        u = (-th2 + span / 2) / span; v = (r - (r_out - H)) / H
    m = (u >= 0) & (u < 1) & (v >= 0) & (v < 1)
    src = a[(v[m] * H).astype(int), (u[m] * W).astype(int)].astype(np.float32)
    al = src[:, 3:4] / 255.0; dst = out[m].astype(np.float32)
    dst[:, :3] = dst[:, :3] * (1 - al) + src[:, :3] * al
    dst[:, 3:4] = np.maximum(dst[:, 3:4], src[:, 3:4]); out[m] = dst.astype(np.uint8)
    return Image.fromarray(out)

def emboss(layer, dark, light, off=3):
    a = layer.split()[3]
    hi = Image.new("RGBA", layer.size, light); hi.putalpha(a)
    out = Image.new("RGBA", layer.size, (0, 0, 0, 0))
    out.alpha_composite(hi, (-off, -off)); out.alpha_composite(layer)
    return out

def centred(dst, im, cx, cy): dst.alpha_composite(im, (int(cx - im.width / 2), int(cy - im.height / 2)))

# metal = face, rim, detail dark, detail mid, highlight
BRASS = (hexc("D9A93A"), hexc("C8962C"), hexc("7A5410"), hexc("8A6118"), hexc("F6D98A"))
SILVER = (hexc("C7CBCE"), hexc("B3B8BC"), hexc("555B60"), hexc("7D848A"), hexc("F4F6F8"))
LEGEND = "جمهورية بوكيتفيل"
c = S / 2; R = S * 0.46; RI = R * 0.80

def base(m):
    face, rim, dark, mid, light = m
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse((c - R - 8, c - R - 8, c + R + 8, c + R + 8), fill=INK)            # ink outline
    d.ellipse((c - R, c - R, c + R, c + R), fill=rim)
    d.ellipse((c - R * 0.86, c - R * 0.86, c + R * 0.86, c + R * 0.86), fill=face)
    sh = Image.new("RGBA", (S, S), (0, 0, 0, 0))                                  # soft shine top-left
    ImageDraw.Draw(sh).ellipse((c - R * 0.86, c - R * 0.86, c + R * 0.4, c + R * 0.4), fill=light[:3] + (80,))
    mk = Image.new("L", (S, S), 0); ImageDraw.Draw(mk).ellipse((c - R * 0.86, c - R * 0.86, c + R * 0.86, c + R * 0.86), fill=255)
    sh.putalpha(Image.composite(sh.split()[3], Image.new("L", (S, S), 0), mk))
    im.alpha_composite(sh.filter(ImageFilter.GaussianBlur(14)))
    for i in range(96):                                                           # dotted reeded edge
        a = 2 * math.pi * i / 96; x, y = c + R * 0.93 * math.cos(a), c + R * 0.93 * math.sin(a)
        d.ellipse((x - 3.5, y - 3.5, x + 3.5, y + 3.5), fill=mid)
    d.ellipse((c - RI, c - RI, c + RI, c + RI), outline=mid, width=3)               # thin inner ring
    return im

def numeral_coin(m, numeral):
    im = base(m); dark, light = m[2], m[4]
    rl = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    rl = arc(rl, strip(LEGEND, ARABIC, 46, dark), RI * 0.98, 150)
    rl = arc(rl, strip("قروش", ARABIC, 46, dark), RI * 0.98, 60, top=False)
    centred(rl, strip(numeral, ARABIC, 190 if len(numeral) == 1 else 165, dark), c, c - 4)
    im.alpha_composite(emboss(rl, dark, light)); return im

def holed(m):
    im = base(m); dark, mid, light = m[2], m[3], m[4]
    H = S * 0.92 * 0.29 / 2                                                       # hole ~29% of diameter
    rl = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(rl)
    d.ellipse((c - H - 20, c - H - 20, c + H + 20, c + H + 20), outline=dark, width=5)
    centred(rl, strip("٢٥ قرش", ARABIC, 54, dark), c, c - H - 62)
    centred(rl, strip("25 PT.", SLAB, 50, dark, arabic=False), c, c + H + 58)
    im.alpha_composite(emboss(rl, dark, light))
    d = ImageDraw.Draw(im)
    d.ellipse((c - H - 8, c - H - 8, c + H + 8, c + H + 8), fill=INK)              # ink edge of the hole
    d.ellipse((c - H - 1, c - H - 1, c + H + 1, c + H + 1), fill=mid)              # thin grey inner rim
    d.ellipse((c - H + 5, c - H + 5, c + H - 5, c + H - 5), fill=(0, 0, 0, 0))      # see-through hole
    return im

def pyramids(m):
    im = base(m); face, rim, dark, mid, light = m
    d = ImageDraw.Draw(im); g = c + 70                                            # ground line y
    for (x0, x1, top) in ((128, 300, 150), (238, 386, 196), (342, 400, 286)):
        apex = ((x0 + x1) / 2, top)
        d.polygon([(x0, g), apex, ((x0 + x1) / 2, g)], fill=light[:3] + (255,))     # lit face
        d.polygon([((x0 + x1) / 2, g), apex, (x1, g)], fill=mid)                    # shadow face
        d.line([(x0, g), apex, (x1, g)], fill=dark, width=5)
        d.line([apex, ((x0 + x1) / 2, g)], fill=dark, width=3)
    d.rectangle((112, g, 400, g + 9), fill=dark)
    for x, w in ((150, 70), (260, 110), (360, 40)):                               # sand ripples
        d.arc((x - w / 2, g + 22, x + w / 2, g + 44), 200, 340, fill=mid, width=4)
    return im

def minarets(m):
    im = base(m); face, rim, dark, mid, light = m
    d = ImageDraw.Draw(im); g = c + 96
    d.rectangle((150, g - 110, 362, g), fill=light[:3] + (255,), outline=dark, width=5)   # mosque block
    for x in range(160, 360, 22): d.line([(x, g - 110), (x, g - 98)], fill=dark, width=3)  # crenellation
    d.chord((210, g - 175, 302, g - 85), 180, 360, fill=mid, outline=dark, width=5)       # dome
    d.rectangle((236, g - 70, 276, g), fill=dark)                                          # arch door
    d.ellipse((236, g - 90, 276, g - 50), fill=dark)
    for x, top in ((168, g - 250), (344, g - 250), (256, g - 205)):                       # three minarets
        d.rectangle((x - 9, top, x + 9, g - 105), fill=light[:3] + (255,), outline=dark, width=4)
        for y in (top + 50, top + 100):
            d.rectangle((x - 15, y, x + 15, y + 9), fill=mid, outline=dark, width=3)       # balconies
        d.polygon([(x - 10, top), (x, top - 30), (x + 10, top)], fill=dark)                # pointed top
    for x in (172, 200, 312, 340): d.rectangle((x - 6, g - 70, x + 6, g - 40), fill=dark)   # windows
    return im

def save(im, name, size): im.resize(size, Image.LANCZOS).save(os.path.join(OUT, name + ".png"))

save(numeral_coin(BRASS, "٥"), "Coin_Brass5", (256, 256))
save(numeral_coin(SILVER, "١٠"), "Coin_Silver10", (256, 256))
save(holed(SILVER), "Coin_Holed25", (256, 256))
save(pyramids(BRASS), "Coin_BrassPyramids", (256, 256))
save(minarets(SILVER), "Coin_SilverMinarets", (256, 256))

# ---------- the tin 7asala (short, wide milk-powder tin) ----------
# 512 x 352 drawn, saved 256 x 176. The coin slot is centred at (256, 64) of the big canvas,
# i.e. x 50%, 18% from the top: the prefab puts its slot mask there.
W, Ht = 512, 352
X0, X1 = 40, 472; TOP, BOT, RY = 64, 296, 40
BODY, LID, LID_IN = hexc("B9C0C6"), hexc("D6DBDF"), hexc("AEB5BB")
GOLD = hexc("F2B33D")
tin = Image.new("RGBA", (W, Ht), (0, 0, 0, 0)); d = ImageDraw.Draw(tin)
def body_mask(inset=0):
    mk = Image.new("L", (W, Ht), 0); md = ImageDraw.Draw(mk)
    md.rectangle((X0 + inset, TOP, X1 - inset, BOT), fill=255)
    md.ellipse((X0 + inset, BOT - RY + inset, X1 - inset, BOT + RY - inset), fill=255)
    return mk
d.bitmap((0, 0), body_mask(-9), fill=INK)                                   # ink outline
d.ellipse((X0 - 9, TOP - RY - 9, X1 + 9, TOP + RY + 9), fill=INK)
paint = Image.new("RGBA", (W, Ht), BODY); pd = ImageDraw.Draw(paint)
pd.rectangle((X1 - 90, 0, X1 - 40, Ht), fill=hexc("8E979E"))                # shadow strip
pd.rectangle((X1 - 40, 0, X1, Ht), fill=hexc("A3ABB2"))
pd.rectangle((X0 + 46, 0, X0 + 82, Ht), fill=hexc("F7F9FA"))                # white shine strip
pd.rectangle((X0 + 92, 0, X0 + 102, Ht), fill=hexc("E3E7EA"))
def band(y0, y1, fill):                                                     # band that follows the tin's curve
    pd.rectangle((X0, y0, X1, y1), fill=fill)
    pd.ellipse((X0, y1 - RY, X1, y1 + RY), fill=fill)
for y in (102, 270):                                                        # two ribs
    pd.arc((X0, y - RY, X1, y + RY), 0, 180, fill=hexc("7C858C"), width=7)
    pd.arc((X0, y - RY + 8, X1, y + RY + 8), 0, 180, fill=hexc("EEF1F3"), width=4)
lab = Image.new("RGBA", (W, Ht), (0, 0, 0, 0)); ld = ImageDraw.Draw(lab)     # gold label band
ld.rectangle((X0, 136, X1, 232), fill=GOLD); ld.ellipse((X0, 232 - RY, X1, 232 + RY), fill=GOLD)
ld.ellipse((X0, 136 - RY, X1, 136 + RY), fill=(0, 0, 0, 0))
shine = Image.new("RGBA", (W, Ht), (0, 0, 0, 0)); ImageDraw.Draw(shine).rectangle((X0 + 46, 0, X0 + 82, Ht), fill=(255, 240, 200, 110))
lab.alpha_composite(Image.composite(shine, Image.new("RGBA", (W, Ht), (0, 0, 0, 0)), lab.split()[3]))
paint.alpha_composite(lab)
tin.alpha_composite(Image.composite(paint, Image.new("RGBA", (W, Ht), (0, 0, 0, 0)), body_mask()))
d = ImageDraw.Draw(tin)
d.arc((X0, 136 - RY, X1, 136 + RY), 0, 180, fill=INK, width=6)               # label ink edges
d.arc((X0, 232 - RY, X1, 232 + RY), 0, 180, fill=INK, width=6)
d.ellipse((X0, TOP - RY, X1, TOP + RY), fill=LID)                            # lid
d.ellipse((X0 + 30, TOP - RY + 10, X1 - 30, TOP + RY - 10), fill=LID_IN)
d.ellipse((X0 + 40, TOP - RY + 15, X1 - 40, TOP + RY - 13), fill=LID)
d.arc((X0, TOP - RY, X1, TOP + RY), 0, 180, fill=hexc("8E979E"), width=4)
d.rounded_rectangle((256 - 70, TOP - 8, 256 + 70, TOP + 8), radius=8, fill=hexc("2A2724"))   # coin slot
tin.resize((256, 176), Image.LANCZOS).save(os.path.join(OUT, "Hasala.png"))

# ---------- soft coin shadows (white, tinted black in Unity) ----------
# The Shadow image is 10% bigger than the coin, so the hole radius is scaled by 1/1.1 to line up.
def soft_shadow(hole):
    im = Image.new("L", (S, S), 0); d = ImageDraw.Draw(im)
    r = S * 0.40
    d.ellipse((c - r, c - r, c + r, c + r), fill=255)
    if hole:
        h = S * 0.92 * 0.29 / 2 / 1.1
        d.ellipse((c - h, c - h, c + h, c + h), fill=0)
    a = im.filter(ImageFilter.GaussianBlur(S * 0.035))
    out = Image.new("RGBA", (S, S), (255, 255, 255, 0)); out.putalpha(a)
    return out
save(soft_shadow(False), "CoinShadowSoft", (256, 256))
save(soft_shadow(True), "CoinShadowSoftRing", (256, 256))
print("ok")
