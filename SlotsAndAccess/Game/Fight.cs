using System.Collections.Generic;
using System.Linq;
using SlotsAndAccess.Core;
using SlotsAndAccess.Speech;
using UnityEngine;

namespace SlotsAndAccess.Game
{
    /// <summary>
    /// Tells the fight. Patches (Patches/FightPatches) report what happens; this class puts it into one short line per symbol,
    /// power up, enemy action and turn. Lines go through a small queue that keeps their order, stays silent while a skill check
    /// runs (its pitch must be heard), and joins results when long chains of respins would leave the speech behind.
    /// </summary>
    internal static class Fight
    {
        // ---- the queue ----

        private sealed class Line { public string Text; public Outcome Out; }
        private static readonly List<Line> Queue = new List<Line>();
        /// <summary>Reported by game code that runs after this frame's update: said after the wheels that stopped with it.</summary>
        private static readonly List<string> Late = new List<string>();
        private static float _busyUntil;

        public static void Tell(string text)
        {
            if (!string.IsNullOrEmpty(text)) Queue.Add(new Line { Text = text });
        }

        public static void TellLate(string text)
        {
            if (!string.IsNullOrEmpty(text) && !Late.Contains(text)) Late.Add(text);
        }

        private static void Speak(string text)
        {
            Say.Event(text);
            // Rough speaking time at a fast screen reader rate.
            _busyUntil = Mathf.Max(_busyUntil, Time.unscaledTime) + 0.1f + text.Length * 0.04f * ModConfig.SpeechPaceFactor;
        }

        private static void Pump(bool all)
        {
            if (!all && Checking) return;
            // A key press silences the screen reader, so nothing is being spoken any more.
            if (Keys.AnyDown) _busyUntil = 0f;
            while (Queue.Count > 0)
            {
                // Results are handed over about a second in advance at most, so that late ones can still be joined.
                if (!all && Queue[0].Out != null && _busyUntil - Time.unscaledTime > 1f) return;
                int n = Queue.TakeWhile(l => l.Out != null).Count();
                if (n >= 3)
                {
                    Speak(Outcome.Join(Queue.Take(n).Select(l => l.Out).ToList()));
                    Queue.RemoveRange(0, n);
                    continue;
                }
                var line = Queue[0];
                Queue.RemoveAt(0);
                string t = line.Out != null ? line.Out.ToString() : line.Text;
                if (!string.IsNullOrEmpty(t)) Speak(t);
            }
        }

        // ---- skill checks ----

        private static bool _checkPending;
        private static bool _checkSeen;
        private static float _checkSince;

        /// <summary>From the moment a skill check is called up until it is decided.</summary>
        public static bool Checking => _checkPending;

        public static void CheckStarts() { _checkPending = true; _checkSeen = false; _checkSince = Time.unscaledTime; Touch(); }

        private static void TrackCheck()
        {
            if (!_checkPending) return;
            bool on = Main.SkillCheckManager.SkillCheckInProgress;
            if (on) _checkSeen = true;
            else if (_checkSeen || Time.unscaledTime - _checkSince > 3f) { _checkPending = false; Touch(); }
        }

        // ---- one symbol or power up ----

        private sealed class Outcome
        {
            public string Name;
            public int InARow, Hits, Coins, Check = -1;
            public float Damage, Heal, Shield, Poison, Phys, Mag, CoinBonus;
            public bool Stun, CheckCrit, CheckMega, Cursed, Power;
            public readonly List<string> Notes = new List<string>();
            public float At;

            public bool Empty => Hits == 0 && Coins == 0 && Heal < 1f && Shield < 1f && Poison <= 0f && Phys + Mag + CoinBonus <= 0f && !Stun && !Cursed && Notes.Count == 0;

