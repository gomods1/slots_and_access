#if DEV
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SlotsAndAccess.Nav;
using UnityEngine;

namespace SlotsAndAccess.Core
{
    /// <summary>
    /// Development builds only: tools/dev.py writes dev-cmd.txt, the mod runs its lines in order (one per frame) and writes
    /// dev-done.txt with the first line's id when the last one has finished. Works without window focus. Commands:
    /// key ctrl+up | wait MS | screen ID [SECONDS] (until that mod screen is active) | gs STATE [SECONDS] (until that game state) |
    /// dump NAME [all] | state | shot NAME | focus ITEM-ID-PREFIX | speed N | lang CODE | data | bindings | sprites |
    /// coins N | chips N | hp N | ehp N | shield N | kill | sym NAME[,NAME..] (next outcomes) | give SYMBOL | power NAME | next ENCOUNTER | level N |
    /// go STATE | stun | poison N | curse symbol/wheel | fast 0/1 | unlockall | tutorials | skip (story, splash) | check (press now) | unlock
    /// </summary>
    internal static class Dev
    {
        private static readonly Queue<string> Queue = new Queue<string>();
        private static string _id;
        private static float _until;
        private static string _screen, _gs;
        private static float _focusEnd;
        /// <summary>Kept through the game's own changes of the time scale (it sets 1 at every state change).</summary>
        private static float _speed = 1f;

        private static string At(string f) => Path.Combine(Plugin.Dir, f);

        public static void Tick()
        {
            Application.runInBackground = true;
            Keys.Injected.Clear();
            if (_speed != 1f && Time.timeScale == 1f) Time.timeScale = _speed;
            // Tests do not wait for the title sequence.
            if (Main.GameManager != null && Main.GameManager.CurrentGameState == GameState.SplashScreen && Main.StartSequenceManager.clicksQueued == 0) Main.StartSequenceManager.clicksQueued = 1;
            if (_id == null) Load();
            if (_id == null) return;
            if (_screen != null)
            {
                if (ScreenRouter.Active?.Id == _screen) { _screen = null; _until = 0f; }
                else if (Time.unscaledTime < _until) return;
                else { Log.Speech("dev", "TIMEOUT waiting for screen " + _screen + ", now " + (ScreenRouter.Active?.Id ?? "none")); _screen = null; Queue.Clear(); }
            }
            if (_gs != null)
            {
                if (Main.GameManager != null && (Main.GameManager.CurrentGameState.ToString() == _gs || (_gs == "ready" && Main.GameManager.CurrentGameState != GameState.SplashScreen && Main.GameManager.CurrentGameState != GameState.NoState))) { _gs = null; _until = 0f; }
                else if (Time.unscaledTime < _until) return;
                else { Log.Speech("dev", "TIMEOUT waiting for state " + _gs + ", now " + Main.GameManager?.CurrentGameState); _gs = null; Queue.Clear(); }
            }
            if (Time.unscaledTime < _until) return;
            if (Queue.Count == 0) { File.WriteAllText(At("dev-done.txt"), _id); _id = null; return; }
            string line = Queue.Dequeue();
            try { Run(line); }
            catch (Exception ex) { Log.Speech("dev", "FAILED " + line + ": " + (ex.InnerException ?? ex).Message); Log.Error("dev " + line + ": " + ex); }
        }

        private static void Load()
        {
            string p = At("dev-cmd.txt");
            if (!File.Exists(p)) return;
            string[] lines;
            try { lines = File.ReadAllLines(p); File.Delete(p); } catch (IOException) { return; }
            if (lines.Length == 0) return;
            _id = lines[0];
            for (int i = 1; i < lines.Length; i++) if (lines[i].Trim().Length > 0) Queue.Enqueue(lines[i].Trim());
        }

        private static SlotSymbol Sym(string n) => Main.BalancingConfig.AllSlotSymbols.First(s => s.DisplayName.Replace(" ", "").StartsWith(n, StringComparison.OrdinalIgnoreCase));
        private static PowerUp Pow(string n) => Main.BalancingConfig.AllPowerUps.First(s => s.displayName.Replace(" ", "").StartsWith(n, StringComparison.OrdinalIgnoreCase));

