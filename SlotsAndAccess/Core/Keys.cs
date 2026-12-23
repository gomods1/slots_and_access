using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SlotsAndAccess.Core
{
    /// <summary>
    /// The mod's reading of keyboard and gamepad. The game itself listens through the Input System: its UI module is
    /// switched off while a mod screen drives (Patches/InputPatches.Tick), and its menu and cancel actions ask
    /// <see cref="EscapeHidden"/>. A gamepad's buttons are read as the keys they stand for:
    /// D-pad and left stick = arrows, A = Enter, B = Backspace, bumpers = Tab and Shift+Tab, left trigger held = Ctrl
    /// (review buffers), View/Select = F1.
    /// </summary>
    internal static class Keys
    {
#if DEV
        /// <summary>Keys pressed by the dev command channel for exactly one frame.</summary>
        public static readonly HashSet<KeyCode> Injected = new HashSet<KeyCode>();
#endif

        private static ButtonControl Pad(KeyCode k, bool stick)
        {
            var g = Gamepad.current;
            if (g == null) return null;
            switch (k)
            {
                case KeyCode.UpArrow: return stick ? g.leftStick.up : g.dpad.up;
                case KeyCode.DownArrow: return stick ? g.leftStick.down : g.dpad.down;
                case KeyCode.LeftArrow: return stick ? g.leftStick.left : g.dpad.left;
                case KeyCode.RightArrow: return stick ? g.leftStick.right : g.dpad.right;
                case KeyCode.Return: return stick ? null : g.buttonSouth;
                case KeyCode.Backspace: return stick ? null : g.buttonEast;
                case KeyCode.Tab: return stick ? g.leftShoulder : g.rightShoulder;
                case KeyCode.LeftControl: return stick ? null : g.leftTrigger;
                case KeyCode.LeftShift: return stick ? null : g.leftShoulder;
                case KeyCode.F1: return stick ? null : g.selectButton;
                case KeyCode.P: return stick ? null : g.buttonWest;
                case KeyCode.E: return stick ? null : g.buttonNorth;
                case KeyCode.R: return stick ? null : g.rightTrigger;
            }
            return null;
        }

        public static bool Down(KeyCode k)
        {
#if DEV
            if (Injected.Contains(k)) return true;
#endif
            if (Input.GetKeyDown(k)) { LastWasPad = false; return true; }
            var a = Pad(k, false); var b = Pad(k, true);
            if ((a != null && a.wasPressedThisFrame) || (b != null && b.wasPressedThisFrame)) { LastWasPad = true; return true; }
            return false;
        }

        /// <summary>Any key was pressed this frame (which silences a screen reader).</summary>
        public static bool AnyDown
        {
            get
            {
#if DEV
                if (Injected.Count > 0) return true;
#endif
                return Input.anyKeyDown;
            }
        }

        public static bool Held(KeyCode k)
        {
#if DEV
            if (Injected.Contains(k)) return true;
#endif
            if (Input.GetKey(k)) return true;
            var a = Pad(k, false);
            return a != null && a.isPressed;
        }

        /// <summary>The last navigation came from a gamepad: help speaks its buttons first.</summary>
        public static bool LastWasPad;

        public static bool Ctrl => Held(KeyCode.LeftControl) || Held(KeyCode.RightControl);
        public static bool Shift => Held(KeyCode.LeftShift) || Held(KeyCode.RightShift);
        public static bool Alt => Held(KeyCode.LeftAlt) || Held(KeyCode.RightAlt);

        /// <summary>Enter, the number pad's Enter, Space or the gamepad's A: the keys the game itself takes as "press".</summary>
        public static bool Submit => Down(KeyCode.Return) || Down(KeyCode.KeypadEnter) || Down(KeyCode.Space);

        /// <summary>Key pressed with exactly the given modifiers.</summary>
        public static bool Pressed(KeyCode k, bool ctrl = false, bool shift = false, bool alt = false) =>
            Down(k) && Ctrl == ctrl && Shift == shift && Alt == alt;

        /// <summary>A mod modal (help, settings) is open or closed this frame: Escape must not reach the game.</summary>
        public static int ModalFrame = -10;
        public static bool ModalActive => Time.frameCount - ModalFrame <= 1;

        private static int _escFrame = -10;
        /// <summary>The active mod screen handles Escape itself (one frame of memory: closing a window must not pause too).</summary>
        public static bool EscapeOwned { get => Time.frameCount - _escFrame <= 1; set { if (value) _escFrame = Time.frameCount; } }

        /// <summary>A mod screen drives the keyboard focus; set every frame by the controller.</summary>
        public static bool NavActive;

        /// <summary>Whether the game's own menu and cancel actions must do nothing now.</summary>
        public static bool EscapeHidden => ModalActive || EscapeOwned;
    }
}
