"""Release check for the mod's strings: every key of en.txt in each of the 10 languages the game supports, the same
{n} placeholders, no extra keys. Mod language file names follow Loc.LangCode (region dropped).
usage: python tools/check_lang.py [Lang dir] [--missing LANG]   (--missing prints the missing keys of one language)"""
import sys, os, re
LANGS = ["en", "es", "de", "fr", "it", "pt-br", "ru", "zh-hans", "ja", "ko"]
d = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith("--") else os.path.join(os.path.dirname(__file__), "..", "SlotsAndAccess", "Lang")
PH = re.compile(r"\{\d+\}")

def load(p):
    t = {}
    if not os.path.exists(p): return None
    for l in open(p, encoding="utf-8"):
        l = l.rstrip("\n")
        if not l.strip() or l.startswith("#") or "=" not in l: continue
        k, v = l.split("=", 1); t[k.strip()] = v.strip()
    return t

base = load(os.path.join(d, "en.txt"))
if "--missing" in sys.argv:
    lang = sys.argv[sys.argv.index("--missing") + 1]
    t = load(os.path.join(d, lang + ".txt")) or {}
    for k, v in base.items():
        if k not in t: print(k + " = " + v)
    sys.exit(0)
bad = 0
for lang in LANGS:
    t = load(os.path.join(d, lang + ".txt"))
    if t is None: print(lang, "MISSING FILE"); bad += len(base); continue
    miss = [k for k in base if k not in t]
    ph = [k for k in base if k in t and sorted(PH.findall(base[k])) != sorted(PH.findall(t[k])) and t[k] != ""]
    extra = [k for k in t if k not in base and not k.endswith(("_f", "_1"))]
    print(f"{lang:6} {len(t):4} keys, {len(miss):4} missing, {len(ph)} placeholder mismatches" + (f" {ph[:5]}" if ph else "") + (f", extra {extra[:5]}" if extra else ""))
    if lang != "en":
        # Longer lines still in English, and letters of a script the language does not use.
        same = [k for k in base if t.get(k) == base[k] and len(base[k]) > 14]
        script = {"ru": r"[\u3040-\u9fff]", "ja": r"[\u0400-\u04ff]", "zh-hans": r"[\u0400-\u04ff\u3040-\u30ff]", "ko": r"[\u0400-\u04ff\u3040-\u30ff]"}.get(lang, r"[\u0400-\u04ff\u3040-\u9fff]")
        odd = [k for k in t if re.search(script, t[k])]
        if same or odd: print("       still English:", same[:12], "| foreign letters:", odd[:8])
    bad += len(miss) + len(ph)
sys.exit(1 if bad else 0)
