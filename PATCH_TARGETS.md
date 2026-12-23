# Hook targets (verified on build 24712744)

Installed by name through `PatchRegistry.TryPatch`; a missing target is logged and switches off one feature. "Pre" and "post" are Harmony prefix and postfix.

| Target | Hook | For |
|---|---|---|
| InputManager.OnMenu, OnUICancel | pre | Escape and gamepad B while the mod's help or settings are open |
| GameManager.SwitchState(GameState, GameObject, bool) | pre | turns, enemy actions, rewards: before the game's own handlers run |
| UIFeedbackManager.PrintMessageToDisplay | post | the machine's text display |
| UIFeedbackManager.SpawnTextPopupWorldSpace, SpawnImagePopupWorldSpace | post | pop-up texts, the lucky clover |
| UIFeedbackManager.SpawnCoinsInternal, SpawnCoinsFromAbove, SpawnChips(int, Action) | pre | coins (after bonuses), dice coins, chips |
| TutorialNote.Activate | pre | tips |
| SlotSymbol.Execute, PowerUp.Execute | pre | whose result follows. Execute is an iterator: the hook runs when it is created, directly before it starts |
| Encounter.Hit, HitAnimation, Stun, AddPoison | pre/post | damage as the pop-up shows it; `suppressSound` means poison |
| HealthManager.AddHealth, AddShields, AttackPlayer(float, float) | pre+post | what was really gained; strikes of the enemy |
| BonusManager.AddToBonusPhysical, Magical, Coins | post | bonus symbols |
| SkillCheckManager.PerformSkillCheck, CritFeedback, MegaCritFeedback | pre/post | silence during a check, perfect hits |
| SpinnerWheel.CurseWheel, SlotSymbol.Curse | post | curses |
| UpgradeShopOption.Select, SlotSymbolInventoryIcon.Select, EquipmentSelectionButton.Select, LevelSelectButton.Select, PowerUpButton.SelectButton, ContinueButton.PrintMessage, UnlockSpinner.PrintDescription | pre+post | what they print describes the selected thing: not a message |
| StoryBeatManager.ExecuteStoryBeat, TypeText | pre | story pictures and pages |
| UnlockManager.SpawnUnlockIcon | post | unlocked things after a run |
| SettingsManager.SetFullScreen, SetResolution(int, bool) | pre | Debug builds only: keep the test window small |
