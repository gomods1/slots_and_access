using System;
using System.Collections.Generic;
using SlotsAndAccess.Core;
using SlotsAndAccess.Speech;
using UnityEngine;

namespace SlotsAndAccess.Nav
{
    /// <summary>
    /// One handler per screen or mode. The router asks every registered screen <see cref="IsActive"/> each frame
    /// in priority order (overlays first) and runs the first active one. Screens decide activity from game
    /// state, never from hooks alone.
    /// </summary>
    internal abstract class ModScreen
    {
        public readonly Navigator Nav = new Navigator();
        /// <summary>Higher wins. Overlays (pause, dialogs) above full screens.</summary>
        public virtual int Priority => 0;
        public abstract string Id { get; }
        /// <summary>Spoken name of the screen.</summary>
        public abstract string Name { get; }
        public abstract bool IsActive();
        /// <summary>Escape belongs to this screen: the game's pause must not also act on it.</summary>
        public virtual bool OwnsEscape => false;
        /// <summary>The mod drives the UI focus here: the game's own navigation keys (WASD, Space) are switched off.</summary>
        public virtual bool OwnsNavigation => true;

        /// <summary>Help lines for F1 (game keys and mod keys for this screen).</summary>
        public virtual List<string> Help()
        {
            // What is special here first, then the keys that are the same everywhere.
            var l = new List<string>();
            if (Loc.Has("help_" + Id)) l.AddRange(Loc.T("help_" + Id).Split('\n'));
            l.Add(Loc.T("help_nav_generic"));
            return l;
        }

        protected float EnteredAt;
        private bool _announced;
        private bool _back;
        private string _context;
        private static readonly HashSet<string> Hinted = new HashSet<string>();
        /// <summary>What makes this a new visit rather than a return from something opened on top (the day, a shop's stock).
        /// Null: every opening is a new visit.</summary>
        protected virtual string Context => null;
        /// <summary>The item to start on, when it is not the first one.</summary>
        protected virtual string FirstFocus => null;
        /// <summary>Coming back to the same visit (after a skill check, from a dialog) says nothing by itself.</summary>
        protected virtual bool QuietReturn => false;
        /// <summary>A screen that never announces itself (the fight tells itself; the skill check is only heard).</summary>
        protected virtual bool Silent => false;
        /// <summary>Forgets the last visit, so that the next one counts as new.</summary>
        protected void Forget() => _context = null;
        private float _rebuildAt;

        /// <summary>Seconds of input grace after entering, so the key that opened the screen does not act in it.</summary>
        protected virtual float Grace => 0.25f;
        /// <summary>Announce anyway after this long, even if the screen never says it is ready.</summary>
        protected virtual float MaxWait => 3f;
        /// <summary>Rebuild sections this often while active (seconds); 0 = only on enter.</summary>
        protected virtual float RebuildInterval => 0.5f;

        public void Enter()
        {
            EnteredAt = Time.unscaledTime;
            _announced = false;
            string c = null;
            try { c = Context; } catch (Exception ex) { Log.Warn(Id + ".Context: " + ex.Message); }
            _back = c != null && c == _context;
            _context = c;
            Buffers.ClearFocused();
            try { OnEnter(); } catch (Exception ex) { Log.Error(Id + ".OnEnter: " + ex); }
            // Keep focus on the same item when coming back from an overlay (help, settings, pause).
            Rebuild(true);
        }

        public void Exit()
        {
            try { OnExit(); } catch (Exception ex) { Log.Error(Id + ".OnExit: " + ex); }
        }

        public void Update(bool input = true)
        {
            if (!_announced)
            {
                bool ready = false;
                try { ready = ReadyToAnnounce(); } catch (Exception ex) { Log.Warn(Id + ".Ready: " + ex.Message); }
                if (ready || Time.unscaledTime - EnteredAt > MaxWait)
                {
                    _announced = true;
                    Rebuild(_back);
                    if (!_back && FirstFocus != null) Nav.FocusId(FirstFocus);
                    if (!Silent && !(_back && QuietReturn)) Announce();
                    else Nav.FillCurrentBuffer();
                }
            }
            if (RebuildInterval > 0 && Time.unscaledTime >= _rebuildAt) Rebuild(true);

            try { OnUpdate(); } catch (Exception ex) { Log.Error(Id + ".OnUpdate: " + ex); }

            if (!input) return;
            if (Time.unscaledTime - EnteredAt < Grace)
            {
                // Only a repeated Enter or Escape is dangerous right after opening. Somebody who moves knows where they are:
                // the key works at once and ends the grace, so quick typing never loses keys in silence.
                if (Nav.HandleKeys(moveOnly: true)) EnteredAt = Time.unscaledTime - Grace;
                return;
            }
            bool used = false;
            try { used = HandleScreenKeys(); } catch (Exception ex) { Log.Error(Id + ".Keys: " + ex); }
            if (!used) Nav.HandleKeys();
        }

