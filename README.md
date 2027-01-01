# Spicy Male NPC Remix

Mix bodies and skins from your mods, clothes optional.

Cyberpunk 2077 mod that changes how male NPCs look: clothes, skin, bodies and subtle shape.

Body and skin mods replace the same game files. You can install as many as you like in your mod manager, but only one body and one skin
can be enabled, or they conflict. This mod uses them all at the same time: it finds every one that is installed, enabled or not, and
makes copies for NPCs. The more of them are installed, the more variety there is. V does not change.

It needs CET, redscript, Codeware and RED4ext. It contains no bodies: everyone uses the ones from their own mods.

## Project

- `mod`: the mod, laid out like the game folder.
  - `r6/scripts/spicy_male_npc_remix`: changes the men while the game builds them. `Bodies.reds` holds the bodies and skins to choose
    from, `BodyTweaks.reds` the changes, `Bridge.reds` the link to the menu.
  - `bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix`: menu and hotkeys (`init.lua`), `CHANGELOG.md`, and `mod_scanner` with
    the data for the scanner.
- `scanner`: the plugin for RED4ext that finds bodies, skins and more in the user's mods. It is part of the download, see [its documentation](scanner/README.md).
- `tests`: checks that run without the game.
- `tools`: scripts for development. None of them is part of a download.
  - `build.py`: builds the download, `dist/SpicyMaleNpcRemix.zip`. With `--mod` it takes the scanner from the last build.
  - `check_redscript.py`: compiles the redscript without starting the game. `scc_quiet` is redscript's compiler without its error window.
  - `check_scanner.py`, `check_shrink.py`, `compare_scans.py`, `update_game_parts.py`: see the documentation of the scanner.
- `docs`: how things work and why, the text of the mod page (`mod-page.txt`), and the results of early experiments in `docs/experiments`.

## Install and use

Needs Cyber Engine Tweaks, redscript, RED4ext and Codeware. [ArchiveXL](https://www.nexusmods.com/cyberpunk2077/mods/4198) is optional but recommended: some pants (such as
Classic Swim Trunks) and Bag of Dicks need it for their colours. Without it, the scan leaves them out and says so in the tab "Settings".

1. Drag `dist\SpicyMaleNpcRemix.zip` into Vortex, install, enable and deploy it with the game closed.
   If you have the separate "Spicy Male NPC Scanner" of 2.0.0, uninstall it: the scanner is part of the mod now.
   The name never changes, so for an update choose to replace the installed mod. Settings, found bodies and folders stay, they are only in the game folder.
   Version and changes are in `CHANGELOG.md` inside the mod, the menu shows the version.
2. Install the body and skin mods you like in the mod manager too, but do not enable them, except for the body and the skin V should have.
   Only downloading them is not enough. The exception is Bag of Dicks: enable it before the scan and keep it enabled, because ArchiveXL
   adds its skins while the game runs.
3. Start the game and open the window "Spicy Male NPC Remix" in the CET overlay (CET asks for its key at the first start). "Scan now"
   searches the staging folder of Vortex or Mod Organizer 2, and the mods in the game folder. Other folders can be added. Without a
   mod manager, extract downloads into `Put body mods here` in the folder of the mod. The scan runs in the background; restart the game
   when it is done. At first everything it found is ticked. What was left out, and why, is in `scanner.log` in the folder of the mod.
   To save disk space, "Remove what is not ticked" in the same place takes everything else out of the result. Another scan brings it back.
   **The result, `archive\pc\mod\spicy-male-npc-remix.archive`, contains the authors' work. Do not share it.**
4. The tabs "Average men" and "Big men" list what was found, grouped by body.
   "The game's own" is what men look like without this mod. A skin mod that is enabled in the mod manager replaces the game's textures,
   so it shows there too. An enabled body mod usually replaces only V's body, because NPCs have a separate file.
   Several entries mean a random mix. Without any, the game's own body is active. The number on the right says how many men got an entry
   since the last load.
   Men who already exist keep their body until you press "Apply to men nearby" or reload a save. The button lights up when that is needed.
   Choices are kept in `settings.txt`.
5. For troubleshooting, tick "Write report.txt and history.txt" at the end of the tab "Characters". It is off at first. The files are written to
   `bin\x64\plugins\cyber_engine_tweaks\mods\spicy_male_npc_remix` in the game folder.

- Four sliders say how many men stay unaltered, are topless in their own pants, topless in "sexy pants", or naked. Together they are always
  100%: when one moves, the others share the rest. Unaltered men keep clothes and body, only their skin can change. So do men who cannot be undressed. Big men can undress too; they keep their own body, but
  can also get a penis when the scan fitted a model to their build.
