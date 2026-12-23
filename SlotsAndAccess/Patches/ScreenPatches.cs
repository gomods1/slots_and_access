using System;
using HarmonyLib;
using SlotsAndAccess.Core;
using SlotsAndAccess.GameScreens;
using UnityEngine;

namespace SlotsAndAccess.Patches
{
    /// <summary>Texts and pictures of single screens.</summary>
    internal static class ScreenPatches
    {
        public static void Apply(Harmony h)
        {
            PatchRegistry.TryPatch(h, "StoryBeatManager", "ExecuteStoryBeat", typeof(ScreenPatches), prefix: nameof(StoryPrefix));
            PatchRegistry.TryPatch(h, "StoryBeatManager", "TypeText", typeof(ScreenPatches), prefix: nameof(LinePrefix));
            PatchRegistry.TryPatch(h, "UnlockManager", "SpawnUnlockIcon", typeof(ScreenPatches), postfix: nameof(UnlockPostfix));
        }

        private static void Safe(Action a) { try { a(); } catch (Exception ex) { Log.Error("Screen hook: " + ex); } }
        public static void StoryPrefix(StoryBeat __0) => Safe(() => StoryScreen.Begins(__0));
        public static void LinePrefix(string __1) => Safe(() => StoryScreen.Line(__1));
        public static void UnlockPostfix(Sprite __0, string __1, string __2) => Safe(() => GameOverScreen.Unlock(__0, __1, __2));
    }
}