            private List<string> Parts()
            {
                var p = new List<string>();
                if (InARow == 3) p.Add(Loc.T("out_crit"));
                if (InARow == 5) p.Add(Loc.T("out_mega"));
                if (CheckMega) p.Add(Loc.T("out_check_mega"));
                else if (CheckCrit) p.Add(Loc.T("out_check_crit"));
                else if (Check >= 0) p.Add(Loc.T("out_check", Check));
                Amounts(p);
                p.AddRange(Notes);
                return p;
            }

            private void Amounts(List<string> p)
            {
                if (Hits > 0 && (Damage >= 1f || Poison <= 0f)) p.Add(Hits > 1 ? Loc.T("out_damage_n", G.Floor(Damage), Hits) : Loc.T("out_damage", G.Floor(Damage)));
                if (Stun) p.Add(Loc.T("out_stun"));
                if (Poison > 0f) p.Add(Loc.T("out_poison", G.Floor(Poison)));
                if (Heal >= 1f) p.Add(Loc.T("out_heal", G.Floor(Heal)));
                if (Shield >= 1f) p.Add(Loc.T("out_shield", G.Floor(Shield)));
                if (Coins > 0) p.Add(Loc.N("out_coins", Coins));
                if (Phys > 0f) p.Add(Loc.T("st_bonus_phys", Status.Percent(Phys)));
                if (Mag > 0f) p.Add(Loc.T("st_bonus_mag", Status.Percent(Mag)));
                if (CoinBonus > 0f) p.Add(Loc.T("st_bonus_coins", Status.Percent(CoinBonus)));
            }

            public override string ToString()
            {
                if (Cursed) return Loc.T("out_cursed", Name);
                if (Empty && Check < 0) return "";
                string s = Name + ": " + string.Join(", ", Parts().ToArray());
                return Power && Damage >= 1f && G.Enemy != null ? s + ". " + EnemyShort() : s;
            }

            /// <summary>Several results at once, when they come faster than they can be said.</summary>
            public static string Join(List<Outcome> l)
            {
                var sum = new Outcome();
                foreach (var o in l)
                {
                    sum.Hits += o.Hits; sum.Damage += o.Damage; sum.Heal += o.Heal; sum.Shield += o.Shield; sum.Poison += o.Poison; sum.Coins += o.Coins;
                    sum.Phys += o.Phys; sum.Mag += o.Mag; sum.CoinBonus += o.CoinBonus; sum.Stun |= o.Stun;
                    foreach (var n in o.Notes) if (!sum.Notes.Contains(n)) sum.Notes.Add(n);
                }
                var p = new List<string>();
                int crits = l.Count(o => o.InARow == 3 || o.InARow == 5 || o.CheckCrit || o.CheckMega);
                if (crits > 0) p.Add(Loc.N("out_crits", crits));
                sum.Amounts(p);
                p.AddRange(sum.Notes);
                string names = string.Join(", ", l.GroupBy(o => o.Name).Select(g => g.Count() > 1 ? Loc.T("out_times", g.Count(), g.Key) : g.Key).ToArray());
                return p.Count == 0 ? names : names + ": " + string.Join(", ", p.ToArray());
            }
        }

        private static Outcome _out;

        private static void Touch() { if (_out != null) _out.At = Time.unscaledTime; }

        private static string _lastName;

        /// <summary>The running result; what arrives after it was told belongs to the same symbol.</summary>
        private static Outcome Now()
        {
            if (_out == null) _out = new Outcome { Name = _lastName ?? Loc.T("out_other") };
            _out.At = Time.unscaledTime;
            return _out;
        }

        private static void Close()
        {
            if (_out != null && (!_out.Empty || _out.Check >= 0)) Queue.Add(new Line { Out = _out });
            _out = null;
        }

        public static void SymbolStarts(SlotSymbol s, int inARow)
        {
            Close();
            _lastName = G.Name(s);
            _out = new Outcome { Name = _lastName, InARow = inARow, Cursed = s.IsCursed, At = Time.unscaledTime };
            if (s.IsCursed) Close();
        }

