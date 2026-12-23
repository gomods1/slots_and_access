using System;
using System.IO;
using BepInEx.Logging;
using UnityEngine;

namespace SlotsAndAccess.Core
{
    /// <summary>
    /// Mod logging. Everything goes to the BepInEx log. Spoken lines go to SlotsAndAccess-speech.log and events to
    /// SlotsAndAccess-events.log next to the plugin (both overwritten each launch), so a tester or a blind player's
    /// bug report shows exactly what was said, in order.
    /// </summary>
    internal static class Log
    {
        private static ManualLogSource _src;
        private static StreamWriter _speech;
        private static StreamWriter _events;
        private static readonly object Lock = new object();

        public static void Init(ManualLogSource src, string pluginDir)
        {
            _src = src;
            _speech = Open(Path.Combine(pluginDir, "SlotsAndAccess-speech.log"));
            _events = Open(Path.Combine(pluginDir, "SlotsAndAccess-events.log"));
        }

        private static StreamWriter Open(string path)
        {
            try { return new StreamWriter(path, false) { AutoFlush = true }; }
            catch (Exception ex) { Warn("Could not open " + path + ": " + ex.Message); return null; }
        }

        public static void Info(string msg) => _src?.LogInfo(msg);
        // Problems also go to the speech log, in order with what was being said.
        public static void Warn(string msg) { _src?.LogWarning(msg); Speech("warn", msg); }
        public static void Error(string msg) { _src?.LogError(msg); Speech("error", msg); }
        public static void Debug(string msg)
        {
            if (ModConfig.DebugLog) _src?.LogInfo("[dbg] " + msg);
        }

        private static string Stamp()
        {
            int frame = 0;
            try { frame = Time.frameCount; } catch { }
            return DateTime.Now.ToString("HH:mm:ss.fff") + " f" + frame + " ";
        }

        /// <summary>One line per spoken item.</summary>
        public static void Speech(string kind, string text)
        {
            if (_speech == null) return;
            lock (Lock)
            {
                try { _speech.WriteLine(Stamp() + kind + ": " + text); } catch { }
            }
        }

        public static void Event(string text)
        {
            if (_events == null) return;
            lock (Lock)
            {
                try { _events.WriteLine(Stamp() + text); } catch { }
            }
        }

        public static void Close()
        {
            try { _speech?.Dispose(); } catch { }
            try { _events?.Dispose(); } catch { }
            _speech = null;
            _events = null;
        }
    }
}
