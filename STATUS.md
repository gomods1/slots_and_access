# Status

## Current state (2026-12-23, session 1)
- Version 0.1.0 is out: https://github.com/gomods1/slots_and_access/releases/tag/v0.1.0 (zip and installer). The game folder holds the released files, put there by the
  published installer.
- Installer tested in a stand-in game folder (refuses while MelonLoader is there, installs, uninstalls, leaves other plugins and settings) and on the real one.
- Game build 24712744 (1.0.20). BepInEx 5.4.23.5 replaced the old mod's MelonLoader; the old files are in `../slots_and_access-saves/old_mod_install_2026-12-23`.
- Every screen and fight event in SCREENS.md exercised through the test channel. The whole campaign ran to its ending in all ten languages (one enemy per level
  after level 4, enemies removed by a test command) without a warning.
- Real keys: pause, help, wheels (one press, one wheel; Fast Mode, one press for all).
- The user's save is in place, unchanged. Test saves are in the library folder.

## Not verified
- A run played fairly from start to end, and how the amount of speech feels at the user's rate.
- Whether speech from the last wheel covers the start of a skill check in practice.
- Gamepad. Long arena runs. Translations by native readers.

## Next steps
1. The user's first impressions; tune wording and pace.
2. The two ideas at the end of ROADMAP.md, if the user wants them.
3. Next release: `installer/README.md`.
