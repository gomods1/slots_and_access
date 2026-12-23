using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using SlotsAndAccess.Core;
using SlotsAndAccess.Speech;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;

namespace SlotsAndAccess.Game
{
    /// <summary>Small typed accessors over the game: names in the player's language, numbers as the game shows them, focus and press.</summary>
    internal static class G
    {
        public static GameState State => Main.GameManager != null ? Main.GameManager.CurrentGameState : GameState.NoState;
        /// <summary>A menu of the game is open over everything (the start menu, pause, settings...).</summary>
        public static bool MenuOpen => Main.UIManager != null && Main.UIManager.currentScreen != null;
        public static bool Playing => Main.GameManager != null && !Main.GameManager.GamePaused && !MenuOpen;

        public static string Term(LocalizedString s)
        {
            try { return s == null || s.IsEmpty ? "" : TextClean.Clean(s.GetLocalizedString()); }
            catch (Exception ex) { Log.Warn("Term: " + ex.Message); return ""; }
        }

        /// <summary>A text of the game's string table by its key ("UI/Settings/Title Settings"), or null.</summary>
        public static string Table(string key)
        {
            try
            {
                var e = UnityEngine.Localization.Settings.LocalizationSettings.StringDatabase.GetTable("ST All")?.GetEntry(key);
                string s = e == null ? null : TextClean.Clean(e.GetLocalizedString());
                return string.IsNullOrEmpty(s) ? null : s;
            }
            catch (Exception ex) { Log.Warn("Table " + key + ": " + ex.Message); return null; }
        }

        public static string Name(SlotSymbol s) => s == null ? "" : Or(Term(s.displayNameLocalized), s.DisplayName);
        public static string Name(PowerUp p) => p == null ? "" : Or(Term(p.displayNameLocalized), p.displayName);
        public static string Name(Encounter e) => e == null ? "" : Or(Term(e.displayNameLocalized), e.displayName);
        public static string Name(Level l) => l == null ? "" : Or(Term(l.displayNameLocalized), l.displayName);
        private static string Or(string a, string b) => string.IsNullOrEmpty(a) ? b ?? "" : a;

        /// <summary>A message used inside a sentence: without its exclamation mark, and small except in German.</summary>
        public static string Low(string s)
        {
            s = (s ?? "").TrimEnd('!', '.');
            return s.Length == 0 || Loc.LangCode == "de" ? s : char.ToLower(s[0], Loc.Culture) + s.Substring(1);
        }

        /// <summary>The enemy's numbers are rounded up on its bar, the player's rounded down.</summary>
        public static int Up(float v) => Mathf.CeilToInt(v);
        public static int Floor(float v) => Mathf.FloorToInt(v + 0.0001f);

        /// <summary>The lines of a description, without markup or empty lines.</summary>
        public static List<string> Lines(string text) => TextClean.Lines(text);

        public static Encounter Enemy => Main.EncounterManager != null ? Main.EncounterManager.CurrentEncounter : null;

        /// <summary>Gives the game's own focus to an object: its highlight, sound and description follow. What the game then
        /// prints about it is not a message, because the mod reads the thing itself.</summary>
        public static void Select(GameObject go)
        {
            var es = EventSystem.current;
            if (es == null || go == null || es.currentSelectedGameObject == go) return;
            Messages.Quiet++;
            try { es.SetSelectedGameObject(go); }
            catch (Exception ex) { Log.Warn("Select " + go.name + ": " + ex.Message); }
            finally { Messages.Quiet--; }
        }

        /// <summary>Presses an object the way the keyboard does in the game itself.</summary>
        public static void Submit(GameObject go)
        {
            if (go == null) return;
            Select(go);
            ExecuteEvents.Execute(go, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
        }

        /// <summary>Whether a printed text comes from a text of the game with its {value} filled in.</summary>
        public static bool Matches(LocalizedString template, string text)
        {
            string t = Term2(template);
            if (string.IsNullOrEmpty(t)) return false;
            string rx = Regex.Escape(TextClean.Clean(t)).Replace("\\{value}", ".*").Replace("\\{value\\}", ".*");
            return Regex.IsMatch(text, "^" + rx + "$", RegexOptions.IgnoreCase);
        }

        private static string Term2(LocalizedString s) { try { return s == null || s.IsEmpty ? "" : s.GetLocalizedString(); } catch { return ""; } }
    }
}
