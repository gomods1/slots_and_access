"""State of the test game's window: minimized, in front, responding. Says nothing about other windows."""
import ctypes, ctypes.wintypes as W, os
u = ctypes.windll.user32; pid = int(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".game_pid")).read()); hs = []
@ctypes.WINFUNCTYPE(W.BOOL, W.HWND, W.LPARAM)
def each(h, _):
    p = W.DWORD(); u.GetWindowThreadProcessId(h, ctypes.byref(p))
    if p.value == pid:
        c = ctypes.create_unicode_buffer(80); u.GetClassNameW(h, c, 80); r = W.RECT(); u.GetWindowRect(h, ctypes.byref(r))
        hs.append((hex(h), c.value, "visible" if u.IsWindowVisible(h) else "hidden", "MINIMIZED" if u.IsIconic(h) else "normal", "IN FRONT" if u.GetForegroundWindow() == h else "behind", "hung" if u.IsHungAppWindow(h) else "responding", (r.left, r.top, r.right, r.bottom)))
    return True
u.EnumWindows(each, 0); print("\n".join(map(str, hs)) or "no windows")
class G(ctypes.Structure): _fields_ = [("cb", W.DWORD), ("flags", W.DWORD), ("a", W.HWND), ("f", W.HWND), ("c", W.HWND), ("m", W.HWND), ("mv", W.HWND), ("cr", W.HWND), ("rc", W.RECT)]
if hs:
    t = u.GetWindowThreadProcessId(int(hs[0][0], 16), None); g = G(); g.cb = ctypes.sizeof(G); u.GetGUIThreadInfo(t, ctypes.byref(g)); print("thread active window", g.a, "focus", g.f, "menu mode flags", g.flags)
