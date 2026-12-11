"""Soft drop shadow for the tin (Hasala.png): the tin's outline, blurred, white (tinted black in Unity).
The PNG has PAD px of empty room on every side (at 256 px tin width) so the blur is not cut off;
the Shadow image in MoneyHasala is sized to match. Run:  python hasala_shadow.py  (needs Pillow)."""
import os
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(HERE)
PAD = 32
tin = Image.open(os.path.join(OUT, "Hasala.png")).convert("RGBA")
a = tin.getchannel("A").point(lambda v: 255 if v > 8 else 0)
big = Image.new("L", (tin.width + 2 * PAD, tin.height + 2 * PAD), 0)
big.paste(a, (PAD, PAD))
big = big.filter(ImageFilter.MaxFilter(9))      # spread the shape a little so the edge stays dark
big = big.filter(ImageFilter.GaussianBlur(8))
out = Image.new("RGBA", big.size, (255, 255, 255, 0))
out.putalpha(big)
out.save(os.path.join(OUT, "HasalaShadowSoft.png"))
print("saved HasalaShadowSoft.png", out.size)
