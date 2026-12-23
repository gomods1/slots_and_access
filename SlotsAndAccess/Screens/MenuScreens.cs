using System.Collections.Generic;
using System.Linq;
using SlotsAndAccess.Core;
using SlotsAndAccess.Game;
using SlotsAndAccess.Nav;
using SlotsAndAccess.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotsAndAccess.GameScreens
{
    /// <summary>A screen of the game's menu system. It counts as open once the game shows it, not while it still slides in.</summary>
    internal abstract class MenuPage : ModScreen
    {
        protected abstract UIScreenUGUI Page { get; }
        public override int Priority => 50;
        public override bool IsActive() => Main.UIManager != null && Page != null && Main.UIManager.currentScreen == Page && Page.rootTransform.gameObject.activeInHierarchy;
        protected override float MaxWait => 1.5f;

        /// <summary>Counts how often play was interrupted: coming back from a page opened here keeps the place in the list.</summary>
        public static int Visit;
        protected override string Context => Visit.ToString();

        /// <summary>Backspace does what the page's Back button does; Escape is the game's own.</summary>
        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Down(KeyCode.Backspace)) return false;
            if (Main.UIManager.ScreenHistoryDepth > 0 || Main.GameManager.CurrentGameState != GameState.NoGameSession) Main.UIManager.CloseCurrentUIScreen();
            else Say.Text(Loc.T("nav_top_level"));
            return true;
        }
    }

    /// <summary>The start menu and the pause menu: the same list, the second one with Continue.</summary>
    internal sealed class MainMenuScreen : MenuPage
    {
        private readonly bool _pause;
        public MainMenuScreen(bool pause) { _pause = pause; }
        public override string Id => _pause ? "pause" : "main_menu";
        public override string Name => Loc.T(_pause ? "scr_pause" : "scr_main_menu");
        protected override UIScreenUGUI Page => _pause ? Main.UIManager.pauseMenuScreen : Main.UIManager.startMenuScreen;
        private static bool _shown;

        protected override string Message()
        {
            if (_pause) return G.Enemy != null ? Fight.EnemyShort() : G.State == GameState.UpgradeShop ? G.Table("Game State/Upgrade Shop") : null;
            if (_shown) return null;
            _shown = true;
            return Describe.Scene("table");
        }

        protected override string Hint() => _pause ? null : Loc.T("hint_menu");

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("menu", () => Name);
            if (Page is PauseScreenUGui p) Fill(s, p.m_ContinueButton, p.m_NewGameButton, p.m_EndlessModeButton, p.m_ModifierShopButton, p.m_ProgressButton, p.m_SettingsButton, p.m_CreditsButton, p.m_QuitButton);
            else if (Page is StartMenuUGUI m) Fill(s, null, m.m_NewGameButton, m.m_EndlessModeButton, m.m_ModifierShopButton, m.m_ProgressButton, m.m_SettingsButton, m.m_CreditsButton, m.m_QuitButton);
            var mobile = Page.rootTransform.GetComponentInChildren<URLOpener>(false);
            if (mobile != null) s.Add(UiItems.Button("mobile", mobile.GetComponent<Button>(), () => Loc.T("ui_web", UiItems.Label(mobile.gameObject))));
            return new List<NavSection> { s };
        }

        private static void Fill(NavSection s, Button cont, Button fresh, Button arena, Button mods, Button progress, Button settings, Button credits, Button quit)
        {
            s.Add(UiItems.Button("continue", cont));
            s.Add(UiItems.Button("new", fresh));
            var a = UiItems.Button("arena", arena, () => Main.EndlessModeManager.ArenaModeUnlocked ? UiItems.Label(arena.gameObject)
                : Loc.T("ui_locked", UiItems.Label(arena.gameObject), G.Term(Main.LocalizationManager.miscArenaLockedMessage)));
            if (a != null)
            {
                var go = a.Activate;
                a.Activate = () => Main.EndlessModeManager.ArenaModeUnlocked ? go() : G.Term(Main.LocalizationManager.miscArenaLockedMessage);
                s.Add(a);
            }
            s.Add(UiItems.Button("mods", mods));
            s.Add(UiItems.Button("progress", progress));
            // Three buttons are pictures only.
            s.Add(UiItems.Button("settings", settings, () => G.Table("UI/Settings/Title Settings") ?? "Settings"));
            s.Add(Menus.SettingsScreen.EntryItem());
            s.Add(UiItems.Button("credits", credits, () => G.Table("UI/Credits/Title Credits") ?? "Credits"));
            s.Add(UiItems.Button("quit", quit, () => Loc.T("ui_quit"), () => { ConfirmScreen.Topic = Loc.T("ask_quit"); return null; }));
        }
    }

    /// <summary>"Are you sure?"</summary>
    internal sealed class ConfirmScreen : ModScreen
    {
        /// <summary>What is asked, for the questions the game leaves without a text.</summary>
        public static string Topic;
        public override string Id => "confirm";
        public override int Priority => 90;
        public override string Name => TextClean.Soft(G.Term(Main.LocalizationManager.safetyDialogueHeader));
        public override bool IsActive() => Main.UIManager != null && Main.UIManager.SafetyDialogueActive;
        protected override string Message()
        {
            string m = TextClean.Clean(Main.UIManager.safetyDialogueMessage.text);
            string t = Topic;
            Topic = null;
            return string.IsNullOrEmpty(m) ? t : m;
        }

        protected override List<NavSection> BuildSections()
        {
            var u = Main.UIManager;
            var s = new NavSection("answers", () => Loc.T("sec_answers"));
            s.Add(UiItems.Button("no", u.safetyDialogueCancelButton));
            s.Add(UiItems.Button("yes", u.safetyDialogueConfirmButton));
            return new List<NavSection> { s };
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Down(KeyCode.Backspace)) return false;
            G.Submit(Main.UIManager.safetyDialogueCancelButton.gameObject);
            return true;
        }
    }

    /// <summary>The game's settings: its tabs, then the open tab's controls.</summary>
    internal sealed class SettingsPage : MenuPage
    {
        public override string Id => "settings";
        public override string Name => G.Table("UI/Settings/Title Settings") ?? "Settings";
        protected override UIScreenUGUI Page => Main.UIManager.settingsScreen;

        private static NavItem Tab(string id, Toggle t)
        {
            if (t == null || !t.gameObject.activeInHierarchy) return null;
            return new NavItem("tab_" + id, () => Loc.T("ui_tab", UiItems.Label(t.gameObject))) { Target = t.gameObject };
        }

        protected override List<NavSection> BuildSections()
        {
            var m = (SettingsMenuUGUI)Page;
            var tabs = new NavSection("tabs", () => Loc.T("sec_tabs"));
            Toggle[] all = { m.tabButtonGame, m.tabButtonVideo, m.tabButtonAudio, m.tabButtonDebug };
            foreach (var t in all)
            {
                var item = Tab(t.name, t);
                if (item == null) continue;
                var toggle = t;
                item.Activate = () => { toggle.isOn = true; Rebuild(true); if (Nav.FocusSection("page")) Nav.AnnounceCurrent(true); return null; };
                tabs.Add(item);
            }
            tabs.Add(Menus.SettingsScreen.EntryItem());
            var open = all.FirstOrDefault(t => t.isOn);
            var page = new NavSection("page", () => open != null ? UiItems.Label(open.gameObject) : "");
            CanvasGroup content = open == m.tabButtonVideo ? m.tabContentVideo : open == m.tabButtonAudio ? m.tabContentAudio : open == m.tabButtonDebug ? m.tabContentDebug : m.tabContentGame;
            // The controls in the order of the page; the parts of an open drop-down list are not controls of their own.
            foreach (var c in content.GetComponentsInChildren<Selectable>(false))
            {
                if (c.GetComponentInParent<ScrollRect>() != null) continue;
                string id = "c_" + c.transform.parent.name + "_" + c.name;
                if (c is TMP_Dropdown d) page.Add(UiItems.Dropdown(id, d));
                else if (c is Slider s) page.Add(UiItems.Slider(id, s));
                else if (c is Toggle t) page.Add(UiItems.Toggle(id, t));
                else if (c is Button b && !m.backButtons.Contains(b))
                    page.Add(UiItems.Button(id, b, null, () =>
                    {
                        if (b == m.buttonRemove5KChips) ConfirmScreen.Topic = UiItems.Label(b.gameObject);
                        return b == m.buttonResetSettings ? Loc.T("set_reset_done") : null;
                    }));
            }
            page.Add(UiItems.Button("back", m.backButtons.FirstOrDefault(b => b.transform.IsChildOf(content.transform))));
            return new List<NavSection> { tabs, page };
        }

        /// <summary>From the controls back to the tabs first, then out.</summary>
        protected override bool HandleScreenKeys()
        {
            if (!Keys.Ctrl && !Keys.Alt && Nav.CurrentSection?.Id == "page" && Keys.Down(KeyCode.Backspace))
            {
                // The open tab: the game opens a tab as soon as it has the focus.
                var m = (SettingsMenuUGUI)Page;
                foreach (var t in new[] { m.tabButtonGame, m.tabButtonVideo, m.tabButtonAudio, m.tabButtonDebug }) if (t.isOn) Nav.FocusId("tab_" + t.name);
                Nav.AnnounceCurrent(true);
                return true;
            }
            return base.HandleScreenKeys();
        }
    }

    /// <summary>Progress: everything that can be unlocked.</summary>
    internal sealed class ProgressPage : MenuPage
    {
        public override string Id => "progress";
        public override string Name => G.Table("UI/Progress/Title Progress") ?? "Progress";
        protected override UIScreenUGUI Page => Main.UIManager.progressScreen;
        private ProgressMenuUGUI Menu => (ProgressMenuUGUI)Page;
        protected override bool ReadyToAnnounce() => Menu.initialized && Menu.isDisplayVisible;
        protected override string Message() => Loc.T("pr_count", Menu.icons.Count(i => i.unlocked), Menu.icons.Count);

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("items", () => Name);
            for (int n = 0; n < Menu.icons.Count; n++)
            {
                var i = Menu.icons[n];
                s.Add(new NavItem("icon_" + n, () => i.unlocked ? i.displayName : Loc.T("ui_locked_plain", i.displayName))
                {
                    Target = i.buttonComponent.gameObject,
                    Details = () =>
                    {
                        var l = i.unlocked ? G.Lines(i.description) : new List<string>();
                        string d = Describe.Item(i.slotSymbol != null ? i.slotSymbol.Sprite : i.powerUp != null ? i.powerUp.icon : null);
                        if (d != null) l.Add(d);
                        return l;
                    },
                });
            }
            var back = new NavSection("back", () => UiItems.Label(Menu.m_BackButton.gameObject));
            back.Add(UiItems.Button("back", Menu.m_BackButton));
            return new List<NavSection> { s, back };
        }
    }

    /// <summary>The modifier shop: permanent upgrades for chips.</summary>
    internal sealed class ModifierPage : MenuPage
    {
        public ModifierPage() { Nav.LetterSearch = false; }
        public override string Id => "modifiers";
        public override string Name => G.Table("UI/Modifiers/Title Modifiers") ?? "Modifiers";
        protected override UIScreenUGUI Page => Main.UIManager.modMenuScreen;
        public override bool IsActive() => Main.UIManager != null && Main.UIManager.currentScreen == Page && Main.ModifierManager.ModShopVisible;
        protected override string Message() => TextClean.Sentences(new[] { G.Term(Main.ModifierManager.messageWelcome), Loc.N("st_chips", Main.PlayerInventory.Chips) });
        protected override string Hint() => Loc.T("hint_money");

        /// <summary>What it does, without the price in brackets the game adds.</summary>
        private static string What(Modifier m)
        {
            string s = TextClean.Clean(m.Description());
            int i = s.LastIndexOf(" (");
            return i > 0 ? s.Substring(0, i) : s;
        }

        private static string Label(Modifier m)
        {
            var p = new List<string> { What(m).TrimEnd('.') };
            p.Add(Loc.T("md_level", m.CurrentLevel, m.maxLevel));
            if (m.CurrentLevel < m.maxLevel)
            {
                p.Add(Loc.N("st_chips", m.CurrentCost));
                if (Main.PlayerInventory.Chips < m.CurrentCost) p.Add(G.Low(G.Term(Main.LocalizationManager.modifierNotEnoughChips)));
            }
            return string.Join(", ", p.ToArray());
        }

        protected override List<NavSection> BuildSections()
        {
            var mm = Main.ModifierManager;
            var s = new NavSection("mods", () => Name);
            foreach (var d in mm.shopDongles)
            {
                var m = d.Modifier; var dongle = d;
                s.Add(new NavItem("mod_" + m.ModType, () => Label(m))
                {
                    Target = d.ButtonComponent.gameObject,
                    Activate = () =>
                    {
                        int before = m.CurrentLevel;
                        G.Submit(dongle.ButtonComponent.gameObject);
                        if (m.CurrentLevel > before) return TextClean.Sentences(new[] { Loc.T("md_bought", m.CurrentLevel, m.maxLevel), Loc.N("sh_left_chips", Main.PlayerInventory.Chips) });
                        return G.Term(m.CurrentLevel >= m.maxLevel ? Main.LocalizationManager.modifierMaxLevel : Main.LocalizationManager.modifierNotEnoughChips);
                    },
                });
            }
            var act = new NavSection("actions", () => Loc.T("sec_actions"));
            var refund = mm.refundButton;
            act.Add(new NavItem("refund", () => TextClean.Soft(G.Table("Mod Menu/Refund All") ?? "Refund all") + (refund.interactable ? "" : ", " + G.Low(G.Term(Main.LocalizationManager.miscCantRefundInRun))))
            {
                Target = refund.gameObject,
                Activate = () =>
                {
                    if (!refund.interactable) return G.Term(Main.LocalizationManager.miscCantRefundInRun);
                    G.Submit(refund.gameObject);
                    return Loc.N("st_chips", Main.PlayerInventory.Chips);
                },
            });
            act.Add(UiItems.Button("back", ((ModMenuUGUI)Page).m_BackButton));
            return new List<NavSection> { s, act };
        }

        protected override bool HandleScreenKeys() => (!Keys.Ctrl && !Keys.Alt && Keys.Down(KeyCode.M) && SayMoney()) || base.HandleScreenKeys();
        private static bool SayMoney() { Say.Text(Loc.N("st_chips", Main.PlayerInventory.Chips)); return true; }
    }

    /// <summary>The credits, each role with its names.</summary>
    internal sealed class CreditsPage : MenuPage
    {
        public override string Id => "credits";
        public override string Name => G.Table("UI/Credits/Title Credits") ?? "Credits";
        protected override UIScreenUGUI Page => Main.UIManager.creditsScreen;

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("credits", () => Name);
            var texts = Page.rootTransform.GetComponentsInChildren<TMP_Text>(false);
            var roles = texts.Where(t => t.name.StartsWith("Credits Role")).Select(t => t.text).ToList();
            var names = texts.Where(t => t.name.StartsWith("Credits Name")).Select(t => t.text).ToList();
            // Roles and names are two columns: a role stands beside its block of names, the last one beside all that remain.
            for (int i = 0; i < roles.Count; i++)
            {
                var who = (i == roles.Count - 1 ? names.Skip(i) : names.Skip(i).Take(1)).SelectMany(TextClean.Lines).ToList();
                string line = string.Join(", ", TextClean.Lines(roles[i]).ToArray()) + ": " + string.Join(", ", who.ToArray());
                s.Add(new NavItem("credit_" + i, () => line) { Details = () => who });
            }
            s.Add(UiItems.Button("back", ((CreditsScreenUGUI)Page).m_BackButton));
            return new List<NavSection> { s };
        }
    }
}
