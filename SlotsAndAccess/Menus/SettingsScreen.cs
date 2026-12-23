using System.Collections.Generic;
using BepInEx.Configuration;
using SlotsAndAccess.Core;
using SlotsAndAccess.Nav;
using SlotsAndAccess.Speech;
using UnityEngine;

namespace SlotsAndAccess.Menus
{
    /// <summary>
    /// The mod's settings (rule 18), opened from an "Accessibility settings" entry the mod adds to the main menu's
    /// button list and to the pause menu (one class in this game). Same navigation as every screen; changes apply and save at once.
    /// </summary>
    internal sealed class SettingsScreen : ModScreen
    {
        public static bool Open;
        public override string Id => "mod_settings";
        public override bool OwnsEscape => true;
        public override int Priority => 100;
        public override string Name => Loc.T("set_title");
        protected override float RebuildInterval => 0f;

        public override bool IsActive() => Open;

        public static NavItem EntryItem() => new NavItem("mod_settings_entry", () => Loc.T("set_entry"))
        {
            Activate = () => { Open = true; return null; },
        };

        private static string OnOff(bool b) => Loc.T(b ? "ui_checked" : "ui_unchecked");

        private static NavItem Toggle(string id, string label, ConfigEntry<bool> e, string help)
        {
            return new NavItem(id, () => Loc.T("ui_checkbox", Loc.T(label), OnOff(e.Value)))
            {
                Activate = () => { e.Value = !e.Value; ModConfig.Save(); return OnOff(e.Value); },
                Details = () => new List<string> { Loc.T(help) },
            };
        }

        private static readonly string[] Langs = { "auto", "en", "de", "fr", "it", "es", "pt-br", "ru", "zh-hans", "ja", "ko" };

        protected override List<NavSection> BuildSections()
        {
            var speech = new NavSection("speech", () => Loc.T("set_sec_speech"));
            speech.Add(Toggle("cinematic", "set_cinematic", ModConfig.CinematicEntry, "set_cinematic_help"));
            speech.Add(Toggle("hints", "set_hints", ModConfig.HintsEntry, "set_hints_help"));
            speech.Add(Toggle("braille", "set_braille", ModConfig.BrailleEntry, "set_braille_help"));
            speech.Add(new NavItem("lang", () => Loc.T("ui_selector", Loc.T("set_language"), LangName(ModConfig.LanguageEntry.Value)))
            {
                Adjust = dir =>
                {
                    int i = System.Array.IndexOf(Langs, ModConfig.LanguageEntry.Value);
                    i = ((i < 0 ? 0 : i) + dir + Langs.Length) % Langs.Length;
                    ModConfig.LanguageEntry.Value = Langs[i];
                    ModConfig.Save();
                    return LangName(Langs[i]);
                },
                Details = () => new List<string> { Loc.T("set_language_help") },
            });
            speech.Add(new NavItem("pace", () => Loc.T("ui_slider", Loc.T("set_pace"), ModConfig.SpeechPaceEntry.Value.ToString("0.0")))
            {
                Adjust = dir =>
                {
                    ModConfig.SpeechPaceEntry.Value = Mathf.Clamp(ModConfig.SpeechPaceEntry.Value + dir * 0.1f, 0.3f, 3f);
                    ModConfig.Save();
                    return ModConfig.SpeechPaceEntry.Value.ToString("0.0");
                },
                Details = () => new List<string> { Loc.T("set_pace_help") },
            });
            var close = new NavSection("close", () => Loc.T("set_sec_close"));
            close.Add(new NavItem("close", () => Loc.T("set_close")) { Activate = () => { Close(); return null; } });
            return new List<NavSection> { speech, close };
        }

        private static string LangName(string code)
        {
            switch (code)
            {
                case "en": return "English";
                case "de": return "Deutsch";
                case "fr": return "Français";
                case "it": return "Italiano";
                case "es": return "Español";
                case "pt-br": return "Português (Brasil)";
                case "ru": return "Русский";
                case "zh-hans": return "简体中文";
                case "ja": return "日本語";
                case "ko": return "한국어";
                default: return Loc.T("set_lang_auto");
            }
        }

        private void Close()
        {
            Open = false;
            Keys.ModalFrame = Time.frameCount;
            Say.Text(Loc.T("set_closed"));
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt) return false;
            if (Keys.Down(KeyCode.Escape) || Keys.Down(KeyCode.Backspace))
            {

                Close();
                return true;
            }
            return false;
        }
    }
}
