using System;
using SlotsAndAccess.Core;
using SlotsAndAccess.Help;
using SlotsAndAccess.Nav;
using SlotsAndAccess.Patches;
using SlotsAndAccess.Speech;
using UnityEngine;

namespace SlotsAndAccess
{
    /// <summary>The mod's per-frame driver on a persistent GameObject. Everything that touches the game runs here.</summary>
    internal sealed class Controller : MonoBehaviour
    {
        private bool _greeted;
        private float _readyAt = -1f;

        private void Start()
        {
            Screens.Register();
            Buffers.Status.Refresher = Game.Status.Lines;
            
        }

        private void Update()
        {
            try
            {
#if DEV
                Dev.Tick();
#endif
                if (!_greeted)
                {
                    // The language is known only once the game has loaded its options.
                    if (!Loc.Ready) return;
                    if (_readyAt < 0f) _readyAt = Time.unscaledTime;
                    if (Time.unscaledTime - _readyAt < 0.5f) return;
                    _greeted = true;
                    Say.Event(Loc.T("mod_loaded", Plugin.Version));
                    if (!BuildCheck.Known) Say.Event(Loc.T("mod_unknown_build"));
                }
                Game.Fight.Tick();
                if (HelpMode.Open || Menus.SettingsScreen.Open) Keys.ModalFrame = Time.frameCount;
                if (HelpMode.HandleKeys() || GlobalKeys()) ScreenRouter.UpdateNoInput();
                else ScreenRouter.Update();

                var active = ScreenRouter.Active;
                Keys.EscapeOwned = active != null && active.OwnsEscape;
                Keys.NavActive = active != null && active.OwnsNavigation;
                InputPatches.Tick();
                Deferred.Tick();
                Say.Tick();
            }
            catch (Exception ex)
            {
                Log.Error("Controller.Update: " + ex);
            }
        }

        /// <summary>Keys that work everywhere. Returns true when one was used this frame.</summary>
        private static bool GlobalKeys()
        {
            if (Keys.Ctrl)
            {
                if (Keys.Down(KeyCode.UpArrow)) { Buffers.Deeper(); return true; }
                if (Keys.Down(KeyCode.DownArrow)) { Buffers.TowardTop(); return true; }
                if (Keys.Down(KeyCode.LeftArrow)) { Buffers.Switch(-1); return true; }
                if (Keys.Down(KeyCode.RightArrow)) { Buffers.Switch(1); return true; }
                return false;
            }
            if (Keys.Pressed(KeyCode.F1)) { HelpMode.Toggle(); return true; }
            if (Keys.Pressed(KeyCode.F2)) { Say.Text(Say.Last); return true; }
            return false;
        }

        private void OnApplicationQuit()
        {
            Say.Shutdown();
            Log.Close();
        }
    }
}
