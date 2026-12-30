# Spicy Male NPC Remix

Mix bodies and skins from your mods, clothes optional.

Cyberpunk 2077 mod that changes how male NPCs look: clothes, skin, bodies and subtle shape.

Body and skin mods replace the same game files. You can install as many as you like in your mod manager, but only one body and one skin
can be enabled, or they conflict. This mod uses them all at the same time: it finds every one that is installed, enabled or not, and
makes copies for NPCs. The more of them are installed, the more variety there is. V does not change.

It needs CET, redscript and Codeware. It contains no bodies: everyone uses the ones from their own mods.

## Project

- `mod`: the mod, laid out like the game folder.
  - `r6/scripts/spicy_male_npc_remix`: changes the men while the game builds them. `Bodies.reds` holds the bodies and skins to choose
    from, `BodyTweaks.reds` the changes, `Bridge.reds` the link to the menu.
  - `bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix`: menu and hotkeys (`init.lua`), `CHANGELOG.md`, and `body_finder`,
    which finds bodies and skins in the user's mods.
- `tests`: checks that run without the game.
- `tools/package.py`: builds `dist/SpicyMaleNpcRemix.zip` for Vortex.
- `docs`: how things work and why, the text of the mod page (`mod-page.txt`), and the results of early experiments in `docs/experiments`.

## Install and use

1. Drag `dist\SpicyMaleNpcRemix.zip` into Vortex, install, enable and deploy it with the game closed. The name never changes, so
   for an update choose to replace the installed mod. Settings, found bodies and folders stay, they are only in the game folder.
   Version and changes are in `CHANGELOG.md` inside the mod, the menu shows the version.
2. Install the body and skin mods you like in the mod manager too, but do not enable them, except for the body and the skin V should have.
   Only downloading them is not enough. The exception is Bag of Dicks: enable it before the scan and keep it enabled, because ArchiveXL
   adds its skins while the game runs.
3. Close the game and start `Scan Mods.bat` in `bin\x64\plugins\cyber_engine_tweaks\mods\spicy_male_npc_remix`. It suggests the
   staging folder of Vortex or Mod Organizer 2; press Enter or type another one. Mods in the game folder are
   searched too. Without a mod manager, downloads go into `Put body mods here` beside it (zip, 7z, rar or extracted). What Windows cannot
   unpack itself is unpacked with 7-Zip or the copy of it in Vortex, if there is one. With Mod Organizer 2,
   start it in the folder where that keeps this mod, and choose "Merge" when updating: "Replace" deletes the settings and the result.
   The menu's tab "Scan" shows what was searched and left out. The game's own meshes are
   shipped with the mod as `game_parts.txt` and are not scanned again; only `Scan Mods.bat -rescanGame` re-reads them (for
   development or after a game update). Meshes found in your mods are written to `mod_parts.txt` with each run.
   **The result, `archive\pc\mod\male_npc_bodies.archive`, contains the authors' work. Do not share it.**
4. The CET overlay (CET asks for its key at the first start) has a window "Spicy Male NPC Remix". The tabs "Average men" and "Big men" list what was found, grouped by body.
   Several entries mean a random mix. Without any, the game's own body is active. The number on the right says how many men got an entry
   since the last load.
   Men who already exist keep their body until you press "Apply to men nearby" or reload a save. The button lights up when that is needed.
   Choices are kept in `settings.txt`.
5. While the game runs, `report.txt` and `history.txt` are written to
   `bin\x64\plugins\cyber_engine_tweaks\mods\spicy_male_npc_remix` in the game folder.

- Clothing can be hidden: topless, everything except boxer shorts, or completely. Big men can undress too, but keep their own body.
- Naked men also have genitals. The game's own penis meshes come with the mod; "Scan Mods" adds any penis mesh that a mod of
  yours ships.
  In the tab "Naked men" you choose none, mixed, erect or flaccid, and under "Models" each model is set to off, flaccid or erect. The
  meshes the game ships cannot be erect and are set to flaccid at first. Its two models with a single skin tone are left out, they look
  wrong. In mixed mode each man keeps one of the chosen models. If none is chosen, the most detailed one is used.
- Sick people get neither a penis nor pubic hair: their skin has a small tanga painted on.
- Naked men can have pubic hair: none, some or all of them, in the shapes that are ticked, in a colour like their own hair. For skins with a
  hairy chest, tick them under "Skins that always have it" in the same tab. It then applies whatever the mode is. The mod cannot see
  which skins are hairy: some known ones are ticked by default, the others are up to you.
- The distance slider sets how far away men are still shown undressed.
- The hotkey "Block or unblock the look of the man in the crosshair" keeps the look unchanged and remembers it in `excluded.txt`.
  Everyone nearby who wears it changes within seconds. The tab "Characters" lists all blocked looks and can remove them.
- The hotkey "Pause and show the body of the man in the crosshair" (assign it under Bindings) shows body, skin, penis model, look and why a man was left alone, and stops
  the game until it is pressed again. Meanwhile the view can be turned, and the window follows the square in the middle of the screen.
  Men looked at for a second, and the last one, are written to `history.txt`.
- "Apply to men nearby" in the window, or the hotkey for it, gives the current settings to the men within 100 m. Another hotkey does it for the
  man in the crosshair only. Each man wears another look for about two seconds and then gets his own again. The dead and people in
  vehicles are left out. Avoid saving meanwhile: the save could keep the look in between.
- Teenager and youngster groups are left alone entirely. Named men with the standard body are affected, V is not.

## Known limits

- **Seams from afar:** thin gaps, mostly at the shoulders, can show at a distance and close when you come nearer. Body mods have one
  detail level, while the arms and heads of NPCs get simpler with distance, so the edges no longer meet exactly.
- **Seams close up:** some poses, such as yoga or strong bends, open a seam the body mod was not made for.
- Men seen from very far away still wear their original clothes. The distance slider moves that point.

## Tests

`python -m unittest discover -s tests` (the Lua tests need `pip install lupa` and are skipped without it)

## Credits

- Codeware by psiberx (MIT)
- BodyLab by DigitalVixen (MIT) showed that `Entity/Extract` is a workable hook for NPC bodies. No code copied.
- Genital meshes are taken from the game's own assets or, when a found mod's mesh is used, from that mod's authors. The MascV_Gens
  author asks for credit when their models are reused. The archive built by "Scan Mods" is not for sharing.
