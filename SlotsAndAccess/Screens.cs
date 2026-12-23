using SlotsAndAccess.Game;
using SlotsAndAccess.GameScreens;
using SlotsAndAccess.Nav;

namespace SlotsAndAccess
{
    /// <summary>Every screen handler, registered once at startup.</summary>
    internal static class Screens
    {
        public static void Register()
        {
            ModScreen[] all =
            {
                new Menus.SettingsScreen(), new ConfirmScreen(), new MainMenuScreen(false), new MainMenuScreen(true), new SettingsPage(), new ProgressPage(), new ModifierPage(), new CreditsPage(),
                new GameOverScreen(), new CheckScreen(), new NudgeScreen(), new StoryScreen(), new LevelScreen(), new EquipmentScreen(), new PowerScreen(), new ShopScreen(), new RemovalScreen(), new FightScreen(),
            };
            foreach (var s in all) ScreenRouter.Register(s);
        }

        /// <summary>From the level's title card to the enemy's defeat: lines go through the fight's queue.</summary>
        public static bool InFight
        {
            get
            {
                switch (G.State)
                {
                    case GameState.NewLevel: case GameState.NewEncounter: case GameState.SetupSlots: case GameState.Spinning: case GameState.ExecutingSlots: case GameState.UsePowerUps:
                    case GameState.PlayerAttack: case GameState.EncounterAttack: case GameState.EncounterDefeat: case GameState.AggroInterruption:
                        return true;
                }
                return false;
            }
        }
    }
}
