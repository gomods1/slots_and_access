using System.Collections.Generic;
using System.Linq;
using SlotsAndAccess.Core;
using SlotsAndAccess.Speech;
using UnityEngine;

namespace SlotsAndAccess.Game
{
    /// <summary>What the screen shows all the time during a run, on demand: P you, E the enemy, R the wheels, M money.</summary>
    internal static class Status
    {
        public static string Player()
        {
            var h = Main.HealthManager;
            var p = new List<string> { Loc.T("st_health", G.Floor(h.CurrentHealth), G.Floor(h.MaxHealth)) };
            p.Add(Loc.T("st_shield", G.Floor(h.CurrentShield), G.Floor(h.MaxShield)));
            p.Add(Loc.N("st_coins", Main.PlayerInventory.TotalCoins));
            string b = Bonus();
            if (b != null) p.Add(b);
            return TextClean.Sentences(p);
        }

        /// <summary>The bonus board beside the wheels; null while it is down.</summary>
        public static string Bonus()
        {
            var b = Main.BonusManager;
            if (!b.displayVisible) return null;
            var p = new List<string>();
            if (b.TempBonusAttackPhysical > 0f) p.Add(Loc.T("st_bonus_phys", Percent(b.TempBonusAttackPhysical)));
            if (b.TempBonusAttackMagical > 0f) p.Add(Loc.T("st_bonus_mag", Percent(b.TempBonusAttackMagical)));
            if (b.TempBonusCoins > 0f) p.Add(Loc.T("st_bonus_coins", Percent(b.TempBonusCoins)));
            if (p.Count == 0) return null;
            string s = Loc.T("st_bonus", string.Join(", ", p.ToArray()));
            return b.carryOver ? s + ", " + Loc.T("st_bonus_stays") : s;
        }

        public static int Percent(float f) => Mathf.FloorToInt(f * 100f + 0.001f);

        public static List<string> PlayerDetails()
        {
            var l = new List<string>();
            var s = Main.SpinnerWheelManager.SlotSymbolsInInventory;
            if (s != null && s.Count > 0) l.Add(Loc.T("st_symbols", string.Join(", ", s.Select(x => G.Name(x) + " " + x.CurrentLevel + (x.IsCursed ? " (" + Loc.T("cursed") + ")" : "")).ToArray())));
            var pw = Main.PowerUpsManager.PowerUpsInInventory;
            if (pw.Count > 0) l.Add(Loc.T("st_powers", string.Join(", ", pw.Select(x => G.Name(x) + " " + x.CurrentLevel).ToArray())));
            var lv = Main.LevelManager.currentLevel;
            if (lv != null) l.Add(Main.IsEndlessMode ? Loc.T("st_arena", G.Name(lv), Main.EncounterManager.CurrentEncounterIndex, Main.EndlessModeManager.CurrentDamageCached) : G.Name(lv));
            string d = lv != null ? Describe.Place(lv) : null;
            if (d != null) l.Add(d);
            l.Add(Loc.N("st_chips", Main.PlayerInventory.Chips));
            return l;
        }

        public static string EnemyLine()
        {
            var e = G.Enemy;
            if (e == null) return Loc.T("st_no_enemy");
            var p = new List<string> { Loc.T("en_health", G.Name(e), G.Up(e.CurrentHealth), G.Up(e.FullHealth)) };
            if (e.CurrentShield > 0f) p.Add(Loc.T("en_shield", G.Up(e.CurrentShield)));
            string n = Next(e);
            if (n != null) p.Add(Loc.T("en_next", n));
            if (Mathf.RoundToInt(e.PoisonSum) > 0) p.Add(Loc.T("en_poison", Mathf.RoundToInt(e.PoisonSum)));
            if (e.stuns > 0) p.Add(Loc.T("en_stunned"));
            if (e.UseAggro) p.Add(Loc.T("en_anger", Mathf.RoundToInt(100f * Mathf.Clamp01((float)Main.SpinnerWheelManager.SpinsThisTurn / e.MaxRespins))));
            return TextClean.Sentences(p);
        }

        public static List<string> EnemyDetails()
        {
            var l = new List<string>();
            var e = G.Enemy;
            if (e == null) return l;
            string d = Describe.Enemy(e);
            if (d != null) l.Add(d);
            if (e.UseAggro) l.Add(Loc.T("en_anger_help"));
            return l;
        }

