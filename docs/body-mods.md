# Body mods checked (2026-12-27)

Read from the mod archives. Tested on NPCs in game 2.51 on 2026-12-27: all three load, no visible seams.

All of them replace V's body, `player_man_average\t0_000_pma_base__full.mesh`:

- Adonis UV (4968), Gymfiend VTK (6423), Atlas Basic and Atlas UV (8766)
- Ripped Physique for MascV VTK (13266) holds three texture-type files and no body. One of them has the same path as a file in Gymfiend.

## Fit on average men

- **Joints:** good. V's body and these mods use only joints the NPC body has too.
- **Parts:** the NPC body has 11 parts. 0 to 7 are torso, legs and feet, 8 to 10 are upper arms, forearms and hands.
  V's body has only 0 to 7, the arms are separate meshes. On Atlas and Gymfiend parts 0 to 7 cover the same areas
  as on the NPC, so masks for covered skin carry over. Adonis merges the neck
  into the chest and the shins into the feet. When clothes hide only one of the two, the original body supplies the other.
  Among 88 masks seen, 18 show the neck without the chest and 23 the shins without the feet.
- **Masks** count through all four detail levels: part + 11 x level.
- **Shoulder seam to the NPC's own arms:** Atlas fits (typically 0 mm). Gymfiend is about 5 mm off, Adonis about 10 mm, so
  both need the arms from their mod.
- **Skins:** only the six base tones are shared. Special ones (dirt, Tyger Claws, Valentinos, sick) need a mapping.
- **Detail levels:** one instead of four. Atlas has about 49,000 vertices, the NPC body about 14,400.

## Textures

| Mod | Skin textures |
|---|---|
| Atlas Basic | the game's own, so NPC skin mods such as 13537 apply |
| Gymfiend | its own, included. Ripped Physique replaces three detail textures of it (body, both arms) |
| Atlas UV, Adonis UV | UV Framework 4.1 (3783). Its `skin.mt` is identical to the game's, so it is not copied |

Atlas Basic and Atlas UV have byte-identical geometry. Only the materials differ.

## Skin tones

All men share one skin texture per body mod. The material tints it with one of six tones, and the game lights it live. The tints
of the UV Framework, the game and the active skin mods (13537, Preem Skin) are identical. One man had a neck of another colour than the
body. Of the 287 surveyed looks with a standard body, 165 have the same tone on head and body, 4 different ones (0.4.0 uses the
head's), 46 have a head with its own painted skin, which may not match any tone exactly, and 72 a special body skin.

## Taking the top off

Of the same 287 looks, 270 wear separate tops and trousers, 4 no top, 13 a one-piece (police uniform, jumpsuit), which 0.4.0
leaves dressed. Another 44 looks have no standard body mesh, among them named men with their own body.

## Torn bodies after hiding clothes (2026-12-27)

Atlas men had holes and ragged edges where the shirt had been. Adonis and Gymfiend men did not.

- For each look the game stores `entGarmentParameter`: per component ID, which triangles are hidden under clothes and how far
  vertices are pushed in. Hiding the clothes does not remove it.
- Only meshes with `meshMeshParamGarmentSupport` seem to react: Atlas and the game's bodies have it, Adonis and Gymfiend do not.
- 0.5.0 gives changed bodies a new component ID, so the list should no longer find them. Trousers get one too when topless,
  unless the man wears boots. User test on 2026-12-27: no torn bodies any more. Which
  part of 0.5.0 fixed it is open: in the first 200 NPCs with a list, none named the body's component ID.
- Open: `citizen__creole_ma_caribbean_15` (plastic bag top `t1_048`, strap vest `t2_092`) showed flakes around head and back,
  also with Adonis. 0.5.0 also disables hidden garments, and the note button lists all visible meshes.
- Looks have fixed names, so a bad one can be reproduced and excluded.

## Men who stayed dressed (0.5.0) and what 0.6.0 does

Counted in the male appearance files (2630 looks). User test of 0.6.0 on 2026-12-27: the men look right.

- **Special skin** (dirt, sick, Tyger Claws, Valentinos): undressed with the game's own body, so tattoos and dirt stay.
  Example: `citizen__tenant_ma_morning_crowd_ma_11`.
- **`_old`, `_censored`, `_naked` skins:** new body with the base tone, also for men who keep their clothes.
- **Crowd body `t0_000_ma_base__full_lc`:** 109 looks, not recognised before. Parts are numbered like the standard body's (three
  detail levels). The close-up body `_hql` is recognised too.
- **No torso under the clothes:** 144 looks get one, attached like their other parts (binding `root`). Example: `caribbean_08`.
- **Left dressed:** looks with another kind of body (heavy `maf`, old `mao`, Maelstrom, androids, cyberware legs), with nothing to
  attach a torso to, and for "topless" one-piece outfits and men without trousers. The report counts the reasons.
