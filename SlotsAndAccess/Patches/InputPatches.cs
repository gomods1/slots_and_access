using HarmonyLib;
using SlotsAndAccess.Core;
using SlotsAndAccess.Nav;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SlotsAndAccess.Patches
{
    /// <summary>Keeps the mod's keys from acting twice.</summary>
    internal static class InputPatches
    {
        public static void Apply(Harmony h)
        {
            PatchRegistry.TryPatch(h, "InputManager", "OnMenu", typeof(InputPatches), prefix: nameof(MenuPrefix));
            PatchRegistry.TryPatch(h, "InputManager", "OnUICancel", typeof(InputPatches), prefix: nameof(CancelPrefix));
        }

        /// <summary>Escape or Start: opens and closes the pause menu, goes back a screen. The input callbacks run before the
        /// mod's update, so a list the mod is about to close still counts as open here.</summary>
        public static bool MenuPrefix() => !Keys.EscapeHidden;

        /// <summary>The game's cancel does what its menu action does as well, and gamepad B is the mod's Backspace: one of them is enough.</summary>
        public static bool CancelPrefix() => !Keys.EscapeHidden && !Keys.NavActive;

        private static float _drivenAt = -10f;

        /// <summary>
        /// Unity's own keyboard navigation would walk and press the game's buttons with the same arrows and Enter: it is off
        /// while a mod screen drives. The mod selects the focused button itself, so the game's highlight, sounds and texts follow.
        /// </summary>
        public static void Tick()
        {
            var es = EventSystem.current;
            if (es == null) return;
            // Between two screens nobody drives for a moment: an Enter pressed then must not reach the old screen's button.
            if (Keys.ModalActive || (ScreenRouter.Active != null && ScreenRouter.Active.OwnsNavigation)) _drivenAt = Time.unscaledTime;
            bool mine = Time.unscaledTime - _drivenAt < 2f;
            if (es.sendNavigationEvents == mine) es.sendNavigationEvents = !mine;
        }
    }
}
