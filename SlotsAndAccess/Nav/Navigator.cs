using System;
using System.Collections.Generic;
using SlotsAndAccess.Core;
using SlotsAndAccess.Speech;
using UnityEngine;

namespace SlotsAndAccess.Nav
{
    /// <summary>One focusable thing: a button, a toggle, a selector, a line of text.</summary>
    internal sealed class NavItem
    {
        /// <summary>Spoken on focus: name plus the one or two key facts (role and value included).</summary>
        public Func<string> Label;
        /// <summary>Detail lines for the Item buffer (Ctrl+Up after focusing).</summary>
        public Func<List<string>> Details;
        /// <summary>Enter. Return a line to speak, or null to say nothing extra (the action speaks itself).</summary>
        public Func<string> Activate;
        /// <summary>Left/Right on a value control (-1/+1). Return the new value text.</summary>
        public Func<int, string> Adjust;
        /// <summary>Optional: called after focus lands (hover sync, game highlight).</summary>
        public Action OnFocus;
        /// <summary>The game object this item stands for: it gets the game's own focus together with the mod's.</summary>
        public UnityEngine.GameObject Target;
        /// <summary>Stable identity, so a rebuilt list keeps focus on the same thing.</summary>
        public string Id;

        public NavItem(string id, Func<string> label) { Id = id; Label = label; }

        public static NavItem Text(string id, Func<string> text) => new NavItem(id, text);
    }

    internal sealed class NavSection
    {
        public string Id;
        public Func<string> Name;
        public readonly List<NavItem> Items = new List<NavItem>();
        public NavSection(string id, Func<string> name) { Id = id; Name = name; }
        public NavSection Add(NavItem i) { if (i != null) Items.Add(i); return this; }
    }

    /// <summary>
    /// The mod's navigation model, the same on every screen (START_HERE 10.4): Tab/Shift+Tab sections (wrap),
    /// Up/Down items (no wrap), Left/Right adjust a value control (otherwise same as Up/Down), Home/End,
    /// Enter activates, letters jump to the next item starting with that letter (when the screen allows).
    /// A screen supplies its sections through <see cref="SetSections"/>; the navigator keeps focus by Id when
    /// the screen rebuilds them.
    /// </summary>
    internal sealed class Navigator
    {
        private List<NavSection> _sections = new List<NavSection>();
        private int _sec, _item;
        private string _focusedId;
        public bool LetterSearch = true;
        /// <summary>What a key answers while there is nothing to move through (Lang key).</summary>
        public string EmptyKey = "nav_nothing";

        public NavSection CurrentSection => _sec >= 0 && _sec < _sections.Count ? _sections[_sec] : null;
        public NavItem Current
        {
            get
            {
                var s = CurrentSection;
                return s != null && _item >= 0 && _item < s.Items.Count ? s.Items[_item] : null;
            }
        }

        public bool IsEmpty
        {
            get { foreach (var s in _sections) if (s.Items.Count > 0) return false; return true; }
        }

        /// <summary>Replaces the content. Keeps focus on the item with the same Id if it still exists.</summary>
        public void SetSections(List<NavSection> sections, bool keepFocus = true)
        {
            _sections = sections ?? new List<NavSection>();
            _sections.RemoveAll(s => s.Items.Count == 0);
            if (keepFocus && _focusedId != null)
            {
                for (int s = 0; s < _sections.Count; s++)
                    for (int i = 0; i < _sections[s].Items.Count; i++)
                        if (_sections[s].Items[i].Id == _focusedId) { _sec = s; _item = i; return; }
            }
            _sec = 0;
            _item = 0;
            _focusedId = Current?.Id;
        }

        /// <summary>Moves focus to the item with this Id, without speaking.</summary>
        public bool FocusId(string id)
        {
            for (int s = 0; s < _sections.Count; s++)
                for (int i = 0; i < _sections[s].Items.Count; i++)
                    if (_sections[s].Items[i].Id == id) { _sec = s; _item = i; _focusedId = id; return true; }
            return false;
        }

#if DEV
        /// <summary>Tests: focus the first item whose id starts with this, and say it.</summary>
        public bool FocusPrefix(string p)
        {
            foreach (var s in _sections) foreach (var i in s.Items) if (i.Id.StartsWith(p, StringComparison.OrdinalIgnoreCase)) { FocusId(i.Id); AnnounceCurrent(); return true; }
            return false;
        }
#endif

        public void FocusFirst() { _sec = 0; _item = 0; _focusedId = Current?.Id; }

        /// <summary>Moves focus to the first item of the section with this Id.</summary>
        public bool FocusSection(string id)
        {
            for (int s = 0; s < _sections.Count; s++)
                if (_sections[s].Id == id && _sections[s].Items.Count > 0) { _sec = s; _item = 0; _focusedId = Current?.Id; return true; }
            return false;
        }

        /// <summary>Speaks the focused item and fills its buffer.</summary>
        public void AnnounceCurrent(bool withSection = false)
        {
            var it = Current;
            if (it == null) { Say.Text(Loc.T(EmptyKey)); return; }
            string label = SafeLabel(it);
            string text = label;
            if (withSection)
            {
                var s = CurrentSection;
                string name = s?.Name?.Invoke();
                if (!string.IsNullOrEmpty(name)) text = Loc.T(s.Items.Count == 1 ? "nav_section_one" : "nav_section", name, s.Items.Count, label);
            }
            Say.Text(text);
            FillBuffer(it, label);
            Focused(it);
        }

        /// <summary>Focus has landed: the game's highlight goes along.</summary>
        public void SyncFocus() { if (Current != null) Focused(Current); }

