using System.Linq;
using System.Text.RegularExpressions;
using SlotsAndAccess.Core;
using SlotsAndAccess.Speech;
using UnityEngine;
using UnityEngine.Localization;

namespace SlotsAndAccess.Game
{
    /// <summary>
    /// The machine's text display and the texts that pop up over the table. Everything unknown is spoken; left out is only what
    /// the mod says itself (descriptions of what is focused, results of symbols, enemy actions) and mere state texts ("Spinning!").
    /// </summary>
    internal static class Messages
    {
        /// <summary>Above zero while something is selected: what is printed then describes the selected thing.</summary>
        public static int Quiet;

        private static string _last;
        private static float _lastAt;
        private static readonly Regex Number = new Regex("^[+-]?\\d+([.,]\\d+)?$");

        private static bool Is(string m, params LocalizedString[] all) => all.Any(t => m == G.Term(t));

        /// <summary>UIFeedbackManager.PrintMessageToDisplay.</summary>
        public static void Printed(string raw)
        {
            if (Quiet > 0) return;
            string m = TextClean.Clean(raw);
            if (string.IsNullOrEmpty(m)) return;
            var l = Main.LocalizationManager; var sk = Main.SkillCheckManager; var sp = Main.SpinnerWheelManager; var e = Main.EncounterManager.currentEncounter;

            // "87% accuracy"
            string acc = G.Term(sk.messageSkillCheckAccuracy);
            if (acc.Length > 0 && m.EndsWith(acc) && int.TryParse(m.Substring(0, m.Length - acc.Length).Trim(), out int pct)) { Fight.CheckResult(pct); return; }
            if (Is(m, sk.messageSkillCheck, sp.messageSpinning, sp.messagePressSpaceToSpin, sp.messageExecuting, sp.messageNothingToRespin, l.miscEncounterAttacking, l.miscEncounterShielding,
                l.miscEncounterHealing, l.upgradeShopBuyUpgrades, Main.LevelSelectionManager.messageSelectLevel, Main.EquipmentSelectionManager.messageSelectEquipment)) return;
            if (m == "Use Power Ups!") return;
            if (Is(m, l.miscEncounterStunned)) { Fight.EnemyWasStunned(); return; }
            if (e != null && (Is(m, e.messageEncounterHealed, e.messageEncounterShieldUp, e.messageEncounterStunned) || G.Matches(e.messageEncounterPoisoned, m))) return;
            if (m.StartsWith(G.Term(Main.LevelManager.messageEnteringLevel) + " ") || m.StartsWith(G.Term(Main.EquipmentSelectionManager.messageSelected))) return;
            if (G.State == GameState.ExecutingSlots || G.State == GameState.UsePowerUps || G.State == GameState.EncounterDefeat)
            {
                if (m.StartsWith(G.Term(l.slotSymbolAttackMessage))) return;
                if (G.Matches(l.slotSymbolCoinMessageCoinPlural, m) || G.Matches(l.slotSymbolCoinMessageCoinSingle, m) || G.Matches(l.slotSymbolHealthRestoredMessage, m)) return;
            }
            // The game over screen shows what was unlocked; the mod's screen reads it.
            if (G.State == GameState.GameOver) return;
            // The game has this one in English only.
            if (m == "Not enough coins!") m = G.Term(l.miscNotEnoughCoins);
            if (Is(m, l.gameOverYouDied) || m == G.Term(l.gameOverYouDied).ToUpper()) { Fight.EnemyEnds(); m = G.Term(l.gameOverYouDied); }
            Tell(TextClean.Soft(m));
        }

        /// <summary>UIFeedbackManager.SpawnTextPopupWorldSpace.</summary>
        public static void Popped(string raw)
        {
            string m = TextClean.Clean(raw);
            if (string.IsNullOrEmpty(m) || Number.IsMatch(m)) return;
            var l = Main.LocalizationManager;
            if (Is(m, Main.SkillCheckManager.messageSkillCheckCriticalSuccess) && Fight.Checking) return;
            if (Is(m, l.miscMegaCriticalHit) && Fight.Checking) return;
            if (Is(m, l.slotSymbolAttackMessageStun, l.slotSymbolAttackMessagePoison, l.newHighScoreMessage)) return;
            if (Is(m, Main.SpinnerWheelManager.criticalHitText, Main.SpinnerWheelManager.megaCriticalHitText)) { Fight.TellLate(m); return; }
            // The dice on the table have nothing to do with the symbol that is acting.
            if (Screens.InFight && G.Matches(Main.DiceManager.messageTripleSixes, m)) { Fight.Tell(m); return; }
            Tell(TextClean.Soft(m));
        }

        /// <summary>UIFeedbackManager.SpawnImagePopupWorldSpace: only the lucky clover is shown this way.</summary>
        public static void Pictured(Sprite s)
        {
            if (s == Main.SpinnerWheelManager.luckyIcon) Fight.TellLate(G.Term(Main.LocalizationManager.luckyMessage));
        }

        private static void Tell(string m)
        {
            // The same text on the display and over the table at once.
            if (m == _last && Time.unscaledTime - _lastAt < 1.5f) return;
            _last = m;
            _lastAt = Time.unscaledTime;
            if (G.Playing && Screens.InFight) Fight.Notice(m);
            else Say.Event(m);
        }

        /// <summary>A paper note of the tutorial appears.</summary>
        public static void Note(TutorialNote n)
        {
            string t = G.Term(n.tutorialTextLocalized);
            if (string.IsNullOrEmpty(t)) return;
            // Three notes only point at a gauge: the key that reads it is what helps here.
            string key = n.name.EndsWith("Player Health") ? "P" : n.name.EndsWith("Enemy Health") || n.name.EndsWith("Enemy Attack") ? "E" : null;
            string line = key != null ? Loc.T("tip_key", t, key) : Loc.T("tip", t);
            if (Screens.InFight) Fight.Tell(line); else Say.Event(line);
        }
    }
}
