using System;
using System.Collections.Generic;
using SlotsAndAccess.Speech;

namespace SlotsAndAccess.Core
{
    /// <summary>
    /// A named list with a review cursor. Index 0 is the top item (the newest event, or a focused thing's name).
    /// Ctrl+Up goes deeper (older events, further detail lines), Ctrl+Down back toward the top. No wrap.
    /// </summary>
    internal sealed class ReviewBuffer
    {
        private readonly List<string> _items = new List<string>();
        private readonly int _max;
        private int _cursor = -1;
        private readonly string _key;

        public string Name => Loc.T(_key);
        public bool FollowLatest;
        /// <summary>Rebuilds content on demand from game state. Returning null marks the buffer unavailable.</summary>
        public Func<List<string>> Refresher;

        public ReviewBuffer(string key, int max = 300)
        {
            _key = key;
            _max = max;
        }

        public int Count => _items.Count;
        public int Cursor => _cursor;

        public void Add(string item)
        {
            if (string.IsNullOrEmpty(item)) return;
            _items.Insert(0, item);
            if (_cursor >= 0) _cursor++;
            while (_items.Count > _max) _items.RemoveAt(_items.Count - 1);
            if (_cursor >= _items.Count) _cursor = _items.Count - 1;
        }

        /// <summary>Replaces the content. The cursor resets only when the content actually changed.</summary>
        public bool SetItems(IList<string> items, int cursorOnChange = -1)
        {
            bool same = items != null && items.Count == _items.Count;
            if (same)
                for (int i = 0; i < items.Count; i++)
                    if (items[i] != _items[i]) { same = false; break; }
            if (same) return false;
            _items.Clear();
            if (items != null)
                foreach (var i in items)
                    if (!string.IsNullOrEmpty(i)) _items.Add(i);
            _cursor = _items.Count == 0 ? -1 : Math.Min(cursorOnChange, _items.Count - 1);
            return true;
        }

        public void Clear()
        {
            _items.Clear();
            _cursor = -1;
        }

        public void Refresh()
        {
            if (Refresher == null) return;
            List<string> content = null;
            try { content = Refresher(); }
            catch (Exception ex) { Log.Warn("Buffer " + Name + " refresh failed: " + ex.Message); }
            SetItems(content ?? new List<string>());
        }

        public void SetCursor(int c) => _cursor = Math.Min(c, _items.Count - 1);

        /// <summary>Ctrl+Up. Returns the item and whether the end was already reached.</summary>
        public string Deeper(out bool atEnd)
        {
            atEnd = false;
            if (_items.Count == 0) return null;
            if (_cursor < _items.Count - 1) _cursor++;
            else atEnd = true;
            return _items[_cursor];
        }

        /// <summary>Ctrl+Down.</summary>
        public string TowardTop(out bool atTop)
        {
            atTop = false;
            if (_items.Count == 0) return null;
            if (_cursor > 0) _cursor--;
            else { _cursor = 0; atTop = true; }
            return _items[_cursor];
        }
    }

    /// <summary>
    /// Review buffers on Ctrl+arrows (Ctrl+Up/Down inside the current buffer, Ctrl+Left/Right switch, skipping
    /// empty ones). Focusing anything makes the Item buffer current, holding that thing only, cursor on its name.
    /// </summary>
    internal static class Buffers
    {
        public static ReviewBuffer Item, Events, Story, Status, Help;
        private static readonly List<ReviewBuffer> All = new List<ReviewBuffer>();
        private static int _current;

        public static void Init()
        {
            Item = new ReviewBuffer("buf_item", 200);
            Events = new ReviewBuffer("buf_events", 300) { FollowLatest = true };
            Story = new ReviewBuffer("buf_story", 400) { FollowLatest = true };
            Status = new ReviewBuffer("buf_status", 80);
            Help = new ReviewBuffer("buf_help", 100);
            All.Clear();
            All.AddRange(new[] { Item, Events, Story, Status, Help });
            _current = 0;
        }

        public static ReviewBuffer Current => All.Count > 0 ? All[_current] : null;

        public static void AddEvent(string t) => Events?.Add(t);
        public static void AddStory(string t) => Story?.Add(t);

        /// <summary>A thing got focus: its buffer becomes current, line 0 its name and summary.</summary>
        public static void SetFocused(string summary, IList<string> details)
        {
            if (Item == null) return;
            var lines = new List<string>();
            if (!string.IsNullOrEmpty(summary)) lines.Add(summary);
            if (details != null) foreach (var d in details) if (!string.IsNullOrEmpty(d)) lines.Add(d);
            Item.SetItems(lines, 0);
            Item.SetCursor(0);
            _current = All.IndexOf(Item);
        }

        /// <summary>On screen change: stale focus details must never be read on the next screen.</summary>
        public static void ClearFocused() => Item?.Clear();

        public static void Deeper()
        {
            var b = Current;
            if (b == null) return;
            if (b.Refresher != null && b.Cursor < 0) b.Refresh();
            string s = b.Deeper(out bool end);
            if (s == null) { Say.Text(Loc.T("buf_empty", b.Name)); return; }
            Say.Text(end ? Loc.T("buf_end", s) : s);
        }

        public static void TowardTop()
        {
            var b = Current;
            if (b == null) return;
            string s = b.TowardTop(out bool top);
            if (s == null) { Say.Text(Loc.T("buf_empty", b.Name)); return; }
            Say.Text(top ? Loc.T("buf_top", s) : s);
        }

        public static void Switch(int dir)
        {
            int n = All.Count;
            for (int step = 1; step <= n; step++)
            {
                int idx = ((_current + dir * step) % n + n) % n;
                var b = All[idx];
                b.Refresh();
                if (b.Count == 0) continue;
                _current = idx;
                b.SetCursor(b == Item ? 0 : -1);
                Say.Text(Loc.T("buf_summary", b.Name, b.Count));
                return;
            }
            Say.Text(Loc.T("buf_all_empty"));
        }

        public static void Show(ReviewBuffer b)
        {
            int i = All.IndexOf(b);
            if (i < 0) return;
            _current = i;
            b.Refresh();
            b.SetCursor(-1);
        }
    }
}