- **0.6.0 also undressed women** and gave them a man's torso: they lack the men's body too, and the count above covered only men's
  files. Since 0.6.1 nobody is touched unless the `deformations` component uses `man_base_deformations.rig`. In the survey
  only average men have it (333 looks). Women, children, big, heavy and massive men have rigs of their own.
- **Age:** children have their own rig (`man_child`) and body. Teenagers (`teen`, `teenager`) use the adult men's body and rig, so
  only names tell them apart. "Youngster" and "slacker" are one street group with adult heads, but its file also holds the
  kidnapped boys of `sq021` (The Hunt). All of these are left alone. Since 0.6.2 also everything named `sq021` or `randy`.
- **0.7.0, arms:** sleeves also hide skin upper arms that belong to cyberarms (`a0_004_ma_arms__body_mlstrm` on
  `king_of_the_stoop_ma_014`). `ArmCover` lists what each arm mesh covers. Those parts are shown again, and the body fills gaps. A
  man stays dressed only if one side is cyberware and nothing covers the other.
- **0.7.0, lowered overalls:** `racing_suit_takeoff` and `racing_suit_pants` count as trousers (`caribbean_10`).
- **0.7.0, skin `default`:** exists on no body. The game falls back to the first skin, `01_ca_pale`, so that is set.
- The note button shows why a look was left alone.
- **0.8.0, heads:** `caribbean_15` had a torn scalp. His `t2_092` strap vest has a hood (reaches 1.82 m), and the cuts stayed when
  it was hidden. Heads now get a new component ID too, unless a hat stays on and no hood was hidden. Tested on 2026-12-27, works.
- **0.8.0, big men** (`man_big` rig): undressed with their own body `t0_000_mb_base__full` (parts numbered like the average one).
  "Only boxer shorts" uses the long `l1_008_mb_shorts__long_boxer`. The new bodies, Gymfiend included, are made for the average
  skeleton: big men's shoulders sit about 12 cm higher. Left alone: sumo, Maelstrom, Jackie. Tested
  in the game on 2026-12-27, works.
- **0.9.0, boxer body** (`t0_003_mb_boxer__full`, 32 looks): numbered like the big body, plus part 11, the metal elbow. So its
  detail levels are 12 bits apart.
- **0.9.0, far away:** the game swaps the whole man for one simple mesh (`AppearanceProxyMesh`) in the original clothes. Option to
  raise `forcedLodDistance` to `Cinematic` on undressed men. The user then asked for more range.
- **0.10.0, slider with four steps:** `engine\systems\visual_controller_lod_distances.json` holds the distances, one set of four
  steps per preset and detail setting. Last step at the highest values: regular 16, cinematic 20, vehicle 50, cinematic vehicle 80.
  So 0.9.0 could only go from 16 to 20. The slider picks regular, cinematic, vehicle or cinematic vehicle per man. Tested on
  2026-12-27: with "very far" (cinematic vehicle) men got a low-poly model and kept it even close up. Vehicle sets are not for people.
- **0.11.0, real slider:** always the cinematic set, whose last two steps the script changes in the loaded table. Tested on
  2026-12-27, works up to 50: the switch is hard to see at 30 and gone at 40. The game reads the table live.
- **0.12.0:** slider from 20 to 50, starts at 40. The changed copy of the game's table that 0.11.0 also shipped is gone again.
- **2.0.0:** slider up to 75. The user found that moving it changes nothing (2026-12-30). Read in the game's program file (2.x, disassembled):
  the game does NOT read the table live. It copies one preset into its own memory once per game start, for the first world (the main menu),
  and when the setting `LODPreset` changes. Measured with `entAppearanceStatusEvent`: with 75 chosen, no man changed beyond 20 m, the
  game's own value. Loading a save does not help. So the service now changes the table in `OnLoad`, before any world exists, and Codeware
  keeps the number between starts (`persistent`). Works in the game (2026-12-30): with 75, men changed at 72 to 93 m when seen first.
  The user finds 20 acceptable and can hardly catch anyone changing at 30, so new installations start with 30.
- **Saved outfits (2.0.0):** the random choice hangs on the entity ID, and a character spawned anew gets a new one. `outfits.txt` keeps the
  things themselves by look name, not the random number, because that would give something else after every change of the ticks. What is
  missing after a new scan is drawn at random. A blocked look wins over a saved outfit. Works in the game (2026-12-31, Angel).
- Yoga poses show seams. Rare, ignored on the user's wish.

## Finding bodies and skins (0.13.0, 2026-12-27)

The scanner (`scanner/`, C#) replaces the fixed list and `tools/build_body_test.py`.

- **Body:** an archive with V's body mesh. For every part the finder measures which NPC parts it replaces (nearest points, up to 6 cm
  away). That finds Adonis's merged neck and shins without a special case. What a body lacks, the NPC keeps, such as arms.
- **Skin:** an archive with nothing but textures, one of which the chest uses in the plain tones. If a body brings its own textures,
  only those count.
