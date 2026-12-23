"""Add or replace mod strings in SlotsAndAccess/Lang/{en,es}.txt.
usage: python tools/addstr.py key "English text" "Spanish text" [key en es ...]"""
import sys, os
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "SlotsAndAccess", "Lang")
args = sys.argv[1:]
assert len(args) % 3 == 0, "triples: key en es"
for i in range(0, len(args), 3):
    key, texts = args[i], {"en": args[i + 1], "es": args[i + 2]}
    for lang, text in texts.items():
        p = os.path.join(root, lang + ".txt")
        lines = open(p, encoding="utf-8").read().rstrip("\n").split("\n")
        idx = next((j for j, l in enumerate(lines) if l.split("=")[0].strip() == key and not l.startswith("#")), None)
        line = f"{key} = {text}"
        if idx is None: lines.append(line)
        else: lines[idx] = line
        open(p, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")
    print("set", key)
