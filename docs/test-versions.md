# Test versions

What changed before the first public release. Newer versions are in the CHANGELOG.md of the mod.

## 0.29.1 (2026-12-29)
- The mod is now called "Spicy Male NPC Remix", also its folders. Anyone with an older version has to remove "male-npc-body-tweaks", run "Scan Mods" again and assign the hotkeys again.

## 0.29.0 (2026-12-29)
- "Scan Mods" finds the staging folder of Vortex or Mod Organizer 2 by itself and suggests it, so mods that are not active can be used too. You can also type another folder.
- "Scan Mods" and "Put body mods here" are now directly in the folder of the mod, no longer in "body_finder".
- "Scan Mods" also works when Mod Organizer 2 manages this mod.
- "All" and "None" for the skins of each body.
- A warning when other bodies are chosen but clothes are unchanged, because the bodies can poke through.
- The reminder to apply changes to men nearby no longer appears in the main menu.
- New tab "Scan": when the last one was, where it searched and which mods it left out. It can copy the path of the folder with "Scan Mods".

## 0.28.0 (2026-12-29)
- New window: one instead of five, with tabs for average men, big men, clothes, naked men and characters. Bodies are grouped with their skins, penis models by mod.
- "Apply to men nearby" is always visible and lights up when men nearby do not show the latest changes yet.
- "Always pubic hair" is now chosen once per skin instead of for every body. Your choices are kept.
- The buttons that set all penis models at once are gone. "Recommended" stays.

## 0.27.1 (2026-12-29)
- Sick people no longer get a penis or pubic hair. Their skin has a small tanga painted on.
- The game's two penis models with a single skin tone are no longer offered, they looked wrong.
- Fixed: five penis models covered the pubic hair, because the skin around their base stands out from the body. Four of them are from the Appearance Menu Mod. **Run "Scan Mods" once after this update.**

## 0.27.0 (2026-12-29)
- Fixed: a possible crash when many men appear at the same time or while settings are changed.
- "Scan Mods" no longer stops because of a single download, skin or body that cannot be read. It skips it and says so.
- Fixed: "Scan Mods" failed if the game had no `archive\pc\mod` folder yet.
- Fixed: a body that could not be copied completely was still listed, and nobody got pubic hair.
- Two versions of the same mod get different names in the menu, so they can be chosen separately.
- Penis models that a later scan adds are ticked by default if they were checked in the game, as on a fresh install. Your own choices stay.
- `history.txt` no longer grows without limit.

## 0.26.0 (2026-12-29)
- Pubic hair for naked men: none, some men or all men, in the game's five shapes. Several ticked shapes are mixed. It starts with "Some men" and the bush. The colour follows the man's own hair, as far as the game has it: black, blonde, ginger, pink or green.
- Bodies with a hairy chest can always have it: tick "Always pubic hair" next to a ticked body in the list for average men. This works in every mode, also with "None". Skins that were checked in the game are ticked by default.
- "Scan Mods" fits the hair to each body and penis model, because on some bodies it would otherwise be inside the skin. **Run "Scan Mods" once after this update, and again after adding bodies or penis models.** Better textures from mods such as High Res Genitalia are used when they are installed.
- The information window shows shape and colour.

## 0.25.0 (2026-12-29)
- New button "Apply to all NPCs", also as a hotkey: men who are already nearby get the current settings within seconds, without reloading a save. Each of them briefly wears another look. The dead and people in vehicles are left out.
- New hotkey: apply the current settings to the man in the crosshair only.
- Bag of Dicks works: three sizes, each uncircumcised or circumcised, and normal or steep, listed as 12 models. Its files hold four variants in the same place, which were all shown at once. If the mod is installed, its own files are used and the copies in Lizzie's Braindances and Konpeki are skipped; without it, those copies are used. Run "Scan Mods" again after removing it.
- Penis models are ticked as erect or flaccid by default, as checked in the game. If you have made a choice before, press "Recommended" under "Choose models..." to use it. **Run "Scan Mods" first.**
- Penis models with only one skin tone go to men with that tone, and to others only if nothing else is ticked.
- Penis models made for a woman's body are no longer listed.
- The information window and the note in the history now show which penis model a man got.
- Fixed: penis models that were stretched down to the floor, for some of them only from close up. They hung on joints that NPCs do not have and now follow the hips. Hanging models are no longer twisted by the movement of the thighs. **Run "Scan Mods" once after this update.** Your choice of models stays, only GYMFIEND's may have to be ticked again.
- Blocking and unblocking a look now shows at once on everyone nearby who wears it, also when it is removed from the list.

