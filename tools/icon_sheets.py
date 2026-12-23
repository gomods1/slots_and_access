"""Labelled sheets of the story pictures and of the symbol and power-up icons -> shots/story.png, shots/icons.png"""
from PIL import Image, ImageDraw
def sheet(items, cols, cw, ch, k, out):
    sh = Image.new("RGB", (cw * cols, ch * ((len(items) + cols - 1) // cols)), (200, 170, 110)); d = ImageDraw.Draw(sh)
    for i, (name, sp) in enumerate(items):
        im = Image.open(f"re/sprites/{sp}.png").convert("RGBA"); im = im.resize((im.width * k, im.height * k), Image.NEAREST)
        x, y = (i % cols) * cw, (i // cols) * ch; sh.paste(im, (x + (cw - im.width) // 2, y + 20 + (ch - 20 - im.height) // 2), im); d.text((x + 4, y + 3), f"{name}", fill=(0, 0, 0))
    sh.save(out)
S = "Story Beat "
sheet([(n, S + n) for n in ("King A", "Book Of History A", "Veiled Woman A", "Skull A", "Hand B")], 5, 380, 400, 8, "shots/story.png")
it = []
for l in open("re/dumps/dump_data.txt", encoding="utf-8-sig"):
    f = l.split("\t")
    if f[0] in ("SYMBOL", "POWER"): it.append((f[2], f[5].replace("sprite ", "").strip()))
sheet(it, 9, 205, 205, 6, "shots/icons.png"); print(len(it))
