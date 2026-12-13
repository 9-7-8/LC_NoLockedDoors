"""python -I tools/make_icon.py
Draws release/icon.png (256x256) with code alone: an open door with a padlock crossed out."""
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
K = 4
N = 256 * K
s = lambda *v: [x * K for x in v]
im = Image.new("RGB", (N, N), (13, 16, 20))
d = ImageDraw.Draw(im)
for i in range(0, N, 32 * K):
    d.line([(i, 0), (i, N)], fill=(24, 30, 37), width=K)
    d.line([(0, i), (N, i)], fill=(24, 30, 37), width=K)
METAL, DARK, TEAL, RED = (150, 160, 170), (90, 98, 108), (64, 214, 196), (232, 86, 72)
# the door frame and an open door
d.rectangle(s(60, 40, 170, 220), outline=DARK, width=10 * K)
d.polygon([(70 * K, 50 * K), (128 * K, 70 * K), (128 * K, 230 * K), (70 * K, 210 * K)], fill=METAL)
d.ellipse(s(112, 136, 122, 146), fill=DARK)
# light through the doorway
d.rectangle(s(130, 50, 160, 210), fill=TEAL)
# a padlock, crossed out
d.arc(s(168, 96, 212, 140), 180, 360, fill=METAL, width=8 * K)
d.rectangle(s(162, 118, 218, 166), fill=METAL)
d.line(s(156, 90, 226, 176), fill=RED, width=12 * K)
os.makedirs(os.path.join(ROOT, "release"), exist_ok=True)
out = os.path.join(ROOT, "release", "icon.png")
im.resize((256, 256), Image.LANCZOS).save(out)
print("saved", out, os.path.getsize(out), "bytes")
