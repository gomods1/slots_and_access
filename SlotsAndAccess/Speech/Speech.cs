using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using SlotsAndAccess.Core;
using UnityEngine;

namespace SlotsAndAccess.Speech
{
    /// <summary>
    /// The only entry point for speech. Main thread only (Prism backends are not thread safe).
    ///
    /// Say   - focus echoes and on-demand reads. Never interrupts (rule 4).
    /// Event - unsolicited announcements (screen changes, game events, story, cinematic descriptions);
    ///         also recorded in the Events buffer and the events log.
    /// Live  - real-time scavenge speech through a small scheduler: one pending line per channel (newer replaces
    ///         older), a time-to-live so stale lines are dropped instead of spoken late, and pacing so the screen
    ///         reader's own queue stays short.
    /// </summary>
    internal static class Say
    {
        private static PrismSpeech _prism;

        private sealed class Pending
        {
            public string Channel;
            public string Text;
            public int Priority;
            public float Expires;
            public bool Record;
        }

        private static readonly List<Pending> _live = new List<Pending>();
        private static float _busyUntil;
        private static string _last = "";

        public static bool Ready => _prism != null && _prism.Ready;
        public static string BackendName => _prism?.BackendName ?? "";
        /// <summary>The last line handed to the screen reader (repeat key).</summary>
        public static string Last => _last;

        public static void Init(string pluginDir)
        {
            _prism = new PrismSpeech();
            _prism.Initialize(pluginDir, ModConfig.SpeechBackend);
        }

        public static void Shutdown()
        {
            _prism?.Shutdown();
            _prism = null;
        }

        /// <summary>Focus echo or on-demand read.</summary>
        public static void Text(string text)
        {
            text = TextClean.Clean(text);
            if (string.IsNullOrEmpty(text)) return;
            Log.Speech("say", text);
            Output(text);
        }

        /// <summary>Unsolicited announcement, recorded in the Events buffer.</summary>
        public static void Event(string text)
        {
            text = TextClean.Clean(text);
            if (string.IsNullOrEmpty(text)) return;
            Buffers.AddEvent(text);
            Log.Speech("event", text);
            Log.Event(text);
            Output(text);
        }

        /// <summary>A line of dialogue or a description: spoken and kept in the Story buffer.</summary>
        public static void Story(string text)
        {
            text = TextClean.Clean(text);
            if (string.IsNullOrEmpty(text)) return;
            Buffers.AddStory(text);
            Log.Speech("story", text);
            Output(text);
        }

        /// <summary>A line an actor says: shown in braille, kept in the Story buffer and for the repeat key, not spoken.</summary>
        public static void StorySilent(string text)
        {
            text = TextClean.Clean(text);
            if (string.IsNullOrEmpty(text)) return;
            Buffers.AddStory(text);
            Log.Speech("voiced", text);
            _last = text;
            if (ModConfig.Braille) _prism?.Braille(text);
        }

        /// <summary>Several lines spoken one after another, each recorded as an event.</summary>
        public static void Events(IEnumerable<string> lines)
        {
            foreach (var l in lines) Event(l);
        }

        /// <summary>
        /// Real-time speech. channel: a newer line replaces an unsent older one on the same channel.
        /// ttl: seconds before the line is stale and dropped. priority: higher goes first.
        /// </summary>
        public static void Live(string channel, string text, float ttl = 1.5f, int priority = 1, bool record = false)
        {
            text = TextClean.Clean(text);
            if (string.IsNullOrEmpty(text)) return;
            float now = Time.unscaledTime;
            for (int i = 0; i < _live.Count; i++)
            {
                if (_live[i].Channel == channel) { _live.RemoveAt(i); break; }
            }
            _live.Add(new Pending { Channel = channel, Text = text, Priority = priority, Expires = now + ttl, Record = record });
        }

        public static void ClearLive() => _live.Clear();
        /// <summary>Drops a pending line whose reason is gone (the thing is no longer in reach).</summary>
        public static void DropLive(string channel) => _live.RemoveAll(p => p.Channel == channel);

        /// <summary>Stops the screen reader. Only ever called by an explicit player key (silence).</summary>
        public static void Silence()
        {
            _live.Clear();
            _prism?.Stop();
        }

        /// <summary>Called every frame from the controller.</summary>
        public static void Tick()
        {
            _prism?.Poll();
            if (_live.Count == 0) return;
            float now = Time.unscaledTime;
            _live.RemoveAll(p => p.Expires < now);
            if (_live.Count == 0) return;
            // Urgent lines (seconds, what was grabbed) do not wait for the pacing of a longer one.
            if (now < _busyUntil && !_live.Exists(p => p.Priority >= 8)) return;
            Pending best = null;
            foreach (var p in _live)
                if (best == null || p.Priority > best.Priority) best = p;
            _live.Remove(best);
            if (best.Record) { Buffers.AddEvent(best.Text); Log.Event(best.Text); }
            Log.Speech("live", best.Text);
            Output(best.Text);
            // Rough speaking time at a fast screen reader rate, so the reader's own queue stays short.
            _busyUntil = now + 0.15f + best.Text.Length * 0.04f * ModConfig.SpeechPaceFactor;
        }

