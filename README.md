# Slots and Access

A screen reader mod for **Slots & Daggers**. It reads every screen, tells the fights as they happen and describes the pictures: the places, the enemies,
the story scenes and the symbols. It speaks through your screen reader (NVDA, JAWS and others) or, without one, through the Windows voices, in every
language of the game: English, German, French, Italian, Spanish, Brazilian Portuguese, Russian, Simplified Chinese, Japanese and Korean.

## Install

1. Close the game. If you used an older mod for this game, delete `version.dll` and the folders `MelonLoader` and `Mods` from the game folder.
2. Download `SlotsAndDaggersAccessibilityInstaller.exe` from the [latest release](https://github.com/gomods1/slots_and_access/releases/latest) and run it.
   It finds the game through Steam, installs the mod and updates it later. It works with a screen reader.
3. Start the game from Steam as always. After a few seconds you hear "Slots and Access", the version and "loaded".

Without the installer: unpack the zip of the same release into the game folder, the one that holds `Slots and Daggers.exe`. In Steam: Manage, Browse
local files.

To remove the mod, run the installer again and choose Uninstall, or delete `winhttp.dll` and the folder `BepInEx` from the game folder. Your saves do
not depend on the mod.

## Keys

Everywhere:

- Tab and Shift+Tab: next and previous section. Up and Down: items. Left and Right: change a value, otherwise like Up and Down. Home and End.
- Enter or Space: activate. Backspace: back. Escape: the game's pause menu, or back.
- Ctrl+Up: more about the focused thing, line by line; Ctrl+Down goes back. Ctrl+Left and Ctrl+Right: other lists (events, story, status).
- F1: help for the current screen. F2: repeat the last line.

In a run:

- Enter or Space: stop the next wheel. In a skill check: strike.
- P: your health, shield and coins. E: the enemy and its next action. R: the wheels. M: coins and chips. Ctrl+Up after them reads more.

On a gamepad: D-pad or left stick, A, B, the shoulder buttons for sections, View for help, X for you, Y for the enemy, the right trigger for the wheels,
and the left trigger held with the D-pad for the lists. The gamepad has not been tested yet.

## Skill checks

The game has a sound for them, and it is all you need: it rises and falls with your accuracy. Strike when it is at its highest. The mod is silent while a
skill check runs and says the result afterwards.

## Settings

"Accessibility settings" is in the main menu, the pause menu and the game's settings: picture descriptions, usage hints, braille, language and speech pace.

## Good to know

- The mod only reads and presses what the game offers. It does not change the rules, the odds or the speed.
- The game keeps an unfinished run only once you have beaten its first enemy.
- An enemy is described when you first meet it; later its description is under E and Ctrl+Up.
- Something is wrong? The files `SlotsAndAccess-speech.log` in `BepInEx\plugins\SlotsAndAccess` and `LogOutput.log` in `BepInEx` show what happened.

## Thanks

To [Lirin111](https://github.com/Lirin111/Slots-and-daggers-access), whose accessibility mod for this game came first. This is a separate mod and shares no
code with it.

Speech: [Prism](https://github.com/ethindp/prism). Loader: [BepInEx](https://github.com/BepInEx/BepInEx). Slots & Daggers is by Friedemann; this mod is not affiliated with its makers.
