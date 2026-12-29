"""Build dist/SpicyMaleNpcRemix.zip for Vortex from the contents of mod/."""
import re
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "mod"
# The name never changes: Vortex names a mod after its zip and offers to replace the one with the same name.
TARGET = ROOT / "dist/SpicyMaleNpcRemix.zip"
CHANGELOG = SOURCE / "bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix/CHANGELOG.md"
# Written while the mod runs, not part of it.
RUNTIME_FILES = {"report.txt", "history.txt", "excluded.txt", "settings.txt", "bodies.txt", "folders.txt",
                 "last search.txt", "mod_parts.txt", "spicy_male_npc_remix.log", "db.sqlite3"}


def main():
    # The bodies are other authors' work. Everyone finds them in their own downloads.
    foreign = [file for file in SOURCE.rglob("*") if file.suffix.lower() in (".archive", ".zip", ".7z", ".rar")]
    if foreign:
        raise SystemExit("mod must not contain other mods: " + ", ".join(file.name for file in foreign))
    version = re.search(r"^## ([\d.]+)", CHANGELOG.read_text(encoding="utf-8"), re.M).group(1)
    TARGET.parent.mkdir(exist_ok=True)
    with zipfile.ZipFile(TARGET, "w", zipfile.ZIP_DEFLATED) as archive:
        for file in sorted(SOURCE.rglob("*")):
            # A test compile leaves a "logs" folder that names this PC's folders.
            if file.is_file() and file.name not in RUNTIME_FILES and "logs" not in file.relative_to(SOURCE).parts:
                archive.write(file, file.relative_to(SOURCE).as_posix())
    print(TARGET, version)


if __name__ == "__main__":
    main()