        public static void PowerStarts(PowerUp p) { Close(); _lastName = G.Name(p); _out = new Outcome { Name = _lastName, Power = true, At = Time.unscaledTime }; }

        /// <summary>Whether symbols or power ups are acting, so that what happens is their result.</summary>
        private static bool Acting => G.State == GameState.ExecutingSlots || G.State == GameState.UsePowerUps;

        public static void Hit(float strength, bool poison)
        {
            if (!Acting) return;
            if (poison) { Close(); Tell(Loc.T("out_poison_hit", G.Floor(strength))); return; }
            var o = Now();
            o.Hits++;
            o.Damage += strength;
        }

        public static void Healed(float gained)
        {
            if (gained <= 0f) return;
            if (Acting) Now().Heal += gained;
            else if (G.State == GameState.Spinning) _regen += gained;
        }

        public static void Shielded(float gained) { if (gained > 0f && Acting) Now().Shield += gained; }

        /// <summary>The last amount of coins the machine paid out.</summary>
        public static int LastCoins;

        public static void Coins(int n)
        {
            LastCoins = n;
            if (n <= 0) return;
            if (Acting) Now().Coins += n;
            else if (_enemy != null) _enemy.Dropped += n;
            else if (G.State == GameState.EncounterDefeat) _rewardCoins += n;
        }

        /// <summary>Coins that rain on the table for three equal dice.</summary>
        public static void CoinRain(int n) { if (n > 0) Tell(Loc.N("out_coins", n)); }

        public static void Chips(int n) { if (n > 0 && G.State == GameState.EncounterDefeat) _rewardChips += n; }
        public static void Stunned() { if (Acting) Now().Stun = true; }
        public static void Poisoned(float n) { if (n > 0f && Acting) Now().Poison += n; }

        public static void Bonus(float phys, float mag, float coins)
        {
            if (!Acting) return;
            var o = Now();
            o.Phys += phys; o.Mag += mag; o.CoinBonus += coins;
        }

        public static void CheckResult(int percent) { if (_out != null) { _out.Check = percent; Touch(); } }
        public static void CheckCrit(bool mega) { if (_out == null) return; if (mega) _out.CheckMega = true; else _out.CheckCrit = true; Touch(); }

        /// <summary>A message the game prints about the running symbol ("Max health"), or anything else worth saying in order.</summary>
        public static void Notice(string text)
        {
            if (Acting && _out != null && !Main.SpinnerWheelManager.NudgeModeEnabled) { if (!_out.Notes.Contains(text)) _out.Notes.Add(text); Touch(); }
            else Tell(text);
        }

        // ---- the enemy's action ----

        private sealed class EnemyTurn
        {
            public Encounter E;
            public string Name;
            public float Health, Shield, MyHealth, MyShield;
            public int Hits, Dropped, Coins;
            public bool Stunned;
            public readonly List<string> Curses = new List<string>();
        }

        private static EnemyTurn _enemy;

        public static void PlayerHit() { if (_enemy != null) _enemy.Hits++; }
        public static void EnemyWasStunned() { if (_enemy != null) _enemy.Stunned = true; }

        public static void Curse(string what)
        {
            if (_enemy != null) _enemy.Curses.Add(what);
            else Tell(what);
        }

        private static void EnemyStarts()
        {
            var e = G.Enemy;
            if (e == null) return;
            var h = Main.HealthManager;
            _enemy = new EnemyTurn { E = e, Name = G.Name(e), Health = e.CurrentHealth, Shield = e.CurrentShield, MyHealth = h.CurrentHealth, MyShield = h.CurrentShield, Coins = Main.PlayerInventory.TotalCoins };
        }

