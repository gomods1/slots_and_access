"""Export the game's string tables (Unity Localization bundles) to re/loc/<lang>.tsv: key id, key name, text.
usage: python tools/extract_loc.py"""
import UnityPy, glob, os, re, sys
G = r"C:/Program Files (x86)/Steam/steamapps/common/Slots and Daggers/Slots and Daggers_Data/StreamingAssets/aa/StandaloneWindows64"
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "re", "loc")
os.makedirs(OUT, exist_ok=True)
keys = {}
for f in glob.glob(G + "/*.bundle"):
    if "string-tables" in f: continue
    try: env = UnityPy.load(f)
    except Exception as e: print("skip", os.path.basename(f), e); continue
    for o in env.objects:
        if o.type.name != "MonoBehaviour": continue
        try: t = o.read_typetree()
        except Exception: continue
        if "m_Entries" in t and "m_TableCollectionName" in t:
            for e in t["m_Entries"]: keys[e["m_Id"]] = (t["m_TableCollectionName"], e["m_Key"])
print("shared keys", len(keys))
for f in sorted(glob.glob(G + "/localization-string-tables-*.bundle")):
    env = UnityPy.load(f); rows = []; code = None
    for o in env.objects:
        if o.type.name != "MonoBehaviour": continue
        t = o.read_typetree()
        if "m_TableData" in t:
            code = t["m_LocaleId"]["m_Code"]
            for e in t["m_TableData"]:
                tab, k = keys.get(e["m_Id"], ("?", str(e["m_Id"]))); rows.append((tab, k, e["m_Localized"].replace("\n", "\\n")))
    rows.sort()
    with open(os.path.join(OUT, code + ".tsv"), "w", encoding="utf-8", newline="\n") as h:
        for r in rows: h.write("\t".join(r) + "\n")
    print(code, len(rows))
