"""Makes EnterArrow.png: a white "return" arrow (the Enter key symbol) for the HUD action prompt.
White so Unity can tint it with the Image colour (red on the street-sign diamond).
Run from this folder:  python enter_arrow.py   (needs Pillow)."""
from PIL import Image, ImageDraw

S = 4            # draw 4x bigger, then shrink for smooth edges
SIZE = 128
img = Image.new("RGBA", (SIZE * S, SIZE * S), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
W = 16 * S       # stroke width
white = (255, 255, 255, 255)

# down stroke on the right, then the long stroke to the left (rounded joint)
x_right, y_top, y_mid = 98 * S, 18 * S, 74 * S
x_tip = 22 * S
d.line([(x_right, y_top), (x_right, y_mid)], fill=white, width=W)
d.line([(x_right, y_mid), (x_tip + 26 * S, y_mid)], fill=white, width=W)
r = W // 2
d.ellipse([x_right - r, y_top - r, x_right + r, y_top + r], fill=white)
d.ellipse([x_right - r, y_mid - r, x_right + r, y_mid + r], fill=white)
# arrow head pointing left
d.polygon([(x_tip, y_mid), (x_tip + 36 * S, y_mid - 30 * S), (x_tip + 36 * S, y_mid + 30 * S)], fill=white)

img = img.resize((SIZE, SIZE), Image.LANCZOS)
img.save("../EnterArrow.png")
print("saved EnterArrow.png")