        private static void Focused(NavItem it)
        {
            try { if (it.Target != null) Game.G.Select(it.Target); it.OnFocus?.Invoke(); }
            catch (Exception ex) { Log.Warn("OnFocus: " + ex.Message); }
        }

        /// <summary>The summary of the focused item, for screen-open announcements.</summary>
        public string CurrentLabel() => Current == null ? null : SafeLabel(Current);

        public void FillCurrentBuffer()
        {
            var it = Current;
            if (it != null) FillBuffer(it, SafeLabel(it));
        }

        private void FillBuffer(NavItem it, string label)
        {
            List<string> details = null;
            try { details = it.Details?.Invoke(); } catch (Exception ex) { Log.Warn("Details: " + ex.Message); }
            var all = new List<string>();
            if (details != null) foreach (var d in details) if (d != label) all.Add(d);
            var s = CurrentSection;
            if (s != null && s.Items.Count > 1) all.Add(Loc.T("nav_position", _item + 1, s.Items.Count));
            Buffers.SetFocused(label, all);
        }

        private static string SafeLabel(NavItem it)
        {
            try { return it.Label?.Invoke() ?? ""; }
            catch (Exception ex) { Log.Warn("Label: " + ex.Message); return "?"; }
        }

        /// <summary>
        /// Handles the navigation keys. Returns true when a key was used (and claimed). Ctrl+arrows belong to the
        /// review buffers and are never handled here.
        /// </summary>
        public bool HandleKeys(bool moveOnly = false)
        {
            if (Keys.Ctrl || Keys.Alt) return false;
            if (Keys.Down(KeyCode.Tab)) { MoveSection(Keys.Shift ? -1 : 1); return true; }
            if (Keys.Down(KeyCode.DownArrow)) { MoveItem(1); return true; }
            if (Keys.Down(KeyCode.UpArrow)) { MoveItem(-1); return true; }
            if (Keys.Down(KeyCode.RightArrow)) { AdjustOrMove(1); return true; }
            if (Keys.Down(KeyCode.LeftArrow)) { AdjustOrMove(-1); return true; }
            if (Keys.Down(KeyCode.Home)) { Jump(0); return true; }
            if (Keys.Down(KeyCode.End)) { Jump(int.MaxValue); return true; }
            if (moveOnly) return false;
            if (Keys.Submit)
            {

                ActivateCurrent();
                return true;
            }
            if (LetterSearch && !Keys.Shift)
            {
                for (KeyCode k = KeyCode.A; k <= KeyCode.Z; k++)
                {
                    if (!Keys.Down(k)) continue;
                    SearchLetter((char)('a' + (k - KeyCode.A)));
                    return true;
                }
            }
            return false;
        }

        public void ActivateCurrent()
        {
            var it = Current;
            if (it == null) { Say.Text(Loc.T(EmptyKey)); return; }
            if (it.Activate == null)
            {
                // A value control: Enter cycles forward. Plain text: repeat it.
                if (it.Adjust != null) { SpeakAdjust(it, 1); return; }
                Say.Text(SafeLabel(it));
                return;
            }
            string r = null;
            try { r = it.Activate(); }
            catch (Exception ex) { Log.Error("Activate " + it.Id + ": " + ex); }
            if (!string.IsNullOrEmpty(r)) Say.Text(r);
        }

        private void MoveSection(int dir)
        {
            if (_sections.Count == 0) { Say.Text(Loc.T(EmptyKey)); return; }
            _sec = ((_sec + dir) % _sections.Count + _sections.Count) % _sections.Count;
            _item = 0;
            _focusedId = Current?.Id;
            AnnounceCurrent(withSection: true);
        }

        private void MoveItem(int dir)
        {
            var s = CurrentSection;
            if (s == null || s.Items.Count == 0) { Say.Text(Loc.T(EmptyKey)); return; }
            int n = _item + dir;
            if (n < 0 || n >= s.Items.Count)
            {
                Say.Text(Loc.T(n < 0 ? "nav_first" : "nav_last", SafeLabel(Current)));
                FillCurrentBuffer();
                return;
            }
            _item = n;
            _focusedId = Current?.Id;
            AnnounceCurrent();
        }

        private void AdjustOrMove(int dir)
        {
            var it = Current;
            if (it?.Adjust != null) { SpeakAdjust(it, dir); return; }
            MoveItem(dir);
        }

        private void SpeakAdjust(NavItem it, int dir)
        {
            string r = null;
            try { r = it.Adjust(dir); }
            catch (Exception ex) { Log.Error("Adjust " + it.Id + ": " + ex); }
            if (!string.IsNullOrEmpty(r)) Say.Text(r);
            FillCurrentBuffer();
        }

        private void Jump(int idx)
        {
            var s = CurrentSection;
            if (s == null || s.Items.Count == 0) { Say.Text(Loc.T(EmptyKey)); return; }
            _item = Math.Min(idx, s.Items.Count - 1);
            _focusedId = Current?.Id;
            AnnounceCurrent();
        }

        /// <summary>The key that stands for a letter: without its accent, and without case.</summary>
        private static char Plain(char c) => char.ToLowerInvariant(c.ToString().Normalize(System.Text.NormalizationForm.FormD)[0]);

        private void SearchLetter(char c)
        {
            var s = CurrentSection;
            if (s == null || s.Items.Count == 0) return;
            for (int step = 1; step <= s.Items.Count; step++)
            {
                int i = (_item + step) % s.Items.Count;
                string l = SafeLabel(s.Items[i]).TrimStart();
                if (l.Length > 0 && Plain(l[0]) == c)
                {
                    _item = i;
                    _focusedId = Current?.Id;
                    AnnounceCurrent();
                    return;
                }
            }
            Say.Text(Loc.T("nav_no_letter", char.ToUpperInvariant(c)));
        }
    }
}