        public static void EnemyEnds()
        {
            var t = _enemy;
            _enemy = null;
            if (t == null) return;
            var h = Main.HealthManager;
            var p = new List<string>();
            float lost = t.MyHealth + t.MyShield - h.CurrentHealth - h.CurrentShield;
            if (t.Stunned) p.Add(Loc.T("et_stunned", t.Name));
            if (t.Hits > 0)
            {
                p.Add(t.Hits > 1 ? Loc.T("et_hits_n", t.Name, G.Floor(lost), t.Hits) : Loc.T("et_hits", t.Name, G.Floor(lost)));
                p.Add(MyShort(t.MyShield > 0f));
            }
            if (t.E != null && t.E.CurrentShield > t.Shield) p.Add(Loc.T("et_shield", t.Name, G.Floor(t.E.CurrentShield - t.Shield), G.Up(t.E.CurrentShield)));
            if (t.E != null && t.E.CurrentHealth > t.Health) p.Add(Loc.T("et_heal", t.Name, G.Floor(t.E.CurrentHealth - t.Health), G.Up(t.E.CurrentHealth)));
            if (t.Dropped > 0) p.Add(Loc.T("et_drops", t.Name, t.Dropped));
            int stolen = t.Coins - Main.PlayerInventory.TotalCoins;
            if (stolen > 0) p.Add(Loc.T("et_steals", t.Name, stolen));
            p.AddRange(t.Curses);
            if (p.Count > 0) Tell(TextClean.Sentences(p));
        }

        private static string MyShort(bool shield)
        {
            var h = Main.HealthManager;
            return Loc.T("my_health", G.Floor(h.CurrentHealth)) + (shield || h.CurrentShield >= 1f ? ", " + Loc.T("my_shield", G.Floor(h.CurrentShield)) : "");
        }

        public static string EnemyShort()
        {
            var e = G.Enemy;
            if (e == null) return "";
            return Loc.T("en_short", G.Name(e), G.Up(e.CurrentHealth)) + (e.CurrentShield > 0f ? ", " + Loc.T("en_short_shield", G.Up(e.CurrentShield)) : "");
        }

        // ---- states and turns ----

        private static GameState _state = GameState.NoState;
        private static string _enemyName = "";
        private static float _regen;
        private static int _rewardCoins, _rewardChips;
        private static readonly bool[] Spun = new bool[5];

        private static bool _meet, _turn;
        /// <summary>The enemy before the symbols act: unchanged numbers are not repeated.</summary>
        private static string _before;

        /// <summary>GameManager.SwitchState is about to leave the old state: what follows in the same frame belongs to the new one.</summary>
        public static void Switching(GameState now)
        {
            var old = _state;
            _state = now;
            Changed(old, now);
        }

        public static void Tick()
        {
            if (Main.GameManager == null) return;
            // These two need what the game sets up on entering the state.
            if (_meet) { _meet = false; Meet(); }
            if (_turn) { _turn = false; Turn(); }
            TrackCheck();
            TrackWheels();
            foreach (var l in Late) Tell(l);
            Late.Clear();
            // A result is complete when nothing was added to it for a moment (a mirror repeats it after a pause).
            if (_out != null && !Checking && Time.unscaledTime - _out.At > (Main.MultiplierManager.AdditionalExecutions > 0 ? Main.SpinnerWheelManager.MultiExecutionDelay + 0.15f : 0.12f) && !_out.Empty) Close();
            Pump(false);
        }

