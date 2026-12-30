"""Unpacks made-up downloads, also as if Windows' own tar did not know the format. Needs Windows' own PowerShell."""
import os
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

SCRIPT = next((Path(__file__).parents[1] / "mod").rglob("Unpack.ps1"))
POWERSHELL = shutil.which("powershell.exe")
TAR = Path(os.environ.get("SystemRoot", "C:/Windows")) / "System32/tar.exe"


def powershell(runner, *arguments):
    return subprocess.run([POWERSHELL, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(runner), str(SCRIPT), *map(str, arguments)],
                          capture_output=True, text=True, timeout=60, stdin=subprocess.DEVNULL)


@unittest.skipUnless(POWERSHELL and TAR.exists(), "no Windows PowerShell or tar")
class UnpackTest(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.base = Path(temporary.name).resolve() / "Bj\u00f6rn's [PC]"
        content = self.base / "content/archive/pc/mod"
        content.mkdir(parents=True)
        (content / "body one.archive").write_text("body")
        (self.base / "content/readme.txt").write_text("text")
        self.runner = self.base / "run.ps1"
        self.runner.write_text("param($script, $file, $target, $tar, $sevenZip) $ErrorActionPreference = 'Stop'; . $script; "
                               "if ($sevenZip -eq 'none') { $sevenZip = '' }; Expand-Download $file $target $tar $sevenZip", encoding="utf-8-sig")
        finder = self.base / "find.ps1"
        finder.write_text("param($script) . $script; Find-SevenZip", encoding="utf-8-sig")
        self.seven_zip = powershell(finder).stdout.strip()

    def pack(self, name, *what):
        file = self.base / name
        subprocess.run([TAR, "-a", "-c", "-f", file, "-C", self.base / "content", *what], check=True)
        return file

    def unpack(self, file, tar=TAR, seven_zip="none"):
        """Whether it worked, and the files that came out."""
        target = Path(tempfile.mkdtemp(dir=self.base))
        done = powershell(self.runner, file, target, tar, seven_zip)
        self.assertEqual((done.returncode, done.stderr), (0, ""))
        return done.stdout.strip(), [path.name for path in target.rglob("*") if path.is_file()]

    def test_tar(self):
        for name in ("a mod.zip", "a mod.7z"):
            self.assertEqual(self.unpack(self.pack(name, "archive", "readme.txt")), ("True", ["body one.archive"]))
        # Without anything for the game it is still a file that could be read.
        self.assertEqual(self.unpack(self.pack("other.zip", "readme.txt")), ("True", []))

    def test_damaged_file(self):
        file = self.pack("a mod.7z", "archive")
        file.write_bytes(file.read_bytes()[:60])
        self.assertEqual(self.unpack(file), ("False", []))
        if self.seven_zip:
            self.assertEqual(self.unpack(file, seven_zip=self.seven_zip), ("False", []))

    def test_seven_zip_when_tar_fails(self):
        file = self.pack("a mod.7z", "archive", "readme.txt")
        # Fails like the tar of an old Windows and leaves an incomplete file.
        old = self.base / "old tar.cmd"
        old.write_text('@echo off\necho x> "%~5\\half.archive"\necho LZMA codec is unsupported 1>&2\nexit /b 1\n')
        self.assertEqual(self.unpack(file, old)[0], "False")
        self.assertEqual(self.unpack(file, self.base / "gone.exe"), ("False", []))
        if not self.seven_zip:
            self.skipTest("no 7-Zip")
        self.assertEqual(self.unpack(file, old, self.seven_zip), ("True", ["body one.archive"]))
        self.assertEqual(self.unpack(file, self.base / "gone.exe", self.seven_zip), ("True", ["body one.archive"]))


if __name__ == "__main__":
    unittest.main()