        private static void Run(string line)
        {
            string[] a = line.Split(' ');
            switch (a[0])
            {
                case "key":
                    foreach (var n in a[1].Split('+')) Keys.Injected.Add(Code(n));
                    Log.Speech("key", a[1]);
                    _until = Time.unscaledTime + 0.06f;
                    break;
                case "wait": _until = Time.unscaledTime + float.Parse(a[1]) / 1000f; break;
                case "screen": _screen = a[1]; _until = Time.unscaledTime + (a.Length > 2 ? float.Parse(a[2]) : 15f); break;
                case "gs": _gs = a[1]; _until = Time.unscaledTime + (a.Length > 2 ? float.Parse(a[2]) : 20f); break;
                case "dump": DevDump.Inactive = a.Length > 2; File.WriteAllText(At("dump_" + a[1] + ".txt"), DevDump.Build(), Encoding.UTF8); break;
                case "sprites": DevDump.ExportSprites(); break;
                case "data": File.WriteAllText(At("dump_data.txt"), DevData.Build(), Encoding.UTF8); break;
                case "bindings": File.WriteAllText(At("dump_bindings.txt"), DevData.Bindings(), Encoding.UTF8); break;
                case "speed": _speed = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture); if (Time.timeScale > 0f) Time.timeScale = _speed; break;
                case "lang": Main.SettingsManager.SetLanguage(a[1]); break;
                case "coins": Main.UIFeedbackManager.SpawnCoins(int.Parse(a[1]), true); break;
                case "chips": Main.PlayerInventory.CheatAddChips(int.Parse(a[1])); break;
                case "hp": Main.HealthManager.SetHealth(float.Parse(a[1])); break;
                case "maxhp": Main.HealthManager.IncreaseMaxHealth(float.Parse(a[1])); break;
                case "shield": Main.HealthManager.AddShields(float.Parse(a[1])); break;
                case "ehp": Main.EncounterManager.CurrentEncounter.currentHealth = float.Parse(a[1]); break;
                case "kill": Main.EncounterManager.DefeatEncounterCheat(); break;
                case "lastfight": Main.EncounterManager.currentEncountersQueue.Clear(); break;
                case "lucky": Main.BalancingConfig.baseLuckValue = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture); break;
                case "aggro": Main.EncounterManager.CurrentEncounter.maxRespins = int.Parse(a[1]); Main.EncounterManager.CurrentEncounter.useAggro = true; break;
                case "stun": Main.EncounterManager.CurrentEncounter.Stun(); break;
                case "poison": Main.EncounterManager.CurrentEncounter.AddPoison(float.Parse(a[1])); break;
                case "curse": if (a[1] == "wheel") Main.SpinnerWheelManager.CurseWheels(1); else Main.SpinnerWheelManager.CurseRandomSymbol(); break;
                case "sym": Main.SpinnerWheelManager.overwriteOutcome.Clear(); foreach (var n in a[1].Split(',')) Main.SpinnerWheelManager.OverrideNextSymbolOutcome(Sym(n)); break;
                case "give": Main.SpinnerWheelManager.AddSlotSymbol(Sym(a[1])); break;
                case "power": Main.PowerUpsManager.CheatsOnlyAddPowerup(Pow(a[1])); break;
                case "act":
                    // The enemy's next action, whatever it had planned: act Shield 20
                {
                    var e = Main.EncounterManager.CurrentEncounter; int v = a.Length > 2 ? int.Parse(a[2]) : 5;
                    e.specialActions = new List<Encounter.SpecialAction>(e.specialActions.Where(x => x.atAttackIndex != e.AttacksExecuted));
                    e.specialActions.Add(new Encounter.SpecialAction { atAttackIndex = e.AttacksExecuted, type = (Encounter.SpecialAction.Type)Enum.Parse(typeof(Encounter.SpecialAction.Type), a[1]), physicalStrength = v, physicalAttacks = 3, magicalStrength = 4, magicalAttacks = 1, shieldStrength = v, healStrength = v, spawnCoinsAmount = v, stealCoinsAmount = v });
                    break;
                }
                case "next":
                {
                    // The next encounter: next Bandit
                    var all = Main.EncounterManager.allEncounters; var e = all.First(x => x.displayName.Replace(" ", "").StartsWith(a[1], StringComparison.OrdinalIgnoreCase));
                    var rest = Main.EncounterManager.currentEncountersQueue.ToArray(); Main.EncounterManager.currentEncountersQueue.Clear();
                    Main.EncounterManager.currentEncountersQueue.Enqueue(e); foreach (var r in rest) Main.EncounterManager.currentEncountersQueue.Enqueue(r);
                    break;
                }
                case "level": Main.LevelManager.currentLevel = Main.BalancingConfig.Levels[int.Parse(a[1])]; Main.GameManager.SwitchState(GameState.NewLevel, Main.GameManager.gameObject); break;
                case "story": Main.StoryBeatManager.StartCoroutine(Main.StoryBeatManager.ExecuteStoryBeat(a[1] == "won" ? Main.StoryBeatManager.storyBeatGameWon : Main.BalancingConfig.Levels[int.Parse(a[1])].storyBeat)); break;
                case "go": Main.GameManager.SwitchState((GameState)Enum.Parse(typeof(GameState), a[1]), Main.GameManager.gameObject); break;
                case "fast": Main.SettingsManager.SetFastMode(a[1] == "1"); break;
                case "unlocklevels": Main.LevelManager.UnlockAllLevels(); break;
                case "arena": Main.EndlessModeManager.UnlockArenaMode(); break;
                case "tutorials": Main.SaveGameManager.ResetTutorialProgress(); break;
                case "skip": Main.StartSequenceManager.Click(); break;
                case "cheatcheck": Main.SkillCheckManager.OverrideSkillCheckDuration(); break;
                case "new": Main.GameManager.StartNewGame(a.Length > 1 ? GameMode.Endless : GameMode.Campaign); break;
                case "visuals":
                {
                    // Only a level's scenery, without playing it.
                    var l = a[1] == "arena" ? Main.BalancingConfig.EndlessModeLevel : Main.BalancingConfig.Levels[int.Parse(a[1])]; var lm = Main.LevelManager;
                    if (Main.EncounterManager.currentEncounter) Main.EncounterManager.currentEncounter.animationParent.gameObject.SetActive(false); lm.ResetLevelVisuals(); lm.levelVisuals = UnityEngine.Object.Instantiate(l.levelVisuals, lm.levelVisualsPositionAnchor.position, Quaternion.identity);
                    Main.ColorSchemeManager.BlendTo(l.colorScheme, 0.05f, lm); Main.LidManager.OpenEncounterLid(); break;
                }
                case "picture": Main.StoryBeatManager.illustrationDisplay.sprite = (a[1] == "won" ? Main.StoryBeatManager.storyBeatGameWon : Main.BalancingConfig.Levels[int.Parse(a[1])].storyBeat).illustration; Main.StoryBeatManager.ShowDisplay(); break;
                case "use": Main.PowerUpsManager.PowerUpButtonsInInventory[int.Parse(a[1])].Execute(); break;
                case "submit": { var o = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject; UnityEngine.EventSystems.ExecuteEvents.Execute(o, new UnityEngine.EventSystems.BaseEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.submitHandler); break; }
                case "stop": Main.SpinnerWheelManager.StopCurrentWheel(); break;
                case "press": Main.SkillCheckManager.QueueInput(); break;
                case "continue": Main.ContinueButtonManager.buttonComponent.onClick.Invoke(); break;
                case "equip": foreach (var b in Main.EquipmentSelectionManager.selectionButtonLayoutGroup.GetComponentsInChildren<EquipmentSelectionButton>()) if (a[1].Split(',').Contains(b.equipment.slotSymbol.DisplayName.Replace(" ", ""))) b.Click(); break;
                case "enter": Main.LevelSelectionManager.selectionButtons[int.Parse(a[1])].EnterLevel(); break;
                case "campaign":
                {
                    // Plays the whole campaign by itself, a new language at every level, until the ending or for so many seconds.
                    if (_autoEnd == 0f) { _autoEnd = Time.unscaledTime + float.Parse(a[1]); _autoLevel = null; }
                    if (Time.unscaledTime > _autoEnd || Main.GameManager.CurrentGameState == GameState.NoGameSession) { _autoEnd = 0f; Log.Speech("dev", "campaign over: " + State()); break; }
                    Auto();
                    { var rest = Queue.ToArray(); Queue.Clear(); Queue.Enqueue(line); foreach (var r in rest) Queue.Enqueue(r); }
                    break;
                }
                case "perfect":
                {
                    // Strikes the running skill check at its best moment (up to 5 seconds).
                    var k = Main.SkillCheckManager;
                    if (_focusEnd == 0f) _focusEnd = Time.unscaledTime + 5f;
                    bool hit = k.SkillCheckInProgress && (k.skillCheckAVisible ? k.skillCheckAFill.size.y / k.skillCheckAFillFullY > 0.93f : k.skillCheckCVisible && k.skillCheckCAccuracy > 0.95f);
                    if (hit || Time.unscaledTime > _focusEnd) { _focusEnd = 0f; Keys.Injected.Add(KeyCode.Return); break; }
                    { var rest = Queue.ToArray(); Queue.Clear(); Queue.Enqueue(line); foreach (var r in rest) Queue.Enqueue(r); }
                    break;
                }
                case "pause": Main.GameManager.PauseGame(); break;
                case "unpause": Main.GameManager.UnPauseGame(); break;
                case "unlock": Main.UnlockManager.StartCoroutine(Main.UnlockManager.CheckIfUnlockSomething(99)); break;
                case "focus":
                    // Waits up to 3 seconds for the item to appear.
                    if (_focusEnd == 0f) _focusEnd = Time.unscaledTime + 3f;
                    if (ScreenRouter.Active != null && ScreenRouter.Active.Nav.FocusPrefix(line.Substring(6))) { _focusEnd = 0f; break; }
                    if (Time.unscaledTime > _focusEnd) { _focusEnd = 0f; Log.Speech("dev", "nothing to focus: " + line.Substring(6)); break; }
                    { var rest = Queue.ToArray(); Queue.Clear(); Queue.Enqueue(line); foreach (var r in rest) Queue.Enqueue(r); }
                    break;
                case "shot": ScreenCapture.CaptureScreenshot(At("shot_" + a[1] + ".png")); _until = Time.unscaledTime + 0.15f; break;
                case "state": Log.Speech("dev", State()); break;
                default: throw new ArgumentException("unknown command");
            }
        }

        private static float _autoEnd, _autoNext;
        private static Level _autoLevel;
        private static readonly string[] AutoLangs = { "en", "de", "fr", "it", "es", "pt-BR", "ru", "zh-Hans", "ja", "ko" };

        private static void Auto()
        {
            var l = Main.LevelManager.currentLevel;
            if (l != null && l != _autoLevel) { _autoLevel = l; string c = AutoLangs[Math.Max(0, Main.BalancingConfig.Levels.IndexOf(l)) % AutoLangs.Length]; Log.Speech("dev", "language " + c); Main.SettingsManager.SetLanguage(c); }
            // One enemy per level is enough: the last one.
            var q = Main.EncounterManager.currentEncountersQueue;
            while (q.Count > 1) q.Dequeue();
            if (Time.unscaledTime < _autoNext) return;
            _autoNext = Time.unscaledTime + 0.12f;
            Keys.Injected.Clear();
            switch (ScreenRouter.Active?.Id)
            {
                case "fight":
                    if (Main.GameManager.CurrentGameState != GameState.Spinning || Main.EncounterManager.CurrentEncounter == null) return;
                    // One stopped wheel, then the next enemy.
                    if (Main.SpinnerWheelManager.Wheels.Count(w => w.Unlocked && w.IsSpinning) >= 3) Keys.Injected.Add(KeyCode.Space);
                    else Main.EncounterManager.DefeatEncounterCheat();
                    break;
                case "shop": ScreenRouter.Active.Nav.FocusId("continue"); Keys.Injected.Add(KeyCode.Return); _autoNext += 0.2f; break;
                case "powers": case "story": case "levels": Keys.Injected.Add(KeyCode.Return); break;
            }
        }

        private static string State()
        {
            var e = Main.EncounterManager.CurrentEncounter;
            var es = UnityEngine.EventSystems.EventSystem.current;
            return "game state " + Main.GameManager.CurrentGameState + ", mod screen " + (ScreenRouter.Active?.Id ?? "none") + ", paused " + Main.GameManager.GamePaused
                + ", ui " + (Main.UIManager.currentScreen ? Main.UIManager.currentScreen.name : "none") + ", hp " + Main.HealthManager.CurrentHealth + "/" + Main.HealthManager.MaxHealth + " shield " + Main.HealthManager.CurrentShield
                + ", coins " + Main.PlayerInventory.TotalCoins + ", chips " + Main.PlayerInventory.Chips + ", level " + (Main.LevelManager.currentLevel ? Main.LevelManager.currentLevel.displayName : "none")
                + ", encounter " + (e ? e.displayName + " " + e.CurrentHealth + "/" + e.FullHealth + " shield " + e.CurrentShield : "none") + " index " + Main.EncounterManager.CurrentEncounterIndex
                + ", symbols " + string.Join(" ", (Main.SpinnerWheelManager.SlotSymbolsInInventory ?? new List<SlotSymbol>()).Select(s => s.DisplayName + s.CurrentLevel))
                + ", powers " + string.Join(" ", Main.PowerUpsManager.PowerUpsInInventory.Select(s => s.displayName + s.CurrentLevel))
                + ", language " + Loc.LangCode + ", time scale " + Time.timeScale + ", selected " + (es && es.currentSelectedGameObject ? es.currentSelectedGameObject.name : "none") + ", nav events " + (es && es.sendNavigationEvents);
        }

        private static KeyCode Code(string n)
        {
            switch (n)
            {
                case "ctrl": return KeyCode.LeftControl;
                case "shift": return KeyCode.LeftShift;
                case "up": return KeyCode.UpArrow;
                case "down": return KeyCode.DownArrow;
                case "left": return KeyCode.LeftArrow;
                case "right": return KeyCode.RightArrow;
                case "enter": return KeyCode.Return;
                case "back": return KeyCode.Backspace;
                case "esc": return KeyCode.Escape;
                default: return (KeyCode)Enum.Parse(typeof(KeyCode), n, true);
            }
        }
    }

    /// <summary>What the game holds: symbols, power ups, levels, enemies, modifiers and key bindings, as text.</summary>
    internal static class DevData
    {
        private static string One(string s) => (s ?? "").Replace("\n", "\\n");

        public static string Build()
        {
            var sb = new StringBuilder();
            var c = Main.BalancingConfig;
            sb.AppendLine("spin speed " + c.baseSpinSpeedWheels + ", crit neighbours " + c.criticalMustBeNeighbors + ", mega x" + c.megaCriticalMultiplier + ", max crit respins " + c.maxCritRespins + ", ignore max shield " + c.ignoreMaxShield + ", luck " + c.baseLuckValue
                + ", quick kill " + string.Join(",", c.quickKillRewards) + ", rerolls " + c.maxRerolls + ", max coins " + Main.PlayerInventory.MaxCoins + ", max symbols " + Main.SpinnerWheelManager.MaxSymbols + ", max powers " + Main.PowerUpsManager.MaxPowerUps);
            var sk = Main.SkillCheckManager;
            sb.AppendLine("skill A duration " + sk.skillCheckADuration + " crit " + sk.skillCheckACriticalSuccessThreshold + " curve " + Curve(sk.skillCheckAEaseCurve));
            sb.AppendLine("skill B move " + sk.skillCheckBMoveSpeed + " freq " + sk.skillCheckBHitFrequency + " crit " + sk.skillCheckBCriticalSuccessThreshold + " curve " + Curve(sk.skillCheckBEaseCurve));
            sb.AppendLine("skill C duration " + sk.skillCheckCDuration + " crit " + sk.skillCheckCCriticalSuccessThreshold + " curve " + Curve(sk.skillCheckCEaseCurve));
            foreach (var s in c.AllSlotSymbols)
                sb.AppendLine("SYMBOL\t" + s.name + "\t" + s.DisplayName + "\t" + s.displayNameLocalized.GetLocalizedString() + "\t" + s.GetType().Name + "\tsprite " + s.Sprite?.name + "\tcheck " + s.skillCheck + " " + s.skillCheckDurationMinMax + "\tequip " + s.IsEquipment + "\tunlock " + s.unlockFromLevel + "\tbuy from " + s.canBuyFromLevel + "\tmax " + s.MaxLevel + "\tnested " + (s.nestedSymbol ? s.nestedSymbol.DisplayName : "") + "\t" + One(s.GetDescription()));
            foreach (var p in c.AllPowerUps)
                sb.AppendLine("POWER\t" + p.name + "\t" + p.displayName + "\t" + p.displayNameLocalized.GetLocalizedString() + "\t" + p.GetType().Name + "\tsprite " + p.icon?.name + "\tcheck " + (p is PowerUpAttack pa ? pa.skillcheck.ToString() : "") + "\tunlock " + p.unlockFromLevel + "\tmax " + p.MaxLevel + "\tuses " + p.usesPerTurn + "/" + p.usesPerFight + "\t" + One(p.GetDescription()));
            foreach (var m in c.Modifiers)
                sb.AppendLine("MODIFIER\t" + m.ModType + "\tmax " + m.maxLevel + "\ticon " + m.icon?.name + "\t" + string.Join("/", m.LevelCosts) + "\t" + One(m.Description()));
            foreach (var l in c.Levels.Concat(new[] { c.EndlessModeLevel }))
            {
                sb.AppendLine("LEVEL\t" + l.name + "\t" + l.displayName + "\t" + l.displayNameLocalized.GetLocalizedString() + "\tvisuals " + (l.levelVisuals ? l.levelVisuals.name : "") + "\tstory " + (l.storyBeat ? l.storyBeat.name + " " + l.storyBeat.illustration?.name + " x" + l.storyBeat.LocalizedStoryText.Length : "none"));
                foreach (var e in l.encounters)
                    sb.AppendLine("ENEMY\t" + e.name + "\t" + e.displayName + "\t" + e.displayNameLocalized.GetLocalizedString() + "\tsprite " + e.mainSprite?.name + "\tparts " + string.Join(",", e.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.sprite).Select(r => r.sprite.name).Distinct())
                        + "\taggro " + e.UseAggro + " " + e.MaxRespins + "\tshield " + e.FullShield + "\tactions " + string.Join(",", e.specialActions.Select(x => x.atAttackIndex + ":" + x.type)) + "\tlines " + string.Join(" | ", (e.dialogueLines ?? new List<UnityEngine.Localization.LocalizedString>()).Select(x => One(x.GetLocalizedString()))));
            }
            foreach (var b in new[] { Main.StoryBeatManager.storyBeatGameWon, Main.StoryBeatManager.storyBeatDemoWon }) sb.AppendLine("STORY\t" + b.name + "\t" + b.illustration?.name + "\tx" + b.LocalizedStoryText.Length);
            foreach (var n in UnityEngine.Object.FindObjectsByType<TutorialNote>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine("NOTE\t" + n.name + "\t" + One(n.tutorialTextLocalized.GetLocalizedString()));
            return sb.ToString();
        }

        private static string Curve(AnimationCurve c) => string.Join(" ", Enumerable.Range(0, 11).Select(i => c.Evaluate(i / 10f).ToString("0.00")));

        public static string Bindings()
        {
            var sb = new StringBuilder();
            foreach (var a in Resources.FindObjectsOfTypeAll<UnityEngine.InputSystem.InputActionAsset>())
                foreach (var m in a.actionMaps) foreach (var act in m.actions) sb.AppendLine(a.name + "\t" + m.name + "\t" + act.name + "\t" + (act.enabled ? "on" : "off") + "\t" + string.Join(", ", act.bindings.Select(b => b.effectivePath)));
            var im = Main.Instance.GetComponentInChildren<InputManager>() ?? UnityEngine.Object.FindFirstObjectByType<InputManager>();
            if (im) sb.AppendLine("InputManager: interact " + im.interactAction?.action?.name + ", click " + im.clickAction?.action?.name + ", menu " + im.menuAction?.action?.name + ", uiClick " + im.uiClickAction?.action?.name + ", uiSubmit " + im.uiSubmitAction?.action?.name + ", uiCancel " + im.uiCancelAction?.action?.name);
            var es = UnityEngine.EventSystems.EventSystem.current; sb.AppendLine("module " + es?.currentInputModule?.GetType().FullName);
            return sb.ToString();
        }
    }
}
#endif