        private static void Changed(GameState old, GameState now)
        {
            Log.Debug("State " + old + " -> " + now);
            Close();
            _checkPending = false;
            if (_enemy != null) EnemyEnds();
            switch (now)
            {
                case GameState.NoGameSession:
                case GameState.SplashScreen:
                    Queue.Clear(); Late.Clear(); _enemy = null; _meet = _turn = false; _met = null;
                    return;
                case GameState.NewLevel:
                {
                    var l = Main.LevelManager.currentLevel;
                    Tell(TextClean.Sentences(new[] { Loc.T("ev_level", G.Name(l)), Describe.Place(l) }));
                    break;
                }
                case GameState.NewEncounter: _meet = true; break;
                case GameState.Spinning: _turn = true; break;
                case GameState.AggroInterruption: Tell(Loc.T("ev_stop_sign", _enemyName)); break;
                case GameState.EncounterDefeat:
                    _rewardCoins = _rewardChips = 0;
                    Tell(Loc.T("ev_defeated", _enemyName));
                    break;
                case GameState.EncounterAttack: EnemyStarts(); break;
            }
            if (old == GameState.ExecutingSlots && G.Enemy != null && now != GameState.AggroInterruption && now != GameState.EncounterDefeat && _before != EnemyShort()) Tell(EnemyShort());
            if (now == GameState.ExecutingSlots) _before = EnemyShort();
            if (old == GameState.EncounterDefeat)
            {
                var p = new List<string>();
                if (_rewardCoins > 0) p.Add(Loc.N("st_coins", _rewardCoins));
                if (_rewardChips > 0) p.Add(Loc.N("st_chips", _rewardChips));
                if (p.Count > 0) Tell(Loc.T("ev_reward", string.Join(", ", p.ToArray())));
            }
            // The next screen speaks by itself: what belongs before it is said now.
            if (now == GameState.UsePowerUps || now == GameState.UpgradeShop || now == GameState.GameWon || now == GameState.LevelSelect || now == GameState.GameOver || now == GameState.StoryBeat) Pump(true);
        }

        private static Encounter _met;

        /// <summary>A new enemy steps up. The game creates it on entering the state.</summary>
        private static void Meet()
        {
            var e = Main.EncounterManager.currentEncounter;
            if (e == null || e == _met) return;
            _met = e;
            _enemyName = G.Name(e);
            var p = new List<string> { Loc.T("ev_enemy", _enemyName, G.Up(e.CurrentHealth)) };
            if (e.CurrentShield > 0f) p[0] += ", " + Loc.T("en_short_shield", G.Up(e.CurrentShield));
            if (Main.IsEndlessMode) p.Insert(0, Loc.T("ev_arena_fight", Main.EncounterManager.CurrentEncounterIndex));
            // Described when it is new; afterwards its description stays under E and Ctrl+Up.
            string d = ModConfig.Cinematic ? Describe.Enemy(e) : null;
            if (d != null && Describe.First("enemy:" + e.mainSprite.name)) p.Add(d);
            if (e.UseAggro) p.Add(Loc.T("en_anger_help"));
            Tell(TextClean.Sentences(p));
        }

        private static void Turn()
        {
            var p = new List<string> { Loc.T("ev_turn") };
            if (_regen >= 1f) p.Add(Loc.T("out_heal", G.Floor(_regen)));
            _regen = 0f;
            string b = Status.Bonus();
            if (b != null) p.Add(b);
            if (Main.MultiplierManager.AdditionalExecutions > 0) p.Add(Loc.T("ev_mirror", Main.MultiplierManager.AdditionalExecutions + 1));
            string n = Status.Next(G.Enemy);
            if (n != null) p.Add(Loc.T("en_next", n));
            Tell(TextClean.Sentences(p));
        }

        private static void TrackWheels()
        {
            var wheels = Main.SpinnerWheelManager.Wheels;
            bool tell = G.State == GameState.Spinning || Acting;
            List<string> names = null;
            for (int i = 0; i < wheels.Length && i < Spun.Length; i++)
            {
                bool on = wheels[i].Unlocked && wheels[i].IsSpinning;
                if (Spun[i] && !on && tell) (names ??= new List<string>()).Add(Status.Wheel(wheels[i]));
                Spun[i] = on;
            }
            if (names != null) { if (Acting) Close(); Tell(string.Join(", ", names.ToArray())); }
        }

        public static bool AnySpinning => Main.SpinnerWheelManager.Wheels.Any(w => w.Unlocked && !w.IsCursed && w.IsSpinning);
    }
}
