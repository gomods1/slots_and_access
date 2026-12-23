using System.Collections.Generic;
using System.Linq;
using SlotsAndAccess.Core;
using SlotsAndAccess.Game;
using SlotsAndAccess.Nav;
using SlotsAndAccess.Speech;
using UnityEngine;
using UnityEngine.UI;

namespace SlotsAndAccess.GameScreens
{
    /// <summary>A screen of the machine during a run. Letters are status keys here, not a search.</summary>
    internal abstract class RunScreen : ModScreen
    {
        protected RunScreen() { Nav.LetterSearch = false; }
        protected override void OnEnter() => MenuPage.Visit++;
        public override int Priority => 20;
        protected virtual bool Fighting => false;
        protected virtual bool FillsBuffer => false;

        protected override bool HandleScreenKeys() => Status.HandleKeys(FillsBuffer, Fighting);

        /// <summary>The big arrow button at the right edge.</summary>
        protected static NavItem Continue(string label = null)
        {
            var c = Main.ContinueButtonManager;
            if (!c.ButtonVisible) return null;
            return new NavItem("continue", () => label ?? G.Table("Continue Button/Continue") ?? "Continue")
            {
                Target = c.buttonComponent.gameObject,
                Activate = () => { if (c.buttonComponent.IsInteractable()) G.Submit(c.buttonComponent.gameObject); return null; },
            };
        }

        protected static void Add(List<string> l, string s) { if (!string.IsNullOrEmpty(s)) l.Add(s); }
    }

    /// <summary>The map: where to begin, or the next level.</summary>
    internal sealed class LevelScreen : RunScreen
    {
        public override string Id => "levels";
        public override string Name => TextClean.Clean(G.Term(Main.LevelManager.currentLevel == null ? Main.LevelSelectionManager.messageSelectLevel : Main.LevelSelectionManager.messageNewLevel));
        public override bool IsActive() => G.Playing && G.State == GameState.LevelSelect && Main.LevelSelectionManager.levelSelectionScreenParent.gameObject.activeInHierarchy;
        private static List<LevelSelectButton> Buttons => Main.LevelSelectionManager.selectionButtons;

        /// <summary>The gates open one after another; the last open one is the one to wait for.</summary>
        protected override bool ReadyToAnnounce()
        {
            if (Main.LevelManager.currentLevel != null) return Buttons.Any(b => b.unlocked);
            return Buttons.Where((b, i) => i == 0 || b.Level.unlocked).All(b => b.unlocked);
        }