        protected void Rebuild(bool keepFocus)
        {
            _rebuildAt = Time.unscaledTime + RebuildInterval;
            List<NavSection> s = null;
            try { s = BuildSections(); } catch (Exception ex) { Log.Error(Id + ".Build: " + ex); }
            Nav.SetSections(s, keepFocus);
        }

        /// <summary>Forces a rebuild now and speaks the focused item (after an action changed the screen).</summary>
        public void RefreshAndAnnounce()
        {
            Rebuild(true);
            Nav.AnnounceCurrent();
        }

        /// <summary>Screen name, the message it shows (if any), the focused item and a hint (rule 20).</summary>
        protected virtual void Announce()
        {
            var parts = new List<string>();
            parts.Add(Name);
            string msg = null;
            try { if (!_back) msg = Message(); } catch (Exception ex) { Log.Warn(Id + ".Message: " + ex.Message); }
            if (!string.IsNullOrEmpty(msg)) parts.Add(msg);
            string focus = Nav.CurrentLabel();
            if (AnnounceSectionName && !string.IsNullOrEmpty(focus))
            {
                string sec = Nav.CurrentSection?.Name?.Invoke();
                if (!string.IsNullOrEmpty(sec)) focus = sec + ": " + focus;
            }
            if (!string.IsNullOrEmpty(focus)) parts.Add(focus);
            if (ModConfig.Hints && !Hinted.Contains(Id))
            {
                string hint = Hint();
                if (!string.IsNullOrEmpty(hint)) { parts.Add(hint); Hinted.Add(Id); }
            }
            Say.Event(TextClean.Sentences(parts));
            Nav.FillCurrentBuffer();
            Nav.SyncFocus();
        }

        protected virtual bool ReadyToAnnounce() => true;
        /// <summary>Say the focused item's section on opening (when the screen starts inside a named choice).</summary>
        protected virtual bool AnnounceSectionName => false;
        protected virtual void OnEnter() { }
        protected virtual void OnExit() { }
        protected virtual void OnUpdate() { }
        protected virtual string Message() => null;
        protected virtual string Hint() => null;
        protected abstract List<NavSection> BuildSections();
        /// <summary>Screen-specific keys before generic navigation (Escape, page keys...). Return true if used.</summary>
        protected virtual bool HandleScreenKeys() => false;
    }

    /// <summary>Picks the active screen each frame and runs it.</summary>
    internal static class ScreenRouter
    {
        private static readonly List<ModScreen> Screens = new List<ModScreen>();
        public static ModScreen Active { get; private set; }

        public static void Register(ModScreen s)
        {
            Screens.Add(s);
            Screens.Sort((a, b) => b.Priority.CompareTo(a.Priority));
        }

        public static void UpdateNoInput() => Update(false);

        public static void Update() => Update(true);

        private static void Update(bool input)
        {
            ModScreen next = null;
            foreach (var s in Screens)
            {
                bool on = false;
                try { on = s.IsActive(); } catch (Exception ex) { Log.Warn(s.Id + ".IsActive: " + ex.Message); }
                if (on) { next = s; break; }
            }
            if (next != Active)
            {
                Log.Info("Screen: " + (Active?.Id ?? "none") + " -> " + (next?.Id ?? "none"));
                Log.Speech("screen", next?.Id ?? "none");
                Active?.Exit();
                Active = next;
                Active?.Enter();
            }
            Active?.Update(input);
        }

        /// <summary>Forces the active screen to re-enter (re-announce) next frame.</summary>
        public static void Reset()
        {
            Active?.Exit();
            Active = null;
        }
    }
}
