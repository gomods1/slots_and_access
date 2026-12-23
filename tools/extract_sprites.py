"""Export every Sprite of the game's data files to re/sprites/ (reference for descriptions; never shipped).
usage: python tools/extract_sprites.py"""
import UnityPy, os, re, sys, collections
D = r"C:/Program Files (x86)/Steam/steamapps/common/Slots and Daggers/Slots and Daggers_Data"
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "re", "sprites"); os.makedirs(OUT, exist_ok=True)
n = 0; bad = 0; idx = open(os.path.join(OUT, "_index.tsv"), "w", encoding="utf-8")
for f in ("sharedassets0.assets", "resources.assets", "globalgamemanagers.assets"):
    env = UnityPy.load(os.path.join(D, f)); c = collections.Counter(o.type.name for o in env.objects); print(f, c.most_common(14))
    for o in env.objects:
        if o.type.name != "Sprite": continue
        try:
            s = o.read(); img = s.image; name = re.sub(r"[^\w\-. ()]", "_", s.m_Name)
            p = os.path.join(OUT, name + ".png"); k = 1
            while os.path.exists(p) and k < 50 and False: k += 1
            img.save(p); n += 1; idx.write(f"{f}\t{o.path_id}\t{s.m_Name}\t{img.size[0]}x{img.size[1]}\n")
        except Exception as e: bad += 1; print("bad", o.path_id, e) if bad < 5 else None
print(n, "sprites", bad, "failed")