        protected override float MaxWait => 4f;
        protected override string FirstFocus => Main.LevelManager.currentLevel == null ? "level_0" : "level_" + Buttons.FindIndex(b => b.unlocked);
        protected override string Message() => Describe.First("map") ? Describe.Scene("map") : null;

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("levels", () => Name);
            for (int n = 0; n < Buttons.Count; n++)
            {
                var b = Buttons[n];
                s.Add(new NavItem("level_" + n, () => b.unlocked ? G.Name(b.Level) : Loc.T("ui_locked_plain", G.Name(b.Level)))
                {
                    Target = b.ButtonComponent.gameObject,
                    // A locked gate answers with the game's own message.
                    Activate = () => { G.Submit(b.ButtonComponent.gameObject); return null; },
                    Details = () => { var l = new List<string>(); Add(l, Describe.Place(b.Level)); return l; },
                });
            }
            return new List<NavSection> { s };
        }
    }

    /// <summary>Choosing the three symbols of a new run.</summary>
    internal sealed class EquipmentScreen : RunScreen
    {
        public override string Id => "equipment";
        public override string Name => G.Term(Main.EquipmentSelectionManager.messageSelectEquipment);
        public override bool IsActive() => G.Playing && G.State == GameState.EquipmentSelect && Main.EquipmentSelectionManager.weaponSelectionScreenParent.gameObject.activeInHierarchy;
        protected override string Message() => Loc.T("eq_rule");

        protected override List<NavSection> BuildSections()
        {
            var m = Main.EquipmentSelectionManager;
            var s = new NavSection("symbols", () => Loc.T("sec_symbols"));
            foreach (var b in m.selectionButtonLayoutGroup.GetComponentsInChildren<EquipmentSelectionButton>())
            {
                if (b.equipment == null || b.equipment.slotSymbol == null) continue;
                var sym = b.equipment.slotSymbol; var btn = b;
                s.Add(new NavItem("eq_" + sym.name, () => btn.selected ? Loc.T("ui_selected", G.Name(sym)) : G.Name(sym))
                {
                    Target = b.buttonComponent.gameObject,
                    Details = () => ShopScreen.SymbolDetails(sym, false),
                    Activate = () =>
                    {
                        var before = m.selectedEquipmentButtons.ToList();
                        G.Submit(btn.buttonComponent.gameObject);
                        var p = new List<string> { Loc.T(btn.selected ? "eq_on" : "eq_off", m.selectedEquipmentButtons.Count) };
                        // A fourth choice pushes the first one out.
                        foreach (var o in before) if (o != btn && !o.selected) p.Add(Loc.T("eq_dropped", G.Name(o.equipment.slotSymbol)));
                        return TextClean.Sentences(p);
                    },
                });
            }
            s.Add(Continue());
            return new List<NavSection> { s };
        }
    }

    /// <summary>A page of the story between levels, or the end of the game: the picture is described, the text read.</summary>
    internal sealed class StoryScreen : RunScreen
    {
        public override string Id => "story";
        public override string Name => Loc.T("scr_story");
        public override int Priority => 25;
        public override bool IsActive() => G.Playing && (G.State == GameState.StoryBeat || G.State == GameState.GameWon || G.State == GameState.DemoWon) && Main.StoryBeatManager.displayParent.localScale.y > 0.5f;
        protected override bool Silent => true;
        private static string _line = "";

        /// <summary>StoryBeatManager.ExecuteStoryBeat begins: the picture comes first.</summary>
        public static void Begins(StoryBeat b)
        {
            _line = "";
            string d = Describe.Story(b);
            if (d != null) Say.Story(d);
        }

        /// <summary>StoryBeatManager.TypeText.</summary>
        public static void Line(string text)
        {
            _line = string.Join(" ", TextClean.Lines(text).ToArray());
            Say.Story(_line);
        }

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("story", () => Name);
            var t = NavItem.Text("line", () => _line);
            t.Activate = Next;
            s.Add(t);
            var c = Continue();
            if (c != null) { c.Activate = Next; s.Add(c); }
            return new List<NavSection> { s };
        }

        /// <summary>The first press only finishes the typing; the text was read already, so one press goes on to the next page.</summary>
        private static string Next()
        {
            var m = Main.StoryBeatManager;
            if (m.storyTextDisplay.maxVisibleCharacters < m.storyTextDisplay.textInfo.characterCount) m.FastForward();
            G.Submit(Main.ContinueButtonManager.buttonComponent.gameObject);
            return null;
        }
    }

    /// <summary>The wheels spin, symbols act, the enemy strikes. The fight tells itself (Game/Fight); here are the keys.</summary>
    internal sealed class FightScreen : RunScreen
    {
        public override string Id => "fight";
        public override string Name => Loc.T("scr_fight");
        public override int Priority => 10;
        protected override bool Silent => true;
        protected override bool Fighting => true;
        protected override bool FillsBuffer => true;
        protected override float Grace => 0f;
        protected override float RebuildInterval => 0.25f;

        public override bool IsActive()
        {
            if (!G.Playing) return false;
            switch (G.State)
            {
                case GameState.NewLevel: case GameState.NewEncounter: case GameState.SetupSlots: case GameState.Spinning: case GameState.ExecutingSlots: case GameState.UsePowerUps:
                case GameState.PlayerAttack: case GameState.EncounterAttack: case GameState.EncounterDefeat: case GameState.MoveToNextEncounter: case GameState.AggroInterruption:
                    return true;
            }
            return false;
        }

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("fight", () => Name);
            if (G.Enemy != null) s.Add(new NavItem("enemy", Status.EnemyLine) { Details = Status.EnemyDetails });
            s.Add(new NavItem("you", Status.Player) { Details = Status.PlayerDetails });
            int n = 0;
            foreach (var w in Main.SpinnerWheelManager.Wheels)
            {
                if (!w.Unlocked) continue;
                int no = ++n; var wheel = w;
                s.Add(new NavItem("wheel_" + no, () => Loc.T("wh_n", no, Status.Wheel(wheel)))
                {
                    Details = () => wheel.IsSpinning || wheel.IsCursed ? new List<string>() : ShopScreen.SymbolDetails(wheel.SelectedSymbolDisplay.slotSymbol, true),
                });
            }
            return new List<NavSection> { s };
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Submit)
            {
                if (G.State == GameState.Spinning && Main.SpinnerWheelManager.spinSequence != null && Fight.AnySpinning) Main.SpinnerWheelManager.StopCurrentWheel();
                return true;
            }
            return base.HandleScreenKeys();
        }
    }

    /// <summary>A skill check: nothing is said, the game's own rising pitch is the information. Enter, Space or A strikes.</summary>
    internal sealed class CheckScreen : ModScreen
    {
        public override string Id => "check";
        public override string Name => Loc.T("scr_check");
        public override int Priority => 40;
        protected override bool Silent => true;
        protected override float Grace => 0f;
        protected override float RebuildInterval => 0f;
        public override bool IsActive() => G.Playing && Fight.Checking;
        protected override List<NavSection> BuildSections() => null;

        protected override bool HandleScreenKeys()
        {
            // The mod's update runs before the check looks at the input in the same frame: no delay is added.
            if (Keys.Submit) Main.SkillCheckManager.QueueInput();
            return true;
        }
    }

    /// <summary>After the wheels: power ups can be used for coins, then Continue ends the turn.</summary>
    internal sealed class PowerScreen : RunScreen
    {
        public override string Id => "powers";
        public override string Name => G.Table("Game State/Use Power Ups") ?? "Power ups";
        protected override bool Fighting => true;
        public override bool IsActive() => G.Playing && G.State == GameState.UsePowerUps && !Main.SpinnerWheelManager.NudgeModeEnabled && Main.PowerUpsManager.ActivePowerUpsCount > 0;
        /// <summary>One visit per turn: a skill check in between is not a new one.</summary>
        protected override string Context => Main.SaveGameManager.TutorialProgress.turnsPlayed.ToString();
        protected override bool QuietReturn => true;
        /// <summary>As in the game, so that a turn without power ups is one key.</summary>
        protected override string FirstFocus => "continue";
        protected override bool ReadyToAnnounce() => Main.ContinueButtonManager.ButtonVisible;
        protected override string Hint() => Loc.T("hint_powers");

        private static string Label(PowerUpButton b)
        {
            var p = b.PowerUp;
            var l = new List<string> { G.Name(p) };
            if (p is PowerUpPassive) l.Add(G.Low(G.Term(Main.LocalizationManager.powerUpsAlwayActive)));
            else
            {
                l.Add(Loc.N("st_coins", p.ExecuteCost));
                int left = p.usesPerFight != 999 ? Mathf.Min(b.usesLeft, b.usesPerFightLeft) : b.usesLeft;
                if (left <= 0) l.Add(Loc.T("pw_used_up"));
                else
                {
                    if (p.usesPerTurn != 99 || p.usesPerFight != 999) l.Add(Loc.N("pw_left", left));
                    if (Main.PlayerInventory.TotalCoins < p.ExecuteCost) l.Add(G.Low(G.Term(Main.LocalizationManager.miscNotEnoughCoins)));
                }
            }
            return string.Join(", ", l.ToArray());
        }

        protected override List<NavSection> BuildSections()
        {
            var active = new NavSection("powers", () => Loc.T("sec_powers"));
            var passive = new NavSection("passive", () => Loc.T("sec_passive"));
            int n = 0;
            foreach (var x in Main.PowerUpsManager.PowerUpButtonsInInventory.OrderBy(b => b.transform.GetSiblingIndex()))
            {
                var b = x; bool isPassive = b.PowerUp is PowerUpPassive;
                var i = new NavItem("power_" + b.PowerUp.name + n++, () => Label(b)) { Target = b.ButtonComponent != null ? b.ButtonComponent.gameObject : null, Details = () => ShopScreen.PowerDetails(b.PowerUp, true) };
                if (!isPassive)
                    i.Activate = () =>
                    {
                        if (!Main.PowerUpsManager.powerUpsCanvasGroup.interactable) return Loc.T("wait");
                        if (!b.ButtonComponent.interactable) return Loc.T("pw_used_up");
                        // The result is told by the fight; a lack of coins by the game's own message.
                        G.Submit(b.ButtonComponent.gameObject);
                        return null;
                    };
                (isPassive ? passive : active).Add(i);
            }
            active.Add(Continue());
            return new List<NavSection> { active, passive };
        }
    }

    /// <summary>The wrench: turning wheels by hand, one symbol at a time.</summary>
    internal sealed class NudgeScreen : RunScreen
    {
        public override string Id => "nudge";
        public override string Name => Loc.T("scr_nudge");
        public override int Priority => 30;
        protected override bool Fighting => true;
        public override bool IsActive() => G.Playing && Main.SpinnerWheelManager.NudgeModeEnabled && Main.SpinnerWheelManager.maxNudgesAvailable > 0;
        protected override string Message() => Left();
        protected override string Hint() => Loc.T("hint_nudge");
        private static string Left() => Loc.T("nd_left", Main.SpinnerWheelManager.NudgesLeft, Main.SpinnerWheelManager.WheelNudgesLeft);

        /// <summary>The symbol some steps away: the wheel's window shows the edges of its neighbours.</summary>
        private static string At(SpinnerWheel w, int steps)
        {
            float a = w.NormalizeAngle(w.SnapAngle(w.CurrentAngle) - steps * 45f);
            int keep = w.currentIndex, i = w.GetSymbolDisplayIndexFromAngle(a);
            w.currentIndex = keep;
            return G.Name(w.SlotSymbolDisplays[i].slotSymbol);
        }

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("wheels", () => Loc.T("sec_wheels"));
            int n = 0;
            foreach (var x in Main.SpinnerWheelManager.Wheels)
            {
                if (!x.Unlocked) continue;
                int no = ++n; var w = x;
                s.Add(new NavItem("wheel_" + no, () => Loc.T("wh_n", no, At(w, 0)) + (w.stepsNudgedThisTurn != 0 ? ", " + Loc.T("nd_by", w.stepsNudgedThisTurn.ToString("+0;-0")) : ""))
                {
                    Target = w.nudgeButtonUp.gameObject,
                    Details = () => new List<string> { Loc.T("nd_next", At(w, 1)), Loc.T("nd_previous", At(w, -1)) },
                    Adjust = dir =>
                    {
                        // The next step counts from a wheel at rest.
                        if (w.angleTween != null && DG.Tweening.TweenExtensions.IsActive(w.angleTween)) DG.Tweening.TweenExtensions.Complete(w.angleTween, true);
                        int before = w.stepsNudgedThisTurn;
                        string will = At(w, dir);
                        w.Nudge(dir);
                        return w.stepsNudgedThisTurn == before ? null : will + ". " + Left();
                    },
                });
            }
            s.Add(Continue(Loc.T("nd_done")));
            return new List<NavSection> { s };
        }
    }

    /// <summary>The upgrade shop between fights.</summary>
    internal sealed class ShopScreen : RunScreen
    {
        public override string Id => "shop";
        public override string Name => G.Table("Game State/Upgrade Shop") ?? "Upgrade shop";
        private static UpgradeShopManager Shop => Main.UpgradeShopManager;
        public override bool IsActive() => G.Playing && G.State == GameState.UpgradeShop && Shop.PickerActive && !Shop.SlotRemovalModeActive && !Shop.PowerUpRemovalModeActive;
        protected override string Context => Main.EncounterManager.CurrentEncounterIndex + "/" + Main.EncounterManager.EncountersDefeatedThisRun;
        protected override string Message() => Loc.N("st_coins", Main.PlayerInventory.TotalCoins);
        protected override string Hint() => Loc.T("hint_shop");
        protected override bool ReadyToAnnounce() => Time.unscaledTime - EnteredAt > 0.6f;
        private bool _rolling;

        internal static List<string> SymbolDetails(SlotSymbol s, bool level)
        {
            var l = new List<string>();
            if (s == null) return l;
            l.AddRange(G.Lines(s.GetDescription()));
            if (level && s.CurrentLevel > 0) l.Add(Loc.T("it_level", s.CurrentLevel, s.MaxLevel));
            if (s.IsCursed) l.Add(Loc.T("cursed_help"));
            Add(l, Describe.Item(s.Sprite));
            return l;
        }

        internal static List<string> PowerDetails(PowerUp p, bool level)
        {
            var l = G.Lines(p.GetDescription());
            if (level && p.CurrentLevel > 0) l.Add(Loc.T("it_level", p.CurrentLevel, p.MaxLevel));
            Add(l, Describe.Item(p.icon));
            return l;
        }

        private static string Label(UpgradeShopOption o)
        {
            var p = new List<string> { TextClean.Clean(o.displayName) };
            int level = o.slotSymbol != null ? o.slotSymbol.CurrentLevel : o.powerUp != null ? o.powerUp.CurrentLevel : 0;
            if (o.HasBeenBought) { p.Add(Loc.T("sh_sold")); return string.Join(", ", p.ToArray()); }
            if (o.isLevelUpOption) p.Add(Loc.T("sh_upgrade", level + 1));
            if (!o.interactivityEnabled) { p.Add(Loc.T("val_unavailable")); return string.Join(", ", p.ToArray()); }
            p.Add(o.upgradeCost == 0 ? Loc.T("sh_free") : Loc.N("st_coins", o.upgradeCost));
            if (Main.PlayerInventory.TotalCoins < o.upgradeCost) p.Add(Loc.T("sh_too_dear"));
            return string.Join(", ", p.ToArray());
        }

        private NavItem Option(string id, UpgradeShopOption x)
        {
            if (x == null) return null;
            var o = x;
            return new NavItem(id, () => Label(o))
            {
                Target = o.gameObject,
                Details = () =>
                {
                    var l = G.Lines(o.description);
                    // What the upgrade adds first, then the thing itself.
                    if (o.isLevelUpOption || o.HasBeenBought) l.AddRange(o.slotSymbol != null ? SymbolDetails(o.slotSymbol, true) : o.powerUp != null ? PowerDetails(o.powerUp, true) : new List<string>());
                    else Add(l, Describe.Item(o.slotSymbol != null ? o.slotSymbol.Sprite : o.powerUp != null ? o.powerUp.icon : null));
                    return l;
                },
                Activate = () =>
                {
                    if (o.HasBeenBought) return Loc.T("sh_sold");
                    if (!o.interactivityEnabled) return o == Shop.optionSlotRemoval ? Loc.T("sh_remove_min") : Loc.T("val_unavailable");
                    int before = Main.PlayerInventory.TotalCoins;
                    G.Submit(o.gameObject);
                    if (!o.HasBeenBought) return null;
                    return TextClean.Sentences(new[] { Loc.T(o.isLevelUpOption ? "sh_upgraded" : "sh_bought", TextClean.Clean(o.displayName)), Loc.N("sh_left", Main.PlayerInventory.TotalCoins) });
                },
            };
        }

        protected override List<NavSection> BuildSections()
        {
            var sym = new NavSection("symbols", () => G.Table("Upgrade Shop/Title Symbols") ?? "Symbols");
            for (int i = 0; i < Shop.OptionsSlotSymbols.Count; i++) sym.Add(Option("symbol_" + i, Shop.OptionsSlotSymbols[i]));
            sym.Add(Option("remove_symbol", Shop.optionSlotRemoval));
            sym.Add(Option("reroll", Shop.optionReroll));
            var pow = new NavSection("powers", () => G.Table("Upgrade Shop/Title Power Ups") ?? "Power ups");
            for (int i = 0; i < Shop.OptionsPowerUps.Count; i++) pow.Add(Option("power_" + i, Shop.OptionsPowerUps[i]));
            pow.Add(Option("remove_power", Shop.optionPowerupRemoval));
            var mine = new NavSection("mine", () => Loc.T("sec_mine"));
            foreach (var x in Icons())
            {
                var s = x.SlotSymbol;
                mine.Add(new NavItem("mine_" + s.name, () => Loc.T("it_name_level", G.Name(s), s.CurrentLevel)) { Target = x.gameObject, Details = () => SymbolDetails(s, true) });
            }
            foreach (var x in Main.PowerUpsManager.PowerUpsInInventory)
            {
                var p = x;
                mine.Add(new NavItem("mine_p_" + p.name, () => Loc.T("it_power_level", G.Name(p), p.CurrentLevel)) { Details = () => PowerDetails(p, true) });
            }
            var go = new NavSection("continue", () => Loc.T("sec_continue"));
            var leave = Continue(Loc.T("sh_leave"));
            if (leave != null)
            {
                // The game connects its button 0.75 seconds after the shop opens: an earlier press waits for that.
                var press = leave.Activate;
                leave.Activate = () =>
                {
                    float wait = EnteredAt + 0.9f - Time.unscaledTime;
                    if (wait <= 0f) return press();
                    Deferred.Run(() => { if (IsActive()) press(); }, wait);
                    return null;
                };
                go.Add(leave);
            }
            return new List<NavSection> { sym, pow, mine, go };
        }

        internal static IEnumerable<SlotSymbolInventoryIcon> Icons() =>
            Main.SpinnerWheelManager.slotsInventoryLayoutGroup.GetComponentsInChildren<SlotSymbolInventoryIcon>().Where(i => Main.SpinnerWheelManager.SlotSymbolsInInventory.Contains(i.SlotSymbol));

        protected override void OnUpdate()
        {
            // A re-roll replaces the offers one by one.
            bool now = Shop.rerollCoroutine != null;
            if (_rolling && !now) 
            {
                Rebuild(false);
                int i = Shop.OptionsSlotSymbols.FindIndex(o => !o.HasBeenBought);
                if (i >= 0) Nav.FocusId("symbol_" + i);
                Say.Event(Loc.T("sh_rerolled"));
                Nav.AnnounceCurrent();
            }
            _rolling = now;
        }
    }

    /// <summary>Choosing what to throw away in the shop.</summary>
    internal sealed class RemovalScreen : RunScreen
    {
        public override string Id => "removal";
        private static bool Symbols => Main.UpgradeShopManager.SlotRemovalModeActive;
        public override string Name => G.Term(Symbols ? Main.LocalizationManager.upgradeShopOptionRemoveSymbol : Main.LocalizationManager.upgradeShopOptionRemovePowerUp);
        public override bool IsActive() => G.Playing && G.State == GameState.UpgradeShop && (Main.UpgradeShopManager.SlotRemovalModeActive || Main.UpgradeShopManager.PowerUpRemovalModeActive);
        protected override string Message() => Loc.T("rm_what");

        private static string Done(string name) => TextClean.Sentences(new[] { Loc.T("rm_done", name), Fight.LastCoins > 0 ? Loc.N("out_coins", Fight.LastCoins) : null });

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("things", () => Name);
            if (Symbols)
                foreach (var x in ShopScreen.Icons())
                {
                    var icon = x; var sym = x.SlotSymbol;
                    s.Add(new NavItem("rm_" + sym.name, () => Loc.T("it_name_level", G.Name(sym), sym.CurrentLevel))
                    {
                        Target = icon.gameObject, Details = () => ShopScreen.SymbolDetails(sym, true),
                        Activate = () => { Fight.LastCoins = 0; G.Submit(icon.gameObject); return Main.SpinnerWheelManager.SlotSymbolsInInventory.Contains(sym) ? null : Done(G.Name(sym)); },
                    });
                }
            else
                foreach (var x in Main.PowerUpsManager.PowerUpButtonsInInventory)
                {
                    var b = x; var p = x.PowerUp;
                    s.Add(new NavItem("rm_" + p.name, () => Loc.T("it_name_level", G.Name(p), p.CurrentLevel))
                    {
                        Target = b.ButtonComponent.gameObject, Details = () => ShopScreen.PowerDetails(p, true),
                        Activate = () => { Fight.LastCoins = 0; G.Submit(b.ButtonComponent.gameObject); return Main.PowerUpsManager.PowerUpsInInventory.Contains(p) ? null : Done(G.Name(p)); },
                    });
                }
            s.Add(Continue(Loc.T("rm_cancel")));
            return new List<NavSection> { s };
        }

        protected override bool HandleScreenKeys()
        {
            if (!Keys.Ctrl && !Keys.Alt && Keys.Down(KeyCode.Backspace))
            {
                if (Symbols) Main.UpgradeShopManager.CancelSlotRemoval(); else Main.UpgradeShopManager.CancelPowerUpRemoval();
                return true;
            }
            return base.HandleScreenKeys();
        }
    }

    /// <summary>The end of a run: the score, the chips and what was unlocked.</summary>
    internal sealed class GameOverScreen : ModScreen
    {
        public override string Id => "game_over";
        public override int Priority => 45;
        public override string Name => TextClean.Soft(G.Term(Main.LocalizationManager.gameOverTitle));
        public override bool IsActive() => G.State == GameState.GameOver && Main.UIManager.currentScreen == Main.UIManager.gameOverScreen;
        /// <summary>The numbers count up and the unlocked things appear one by one; the arrow button comes last.</summary>
        protected override bool ReadyToAnnounce() => Main.ContinueButtonManager.ButtonVisible && Time.unscaledTime - EnteredAt > 1f;
        protected override float MaxWait => 15f;
        protected override string FirstFocus => "score";

        private static int _oldBest;
        private sealed class Found { public string Name, Description; public Sprite Icon; }
        private static readonly List<Found> Unlocked = new List<Found>();

        /// <summary>UnlockManager.SpawnUnlockIcon.</summary>
        public static void Unlock(Sprite icon, string name, string description)
        {
            Unlocked.Add(new Found { Icon = icon, Name = TextClean.Clean(name), Description = description });
            Say.Event(Loc.T("go_unlocked", TextClean.Clean(name)));
        }

        protected override void OnEnter() { Unlocked.Clear(); _oldBest = Main.ScoreManager.CurrentHighscore; }

        protected override string Message() => Unlocked.Count > 0 ? Loc.N("go_unlocked_n", Unlocked.Count) : null;

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("result", () => Name);
            var sc = Main.ScoreManager;
            s.Add(NavItem.Text("score", () => Loc.T(sc.CurrentScore > _oldBest ? "go_score_best" : "go_score", sc.CurrentScore)));
            s.Add(NavItem.Text("best", () => Loc.T("go_best", sc.CurrentHighscore)));
            s.Add(NavItem.Text("chips", () => Loc.T("go_chips", sc.ChipsEarnedThisRun, Main.PlayerInventory.Chips)));
            for (int i = 0; i < Unlocked.Count; i++)
            {
                var u = Unlocked[i];
                s.Add(new NavItem("unlocked_" + i, () => Loc.T("go_unlocked", u.Name)) { Details = () => { var l = G.Lines(u.Description); string d = Describe.Item(u.Icon); if (d != null) l.Add(d); return l; } });
            }
            var c = Main.ContinueButtonManager;
            if (c.ButtonVisible)
                s.Add(new NavItem("continue", () => Loc.T("go_continue")) { Target = c.buttonComponent.gameObject, Activate = () => { G.Submit(c.buttonComponent.gameObject); return null; } });
            return new List<NavSection> { s };
        }
    }
}
