"""Runs the scanner's search for the mod managers' folders in made-up installations. Needs scanner/cli, built with tools/build.py."""
import json
import os
import subprocess
import tempfile
import unittest
from pathlib import Path

from scanner_program import SCANNER



@unittest.skipUnless(SCANNER.exists(), "the scanner is not built")
class ScannerFoldersTest(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        # An apostrophe, brackets and letters outside of ASCII must not matter.
        self.base = Path(temporary.name).resolve() / "Bj\u00f6rn's [PC]"
        self.game = self.folder("Games/Cyberpunk 2077")
        exe = self.game / "bin/x64/Cyberpunk2077.exe"
        exe.parent.mkdir(parents=True)
        exe.touch()
        self.profile = self.folder("Local")

    def folder(self, name):
        path = self.base / name
        path.mkdir(parents=True, exist_ok=True)
        return path

    def run_scanner(self, *arguments):
        done = subprocess.run([SCANNER, *map(str, arguments)], capture_output=True, encoding="utf-8", env={**os.environ, "LOCALAPPDATA": str(self.profile)})
        self.assertEqual(done.returncode, 0, done.stderr)
        return [line.split("\t") for line in done.stdout.splitlines()], done.stderr

    def find(self, root):
        lines, _ = self.run_scanner("folders", root)
        if lines == [["none"]]:
            return None
        active = [Path(line[1]) for line in lines if line[0] == "active"]
        self.assertEqual(active[0], self.game / "archive/pc/mod")
        self.active = active[1:]
        self.has_archivexl = lines[-1] == ["archivexl", "True"]
        return Path(lines[0][1]), [Path(line[1]) for line in lines if line[0] == "folder"]

    def vortex(self, folder, name="vortex.deployment.json"):
        text = json.dumps({"instance": "x", "version": 1, "stagingPath": str(folder), "targetPath": str(self.game), "files": [{"relPath": "a"}] * 50},
                          indent=2, ensure_ascii=False)
        (self.game / name).write_text(text, encoding="utf-8")

    def organizer(self, ini, game, *lines):
        ini.parent.mkdir(parents=True, exist_ok=True)
        path = str(game).replace("\\", "\\\\")
        ini.write_text("\n".join(["[General]", "gameName=x", f"gamePath=@ByteArray({path})", "[Settings]", *lines]) + "\n", encoding="utf-8")

    def test_folders_on_the_network(self):
        """Only looking at one can send the user's login there. This form of a path begins like one, but leads to this computer."""
        staging = self.folder("staging")
        self.vortex(staging)
        self.assertEqual(self.find(self.game), (self.game, [staging]))
        self.vortex("\\\\?\\" + str(staging))
        self.assertEqual(self.find(self.game), (self.game, []))

    def test_typed_folders(self):
        self.folder("Games/Cyberpunk 2077/archive/pc/content")
        inside, beside = self.folder("Games/Cyberpunk 2077/my mods"), self.folder("Games/Cyberpunk 2077 mods")
        refused = [self.game, self.game.parent, Path(self.game.anchor), self.game / "archive/pc/content", "7", "mods", "", self.base / "gone"]
        # Explorer copies paths with quotes.
        lines, _ = self.run_scanner("resolve", self.game, *refused, inside, f'"{beside}"', str(beside) + "\\")
        self.assertEqual([line[0][0] for line in lines[:len(refused)]], ["!"] * len(refused))
        self.assertEqual([Path(line[0]) for line in lines[len(refused):]], [inside, beside, beside])

    def test_mods(self):
        own = "bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix"
        def put(file):
            path = self.base / file
            path.parent.mkdir(parents=True, exist_ok=True)
            path.touch()
        for file in ("Atlas - Basic-8766-1-2-1/archive/pc/mod/x.archive", "02_GYMFIEND_VTK 6423 1.4.3 2026-10-10/archive/pc/mod/one.archive",
                     "02_GYMFIEND_VTK 6423 1.4.3 2026-10-10/archive/pc/mod/two.archive", "loose_skin.archive", "old.zip",
                     f"Spicy/{own}/Put body mods here/Mine/mine.archive", "Spicy/archive/pc/mod/other.archive", "Result/spicy-male-npc-remix.archive"):
            put("staging/" + file)
        for file in ("archive/pc/mod/installed.archive", "archive/pc/mod/spicy-male-npc-remix.archive",
                     "archive/pc/mod/note.archive.xl", f"{own}/Put body mods here/packed.7z", f"{own}/Put body mods here/How this works.txt"):
            put("Games/Cyberpunk 2077/" + file)
        lines, log = self.run_scanner("list", self.game, self.base / "staging", self.base / "gone")
        self.assertEqual([line[1] for line in lines if line[0] not in ("game", "archivexl", "active")], ["Mine", "GYMFIEND VTK / one", "GYMFIEND VTK / two", "Atlas - Basic", "loose skin", "installed"])
        self.assertIn("Folder is gone", log)
        self.assertIn("packed.7z", log)
        self.assertNotIn("old.zip", log)

    def test_no_manager(self):
        self.assertEqual(self.find(self.game), (self.game, []))

    def test_vortex(self):
        staging = self.folder("staging")
        self.vortex(staging)
        # Other kinds of mods have a file of their own, mostly with the same folder.
        self.vortex(staging, "vortex.deployment.collection.json")
        self.assertEqual(self.find(self.game), (self.game, [staging]))
        # A folder that is gone and a damaged file are no reason to stop.
        self.vortex(self.base / "gone")
        (self.game / "vortex.deployment.collection.json").write_text('{ "stagingPath": "C:\\', encoding="utf-8")
        self.assertEqual(self.find(self.game), (self.game, []))

    def test_organizer(self):
        base = self.folder("Organizer")
        mods = self.folder("Organizer/mods")
        ini = self.profile / "ModOrganizer/Cyberpunk/ModOrganizer.ini"
        self.organizer(ini, self.game, "base_directory=" + base.as_posix())
        # One for another game must not be taken.
        other = self.folder("Other game")
        self.folder("Other/mods")
        self.organizer(self.profile / "ModOrganizer/Other/ModOrganizer.ini", other, "base_directory=" + (self.base / "Other").as_posix())
        self.assertEqual(self.find(self.game), (self.game, [mods]))
        # Started from the folder Mod Organizer keeps this mod in, it still finds the game.
        own = self.folder("Organizer/mods/Spicy Male NPC Remix")
        self.assertEqual(self.find(own), (self.game, [mods]))
        elsewhere = self.folder("elsewhere/my mods")
        self.organizer(ini, self.game, "base_directory=" + base.as_posix(), "mod_directory=" + elsewhere.as_posix())
        self.assertEqual(self.find(self.game), (self.game, [elsewhere]))
        self.organizer(ini, self.game, "base_directory=" + base.as_posix(), "mod_directory=%BASE_DIR%/mods")
        self.assertEqual(self.find(self.game), (self.game, [mods]))

    def test_portable_organizer(self):
        mods = self.folder("Portable/mods")
        own = self.folder("Portable/mods/Spicy Male NPC Remix")
        self.organizer(self.base / "Portable/ModOrganizer.ini", self.game)
        self.assertEqual(self.find(own), (self.game, [mods]))

    def test_only_mods_that_are_switched_on_count_as_installed(self):
        for mod in ("On \u00e4", "Off", "Without archives"):
            self.folder(f"Portable/mods/{mod}" + ("" if mod.startswith("W") else "/archive/pc/mod"))
        self.organizer(self.base / "Portable/ModOrganizer.ini", self.game)
        ini = self.base / "Portable/ModOrganizer.ini"
        ini.write_text(ini.read_text(encoding="utf-8").replace("[Settings]", "selected_profile=@ByteArray(Default)\n[Settings]"), encoding="utf-8")
        own = self.folder("Portable/mods/Spicy Male NPC Remix")
        self.find(own)
        self.assertEqual(self.active, [])
        (self.folder("Portable/profiles/Default") / "modlist.txt").write_text(
            "# This file was automatically generated by Mod Organizer.\n+On \u00e4\n-Off\n+Without archives\n+Gone\n*DLC: Phantom Liberty\n", encoding="utf-8")
        self.find(own)
        self.assertEqual(self.active, [self.base / "Portable/mods/On \u00e4/archive/pc/mod"])

    def test_archivexl(self):
        plugin = "red4ext/plugins/ArchiveXL/ArchiveXL.dll"
        def put(place):
            file = self.base / place / plugin
            file.parent.mkdir(parents=True, exist_ok=True)
            file.touch()
        ini = self.base / "Portable/ModOrganizer.ini"
        self.organizer(ini, self.game)
        ini.write_text(ini.read_text(encoding="utf-8").replace("[Settings]", "selected_profile=Default\n[Settings]"), encoding="utf-8")
        own = self.folder("Portable/mods/Spicy Male NPC Remix")
        modlist = self.folder("Portable/profiles/Default") / "modlist.txt"
        # Only a mod that is switched on counts. Some setups keep files for the game's folder below "root".
        put("Portable/mods/AXL [1]")
        put("Portable/mods/Rooted/root")
        for lines, expected in (("-AXL [1]\n-Rooted\n", False), ("+AXL [1]\n", True), ("+Rooted\n", True)):
            modlist.write_text(lines, encoding="utf-8")
            self.find(own)
            self.assertIs(self.has_archivexl, expected, lines)
        modlist.write_text("", encoding="utf-8")
        put("Games/Cyberpunk 2077")
        self.find(self.game)
        self.assertIs(self.has_archivexl, True)

    def test_somewhere_else(self):
        self.assertIsNone(self.find(self.folder("Downloads/extracted/mod")))


RULES = next((Path(__file__).parents[1] / "mod").rglob("scan_rules.txt"))


@unittest.skipUnless(SCANNER.exists(), "the scanner is not built")
class ScannerRulesTest(unittest.TestCase):
    def check(self, text):
        with tempfile.TemporaryDirectory() as folder:
            file = Path(folder) / "scan_rules.txt"
            if text is not None:
                file.write_text(text, encoding="utf-8")
            done = subprocess.run([SCANNER, "rules"], capture_output=True, encoding="utf-8", env={**os.environ, "SCANNER_RULES": str(file)})
        return done.stdout.strip() or done.stderr.strip()

    def test_files_it_does_not_understand(self):
        """Nothing is skipped in silence: the scan would find less, and nobody would know why."""
        good = RULES.read_text(encoding="utf-8")
        self.assertEqual(self.check(good), "fine")
        self.assertIn("missing", self.check(None))
        self.assertIn("damaged", self.check(""))
        self.assertIn("damaged", self.check(good.replace("format\t2", "", 1)))
        self.assertIn("newer version of the scanner", self.check(good.replace("format\t2", "format\t3", 1)))
        self.assertIn("newer version of the mod", self.check(good.replace("format\t2", "format\t1", 1)))
        self.assertIn('unknown keyword "bodi"', self.check(good + "bodi\tadonis\n"))
        self.assertIn('"limit" needs 2 values', self.check(good + "limit\tpenis size\n"))
        self.assertIn('no limit "skin files"', self.check(good.replace("limit\tskin files", "limit\tother", 1)))
        self.assertIn("line 4", self.check("format\t2\n\n# x\nskin texture\t(\n"))

    def test_names_of_downloads(self):
        names = {"02_GYMFIEND_VTK 6423 1.4.3 2026-10-10": "GYMFIEND VTK", "Atlas - Basic-8766-1-2-1": "Atlas - Basic", "-KS- Adonis UV-4968-1-4-1710797087": "Adonis UV", "1234": "Unnamed mod"}
        done = subprocess.run([SCANNER, "names", *names], capture_output=True, encoding="utf-8")
        self.assertEqual(done.stdout.splitlines()[:3], list(names.values())[:3])


if __name__ == "__main__":
    unittest.main()
