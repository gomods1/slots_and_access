"""Every text key the code asks for exists in en.txt, every key in en.txt is used, and every enemy, item, level and story
picture of the game (re/dumps/dump_data.txt) has its description. usage: python tools/check_keys.py"""
import re, glob, sys
R = "SlotsAndAccess/"; en = {l.split("=", 1)[0].strip() for l in open(R + "Lang/en.txt", encoding="utf-8") if "=" in l and not l.startswith("#")}
src = "\n".join(open(f, encoding="utf-8").read() for f in glob.glob(R + "**/*.cs", recursive=True) if "obj" not in f.replace("\\", "/").split("/"))
used = set()
for m in re.finditer(r'Loc\.(?:T|N|G|Has)\(([^;]*?)\)', src): used |= set(re.findall(r'"([a-z]\w+)"', m.group(1)))
used |= set(re.findall(r'Toggle\("\w+", "(\w+)", [\w.]+, "(\w+)"\)', src) and [x for t in re.findall(r'Toggle\("\w+", "(\w+)", [\w.]+, "(\w+)"\)', src) for x in t])
used |= {x for t in re.findall(r'new ReviewBuffer\("(\w+)"', src) for x in [t]} | set(re.findall(r'EmptyKey = "(\w+)"', src))
used |= {"help_" + i for i in re.findall(r'string Id => "(\w+)"', src) if "help_" + i in en} | {"scene_" + x for x in re.findall(r'Describe\.Scene\("(\w+)"\)', src)}
need = set(); key = lambda s: "".join(c if c.isalnum() else "_" for c in s.lower()).strip("_")
for l in open("re/dumps/dump_data.txt", encoding="utf-8-sig"):
    f = l.rstrip("\n").split("\t")
    if f[0] == "ENEMY": need.add("enemy_" + key(f[4][7:]).replace("encounters_", ""))
    if f[0] in ("SYMBOL", "POWER"): need.add("look_" + key(f[5][7:]))
    if f[0] == "LEVEL" and f[5] != "story none": need.add("story_" + key(re.search(r"(Story Beat [A-Z][\w ]+ [AB]) x\d", f[5]).group(1).split("Story Beat ")[-1]))
need |= {"place_%d" % i for i in range(10)} | {"place_arena"}
miss = sorted(k for k in used | need if k not in en and k != "help_"); idle = sorted(k for k in en if k not in used | need and not k.endswith("_1"))
print("used", len(used), "pictures", len(need), "| missing:", miss, "| not used:", idle); sys.exit(1 if miss else 0)
