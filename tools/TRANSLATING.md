# Translating Slots and Access

The mod speaks through a screen reader to blind players of the game Slots & Daggers. Source: `SlotsAndAccess/Lang/en.txt`; `es.txt` is a finished
example. One file per language, `SlotsAndAccess/Lang/<code>.txt`, codes: de, fr, it, pt-br, ru, zh-hans, ja, ko. UTF-8 without BOM, LF, the same
keys in the same order, `key = text`.

- Everything is heard, never seen. Short and natural beats literal. Address the player informally, as the game's own texts do.
- Use the game's own words: `re/loc/<code>.tsv` (key, text; English in `en.tsv`) holds the game's official texts. Look up at least wheel, power up, chips, coins,
  shield, health, physical and magical damage, nudge, skill check, critical, stunned, poison, upgrade shop, modifier shop, symbols, level, score, high score, tips.
- Placeholders `{0}`, `{1}`, `{2}` stay, each exactly as often as in English; their order may change. `\n` (backslash n) stays: it separates help lines.
  A percent sign after a placeholder stays.
- `{0}` is often a name of unknown gender and number, or a number. Word the line so that nothing has to agree with it ("Name: 5 damage").
- Keys ending in `_1` are the singular (used for exactly 1). Languages without a plural use the same text. In Russian word the plural so that it fits any
  number ("Монеты: {0}").
- Lines with a small first letter are parts that get joined with commas; keep them small (German nouns stay capital). The mod adds full stops between
  sentences where a line has none.
- Key names as screen readers in that language say them (Enter, Escape, Tab, Space, Backspace, arrows, Ctrl). F1, F2 and the letters P, E, R, M never change.
- Descriptions (`scene_`, `place_`, `story_`, `enemy_`, `look_`) are audio description: present tense, neutral, only what is said in English. No names of the
  enemies in them, no guesses, no jokes explained. "Picture:" at the start is the usual word for an image.
- `ui_quit` and `ask_quit` mean leaving the program. "Next:" in `en_next` is the enemy's coming action. `out_mega`, `out_crit`: mega critical, critical.
  `sh_too_dear`: the player has too few coins.

Check: `python tools/check_lang.py` must show 0 missing and 0 placeholder mismatches for the language and nothing under "still English" that is not
truly the same word.
