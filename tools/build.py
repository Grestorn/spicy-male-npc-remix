"""Build the download, dist/SpicyMaleNpcRemix.zip: the mod with its scanner.

    python tools/build.py          everything, and the program for the tests
    python tools/build.py --mod    with the DLL of the last build, which needs no .NET SDK

The same source gives the same files. The checksums at the end can be compared with those of a published version."""
import argparse
import hashlib
import os
import re
import shutil
import subprocess
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MOD, SCANNER, DIST = ROOT / "mod", ROOT / "scanner", ROOT / "dist"
DLL = SCANNER / "bin/publish/SpicyMaleNpcRemix.dll"
CET = MOD / "bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix"
# Everything else, such as programs, scripts for Windows and other mods, does not belong into the mod.
ALLOWED = {".lua", ".reds", ".txt", ".md"}
# Written while the mod runs, not part of it.
RUNTIME_FILES = {"report.txt", "history.txt", "excluded.txt", "outfits.txt", "settings.txt", "bodies.txt", "bodies.next.txt", "clothes.txt", "scanner request.txt",
                 "scanner status.txt", "scan folders.txt", "mod_parts.txt", "scanner.log"}


def pack(name, date, files):
    """files: path in the zip -> file. All get the same date, because the zip would differ otherwise. The names never change: Vortex
    names a mod after its zip and offers to replace the one with the same name."""
    DIST.mkdir(exist_ok=True)
    target = DIST / name
    with zipfile.ZipFile(target, "w") as archive:
        for path, file in sorted(files.items()):
            entry = zipfile.ZipInfo(path, (*date, 0, 0, 0))
            entry.compress_type = zipfile.ZIP_DEFLATED
            # Git may store texts with other line ends on another computer.
            data = file.read_bytes()
            archive.writestr(entry, data.replace(b"\r\n", b"\n") if file.suffix in ALLOWED else data)
    print(f"{hashlib.sha256(target.read_bytes()).hexdigest()}  {target}")


def build_scanner():
    dotnet = shutil.which("dotnet") or r"C:\Program Files\dotnet\dotnet.exe"
    # The linker step looks for vswhere.exe in the PATH.
    installer = r"C:\Program Files (x86)\Microsoft Visual Studio\Installer"
    environment = {**os.environ, "PATH": os.environ["PATH"] + ";" + installer, "DOTNET_CLI_TELEMETRY_OPTOUT": "1"}
    projects = (SCANNER / "Scanner.csproj", SCANNER / "cli/Cli.csproj")
    # In this folder, so that global.json decides which SDK is used.
    builds = [subprocess.Popen([dotnet, "publish", str(project), "-c", "Release", "-o", str(project.parent / "bin/publish"), "--nologo", "-v", "quiet"],
                               env=environment, cwd=SCANNER) for project in projects]
    if any([build.wait() for build in builds]):
        raise SystemExit("The scanner could not be built.")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--mod", action="store_true", help="do not build the scanner again")
    options = parser.parse_args()

    version, *date = re.search(r"^## ([\d.]+) \((\d+)-(\d+)-(\d+)\)", (CET / "CHANGELOG.md").read_text(encoding="utf-8"), re.M).groups()
    date = tuple(map(int, date))
    # A test compile leaves a "logs" folder that names this PC's folders.
    files = {file.relative_to(MOD).as_posix(): file for file in MOD.rglob("*")
             if file.is_file() and file.name not in RUNTIME_FILES and "logs" not in file.relative_to(MOD).parts}
    foreign = [path for path, file in files.items() if file.suffix.lower() not in ALLOWED]
    if foreign:
        raise SystemExit("These files do not belong into the mod: " + ", ".join(foreign))
    if not options.mod:
        build_scanner()
    elif not DLL.exists() or any(file.stat().st_mtime > DLL.stat().st_mtime for file in (*SCANNER.glob("*.cs"), SCANNER / "Scanner.csproj")):
        raise SystemExit("The scanner has changed since the last build. Build without --mod.")
    print(f"{hashlib.sha256(DLL.read_bytes()).hexdigest()}  {DLL}")
    files["red4ext/plugins/SpicyMaleNpcRemix/SpicyMaleNpcRemix.dll"] = DLL
    pack("SpicyMaleNpcRemix.zip", date, files)
    print("Version of the mod:", version)


if __name__ == "__main__":
    main()