- **RIPPED (21823):** five textures, no mesh. It replaces `t0_000_ma__c_base_d03_naked` and `n03_naked`. V uses them, dressed NPCs
  use `d03` and `n03`, so installing it does nothing for most NPCs. Both sets have the same layout (96 % identical), so the finder
  uses the naked ones for both.
- **UV Framework bodies (0.15.0):** Adonis's body has the texture layout of the game's body (off by under 1 %), his arms exactly that
  of the arms on the NPC body. Both take colour and relief from the framework's `base\\4k\\common\\body\\ma\\textures\\d03_naked` and
  `n03_naked`, so skins for the game's files fit. The framework's roughness, tint mask and overlays stay. Atlas UV would work too,
  but looks the same as Atlas Basic with that skin, so it is only offered if Basic is missing.
- **Fixed and dynamic parts (0.24.0):** the meshes in the game's own archives are listed
  in `game_parts.txt`, which comes with the mod: one `A` line per archive checked and found empty, one `M` line per mesh
  (archive, mesh hash, name, vertices, size). The scan only checks that each listed mesh is still present in its archive and
  copies its bytes; it never parses the game's meshes again. What the scan finds in mod archives goes to `mod_parts.txt`,
  rewritten with every run, and `bodies.txt` joins both. `tools/update_game_parts.py` reads the game archives anew and writes
  `game_parts.txt` again — for development and for the rare case that a game update changed the files. An archive whose
  listed meshes no longer exist is re-read on its own, so a wrong list corrects itself.
- **Copies** get a path of the same length, `mnb\\` plus a hash of the contents. Paths inside the files are replaced and checksums
  redone. Files that end up the same are shared. The game's shaders (`.mt`) are never copied.
- A body is skipped if files are missing (Adonis without the UV Framework) or it uses joints NPCs do not have.
- **0.13.1:** a mod manager's folder contains this mod too. It is skipped, except for downloads in its `Put body mods here`. Results
  of this mod are ignored by name wherever they are.
- Checked on this PC: 170 archives in about 15 seconds, all references resolve, all checksums right. Tested in the game on 2026-12-27: works, the user
  got the variety of bodies they wanted.
- Seams that close when coming nearer, and seams in certain poses, are accepted and documented in the README. The first kind is
  probably the single detail level of body mods next to NPC arms and heads that get simpler.

## Torn trousers (0.14.0, 2026-12-28)

`citizen__creole_mb_caribbean_09` had no trousers between waistband and thighs. He wears boots, so the trousers kept their cut data
(it tucks the legs in), and a long coat (`t2_087_mb_jacket__river`, down to 0.70 m) that cuts everything beneath. After hiding a top
that reaches below 0.89 m, trousers now lose the data with boots as well. Then trouser legs may show through boots. Not tested yet.

## Adonis Refits (5549)

147 known files, all versions of clothes for V (`pma`), at V's paths. NPCs wear separate files (`ma`), so installing it changes no
NPC. 56 of the 186 NPC tops in the survey have a refit of the same name. Compared on 2026-12-27 (55 pairs):

- Joints: 54 use only joints of the NPC rig. `t2_050` (scavenger jacket) needs jaw and neck joints that the rig lacks.
- Colour variants: 12 refits lack one or more variants that NPCs wear. Those men would have to keep the original.
- Of 228 looks with the standard body and a top, all tops are covered for 54 and some for 135 (including the 54). A refit
  next to an unchanged top may clip.
- Not checked: parts and sleeve ends. V's long sleeves often have a separate `_cuff` mesh, so forearms may show a gap.

Also in `resources/`: the refit patch (4968) only tells ArchiveXL which body type V has, so it does nothing for NPCs.
The Blender file (5549) is for making new refits, which is out of scope (no mesh editing).

## Using several at once

`tools/build_body_test.py` copies the bodies from the user's own downloads to separate paths, so they work side by side and
V stays unchanged. Textures keep their paths, because the materials refer to them. The archive contains other
authors' work and must not be shared.

## Versions and manifests (0.15.1, 2026-12-28)

Looked up in the installed Vortex and its Cyberpunk 2077 extension 0.13.3: neither reads name or version from `fomod/info.xml`. The
extension only reads the `info.json` of REDmods. Vortex takes the name from the zip and, for downloads, the version from the Nexus
page. So there is no `fomod` folder. `CHANGELOG.md` in the mod is the one place for version and changes, also for the Nexus page later.
Replacing a mod deletes its staging folder. What the mod or the finder writes into the game folder is not Vortex's and stays.

The information window's pause was not lifted in 0.15.0: the undo got `CName.new('')` as curve, which is not the empty name `None`.

## Tested on 2026-12-28 (0.15.1)

Pause and information window work, settings survive replacing the mod, RIPPED fits Adonis and Atlas. A new selection
also shows without loading a save, but only after moving on for a while: men are changed when the game builds them, and those who
already exist keep their body.

## Men who keep the game's body (2026-12-28)

