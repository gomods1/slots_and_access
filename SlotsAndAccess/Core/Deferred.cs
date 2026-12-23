using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotsAndAccess.Core
{
    /// <summary>Speech or actions scheduled a little later (values the game updates on later frames; clicks
    /// that must not see the key that triggered them).</summary>
    internal static class Deferred
    {
        private struct Job { public float At; public int Frame; public Func<string> Text; public Action Act; }
        private static readonly List<Job> Jobs = new List<Job>();

        public static void Say(Func<string> text, float delay) => Jobs.Add(new Job { At = Time.unscaledTime + delay, Frame = Time.frameCount, Text = text });

        /// <summary>Runs an action on a later frame (at least one frame after this one), optionally after a delay.</summary>
        public static void Run(Action act, float delay = 0f) => Jobs.Add(new Job { At = Time.unscaledTime + delay, Frame = Time.frameCount, Act = act });

        /// <summary>Says value() once it differs from <paramref name="old"/> (the game updates some labels after an
        /// animation), or whatever it is after <paramref name="timeout"/> seconds.</summary>
        public static void SayWhenChanged(Func<string> value, string old, float timeout = 1.5f)
        {
            float end = Time.unscaledTime + timeout;
            Action poll = null;
            poll = () =>
            {
                string now = null;
                try { now = value(); } catch { }
                if (now != old || Time.unscaledTime >= end) { if (!string.IsNullOrEmpty(now)) Speech.Say.Text(now); }
                else Run(poll, 0.05f);
            };
            Run(poll, 0.05f);
        }

        public static void Tick()
        {
            for (int i = Jobs.Count - 1; i >= 0; i--)
            {
                if (Time.unscaledTime < Jobs[i].At || Time.frameCount <= Jobs[i].Frame) continue;
                var j = Jobs[i];
                Jobs.RemoveAt(i);
                try
                {
                    if (j.Act != null) j.Act();
                    else Speech.Say.Text(j.Text());
                }
                catch (Exception ex) { Log.Warn("Deferred: " + ex.Message); }
            }
        }
    }
}
