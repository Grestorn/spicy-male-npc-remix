"""Write mod_scanner/game_parts.txt of the mod anew, from the files of the game: update_game_parts.py <game folder>

Only needed if an update of the game changes its penis models. Takes about two minutes. Needs the scanner, built with tools/build.py.
The game is only read. Check the difference in git, then build and publish the mod again. The scanner stays the same."""
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCANNER = ROOT / "scanner/cli/bin/publish/scanner.exe"
TARGET = ROOT / "mod/bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix/mod_scanner/game_parts.txt"


def main():
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    with tempfile.TemporaryDirectory() as folder:
        subprocess.run([SCANNER, "game-parts", sys.argv[1], folder], check=True)
        new = (Path(folder) / "mod_scanner/game_parts.txt").read_text(encoding="utf-8")
    if not any(line.startswith("M\t") for line in new.splitlines()):
        raise SystemExit("No models of the game were found. The list was not changed.")
    changed = new.splitlines() != TARGET.read_text(encoding="utf-8").splitlines()
    if changed:
        TARGET.write_text(new, encoding="utf-8", newline="\n")
    print("game_parts.txt", "has changed." if changed else "is still correct.")


if __name__ == "__main__":
    main()