About one in six looks for average men (432 of 2,630) has a special skin: dirty, sick, Valentino, Tyger Claws, dead, plastic or metal.
V's bodies do not have these. Decided by the user: they stay as they are, so these characters keep their look. The information window
names the reason since 0.17.0.

## Shorts on new bodies (tried in 0.23.0, shelved)

Bulkier bodies (Adonis, Gymfiend) cut into the added boxer shorts: the shorts are modelled for the game's body, and a changed body has no culling data any more (new component ID, see 0.5.0). One attempt measured the fit instead of guessing: "Find bodies" sampled 300 points of each body part of `t0_000_ma_base__full` and marked a part as covered when at least 30 % of its points were within 5 cm of the shorts mesh (`l1_049_ma_shorts__boxers`). Measured on game 2.51: belly 45 %, pelvis 99 %, thighs 39 %, all other parts 0 %. `ChangeBody` then kept those parts on the original mesh, so the shorts still cull correctly against them.

User test on 2026-12-28: worse than the problem. Body parts are too coarse for this — the belly and thigh parts reach up into areas the shorts never touch, so a kept original lower body does not line up with a new upper body: a visible seam right under the chest, on Adonis even a gap. A clipping short beats a seam across the torso, so 0.23.0 was reverted and the shorts stay as in 0.22.0. Shelved for a later follow-up. The measurement itself works and is worth keeping as data: it shows exactly where the shorts sit. Any real fix needs work at the part border or in the mesh itself, not a whole-part keep.

## Sexy clothes (2.0.0, 2026-12-30)

The user's list names items of V (`Shorts_01_*` to `Shorts_05_*`, `Pants_01_*` to `Pants_06_*`). Each family is one mesh in `player_equipment\legs`, and its items are skins of it: item, `player_legs_item.ent`, `player\items\legs\<family>.app`, mesh. The list is `GARMENTS` in `init.lua`. Quest versions are left out.

- **Joints:** none of the 11 meshes uses one that the NPC body lacks, so nothing has to be copied.
- **`default`** is a real skin in these files. It is the first one and stored without a name.
- **Shorts_05** is a pair of long trousers with the lower legs masked away, so the mask belongs to the colour.
- **Hidden body parts:** the look has no cut data for added clothes, so the script hides parts that are completely inside: hips, thighs and knees under long trousers, hips and thighs under Pants_02, hips under the longer shorts. Drawn outside the game with the NPC's body, Adonis and Atlas, standing: hiding the hips under Shorts_01 and Shorts_02 leaves a hole below the buttocks, and hiding the shins leaves a hollow ankle above bare feet. With the masks chosen there were no holes and nothing poked through. The user saw no clipping in the game either (2026-12-30).
- **Big men:** versions exist for Shorts_01, Shorts_03, Pants_01 and Pants_05. The one of Shorts_05 has no separate lower legs.
- **Refits:** they lie at V's paths, which this mode uses too, so an enabled refit would count here, unlike for the NPCs' own clothes. None of the mods in the user's staging folder contains one of the 11 meshes.

## Pants from mods (2.0.0, 2026-12-30)

