using BepInEx.Configuration;

namespace SlotsAndAccess.Core
{
    /// <summary>
    /// Mod settings. Stored in BepInEx\config\gomsen.slotsanddaggers.access.cfg, but players change them in the game, from the
    /// mod's settings screen (Menus/SettingsScreen); nothing here is meant to be edited by hand.
    /// </summary>
    internal static class ModConfig
    {
        private static ConfigFile _cfg;

        public static ConfigEntry<bool> DebugLogEntry;
        public static ConfigEntry<bool> DevUnknownBuildEntry;
        public static ConfigEntry<string> SpeechBackendEntry;
        public static ConfigEntry<float> SpeechPaceEntry;
        public static ConfigEntry<bool> BrailleEntry;
        public static ConfigEntry<string> LanguageEntry;
        public static ConfigEntry<bool> CinematicEntry;
        public static ConfigEntry<bool> HintsEntry;

        public static void Init(ConfigFile cfg)
        {
            _cfg = cfg;
            DebugLogEntry = cfg.Bind("Debug", "DebugLog", false, "Verbose mod log.");
            DevUnknownBuildEntry = cfg.Bind("Debug", "SimulateUnknownBuild", false, "Testing only (needs DebugLog): act as if the game build were not the verified one.");
            SpeechBackendEntry = cfg.Bind("Speech", "Backend", "Auto", "Prism backend name, or Auto.");
            SpeechPaceEntry = cfg.Bind("Speech", "PaceFactor", 1.0f, "Estimated speaking time factor, used to pace lines during a fight.");
            BrailleEntry = cfg.Bind("Speech", "Braille", true, "Also send speech to braille where the screen reader supports it.");
            LanguageEntry = cfg.Bind("Speech", "Language", "auto", "Mod language: auto follows the game.");
            CinematicEntry = cfg.Bind("Narration", "Cinematic", true, "Describe scenes, places and enemies, not only the facts.");
            HintsEntry = cfg.Bind("Narration", "Hints", true, "One-line usage hints when a screen opens.");
        }

        public static void Save() => _cfg?.Save();

        public static bool DebugLog => DebugLogEntry?.Value ?? false;
        public static bool DevUnknownBuild => DebugLog && (DevUnknownBuildEntry?.Value ?? false);
        public static string SpeechBackend => SpeechBackendEntry?.Value ?? "Auto";
        public static float SpeechPaceFactor => SpeechPaceEntry?.Value ?? 1f;
        public static bool Braille => BrailleEntry?.Value ?? true;
        public static string LanguageOverride => LanguageEntry?.Value ?? "auto";
        public static bool Cinematic => CinematicEntry?.Value ?? true;
        public static bool Hints => HintsEntry?.Value ?? true;
    }
}
