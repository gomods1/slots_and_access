"""Labelled sheets of the enemy sprites (re/sprites) with their names from re/dumps/dump_data.txt -> shots/enemies_<n>.png"""
import re
from PIL import Image, ImageDraw
rows = []; seen = set()
for l in open("re/dumps/dump_data.txt", encoding="utf-8-sig"):
    f = l.rstrip("\n").split("\t")
    if f[0] == "ENEMY":
        sp = f[4].replace("sprite ", "")
        if sp not in seen: seen.add(sp); rows.append((f[3], sp))
per, cols, cw, ch = 12, 4, 480, 380
for n in range(0, len(rows), per):
    part = rows[n:n + per]; sh = Image.new("RGB", (cw * cols, ch * ((len(part) + cols - 1) // cols)), (200, 170, 110)); d = ImageDraw.Draw(sh)
    for i, (name, sp) in enumerate(part):
        im = Image.open(f"re/sprites/{sp}.png").convert("RGBA"); k = min(4, (cw - 10) / im.width, (ch - 30) / im.height); im = im.resize((int(im.width * k), int(im.height * k)), Image.NEAREST)
        x, y = (i % cols) * cw, (i // cols) * ch; sh.paste(im, (x + (cw - im.width) // 2, y + 24 + (ch - 24 - im.height) // 2), im); d.text((x + 6, y + 4), f"{name} [{sp}]", fill=(0, 0, 0))
    sh.save(f"shots/enemies_{n // per}.png")
print(len(rows), "enemies")