## 0.24.0 (2026-12-29)
- Naked men can now choose their penis. The scanner collects every penis mesh it can find — the game's own, and any installed or downloaded mod that has one — and lists them all. The menu has a "Genitals" section: pick a mode (none, mixed, erect only, flaccid only) and set each model under "Choose models..." to erect or to flaccid - one shape per model, never both. A model with neither box ticked is not used. In mixed mode every man gets one of the ticked meshes, the same one each time you see him. Nothing ticked at all means the most detailed mesh found. Run the scan again after installing a mod with genitals.
- The search is now called "Scan Mods" (it finds more than bodies). The game's own meshes are part of the mod as `game_parts.txt`, so a fresh install never has to read the game files; meshes found in your mods are written to `mod_parts.txt` with each run. Only `Scan Mods.bat -rescanGame` reads the game files again — a development option for the rare case that the game itself has changed.
- The game's penis variants are listed with their kind (small, big, circumcised...), so the different models can be told apart.
- Fixed: the mod did not compile ("REDScript compilation has failed"). A helper function was called without naming its class, which redscript does not allow.
- Fixed: the mod did not load ("Mod male_npc_body_tweaks failed to load"). The menu used `continue`, a word that the Lua version of CET does not know.
- Fixed: packs like the Clouds nude patch and Bag of Dicks were not collected. Mod archives do not always store a real digest for each of their entries, so the first mesh the scanner found stood for every other one; meshes are now compared by their shape. Parts are also recognised when they are bound to the groin muscles and only named in the material names, not when a bone says "penis". Run "Scan Mods" again to collect them.
- "Choose models..." has two buttons that set several meshes at once: "All mod meshes: erect" and "All meshes: flaccid". The meshes the game itself ships have no erect box at all, and a fresh install starts with them ticked as flaccid. Models that do not have all skin tones are marked in the list and not ticked, because they would not match most men.
- Fixed: a new scan could turn the saved choices into choices for other models, because the models were numbered anew each time. Choices made with an earlier build of 0.24.0 are dropped after the next scan.
- Fixed: in mixed mode some ticked models were never used, and the shape depended on the body a man got.
- Fixed: the list contained models that cannot be shown, and parts made for a woman's body. Belts and similar pieces are no longer taken for one either.
- Fixed: models from mods that are only downloaded, not installed, lacked their textures.
- Fixed: exact copies of the game's own models in other mods were offered as erect. They are now listed as the game's own.
- Fixed: with no model ticked, the first men after starting the game had no penis. Men with dirty or tattooed skin get the matching skin tone.
- The menu says so when no model is ticked for "Erect only" or "Flaccid only" and the other ones are used. Run "Scan Mods" once after this update.
- The game's own meshes are now chosen by their name, not by their shape alone: only parts the game calls `basepenis` and names as male are collected. The names in the menu are the game's own words — "circumcised" or "uncircumcised", and "small", "big" or "default". The type comes from the name; the size cannot, because every one of these meshes names all three sizes in its text, so it is taken from the model by comparing the parts of the same kind. Female parts and pubic-hair meshes are no longer collected. Run `Scan Mods.bat -rescanGame` once to rebuild `game_parts.txt` with the new list.

## 0.22.0 (2026-12-28)
- New clothes mode: naked, everything hidden including the shorts.
- Fixed: the "Naked" option did nothing and acted like "Only boxer shorts".
- Fixed: men whose torso had to be added were not counted for the body they got.

## 0.21.0 (2026-12-28)
- New name without "Test", also for the zip and the folders. Remove the old "male-npc-body-test" from the mod manager first.

## 0.20.0 (2026-12-28)
- A window lists the blocked characters. Entries can be removed one by one or all at once.
- Removed: the attempt to update a man right after blocking him. The game does not do it.

## 0.19.0 (2026-12-28)
- The information window follows the crosshair while the game is paused, and a square marks the middle of the screen.

## 0.18.0 (2026-12-28)
- Bodies and skins are selected in windows of their own. The game's own becomes active when nothing else is.
- Notes and blocking work by hotkey only. Blocking shows a message and tries to update the man at once.

## 0.17.0 (2026-12-28)
- The information window says why a man still has the game's own body.

## 0.16.1 (2026-12-28)
- Clearer note on when a change becomes visible.

## 0.16.0 (2026-12-28)
- The menu shows behind each body and skin how many men got it since the last load.

## 0.15.1 (2026-12-28)
- Fixed: the game stayed frozen after closing the information window.
- The zip always has the same name, so Vortex replaces the old version.
- The menu shows the version.

## 0.15.0 (2026-12-28)
- Skins made for the game's body also work on bodies made for the UV Framework, such as Adonis. Run "Find bodies.bat" again.

## 0.14.0 (2026-12-28)
- New hotkey: pause the game and show body, skin and look of the man in the crosshair.
- Fixed: torn trousers on men with boots whose long coat was hidden.

## 0.13.1 (2026-12-27)
- "Find bodies.bat" finds male bodies and skins in the user's downloads and adds them to the menu.

## 0.12.0 and older
- Topless and boxer shorts, distance slider, hotkey to leave a look alone.
