# The scanner of Spicy Male NPC Remix

A plugin for [RED4ext](https://www.nexusmods.com/cyberpunk2077/mods/2380) that finds body, skin, penis, pants and other clothes mods and prepares them for the NPCs of
[Spicy Male NPC Remix](../README.md). Without that mod it does nothing. It has no window of its own: it is used from the menu of the mod, and comes with it.

## What it does

1. It looks for the folders in which Vortex and Mod Organizer 2 keep their mods, and tells the menu.
2. When the user presses "Scan now", it reads the `.archive` files of the mods in the background and picks what fits male NPCs. It never changes the mods.
3. It writes copies under paths of their own into one new archive, together with a list for the menu. The meshes are adjusted where needed, for example to the
   skin of other bodies.
4. At the next start of the game, before the game opens its archives, it puts the new archive in the place of the last one.
5. It lists all other clothes in the mods, with the parts of the body they cover, but copies only those the user has chosen. They can be added to the archive or
   taken away without another scan.
6. On request it makes this archive smaller: only what the user has ticked in the menu stays, with everything it needs. This is installed at the next start as well.

## What it does not do

- It has no access to the internet.
- It starts no other programs, and installs nothing.
- It does not open zip, 7z or rar files. Mods have to be installed in a mod manager or extracted.
- It does not touch the memory or the functions of the game. It uses only the loader of RED4ext and not its SDK, so it does not depend on the version of the game.
- It writes to and deletes from only the files listed below. A request can name folders to read, but none to write to.

## Files

In the game folder, `<mod>` is `bin\x64\plugins\cyber_engine_tweaks\mods\spicy_male_npc_remix`.

| File | Use |
|---|---|
| `red4ext\plugins\SpicyMaleNpcRemix\SpicyMaleNpcRemix.dll` | the scanner, its only file |
| `<mod>\mod_scanner\scan_rules.txt` | read: what it knows about other mods, see below. Comes with the mod |
| `<mod>\mod_scanner\game_parts.txt` | read: the penis models of the game, see below. Comes with the mod. Written anew if an update of the game has changed them |
| `<mod>\scanner request.txt` | written by the menu, read and deleted by the scanner |
| `<mod>\scanner status.txt` | written twice a second for the menu |
| `<mod>\scanner.log` | the log, see below. Always written |
| `<mod>\mod_scanner\mod_parts.txt` | the penis models found in mods, for troubleshooting |
| `<mod>\bodies.txt` | the list for the menu: what is in the archive |
| `<mod>\clothes.txt` | the list of all clothes that could be copied, see below. Written by every scan |
| `archive\pc\mod\spicy-male-npc-remix.archive` | the copies. They are other authors' work: do not share this file |
| `<mod>\bodies.next.txt`, `...archive.next` | a finished scan that waits for the next start |
| the same with `.work`, `.work.new` or `.new` | while they are written. Rests of a scan that was interrupted are deleted |

It reads `vortex.deployment*.json` in the game folder, `ModOrganizer.ini` in `%LOCALAPPDATA%\ModOrganizer\*` or beside a portable Mod Organizer, and `modlist.txt`
of its profile, to find the folders. Folders on the network (`\\server\...`) are not taken from these files, but the user can type them. It reads the archives in these folders, in folders the user has added, in `<mod>\Put body mods here` and in the game. To unpack
and pack data it uses the Oodle library that comes with the game (`bin\x64\oo2ext_*_win64.dll`).

### The separate scanner

With 2.0.0 of the mod, the scanner was a download of its own: `SpicyMaleNpcScanner.dll`, 1.0.0 and 1.0.1. If it is still installed, both run. That does no harm, because the
request and the status had other names then: the old one waits for requests that never come. At the start both would put a waiting scan in its place, and the second finds nothing
left to do. The menu asks the user to uninstall it.

### Requests

A text file with one entry per line, written under another name and then renamed, so that it is never read half finished.

    scan
    id=1798716995-1
    folder=H:\Games\mods\Cyberpunk 2077

`folder` can be repeated. `cancel` alone stops the work.

    clothes
    id=1798716995-3
    folder=H:\Games\mods\Cyberpunk 2077
    clothes=76bffcd5a0ad0268
    clothes=79fd8de97f240706:768
    pair=76bffcd5a0ad0268+3d9c0300b093baa8

changes only the clothes in the installed archive: afterwards it has those that are named, and everything else as before. `clothes` is an id from `clothes.txt`. The number
after it is optional: the parts of the body, as bits, that the mod will hide below this piece, so that it does not have to fit there. `pair` names legs and the shoes they are worn with,
also of different mods. If the legs belong inside the shoes, a copy of the legs without this part is made. Both kinds of lines can also be in the request for a `scan`.

    shrink
    id=1798716995-2
    body=Atlas - UV + UV MascV 4K Skin type0
    model=mnb\genitals\7afa3c2f5d3c6566.mesh
    pants=undies_boxer
    clothes=76bffcd5a0ad0268

names what stays, as it is called in `bodies.txt`: each line can be repeated. Everything else is removed.

The status has lines `key=value`: `beat` (changes as long as the scanner runs), `task` (`scan`, `clothes` or `shrink`), `id` (of the request), `phase` (`ready`,
`scanning`, `done`, `cancelled`, `failed`), `stage`, `current`, `total`, `last` (line of the log), `message`, `installed` (what happened at the start), `old` (1 if the separate scanner is still installed), `scanned` (when the installed scan was made), `size` (of the installed archive in MB), `next` (1 if a finished
scan waits for a restart) and `found` (mod manager and folder, separated by a tab).

### The list of clothes

`clothes.txt` has one entry per line, with its fields separated by tabs. The first line is `format` and `1`.

- `O`: a piece. Its id, the mod, the file that describes its looks, its name there, the item, its slots, what the item is based on, the tags of the author, the parts of the body these
  tags hide (as bits), how much of each part is behind cloth (in percent: chest, collar bones, belly, hips, thighs, calves, ankles, feet, upper arms, forearms, hands), whether it is
  see-through (0 no, 1 maybe, 2 yes, in some colours), the room between cloth and skin in mm, how much of the cloth is inside the body in percent, and the colours.
- `A`: a mesh of the piece: the id, the name of the component, the path, the parts of the mesh that are shown (as bits), and 1 if it is only shown together with other clothes.
- `R`: a rule of the mod: the mod, a tag, a component, `hide`, `show` or `set`, and the parts of its mesh. It applies while something with this tag is worn.

The scanner only reports facts. What belongs together, what is offered, and what is hidden is decided by the mod.

In `bodies.txt`, the clothes that were copied have the same `O` and `A` lines, but with the path of the copy for the usual body. `F` has this path, the path of a body, and the version
of the mesh for that body. `T` has the paths of legs, of shoes, and of these legs without what is inside the shoes.

Left out are clothes for women, those that need joints NPCs do not have, and what takes the skin or the hair of V. The log says why.

### The log

`scanner.log` is the file to ask for if a user reports that something is not found. It is kept when the game starts again, because every scan is followed by a restart. When it
has more than 2 MB, the older half is removed at the next start. For each scan it has the versions, the folders that were searched, everything that was found, everything that was
left out and why, and at the end one line for each file: what it was good for, or that there was nothing for men in it. It contains the paths of the user's mods.

### Installing the result

The game keeps its archives open, so a new one can only be installed at the start. The list is always moved last. So an archive without a list was never completed and is deleted,
and a list without an archive belongs to the archive that is already installed. The two never get out of step, even if the game ends in between.

### Making the archive smaller

`Shrinker.cs` starts from the ticked entries in `bodies.txt` and follows the paths in their files, in the same way as the scan followed them when it copied them. Every file it
reaches goes unchanged into the new archive. Whole entries stay or go, not single colours. Pubic hair and pants fitted to a removed body go too. `bodies.txt` gets `X` lines with the
names of what was removed, only for the menu. It is refused while another new archive waits for a restart, because the choice belongs to the installed one.

### Speed and memory

It uses at most half of the processor and eight threads, with a lower priority than the game. With 312 archives, on an i9-13900K and with the files already in Windows' cache, a
scan takes 25 seconds and at most 1 GB of memory. Changing the clothes takes less than 10 seconds.

## scan_rules.txt

What the scanner knows about other mods: models that can only be recognised by their path, words, name patterns, versions for other bodies, and limits. The file explains each
keyword. To support another mod, usually only this file has to change, and not the DLL. The scanner has no values of its own to fall back on: if the file is missing or has an entry
it does not understand, it does not scan and says why. A new keyword needs a higher `format`, in the file and in class `Rules`.

## game_parts.txt

The penis models in the archives of the game. The list saves every user from reading all files of the game, which takes about two minutes. It only has to be made anew if an update of
the game changes these models:

1. Build the scanner: `python tools/build.py`
2. `python tools/update_game_parts.py "<game folder>"` reads the files of the game, which are not changed, and writes the list in `mod`. It says whether anything is different.
3. Look at the difference in git, then build and publish the mod with the new list. The scanner stays the same.

Until then the scan still works: if a model in the list is gone, the scanner reads that archive itself.

## Build

Needs Windows, Python 3, the .NET SDK in the version named in `global.json`, and the C++ tools of Visual Studio or its Build Tools ("Desktop development with C++").

    python tools/build.py

This writes `dist/SpicyMaleNpcRemix.zip` and the program for development, `scanner/cli/bin/publish/scanner.exe`. The DLL is compiled to native code
(.NET Native AOT), so users need no .NET. At the first build, the SDK downloads its compiler and runtime from nuget.org. No other packages are used.

**Checking a published file:** the same source gives the same DLL, byte for byte, in whatever folder it is built. The build prints the SHA-256 checksums. Besides the SDK, the linker and
the Windows SDK have to be the same: MSVC 14.50.35717 and Windows SDK 10.0.26100.0.

## Source

| File | Contents |
|---|---|
| `Plugin.cs` | the three functions RED4ext calls |
| `Worker.cs` | requests, status, installing the result |
| `ModFolders.cs` | the folders of the mod managers |
| `Mods.cs` | the archives in them and their names |
| `Shrinker.cs` | making the archive smaller |
| `Clothes.cs` | clothes: listing, measuring, copying, legs inside shoes |
| `BodyFinder.cs` | the scan: reading and writing archives, recognising, copying and fitting |
| `cli/` | the program for development |

How the scan recognises and fits things, and why, is in [docs/body-mods.md](../docs/body-mods.md).

## For development

None of this is part of a download.

- `python -m unittest discover -s tests` tests single functions and the search for folders with made-up installations.
- `python tools/check_scanner.py <game folder> <folder with mods> <empty folder> <part of a mod's name>...` loads the DLL as RED4ext does, in a stand-in game folder: scan, cancel, quit in the
  middle, install, recover from an interrupted installation, shrink, add clothes. With `OLD_SCANNER=<path of the old DLL>` in the environment it runs next to the separate scanner. The real game and mods are only read.
- `scanner.exe start <folder>` does what the DLL does when the game starts and ends, for a folder with the mod in it, and shows the status.
- `scanner.exe list <game folder> <folder with mods>... > list.txt` writes what would be scanned, and `scanner.exe scan list.txt <result folder> [<file for times> [<request file>]]` scans it outside of the game.
  `SCANNER_THREADS=1` in the environment shows how slow it is on a small processor.
- `scanner.exe clothes list.txt <result folder> <empty folder> <request file>` changes the clothes in such a result.
- `scanner.exe shrink <game folder> <result folder> <empty folder> <request file>` makes such a result smaller. `python tools/check_shrink.py <game folder> <result folder> <empty folder>` does it
  with several choices, and searches all files that are left for paths that lead nowhere.
- `python tools/compare_scans.py <result folder> <result folder>` tells whether two results are the same. Scan with the same list before and after a change that should not alter the result.
