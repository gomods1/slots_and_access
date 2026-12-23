"""Drive the running dev build without window focus and print what it said.
usage: python tools/dev.py "key down" "key enter" "screen options" ...   (commands: SlotsAndAccess/Core/Dev.cs)
Options: --timeout S (default 45). Exit 1 when the game did not finish in time."""
import sys, os, time, uuid
D = r"C:/Program Files (x86)/Steam/steamapps/common/Slots and Daggers/BepInEx/plugins/SlotsAndAccess"
sys.stdout.reconfigure(encoding="utf-8")
args = sys.argv[1:]; limit = 45.0
if "--timeout" in args: i = args.index("--timeout"); limit = float(args[i + 1]); del args[i:i + 2]
log, cmd, done = (os.path.join(D, f) for f in ("SlotsAndAccess-speech.log", "dev-cmd.txt", "dev-done.txt"))
start = os.path.getsize(log); me = uuid.uuid4().hex
with open(cmd + ".tmp", "w", encoding="utf-8", newline="\n") as f: f.write("\n".join([me] + args) + "\n")
os.replace(cmd + ".tmp", cmd)
end = time.time() + limit; ok = False
while time.time() < end:
    try: ok = open(done).read() == me
    except OSError: pass
    if ok: break
    time.sleep(0.05)
time.sleep(0.15)
with open(log, "rb") as f: f.seek(start); print(f.read().decode("utf-8", "replace").rstrip())
if not ok: print("NOT FINISHED after %g s" % limit); sys.exit(1)