        /// <summary>The enemy's next action as its little board shows it; null while the board is hidden.</summary>
        public static string Next(Encounter e)
        {
            if (e == null || !Main.EncounterManager.attackDisplayVisible) return null;
            var a = e.GetNextAction();
            switch (a.type)
            {
                case Encounter.SpecialAction.Type.Shield: return Loc.T("act_shield", G.Floor(a.shieldStrength));
                case Encounter.SpecialAction.Type.Heal: return Loc.T("act_heal", G.Floor(a.healStrength));
                case Encounter.SpecialAction.Type.SpawnCoins: return Loc.N("act_coins", a.spawnCoinsAmount);
                case Encounter.SpecialAction.Type.StealCoins: return Loc.N("act_steal", a.stealCoinsAmount);
                case Encounter.SpecialAction.Type.CurseWheels: return Loc.T("act_curse_wheel");
                case Encounter.SpecialAction.Type.CurseSymbol: return Loc.T("act_curse_symbol");
            }
            var p = new List<string>();
            int ph = a.physicalAttacks > 0 ? G.Floor(a.physicalStrength) : 0, mg = a.magicalAttacks > 0 ? G.Floor(a.magicalStrength) : 0;
            if (ph > 0) p.Add(a.physicalAttacks > 1 ? Loc.T("act_phys_n", a.physicalAttacks, ph) : Loc.T("act_phys", ph));
            if (mg > 0) p.Add(a.magicalAttacks > 1 ? Loc.T("act_mag_n", a.magicalAttacks, mg) : Loc.T("act_mag", mg));
            return p.Count == 0 ? Loc.T("act_nothing") : string.Join(", ", p.ToArray());
        }

        public static string Wheels()
        {
            var p = new List<string>();
            var open = Main.SpinnerWheelManager.Wheels.Where(w => w.Unlocked).ToList();
            if (open.Count > 1 && open.All(w => w.IsSpinning && !w.IsCursed)) return Loc.T("wh_all_spinning", open.Count);
            foreach (var w in open) p.Add(Wheel(w));
            return p.Count == 0 ? Loc.T("wh_none") : string.Join(", ", p.ToArray());
        }

        public static string Wheel(SpinnerWheel w)
        {
            if (w.IsCursed) return Loc.T("wh_cursed");
            if (w.IsSpinning) return Loc.T("wh_spinning");
            string n = G.Name(w.SelectedSymbolDisplay.slotSymbol);
            return w.SelectedSymbolDisplay.slotSymbol != null && w.SelectedSymbolDisplay.slotSymbol.IsCursed ? n + " (" + Loc.T("cursed") + ")" : n;
        }

        public static string Money() => TextClean.Sentences(new[] { Loc.N("st_coins", Main.PlayerInventory.TotalCoins), Loc.N("st_chips", Main.PlayerInventory.Chips) });

        /// <summary>The Status buffer.</summary>
        public static List<string> Lines()
        {
            var l = new List<string>();
            if (G.State == GameState.NoGameSession || G.State == GameState.SplashScreen || G.State == GameState.NoState) { l.Add(Loc.N("st_chips", Main.PlayerInventory.Chips)); return l; }
            l.Add(Player());
            if (G.Enemy != null) { l.Add(EnemyLine()); l.Add(Loc.T("st_wheels", Wheels())); }
            l.AddRange(PlayerDetails());
            return l;
        }

        private static void Tell(string line, List<string> details, bool fill)
        {
            Say.Text(line);
            // On a screen with focused items the buffer belongs to the focused one.
            if (fill) Buffers.SetFocused(line, details);
        }

        /// <summary>The HUD keys. fill: whether the readout may take the review buffer.</summary>
        public static bool HandleKeys(bool fill, bool fight)
        {
            if (Keys.Ctrl || Keys.Alt || Keys.Shift) return false;
            if (Keys.Down(KeyCode.M)) { Tell(Money(), null, false); return true; }
            if (Keys.Down(KeyCode.P)) { Tell(Player(), PlayerDetails(), fill); return true; }
            if (fight && Keys.Down(KeyCode.E)) { Tell(EnemyLine(), EnemyDetails(), fill); return true; }
            if (fight && Keys.Down(KeyCode.R)) { Tell(Wheels(), WheelDetails(), fill); return true; }
            return false;
        }

        private static List<string> WheelDetails()
        {
            var l = new List<string>();
            int n = 0;
            foreach (var w in Main.SpinnerWheelManager.Wheels)
            {
                if (!w.Unlocked) continue;
                n++;
                if (w.IsCursed || w.IsSpinning) { l.Add(Loc.T("wh_n", n, Wheel(w))); continue; }
                var s = w.SelectedSymbolDisplay.slotSymbol;
                l.Add(Loc.T("wh_n", n, Wheel(w)) + ". " + string.Join(". ", G.Lines(s.GetDescription()).ToArray()));
            }
            return l;
        }
    }
}
