"""Runs the search for the mod managers' folders in made-up installations. Needs Windows' own PowerShell."""
import base64
import json
import os
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

SCRIPT = next((Path(__file__).parents[1] / "mod").rglob("ModFolders.ps1"))
POWERSHELL = shutil.which("powershell.exe")


@unittest.skipUnless(POWERSHELL, "no Windows PowerShell")
class ModFoldersTest(unittest.TestCase):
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

    def find(self, root):
        # Paths go in as arguments and come out as ASCII, so that no code page can change them.
        code = ("param($script, $root) $ErrorActionPreference = 'Stop'; . $script; $found = Find-ModFolders $root; "
                "$text = if ($found) { ConvertTo-Json @($found.Game, @($found.Folders | ForEach-Object Path), @($found.Active)) -Compress } else { 'null' }; "
                "[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($text))")
        runner = self.base / "run.ps1"
        runner.write_text(code, encoding="utf-8-sig")
        done = subprocess.run([POWERSHELL, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(runner), str(SCRIPT), str(root)],
                              capture_output=True, text=True, env={**os.environ, "LOCALAPPDATA": str(self.profile)})
        self.assertEqual((done.returncode, done.stderr), (0, ""))
        found = json.loads(base64.b64decode(done.stdout))
        if found is None:
            return None
        self.assertEqual(Path(found[2][0]), self.game / "archive/pc/mod")
        self.active = [Path(folder) for folder in found[2][1:]]
        return Path(found[0]), [Path(folder) for folder in found[1]]

    def vortex(self, folder, name="vortex.deployment.json"):
        text = json.dumps({"instance": "x", "version": 1, "stagingPath": str(folder), "targetPath": str(self.game), "files": [{"relPath": "a"}] * 50},
                          indent=2, ensure_ascii=False)
        (self.game / name).write_text(text, encoding="utf-8")

    def organizer(self, ini, game, *lines):
        ini.parent.mkdir(parents=True, exist_ok=True)
        path = str(game).replace("\\", "\\\\")
        ini.write_text("\n".join(["[General]", "gameName=x", f"gamePath=@ByteArray({path})", "[Settings]", *lines]) + "\n", encoding="utf-8")

    def ask(self, *answers, last=()):
        """What is searched after these answers, and everything that was shown."""
        runner = self.base / "ask.ps1"
        runner.write_text("param($script, $root) $ErrorActionPreference = 'Stop'; . $script; $last = @($args | Where-Object { $_ }); "
                          "$chosen = @(Select-ModFolders (Find-ModFolders $root) $last); "
                          "'RESULT ' + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($chosen -join '|'))", encoding="utf-8-sig")
        done = subprocess.run([POWERSHELL, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(runner), str(SCRIPT), str(self.game), *map(str, last)],
                              input="".join(answer + "\n" for answer in answers), capture_output=True, text=True, timeout=30,
                              env={**os.environ, "LOCALAPPDATA": str(self.profile)})
        self.assertEqual((done.returncode, done.stderr), (0, ""))
        shown, result = done.stdout.split("RESULT ")
        chosen = base64.b64decode(result).decode("utf-8")
        return [Path(folder) for folder in chosen.split("|") if folder], shown

    def test_the_question(self):
        staging, other, third = self.folder("staging"), self.folder("Other mods"), self.folder("third")
        chosen, shown = self.ask("")
        self.assertEqual(chosen, [])
        self.assertIn("No staging folder of Vortex or Mod Organizer 2 was found.", shown)
        self.vortex(staging)
        chosen, shown = self.ask("")
        self.assertEqual(chosen, [staging])
        self.assertIn("Staging folder of Vortex:", shown)
        # Another folder, pasted with quotes as Explorer copies it. What cannot be searched is asked again.
        plain = Path(tempfile.mkdtemp())
        self.addCleanup(shutil.rmtree, plain)
        self.assertEqual(self.ask(f'"{plain}"')[0], [plain])
        chosen, shown = self.ask("7", "mods", str(plain / "gone"), str(plain))
        self.assertEqual((chosen, shown.count("does not exist")), ([plain], 3))
        # The last answer comes first, and the mod manager stays on offer.
        chosen, shown = self.ask("", last=[other, third])
        self.assertEqual(chosen, [other, third])
        self.assertIn("1  Used last time: ", shown)
        self.assertEqual(self.ask("2", last=[other])[0], [staging])
        # The same folder is not offered twice.
        self.assertNotIn("Folders found:", self.ask("", last=[staging])[1])

    def test_the_game_is_not_a_folder_with_mods(self):
        self.folder("Games/Cyberpunk 2077/archive/pc/content")
        inside = self.folder("Games/Cyberpunk 2077/my mods")
        runner = self.base / "resolve.ps1"
        runner.write_text("param($script, $game) . $script; foreach ($path in $args) { [bool](Resolve-ModFolder $path $game).Path }", encoding="utf-8-sig")
        paths = [self.game, self.game.parent, Path(self.game.anchor), self.game / "archive/pc/content", inside, self.folder("Games/Cyberpunk 2077 mods")]
        done = subprocess.run([POWERSHELL, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(runner), str(SCRIPT), str(self.game), *map(str, paths)],
                              capture_output=True, text=True)
        self.assertEqual(done.stdout.split(), ["False", "False", "False", "False", "True", "True"])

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

    def test_somewhere_else(self):
        self.assertIsNone(self.find(self.folder("Downloads/extracted/mod")))


if __name__ == "__main__":
    unittest.main()
