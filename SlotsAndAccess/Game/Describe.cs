using System.Collections.Generic;
using System.IO;
using System.Text;
using SlotsAndAccess.Core;
using UnityEngine;

namespace SlotsAndAccess.Game
{
    /// <summary>
    /// What the game's pictures show, in the mod's words (Lang keys enemy_, place_, story_, look_ and scene_). Written from the
    /// art itself; NARRATION.md lists the source of each. First meetings are remembered across sessions, so an enemy is
    /// described when it is new and only named afterwards; its description stays in its details.
    /// </summary>
    internal static class Describe
    {
        private static HashSet<string> _seen;
        private static string SeenFile => Path.Combine(BepInEx.Paths.ConfigPath, "SlotsAndAccess.seen.txt");

        private static string Key(string sprite)
        {
            var sb = new StringBuilder();
            foreach (char c in sprite.Replace("(Clone)", "").ToLowerInvariant()) sb.Append(char.IsLetterOrDigit(c) ? c : '_');
            return sb.ToString().Trim('_');
        }

        private static string Get(string key)
        {
            if (!ModConfig.Cinematic) return null;
            if (Loc.Has(key)) return Loc.T(key);
            Log.Warn("No description: " + key);
            return null;
        }

        public static string Enemy(Encounter e) => e == null || e.mainSprite == null ? null : Get("enemy_" + Key(e.mainSprite.name).Replace("encounters_", ""));
        public static string Item(Sprite s) => s == null ? null : Get("look_" + Key(s.name));
        public static string Story(StoryBeat b) => b == null || b.illustration == null ? null : Get("story_" + Key(b.illustration.name).Replace("story_beat_", ""));

        public static string Place(Level l)
        {
            if (l == null) return null;
            int i = Main.BalancingConfig.Levels.IndexOf(l);
            return Get(i >= 0 ? "place_" + i : "place_arena");
        }

        public static string Scene(string id) => Get("scene_" + id);

        /// <summary>True the first time ever for this key; remembered from then on.</summary>
        public static bool First(string key)
        {
            if (_seen == null)
            {
                _seen = new HashSet<string>();
                try { if (File.Exists(SeenFile)) _seen.UnionWith(File.ReadAllLines(SeenFile)); } catch (IOException ex) { Log.Warn("seen: " + ex.Message); }
            }
            if (!_seen.Add(key)) return false;
            try { File.WriteAllLines(SeenFile, new List<string>(_seen).ToArray()); } catch (IOException ex) { Log.Warn("seen: " + ex.Message); }
            return true;
        }
    }
}