        private static void Output(string text)
        {
            _last = text;
            if (_prism == null) return;
            try { _prism.Speak(text, interrupt: false, braille: ModConfig.Braille); }
            catch (Exception ex) { Log.Warn("Speak failed: " + ex.Message); }
        }
    }

    /// <summary>Single cleanup pipeline for every spoken string.</summary>
    internal static class TextClean
    {
        /// <summary>Joins parts as sentences: a period only where the part does not already end in punctuation.</summary>
        public static string Sentences(IList<string> parts)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var raw in parts)
            {
                string p = raw?.Trim();
                if (string.IsNullOrEmpty(p)) continue;
                if (sb.Length > 0)
                {
                    char last = sb[sb.Length - 1];
                    if ("。！？：；，、".IndexOf(last) < 0) sb.Append(".!?:;,…".IndexOf(last) >= 0 ? " " : Loc.FullWidth ? "。" : ". ");
                    // A new sentence starts with a capital (descriptions are written as phrases).
                    if (".!?…".IndexOf(last) >= 0 || ".!?:;,…".IndexOf(last) < 0) p = char.ToUpper(p[0], Loc.Culture) + p.Substring(1);
                }
                else p = char.ToUpper(p[0], Loc.Culture) + p.Substring(1);
                sb.Append(p);
            }
            return sb.ToString();
        }

        /// <summary>A label the game writes in capitals ("LIVE"), as a word.</summary>
        public static string Soft(string s)
        {
            s = Clean(s);
            if (string.IsNullOrEmpty(s) || s.Length < 2 || s != s.ToUpper(Loc.Culture) || s == s.ToLower(Loc.Culture)) return s;
            return s.Substring(0, 1) + s.Substring(1).ToLower(Loc.Culture);
        }

        /// <summary>The printed lines of a text, without the signs that only draw a list.</summary>
        public static List<string> Lines(string s)
        {
            var l = new List<string>();
            foreach (var raw in (s ?? "").Replace("\\n", "\n").Split('\n', '\r'))
            {
                string t = Clean(raw)?.TrimStart('*', '-', '\u2022', ' ');
                if (!string.IsNullOrEmpty(t)) l.Add(t);
            }
            return l;
        }

        private static readonly Regex Breaks = new Regex("<br\\s*/?>", RegexOptions.IgnoreCase);
        private static readonly Regex Tags = new Regex("<[^>]*>|\\[/?(color|b|i|u|size)[^\\]]*\\]", RegexOptions.IgnoreCase);
        /// <summary>A space before a comma or full stop, left by removed markup. Only before a space or the end, so ;) and ... stay as they are.</summary>
        private static readonly Regex LooseMark = new Regex(" +([,;:.])(?=\\s|$)");
        private static readonly Regex Spaces = new Regex("[ \\t\\u00A0]+");
        /// <summary>*sigh* before a sentence: what the speaker does, so a pause follows.</summary>
        private static readonly Regex Aside = new Regex("^\\*([^*.!?]+)\\*\\s+(?=[\\p{Lu}\u00bf\u00a1.\u2026])");
        /// <summary>*stressed words*: the signs would be read as "star".</summary>
        private static readonly Regex Emphasis = new Regex("\\*+(?=[^\\s*])([^*\\n]+?)(?<=[^\\s*])\\*+");
        /// <summary>The star that opens a line of a list, not one that opens a stressed word.</summary>
        private static readonly Regex Bullet = new Regex("^[ \\t]*\\*(?:[ \\t]+|(?![^*\\n]*\\*))", RegexOptions.Multiline);
        /// <summary>A star without its partner, a slip in some translations.</summary>
        private static readonly Regex LooseStar = new Regex("(?<=\\w)\\*(?![\\w*])|(?<![\\w*])\\*(?=\\w)");
        private static readonly Regex Placeholders = new Regex("\\{\\d+\\}");

        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            s = Breaks.Replace(s, " ").Replace("_x000D_", " ");  // a line end from a spreadsheet, left in some Japanese texts
            s = Tags.Replace(s, "");
            s = Bullet.Replace(s.Replace("\\n", "\n"), "");
            s = s.Replace('\n', ' ').Replace('\r', ' ');
            s = Placeholders.Replace(s, "");
            s = Aside.Replace(s, "$1. ");
            s = LooseStar.Replace(Emphasis.Replace(s, "$1"), "");
            s = Spaces.Replace(s, " ").Trim();
            s = LooseMark.Replace(s, "$1");
            return s;
        }
    }
}
