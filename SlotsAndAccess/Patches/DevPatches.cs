#if DEV
using HarmonyLib;

namespace SlotsAndAccess.Patches
{
    /// <summary>Test builds stay in the small window they are started in, whatever the saved settings say.</summary>
    internal static class DevPatches
    {
        public static void Apply(Harmony h)
        {
            PatchRegistry.TryPatch(h, "SettingsManager", "SetFullScreen", typeof(DevPatches), prefix: nameof(No));
            PatchRegistry.TryPatch(h, "SettingsManager", "SetResolution", typeof(DevPatches), prefix: nameof(OnlyAsked), args: new[] { typeof(int), typeof(bool) });
        }
        public static bool No() => false;
        public static bool OnlyAsked(bool showSafetyDialogue) => showSafetyDialogue;
    }
}
#endif
