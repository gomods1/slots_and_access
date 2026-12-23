"""Contact sheet of shots/shot_<name>.png. usage: sheet.py OUT COLS SCALE NAME [NAME ...]"""
import sys
from PIL import Image
out, cols, sc, names = sys.argv[1], int(sys.argv[2]), float(sys.argv[3]), sys.argv[4:]
ims = [Image.open(f"shots/shot_{n}.png").convert("RGB") for n in names]; w, h = ims[0].size; w, h = int(w * sc), int(h * sc)
rows = (len(ims) + cols - 1) // cols; sh = Image.new("RGB", (w * cols, h * rows))
for i, im in enumerate(ims): sh.paste(im.resize((w, h)), ((i % cols) * w, (i // cols) * h))
sh.save(out)