Made for [Undies by PinkyDude](https://www.nexusmods.com/cyberpunk2077/mods/14764), which is supported by name, but it finds others too.

- **Finding them:** a compiled entity (`.ent`) in the mod's archive names its meshes, also those of which the archive only has the hash. Newer mods write `p{gender}a_{body}`; the scan fills in `m` and the ArchiveXL names `base_body`, `adonis`, `gymfiend` and `atlas`. The colours are the skins of the mesh.
- **What counts as pants:** goes around the hips and ends at the waist, the waistband crossing the middle of the front. Pants lowered in front are left out, their opening is at the top. Pants with an open fly are now taken: the waistband is there, nothing crosses the middle at the groin (z 0.88–0.94), and cloth borders the opening on both sides (2–12 cm from the middle). Triangles across the middle count, not only points, so a coarse closed mesh is not taken for an open one. Measured with the real meshes: Kurt Pants Unzipped is recognised as open, the pulled-down athletic shorts stay out, the Undies and the Noctem rave bottoms remain closed. Open ones are marked NSFW, off until the user switches them on (`clotheson` in `settings.txt`, all others are remembered when off), and the man gets a penis like a naked one while still counting as dressed; he does not get the pubic hair mesh, which would lie in the cloth. Also left out: foreign joints, missing files, and colours that ArchiveXL only makes while the game runs.
- **Material templates:** Classic Swim Trunks (30787) has one material for all colours, with the texture path `*…\d_{material}.xbm`. ArchiveXL fills in the colour while the game runs, also in our copy. Until 2026-12-30 the scan did not know such paths and left these textures out, so without the mod enabled the trunks had no material (`failed to instantiate` in `ArchiveXL.log`) and looked painted on. Now it copies the texture of every colour under one new beginning and changes the template to match. Paths with other placeholders, such as `{body}`, are still left out. Such pants need ArchiveXL in the game: the scan looks for its DLL in the game folder and in the mods switched on in Mod Organizer 2, and without it leaves out every mesh with such templates and Bag of Dicks' own models. The trunks look right in the game (user, 2026-12-30).
- **Undies:** five types, each with and without a bulge, the same points in every version. Editions (classic, pride) share a folder for each type, so they share a checkbox.
- **Refits** are archives with the same paths and nothing else. The scan collects every archive that has the path and measures each version on each body: 1500 points of the cloth against 24000 points of the skin. Of those that sink in less than 0.9 mm (without the worst hundredth) the closest one wins, but the usual version is only replaced by one that is at least 0.5 mm closer. Results: Adonis and Gymfiend get their refits, Atlas keeps the original, and the game's muscular NPC body gets the Gymfiend refit, which happens to fit it best.
- **In the game:** W and V lines in `bodies.txt`. The script looks the version up once it knows which body the man gets, the same way as for pubic hair, so a man whose skin his new body lacks gets the version for his old one.
- **Cost:** no simpler versions for a distance, the underpants have 17,000 points. Not measured in the game. The distance slider limits how many men wear them.

## What enabled mods change for NPCs (2026-12-30)

Checked against the user's staging folder: all body mods (Adonis, Gymfiend, Atlas, Better Feet) replace only V's `pma` body, so "The game's own" stays the same. Skin mods (13537, 7161, and Preem Skin for one tone) replace textures or materials the NPC bodies use, so it changes with them. RIPPED replaces only the `_naked` textures, which dressed NPCs do not use.

**Better Feet (8754):** V's standard body with finer feet, all other parts identical. The scan accepts both versions. Not worth recommending: only bare feet differ, and the garment support has no known use for NPCs.

## Male genitals (0.23.0, selection in 0.24.0)

The game does have small penis meshes for V: skinned to hips, spine, thigh and groin bones, with jiggle joints `dyng_penis_01..04`, and variants `dyng_penis_shaft_01..05` and `dyng_penis_sack_01..02`, sitting in `basegame_4_appearance.archive`. No ordinary NPC uses them, which is why undressed men look smooth below the waist and Nexus is full of "add genitals" mods. Checked on 2026-12-30: Kerry and River are NPCs and do have the joints in their dangle skeletons, but no simulation graph is attached to them. Two of the models our scan collects (940 and 952 points, one skin tone each) are their own penis meshes; River's is skinned to the `dyng_penis_shaft_*` joints.

How V gets the jiggle (read from her appearance file, decoded 2026-12-30): besides the mesh there is a second component named `penis_dangles`, an `entAnimatedComponent` with a small skeleton (`animRig`: Root, Hips, Spine, thigh and groin joints, `dyng_penis_01..04`) and a `Dangle` graph that moves those joints live. The mesh is skinned to it: its `skinning` binding carries the component's name as `bindName`, and its `parentTransform` is a hard transform binding of the same name. The dangle component itself is tied to the body's `root` skeleton by a `controlBinding` (`entAnimationControlBinding` with `bindName` `root`) — that is how the simulation gets a parent skeleton; without it the appearance breaks.

So no mesh work is needed: the mod borrows assets that are already there. The scan looks through the game archives and the installed and downloaded mod archives. A mesh is a penis part when:

- it has few pieces (1 to 4 chunks — a whole body has dozens),
- its bounding box is at most 30 cm in every direction (scrotum pieces and whole bodies are bigger),
- it sits at hip height (z between 0.5 and 1.5 m),
- it has at least 400 vertices, and
- the name says it is a penis. For meshes of the game the name is required: the game calls its own parts `basepenis` (`i0_000_pma_c__basepenis_circumcised_n01`, `i0_000_ma_c__basepenis_mat`, `male_penis_circumcised_...`), and a part is only taken when its text says `basepenis` and names a male one (`pma_`, `male_penis_`, `ma_c__`). "circumcised" in the name is shown in the menu, a name without it means uncircumcised. The size words are the game's own — `small`, `big`, `default` — but they cannot be read off a mesh: every one of these meshes lists `pma_base__penis_small`, `pma_base__penis_big` and `pma_base__penis` in its text at once, the name tells only the type. So the size comes from the models: within one type the meshes are sorted by their bounding-box volume, and a mesh that is more than 15 % bigger than the one before it begins a size of its own. The smallest group is `small`, the largest `big`, what is between them `default`. When all the meshes of a type are about the same size, no size is claimed. Mod meshes are never given a size this way — a mod that borrows the game's meshes lists all three size names in its text too — only the type, when the mesh says `penis_circumcised` or `penis_uncircumcised`. The menu prints the bounding box in centimetres next to each model, so this can be checked. The female organ is named the same way (`pwa_`, `female_penis_`) and is not taken, and neither are the pubic-hair meshes (`basepenis_hairstyle`). For meshes from a mod it is enough that a bone is named after the penis (the game rigs every genital part with `dyng_penis` bones, and mods that replace them keep those), or that its materials say "penis" or "dick". Being bound to the groin muscles is not enough, belts and underwear are too. Every model must be a real `CMesh` with at least one appearance. Where a mod uses the game's own words in its file names (`penis_small`, `penis_big`, `penis_circumcised`), the menu shows them after the mod name too.

Every mesh that passes is copied into the mod's own archive as `mnb\genitals\<hash of its points>.mesh`, so the choice saved in the menu still means the same model after another scan. The same model shipped by several mods is listed once: the comparison is by the points of the mesh, hashed. The digest in the archive index cannot be used for this, because mod tools often write one digest for every entry of an archive — with it the first mesh found stood for all the rest, which is why packs like the Clouds nude patch and Bag of Dicks were missing. When a mesh comes from a mod (for example MascV_Gens, which also ships its own materials and textures), everything it refers to is copied along under new names, by the same `Copier` the bodies use. The paths are mostly not in the first segment of the mesh but in its material buffer. The script adds it the way it adds the boxer shorts: an extra skinned part, all chunks, the skin tone taken from the body with `NearestTone` (`npc_02_black_dirt` becomes `06_bl_dark`, dolls take the tone of the head), because the meshes only carry the plain tones and not the tattoo, dirt or plastic variants.

What was found on this PC (2026-12-29, after the review fixes): 31 models, 8 of the game and 23 from mods: ten AMM variants, seven from Lizzie's Braindances, two Bag of Dicks, two MascV_Gens, one GYMFIEND and the Clouds nude patch (84112 vertices). The game is read first, so an exact copy in a mod is listed as the game's own; the UV Framework only has such copies and parts for the woman's body. An earlier list of 36 contained five morph targets (`MorphTargetMesh`, they hold points too but cannot be shown as a mesh) and six Bag of Dicks meshes without any appearance; Lizzie's Braindances has the same six shapes complete. The woman's parts and two scrotum-only game meshes (3190 and 5227 vertices) are not collected. A scan of all archives with the fixed list takes about a minute and a half.

Bag of Dicks (checked 2026-12-29): its file `dp77_bagofdicks.xl` shows that each of its models holds four variants as parts of one mesh (0 uncircumcised, 1 circumcised, 2 and 3 the same "laid back"), of which its tags hide three. So a G line in `bodies.txt` can name one part (last field, a bit; the settings then remember `<path>|<bit>`). There are six models, three sizes each for V's male (`pma`) and female (`pwa`) body. They have no skins of their own, ArchiveXL adds them from `00_materials_penis_m.mesh`, which itself has no joints. Konpeki - Room D (regular) and Lizzie's Braindances (the other five) contain the same shapes with skins built in. If Bag of Dicks is installed with its `.xl` file, the G line names the mod's own path in one more field and the game loads that, so ArchiveXL's patch applies and nothing is copied (`AddBag`). Otherwise the copies are used. The settings remember the shape in both cases, so a choice survives the switch. The female ones start at 0.90 m or higher, all others at 0.89 m or lower, which is how they are left out. Models with one built-in tone (the game's 940 and 952 vertex ones and AMM's variants of them) name it in the field before.

Erect or flaccid cannot be told from a mesh, so the menu asks the user. Each model has one shape only: it is set to off, flaccid or erect. The meshes the game itself ships cannot be set to erect — they never look erect — and they come set to flaccid when the mod is installed, except those that lack some of the six plain skin tones (last field of the G line): since 0.27.1 the menu leaves the game's two out completely, because they look wrong (user, 2026-12-29), while those of mods are listed but not ticked; two buttons do the ticking in bulk, "All mod meshes: erect" and "All meshes: flaccid". A mode decides how men are assigned: none, erect only, flaccid only, or mixed (each man gets one of the ticked meshes by a hash of his entity id, so the same man keeps the same choice; shape and model are drawn independently of each other and of the body). If a mode has no ticked model of its shape, the other shape is used and the menu says so. If not a single model is ticked, the most detailed mesh found is used, as in 0.23.0. `settings.txt` keeps a `genitalsset=1` marker so that "I unticked everything" is not confused with "the mod was never set up".

Skins with `_sick` in the name (homeless, junkies, scavengers) have a small tanga painted on, so since 0.27.1 these men get neither a penis nor pubic hair (user's decision, 2026-12-29).

Limits: only fully naked men get a penis (under the shorts it would poke through). The meshes are built for the average body; since 2.0.0 the scan also makes copies fitted to the two big bodies, see below. NPC skeletons have none of the `dyng_penis` joints (checked 2026-12-29: neither rig nor body mesh). Points on them land at the origin and the model stretches to the floor; 14 of 31 models were affected, some only in the near detail level. The scan therefore moves these points to `Hips` (`Mesh.OnJointsOf`), so nothing jiggles. Models without such joints hang on the thighs up to the tip (22 to 46 %), which twists them on a walking man. So `Groin.Steady` moves the weight of every point to the hips the farther it sticks out of the NPC's skin (nothing up to 4 mm, all from 20 mm). A model is left alone if neighbouring points would then move more differently than before (Clouds and two of AMM's). The game has skeletons and `Dangle` graphs for the joints. Since 2.0.0 the mod uses them on NPCs: "Scan Mods" copies V's rig and graph unchanged to `mnb\dangle\penis_dangles.rig` and `.animgraph`, and for every model with points on `dyng_penis_01..04` and on no other `dyng_penis` joint (the small skeleton has no `dyng_penis_shaft_*` or `dyng_penis_sack_*`; some models only name the joints without using them) it keeps a second, unmodified copy (`<name>_d.mesh`) in addition to the hip-fitted one. The script then builds the same wiring the game uses. First user test on 2026-12-30: with jiggle on, every male model stood in a T-pose with body and head displaced. The cause was a piece of the wiring the first version left out: the game's dangle component carries a `controlBinding` to the body root (see above), and an `AnimatedComponent` without it gives the engine no parent skeleton for the graph. The same day the script adds that control binding (its `bindName` is taken from the body's own skinning binding, normally `root`) and no longer sets a `parentTransform` on the dangle component, which the game does not have either. With that it works in the game (confirmed by the user on 2026-12-30). Models that do not use these joints cannot jiggle; the menu marks the ones that can with the badge "jiggles". The two Bag of Dicks models have no joints at all and may not follow the body. User test of 0.23.0 on 2026-12-28: naked men show the Clouds patch mesh (erect). Crediting: the MascV_Gens author asks for credit when their work is reused — the credits section of the README names the sources.

### Models that do not say what they are (2.0.0)

Morning and Night - Genitalia Box, Naughty Wishes and Rubber Cocksheath contain neither "penis" nor "dick" nor a joint with such a name, so `IsGenitalPart` leaves them out. Loosening it would let in belts and underwear. `Finder.NamedModels` lists their paths instead (their item files name them as patterns, `..._{gender}_{body}.mesh`), only the ones for men with the game's body. The piercing of the cocksheath is a mesh of its own and is left out.

Their skins are called `color_1` or `01`, and the game shows the first one if a skin does not exist, so all men would be pale. The last field of a G line therefore names the skin for each of the six plain tones. They were measured on 2026-12-30: an NPC's skin is the texture `t0_000_ma__c_base_d03.xbm` times `TintColor` (weakened by `TintScale`) of `character_mat_instance\<tone>.mi`, the mods have a finished texture for each colour; compared in Lab. The user checked it in the game on 2026-12-30: Naughty Wishes looks great and is recommended. Morning and Night does not look natural where it is attached. A cut through the models shows why: they are not sunk in, but end exactly at the skin with a hard edge, without a transition. Moving them would not help, they would have to be modelled anew. So they stay available but are off by default (`off` in `RECOMMENDED` in `init.lua`).

### Big men (2.0.0, 2026-12-30)

The models sit on V's average body. The two big bodies of the game differ: hips 5.5 cm higher, the skin of the groin 12 to 21 cm further
forward in the middle, up to 30 cm at the sides, and not evenly. The skeletons are the same joint names everywhere (172 bones), the joint
offsets differ only by 1 to 20 mm — the bulge is mesh geometry, not the rig. So a copy has to be bent, not just moved.

`Groin` now stores the pose of every joint of a body (`Poses`). `Shown` computes where the game would show each point of a model on
that skeleton (every point is moved by the joints it hangs on, weighted). `Move` compares the two: it takes the points that begin at the
skin of the body the model was made for (within 5 mm), ignores places where the skin is steep (near the thighs the surface jumps, `Slope`
over 2.5), finds how much further forward the skin is there, and spreads that shift over all points smoothly (Gaussian around the anchors,
radius 1 cm), so no edge tears. A model with fewer than 10 usable anchors does not begin at the skin and is dropped; so is any model whose
base ends more than 7 mm off in nine of ten anchor points. Measured 2026-12-30 on the 31 models: residuals 0.2 to 1.8 mm in the middle,
at most 5 mm for nine of ten points, edge stretches under 1.6×. Models already authored on the big skeleton (AMM Patches 3, 6, 7 and the
game's "uncircumcised, big") are copied unchanged; `IsFor` recognises them by their hip position.

Each model gets `<name>_big.mesh` and `<name>_boxer.mesh`, plus `<name>_big_d.mesh` if it can jiggle. A K line in `bodies.txt` names
model, body, copy and jiggle copy; the menu sends them as two more fields of `AddGenital`. The script uses the ordinary model for
average men and the copy for a big man, choosing by which of the two big bodies he has. Big men get the pubic-hair patch fitted to their
bodies too. A model can fit one of the two bodies and not the other; then only men with the first one use it. If models are ticked, only
those count for big men as well. A big man is only undressed below the waist when a copy exists and is loaded; if none exists, he is never fully naked (pants, then his own trousers).
Open question for the next game test: the small dangle skeleton is anchored at the average hips, so the swing of the jiggle on a big
body may sit at the wrong hinge even though the rest position is correct.

### What ArchiveXL puts in for {material} (looked up in its source on 2026-12-30)

Each part of a mesh names its material in `chunkMaterials`. If the mesh has an entry of that name, it is used. Otherwise `black@cloth`
means the entry `@cloth` with `{material}` = `black`, and a plain `black` means the entry `@material`. So the value is not the name of the
skin. A skin without any materials gets those of the first skin, under its own name. Templates can also be in the `.mi` files a material
is based on. The scan (`Materials` and `Copier.Changes`) follows these rules and only asks for files that a part of a real skin uses.

## Pubic hair (0.26.0)

Surveyed on 2026-12-29: the game's archive for appearances and all mods on this PC.

- The game has one patch for male V, `player_man_average\genitals\i0_000_pma_base__penis_hairstyle_01.mesh`: 91 points, one detail level,
  a `mesh_decal` material. Its 25 skins are 5 shapes (`bush`, `landing_strip`, `chaplin`, `heart`, `lighting_bolt`, spelled like that) in 5 colours
  (`black`, `blonde`, `ginger`, `pink`, `green`). `_small_`, `_big_`, `_circumcised_` and `vagina` versions are the same patch, laid on other skin.
- Mods have no shapes of their own. GYMFIEND and MascV_Gens ship the same patch adjusted to their bodies, High Res Genitalia replaces the textures at
  the game's paths. So there is no list of models in the menu, and installed textures work by themselves.
- The patch lies 1 mm above the skin of V, which is also that of the standard NPC. Measured straight ahead: right on Adonis, nearly on Atlas, but
  54 of 91 points are under the skin of GYMFIEND and 57 under that of the game's muscular body, by up to 5 mm. The larger penis models bring skin that
  bulges up to 7 mm more.
- So the finder lays the patch on every body shape with every penis model (`Groin.Hair`): only the depth of the points changes. Skin counts from 12 mm behind
  to 8 mm in front of the original. What is further in front is an erect penis, which goes through the hair.
  Exception since 0.27.1: on five models the skin around the base itself stands 12 to 19 mm out (AMM Patches 3, 5, 6, 7, the game's "uncircumcised, big"; all others
  4.4 mm or less). The finder measures this beside the shaft and then counts skin that far out, and the hair takes over how much the skin below it follows the hips. Files are `mnb\pubic\<body shape>_<penis file>`,
  and an H line in `bodies.txt` gives the beginning of the name for each body path.
- The script picks the file for the body the man is about to get (`BodyToCome`), which is the game's own if his skin does not exist on the new one.
- Whether a skin has chest hair is not detected. The ones the user ticked in the game on 2026-12-29 are the default (`HAIRY_SKINS` in `init.lua`), by the names of the downloads. Settings only store what someone changed, so later scans get the defaults too. Since 0.28.0 the choice is per skin (`pubicskin=`) instead of per body with a skin (`pubicbody=`); older settings are converted, and one yes is enough for the skin.

## Updating a man at once (0.18.0, given up in 0.20.0)

`PrefetchAppearanceChange` and `ScheduleAppearanceChange` with the look a man already wears do not make the game build him again:
`Entity/Extract` never came for him within three seconds. So blocking shows only on men who appear anew, or after loading a save.

## Updating men at once (0.25.0)

Only the switch to a *different* look makes the game rebuild someone (known from AMM; `Cycle` is the next look). Such a build has entity
ID 0 and no entity part (known from the Convai mod), and our hook left those alone. So a man is remembered (ID, look, template,
skeleton), switched to `Cycle` and back, and the build with his own look gets the settings. Confirmed in the game on 2026-12-29 with
one man: one build per switch, each done well within two seconds.

For several men:
- A nameless build can only be told by template and look, so men who share both take turns. Up to ten others run at the same time.
- The menu gives each man a number. The first version passed his entity ID back to the script, which matched nobody: men stayed in the
  look in between, and their looks stayed marked as busy until nothing started any more.
- `Entity/Reassemble` names the man and says that his new look has arrived.
- A second rebuild while the first is still loading can crash the game (AMM), so there are two quiet seconds after each.

## Where the scan looks (0.29.0)
How the scanner works, what it reads and writes and how it is built is in `scanner/README.md`. The menu alone cannot do it: CET 1.39.2 gives mods no way to start programs, and files only in their own folder (`LuaSandbox.cpp`).
- **Vortex** writes `vortex.deployment*.json` into the game folder; `stagingPath` near its beginning is the folder with all mods.
- **Mod Organizer 2** keeps `ModOrganizer.ini` in `%LOCALAPPDATA%\ModOrganizer\<instance>`, or beside the program if portable. `gamePath` names the game,
  `base_directory`, `mod_directory` and `profiles_directory` the rest. Bag of Dicks counts as installed if `modlist.txt` of the selected profile has it with a plus.
- Tested with made-up installations of Mod Organizer (`tests/test_scanner_folders.py`), not with a real one that runs Cyberpunk.
