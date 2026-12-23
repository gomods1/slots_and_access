"""Send keys to Slots and Daggers by scancode, only when its window is in front.
Stops when the game is not in front. --take brings it to the front first.
usage: keys.py KEY[:holdms] [KEY ...]   chord: a+b; keys: enter esc up down left right space lctrl rctrl a..z 0..9 f1..f12, wait:ms"""
import sys, time, ctypes, ctypes.wintypes as W
import os
u = ctypes.windll.user32
SC = {'esc': 0x01, 'enter': 0x1C, 'space': 0x39, 'lctrl': 0x1D, 'rctrl': (0x1D, True), 'up': (0x48, True), 'down': (0x50, True),
      'left': (0x4B, True), 'right': (0x4D, True), 'tab': 0x0F, 'backspace': 0x0E, 'lshift': 0x2A, 'shift': 0x2A, 'ctrl': 0x1D, 'rshift': 0x36, 'lalt': 0x38, 'home': (0x47, True), 'end': (0x4F, True), 'pgup': (0x49, True), 'pgdn': (0x51, True), 'f1': 0x3B}
for i, c in enumerate('1234567890'): SC[c] = 0x02 + i
for row, start in (('qwertyuiop', 0x10), ('asdfghjkl', 0x1E), ('zxcvbnm', 0x2C)):
    for i, c in enumerate(row): SC[c] = start + i
for i in range(10): SC['f%d' % (i + 1)] = 0x3B + i
SC['f11'] = 0x57; SC['f12'] = 0x58
class KI(ctypes.Structure): _fields_ = [('wVk', W.WORD), ('wScan', W.WORD), ('dwFlags', W.DWORD), ('time', W.DWORD), ('dwExtraInfo', ctypes.c_size_t)]
class INP(ctypes.Structure):
    class U(ctypes.Union): _fields_ = [('ki', KI), ('pad', ctypes.c_byte * 32)]
    _anonymous_ = ('u',); _fields_ = [('type', W.DWORD), ('u', U)]
def send(sc, up):
    ext = isinstance(sc, tuple); code = sc[0] if ext else sc
    i = INP(); i.type = 1; i.ki = KI(0, code, 0x8 | (0x2 if up else 0) | (0x1 if ext else 0), 0, 0)
    u.SendInput(1, ctypes.byref(i), ctypes.sizeof(i))
def window():
    """The window of the test game started by launch.ps1 (tools/.game_pid), never another one."""
    pid = int(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".game_pid")).read()); found = []
    @ctypes.WINFUNCTYPE(W.BOOL, W.HWND, W.LPARAM)
    def each(h, _):
        p = W.DWORD(); u.GetWindowThreadProcessId(h, ctypes.byref(p))
        if p.value == pid and u.IsWindowVisible(h): found.append(h)
        return True
    u.EnumWindows(each, 0); return found[0] if found else None
def front():
    h = window()
    if not h: sys.exit("no game window")
    if u.IsIconic(h): u.ShowWindow(h, 9); time.sleep(1.5)
    for attempt in range(3):
        if u.GetForegroundWindow() == h: return
        for up in (0, 2):  # a synthetic Alt press lets this process take the foreground
            i = INP(); i.type = 1; i.ki = KI(0x12, 0, up, 0, 0); u.SendInput(1, ctypes.byref(i), ctypes.sizeof(i))
        u.SetForegroundWindow(h); time.sleep(0.4)
    if u.GetForegroundWindow() != h: sys.exit("could not bring game to front")
def stop(why, code): print("STOPPED: " + why, file=sys.stderr); sys.exit(code)
before = u.GetForegroundWindow()
if "--take" in sys.argv: front()
for k in [a for a in sys.argv[1:] if not a.startswith("--")]:
    if k.startswith('wait:'): time.sleep(int(k[5:]) / 1000); continue
    if u.GetForegroundWindow() != window(): stop("the game is not in front (before %s)" % k, 3)
    name, _, hold = k.partition(':'); hold = int(hold or 80)
    names = name.split('+')
    for n in names: send(SC[n], False)
    time.sleep(hold / 1000)
    for n in reversed(names): send(SC[n], True)
    time.sleep(0.25)
    print('sent', k)
if "--take" in sys.argv and before: u.SetForegroundWindow(before)  # give the keyboard back