- "Sexy pants" gives men trousers and shorts that the game made for V. The categories can be switched on and off, each man gets one of
  them at random. Only some come in a size for big men. Men keep their shoes unless "Barefoot" is ticked.
- The scan adds pants and underwear from clothing mods for V, under "From your mods". PinkyDude's [Undies](https://www.nexusmods.com/cyberpunk2077/mods/14764) is recommended and
  explicitly supported, with a checkbox for each type and one for the bulge. Its refits for Adonis and Gymfiend are used by themselves: the
  scan measures which version fits which body. These models have no simpler versions for a distance. If crowds get slow, lower the
  distance slider.
- Naked men also have genitals. The game's own penis meshes are made for the skeleton of V and look broken on NPCs, so the scan copies and changes them.
  Without a scan there are none. It also adds any penis mesh that a mod of yours ships.
  In the tab "Nudity" you choose none, mixed, erect or flaccid (at first flaccid), and under "Models" each model is set to off, flaccid or erect. The
  button "Recommended" sets the models that were checked in the game. Naughty Wishes is recommended, Morning and Night - Genitalia Box
  is not: it works, but its models end at the skin with a hard edge. The meshes the game ships cannot be erect and
  are set to flaccid at first. Its two models with a single skin tone are left out, they look wrong. In mixed mode each man keeps one of the chosen models. If none is chosen, the most detailed one is used.
  The scan also bends every model to the skin of the two big bodies of the game and keeps a copy for each; models that fit big men
  carry the badge "big men". A big man for whom nothing fits is never made fully naked: he wears sexy pants if they are on, or stays
  topless in his own trousers.
- Sick people get neither a penis nor pubic hair: their skin has a small tanga painted on.
- Naked men can have pubic hair: none, some or all of them, in the shapes that are ticked, in a colour like their own hair. For skins with a
  hairy chest, tick them under "Skins that always have it" in the same tab. It then applies whatever the mode is. The mod cannot see
  which skins are hairy: some known ones are ticked by default, the others are up to you.
- The distance slider sets how far away men are still shown undressed. A new distance needs a restart of the game.
- The hotkey "Block or unblock the look of the man in the crosshair" keeps the look unchanged and remembers it in `excluded.txt`.
  Everyone nearby who wears it changes within seconds. The tab "Characters" lists all blocked looks and can remove them.
- The hotkey "Save or release the outfit of the man in the crosshair" keeps what he wears now, also after loading, and remembers it in
  `outfits.txt`. It counts for everyone with the same look.
- The hotkey "Pause and show the body of the man in the crosshair" (assign it under Bindings) shows body, skin, penis model, look and why a man was left alone, and stops
  the game until it is pressed again. Meanwhile the view can be turned, and the window follows the square in the middle of the screen.
  Men looked at for a second, and the last one, are written to `history.txt` if that is switched on.
- "Apply to men nearby" in the window, or the hotkey for it, gives the current settings to the men within 100 m,
  the nearest first. Pressed again meanwhile, it starts over with the men who are near now. The hotkey "New random choice
  for the man in the crosshair" also rolls the dice again: each time he gets another mix, unless his outfit is saved. He does not have
  to wait for the others. Each man wears another look for about two seconds and then gets his own again. The dead and people in
  vehicles are left out. Avoid saving meanwhile: the save could keep the look in between.
- Teenager and youngster groups are left alone entirely. Named men with the standard body are affected, V is not.

## Known limits

- **Seams from afar:** thin gaps, mostly at the shoulders, can show at a distance and close when you come nearer. Body mods have one
  detail level, while the arms and heads of NPCs get simpler with distance, so the edges no longer meet exactly.
- **Seams close up:** some poses, such as yoga or strong bends, open a seam the body mod was not made for.
- Men seen from very far away still wear their original clothes. The distance slider moves that point.

## Tests

`python -m unittest discover -s tests` (the Lua tests need `pip install lupa`, those of the scanner need it built with `python tools/build.py`; without that they are skipped)

## Credits

- Codeware by psiberx (MIT)
- BodyLab by DigitalVixen (MIT) showed that `Entity/Extract` is a workable hook for NPC bodies. No code copied.
- Genital meshes are taken from the game's own assets or, when a found mod's mesh is used, from that mod's authors. The MascV_Gens
  author asks for credit when their models are reused. The archive built by the scan is not for sharing.
