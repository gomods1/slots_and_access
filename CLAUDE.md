# Slots and Access: instructions for agents

Screen reader mod for **Slots & Daggers** (Friedemann, published by Future Friends). Goal: the whole game by ear and keyboard, every wheel, result,
enemy action, screen and picture. Read `STATUS.md` first in every session, then `ROADMAP.md`.

Playbook: the game-mod-* skills (game-mod-core first); genre: game-mod-roguelike. Tier: [managed]; the game has uGUI focus, but the mod drives
navigation itself (order by meaning) and takes the game's focus along.
Scaffold (Core, Nav, Speech, Help) came from `../deathandaccess`; a fix to those shared files is worth porting there.

## The earlier mod
`../slots-and-daggers-access_old` (MelonLoader, by Lirin111). This mod is written from scratch: never copy code from it. What to do differently: wheels that stop
within 100 ms of each other were dropped, symbols were read before a lucky roll replaced them, English internal names, interrupting speech.
Its installed files are kept in `../slots_and_access-saves/old_mod_install_2026-12-23`.

## Game and environment (verified 2026-12-23)
- Install: `C:\Program Files (x86)\Steam\steamapps\common\Slots and Daggers`, Steam app 3631290, build 24712744, version 1.0.20. Unity 6000.2.6f2, Mono, x64.
- Assembly-CSharp.dll: 538,112 bytes, SHA-256 0D8A160384A81AF5BB1FD2D21E6E808C829525DBD1EA9CB3499974F5B9DF2D32.
- BepInEx 5.4.23.5 x64 (`vendor/`), Prism 0.18.4. The game never had another loader besides the old mod's MelonLoader, which was removed.
- Reference material, never committed: `re/decompiled/`, `re/loc/<lang>.tsv` (all texts), `re/sprites/`, `re/dumps/` (scene trees, data, key bindings), `shots/`.
- Languages: en, de, fr, it, es, pt-BR, ru, zh-Hans, ja, ko (Unity Localization, table "ST All"). Without a settings file the game starts in Windows' language.
- Saves: `%USERPROFILE%\AppData\LocalLow\Friedemann\SlotsAndDaggers`. The user's originals: `../slots_and_access-saves/00_user_original_2026-12-23`.

## Build and test
- `dotnet build SlotsAndAccess/SlotsAndAccess.csproj -c Release` deploys to `BepInEx/plugins/SlotsAndAccess`; `-p:NoDeploy=true` only compiles.
- Debug builds hold the test channel, skip the title sequence and stay in a small window: **always leave a Release build in the game folder.**
- `tools/saves.sh test [NAME]` before testing, `tools/saves.sh back` after. `tools/start.sh` builds Debug, restarts the test game, returns when the mod speaks.
  `tools/dev.py "cmd" ...` drives it without window focus (commands: `Core/Dev.cs`); `tools/fight.sh` starts a run up to the first turn; `speed 3` shortens waits.
- `tools/keys.py --take` sends real keys and takes the foreground: only when the user is away. It stops as soon as another window is in front.
- Repository: https://github.com/gomods1/slots_and_access (public). How to release: `installer/README.md`. The installer is built in `../installer`.
- `tools/check_keys.py` (texts and picture descriptions complete), `tools/check_lang.py` (languages), `package.ps1` (release zip; needs PowerShell 7, `pwsh`).

## Architecture (SlotsAndAccess/)
- `Game/Fight.cs`: tells the fight. Patches report hits, heals, coins..., it makes one line per symbol, power up, enemy action and turn. Its queue keeps the order,
  is silent during skill checks and joins results when they come faster than speech.
- `Game/Messages.cs`: the machine's display and pop-up texts. Unknown texts are spoken; left out is what the mod says itself.
- `Game/Status.cs`: P, E, R, M and the Status buffer. `Game/Describe.cs`: picture descriptions and the memory of first meetings (`BepInEx/config/SlotsAndAccess.seen.txt`).
- `Screens/`: one class per screen; `Screens.cs` registers them. `Patches/`: see PATCH_TARGETS.md. `Lang/`: every text, one file per language.

## Facts read in the code
- `GameManager.SwitchState` sets the state and runs its handlers at once: a symbol's coroutine starts, and a skill check can be called up, inside that call.
  `Fight.Switching` therefore hangs on its prefix; polling the state one frame later closed fresh results and lost skill checks.
- A wheel's symbol is final only after `SpinningCoroutine` has applied overrides (lucky roll, tutorial): read it one frame after the wheel stops.
- `SlotSymbol.DisplayName` is the English working name; `displayNameLocalized` is the shown one.
- Skill checks: the game's own FMOD loops follow the accuracy (`skillCheckFill_pitch`, `skillCheckSpallCast_frequency`). **The user likes this sound: never touch or cover it.**
  Critical from 87% (bar), 80% (aim), 92% (spell), less with luck. `QueueInput` before the end of the frame counts for that frame.
- Three equal neighbours are critical, five are mega. Fast Mode: one press stops all wheels, 0.15 s apart.
- The game keeps a run only after its first enemy is beaten (`SaveData.CollectSaveableData`).
- "Not enough coins!" and "Use Power Ups!" are printed in English in every language; the mod says the localized text instead.
- Tabs of the settings open as soon as they have the focus.

## User's rules
- Descriptions are neutral and only say what the picture shows.
- The skill check sound stays as it is (2026-12-23).
- The mod speaks every language of the game (2026-12-23).

## Pitfalls
- `Keys.ModalFrame`: the game's Escape runs before the mod's update in the same frame; a list that closes on Escape must still count as open then.
- The shop connects its arrow button 0.75 s after opening; an earlier press is kept and repeated (ShopScreen).
- The right end of a wheel's window shows the neighbour only partly; nudging says both neighbours.
