using System.Collections.Generic;
using SlotsAndAccess.Core;
using SlotsAndAccess.Nav;
using SlotsAndAccess.Speech;
using UnityEngine;

namespace SlotsAndAccess.Help
{
    /// <summary>
    /// F1: a browsable help list for the active screen (START_HERE 15). Up/Down read one entry at a time;
    /// F1, Escape or Enter close it. While open it owns the keys.
    /// </summary>
    internal static class HelpMode
    {
        public static bool Open { get; private set; }
        private static List<string> _lines = new List<string>();
        private static int _i;

        public static void Toggle()
        {
            if (Open) { Close(); return; }
            var s = ScreenRouter.Active;
            _lines = s != null ? s.Help() : new List<string> { Loc.T("help_nav_generic") };
            _lines.Add(Loc.T("help_global"));
            _i = 0;
            Open = true;
            Buffers.Help.SetItems(_lines);
            Say.Text(Loc.T("help_open", s != null ? s.Name : "") + " " + _lines[0]);
        }

        private static void Close()
        {
            Open = false;
            Keys.ModalFrame = Time.frameCount;
            Say.Text(Loc.T("help_closed"));
        }

        /// <summary>Returns true while help owns the keyboard.</summary>
        public static bool HandleKeys()
        {
            if (!Open) return false;
            if (Keys.Down(KeyCode.Escape) || Keys.Down(KeyCode.Return) || Keys.Down(KeyCode.F1))
            {

                Close();
                return true;
            }
            if (Keys.Down(KeyCode.DownArrow)) { Move(1); }
            else if (Keys.Down(KeyCode.UpArrow)) { Move(-1); }
            else if (Keys.Down(KeyCode.Home)) { _i = 0; Say.Text(_lines[_i]); }
            else if (Keys.Down(KeyCode.End)) { _i = _lines.Count - 1; Say.Text(_lines[_i]); }
            return true;
        }

        private static void Move(int d)
        {
            int n = _i + d;
            if (n < 0 || n >= _lines.Count) { Say.Text(Loc.T(n < 0 ? "nav_first" : "nav_last", _lines[_i])); return; }
            _i = n;
            Say.Text(_lines[_i]);
        }
    }
}
