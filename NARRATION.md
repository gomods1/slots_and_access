# Picture descriptions

Texts: `SlotsAndAccess/Lang/<lang>.txt`. Written from the pictures themselves (rule: neutral, only what is shown). Sources, not committed:

| Keys | Said when | Written from |
|---|---|---|
| scene_table | first time the main menu opens in a session | screenshots of the table (`shots/sheet1.png`) |
| scene_map | first time ever the map opens | `shots/shot_map2.png` |
| place_0 to place_9, place_arena | entering a level; details of its gate on the map; under P | screenshots of each backdrop without an enemy (`shots/levels.png`, `tools/levels_sheet.py`) |
| enemy_01_N, enemy_endless_N | first meeting ever; afterwards under E and Ctrl+Up | sprites "Encounters 01_N", "Encounters Endless_N" (`shots/enemies_*.png`, `tools/enemy_sheets.py`) |
| story_* | the story page opens, before its text | sprites "Story Beat ..." (`shots/story.png`, `tools/icon_sheets.py`) |
| look_* | details of a symbol or power up, last line | item sprites (`shots/icons.png`) |

`tools/check_keys.py` checks that every picture the game uses has a description. "Enemy" numbers are the sprite's own, not the order of appearance.
Not described: particle effects, camera shakes, the table's decorations changing with the light.
