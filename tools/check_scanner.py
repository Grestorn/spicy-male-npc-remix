"""Load the scanner as RED4ext does, in a stand-in game folder, and use it like the menu.

Usage: check_scanner.py <folder of the game> <folder with mods> <empty folder for the stand-in> <part of a mod's name>...
The stand-in links to the game's archives and the mods, which are only read. Everything is written into the stand-in.
With the path of the old DLL, SpicyMaleNpcScanner.dll, in OLD_SCANNER in the environment, it is loaded too, as if it had not been uninstalled."""
import ctypes as c
import os
import shutil
import subprocess
import sys
import time
from pathlib import Path

from check_shrink import hash_of, index_of

ROOT = Path(__file__).resolve().parents[1]
DLL = ROOT / "scanner/bin/publish/SpicyMaleNpcRemix.dll"
PLUGIN = "red4ext/plugins/SpicyMaleNpcRemix"
OLD = "red4ext/plugins/SpicyMaleNpcScanner/SpicyMaleNpcScanner.dll"
CLI = ROOT / "scanner/cli/bin/publish/scanner.exe"
CET = "bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix"
RESULT = "archive/pc/mod/spicy-male-npc-remix.archive"


class Info(c.Structure):
    _fields_ = [("sdk", c.c_uint32 * 4), ("name", c.c_wchar_p), ("author", c.c_wchar_p), ("version", c.c_uint32 * 4), ("runtime", c.c_uint16 * 4)]


def status(root):
    for _ in range(300):
        try:
            return dict(line.split("=", 1) for line in (root / CET / "scanner status.txt").read_text("utf-8").splitlines())
        except (OSError, ValueError):
            time.sleep(0.01)
    raise SystemExit("the status cannot be read")


def send(root, *lines):
    new = root / CET / "scanner request.new"
    new.write_text("\n".join(lines) + "\n", encoding="utf-8")
    new.rename(root / CET / "scanner request.txt")


def shrink(root):
    """Keeps one body and one model, and tries it again before the restart."""
    fields = [line.split("\t") for line in (root / CET / "bodies.txt").read_text("utf-8").splitlines()]
    body, model = next(f[1] for f in fields if f[0] == "B"), next(f[2] for f in fields if f[0] == "G")
    for number, phase in (("1", "done"), ("2", "failed")):
        send(root, "shrink", "id=" + number, "body=" + body, "model=" + model)
        end = time.time() + 60
        while time.time() < end and ((now := status(root))["id"] != number or now["phase"] == "scanning"):
            time.sleep(0.02)
        assert (now["id"], now["task"], now["phase"], now["next"]) == (number, "shrink", phase, "1"), now
        print(f"  {now['phase']}: {now['message']}")


def clothes(root):
    """Adds two pieces to the installed archive. The list of what can be copied is there at once."""
    can = [line.split("\t") for line in (root / CET / "clothes.txt").read_text("utf-8").splitlines()]
    pieces = [f[1] for f in can if f[0] == "O"][:2]
    assert pieces, "the mods have no clothes"
    send(root, "clothes", "id=1", "folder=" + str(root / "staging"), *("clothes=" + piece for piece in pieces))
    end = time.time() + 60
    while time.time() < end and ((now := status(root))["id"] != "1" or now["phase"] == "scanning"):
        time.sleep(0.02)
    assert (now["task"], now["phase"], now["next"]) == ("clothes", "done", "1"), now
    print(f"  {now['phase']}: {now['message']}")


def forbid_memory_calls(root):
    """Oodle with the game's functions for memory, which stop game 2.5 when they are called. The scanner gets the same copy of the library."""
    def stop(*_):
        print("  Oodle asked the game for memory, this ends game 2.5", flush=True)
        os._exit(99)
    oodle = c.WinDLL(str(next((root / "bin/x64").glob("oo2ext_*_win64.dll"))))
    kinds = c.CFUNCTYPE(c.c_void_p, c.c_int64, c.c_int32), c.CFUNCTYPE(None, c.c_void_p)
    functions = [kind(stop) for kind in kinds]
    oodle.OodleCore_Plugins_SetAllocators.argtypes = kinds
    oodle.OodleCore_Plugins_SetAllocators(*functions)
    return functions


def session(root, action):
    """One start of the 'game': load, use, unload."""
    kept = forbid_memory_calls(root)  # noqa: F841, Python must not free them
    kernel = c.WinDLL("kernel32", use_last_error=True)
    kernel.LoadLibraryExW.restype = kernel.GetProcAddress.restype = c.c_void_p
    kernel.LoadLibraryExW.argtypes = [c.c_wchar_p, c.c_void_p, c.c_uint32]
    kernel.GetProcAddress.argtypes = [c.c_void_p, c.c_char_p]
    kernel.FreeLibrary.argtypes = [c.c_void_p]
    (root / CET / "scanner status.txt").unlink(missing_ok=True)
    began = time.perf_counter()
    module = kernel.LoadLibraryExW(str(root / PLUGIN / DLL.name), None, 8)
    assert module, c.get_last_error()
    find = lambda name, kind: kind(kernel.GetProcAddress(module, name))
    assert find(b"Supports", c.CFUNCTYPE(c.c_uint32))() == 0
    info = Info()
    find(b"Query", c.CFUNCTYPE(None, c.POINTER(Info)))(c.byref(info))
    assert (info.name, list(info.runtime)) == ("Spicy Male NPC Remix Scanner", [0xFFFF] * 4)
    main = find(b"Main", c.CFUNCTYPE(c.c_bool, c.c_void_p, c.c_uint8, c.c_void_p))
    assert main(module, 0, None)
    # RED4ext loads the plugins one after the other, by name.
    old = None
    if (root / OLD).exists():
        old = kernel.LoadLibraryExW(str(root / OLD), None, 8)
        assert old, c.get_last_error()
        old_main = c.CFUNCTYPE(c.c_bool, c.c_void_p, c.c_uint8, c.c_void_p)(kernel.GetProcAddress(old, b"Main"))
        assert old_main(old, 0, None)
        print("  the old scanner runs as well")
    assert status(root)["old"] == str(int(old is not None))
    print(f"  loaded in {(time.perf_counter() - began) * 1000:.0f} ms, new archive: {status(root)['installed']}")
    if action == "shrink":
        shrink(root)
    elif action == "clothes":
        clothes(root)
    elif action != "look":
        send(root, "scan", "id=1", "folder=" + (str(root / "gone") if action == "wrong" else str(root / "staging")))
        stages, began, end = [], time.perf_counter(), time.time() + 100
        while time.time() < end:
            now = status(root)
            if now["stage"] not in stages:
                stages.append(now["stage"])
            if action == "cancel" and now["phase"] == "scanning" and now["stage"]:
                send(root, "cancel")
                action = "cancelled"
            if action == "quit" and now["phase"] == "scanning" and now["stage"]:
                break
            if now["id"] == "1" and now["phase"] != "scanning":
                break
            time.sleep(0.05)
        if action == "scan":
            # The next request must not get lost, however quickly it comes.
            send(root, "scan", "id=2", "folder=" + str(root / "gone"))
            while time.time() < end and (again := status(root))["id"] != "2":
                time.sleep(0.01)
            assert again["id"] == "2", again
            time.sleep(1.5)
            assert status(root)["phase"] == "failed" and status(root)["next"] == "1", status(root)
        print(f"  {now['phase']} after {time.perf_counter() - began:.1f} s: {now['message']} (stages: {', '.join(filter(None, stages))})")
        assert now["phase"] == {"scan": "done", "cancelled": "cancelled", "quit": "scanning", "wrong": "failed"}[action], now
    began = time.perf_counter()
    assert main(module, 1, None)
    kernel.FreeLibrary(module)
    if old:
        assert old_main(old, 1, None)
        kernel.FreeLibrary(old)
    print(f"  unloaded in {(time.perf_counter() - began) * 1000:.0f} ms")


def run(root, action, installed):
    print(action)
    log = root / CET / "scanner.log"
    before = log.stat().st_size if log.exists() else 0
    # A process of its own, whose exit code shows whether it ended cleanly.
    code = subprocess.run([sys.executable, __file__, "session", str(root), action], timeout=130).returncode
    assert code == 0, f"exit code {code:#x}"
    # It holds earlier starts as well.
    new = log.read_bytes()[before:].decode("utf-8")
    assert f"New archive: {installed}" in new, new
    # Every request is done once, also if the old scanner runs as well.
    assert new.count("Request: ") == {"look": 0, "scan": 2, "cancel": 2, "shrink": 2}.get(action, 1), new
    leftovers = [file.name for folder in (root / CET, root / "archive/pc/mod") for file in folder.iterdir() if ".work" in file.name]
    assert not leftovers, leftovers


def main():
    if sys.argv[1] == "session":
        return session(Path(sys.argv[2]), sys.argv[3])
    game, mods, root = map(Path, sys.argv[1:4])
    assert not root.exists() or not any(root.iterdir()), "The stand-in folder must be empty."
    for folder in ("bin/x64", "archive/pc/mod", PLUGIN, CET + "/mod_scanner", "staging"):
        (root / folder).mkdir(parents=True)
    shutil.copy(DLL, root / PLUGIN)
    if old := os.environ.get("OLD_SCANNER"):
        (root / OLD).parent.mkdir()
        shutil.copy(old, root / OLD)
    for library in (game / "bin/x64").glob("oo2ext_*_win64.dll"):
        shutil.copy(library, root / "bin/x64")
    (root / "bin/x64/Cyberpunk2077.exe").touch()
    (root / CET / "init.lua").touch()
    parts = root / CET / "mod_scanner/game_parts.txt"
    shutil.copy(ROOT / "mod" / CET / "mod_scanner/game_parts.txt", parts)
    shutil.copy(ROOT / "mod" / CET / "mod_scanner/scan_rules.txt", parts.parent)
    (root / CET / "bodies.txt").write_text("old")
    links = {root / "archive/pc" / name: game / "archive/pc" / name for name in ("content", "ep1") if (game / "archive/pc" / name).is_dir()}
    for number, mod in enumerate(sorted(mods.iterdir())):
        if mod.is_dir() and any(part.lower() in mod.name.lower() for part in sys.argv[4:]):
            links[root / "staging" / mod.name] = mod
    print("Mods:", ", ".join(link.name for link in links if link.parent.name == "staging"))
    try:
        for link, target in links.items():
            subprocess.run(["cmd", "/c", "mklink", "/J", str(link), str(target)], check=True, capture_output=True)
        result, menu, waiting = root / RESULT, root / CET / "bodies.txt", root / (RESULT + ".next")
        before = parts.read_bytes()
        run(root, "wrong", "nothing new")
        run(root, "cancel", "nothing new")
        run(root, "quit", "nothing new")
        # Nothing has changed so far: no half lists, and the old list is still there.
        assert parts.read_bytes() == before and menu.read_text() == "old" and not waiting.exists() and not result.exists()
        run(root, "scan", "nothing new")
        assert waiting.exists() and menu.read_text() == "old"
        # The game ends between the two moves: the list follows at the next start.
        waiting.rename(result)
        run(root, "look", "installed")
        assert menu.read_text("utf-8").count("\n") > 10
        # An archive that never got its list is not used.
        waiting.write_text("incomplete")
        run(root, "look", "nothing new")
        assert not waiting.exists() and result.stat().st_size > 1000
        # Made smaller, and installed like a scan. The list keeps the time of the scan.
        scanned, size, big = menu.stat().st_mtime, result.stat().st_size, root / "big"
        big.mkdir()
        shutil.copy2(menu, big)
        shutil.copy2(result, big)
        run(root, "shrink", "nothing new")
        assert result.stat().st_size == size
        run(root, "look", "installed")
        assert result.stat().st_size < size / 2 and abs(menu.stat().st_mtime - scanned) < 1 and not waiting.exists()
        marks = [line.split("\t")[0] for line in menu.read_text("utf-8").splitlines()]
        assert (marks.count("B"), marks.count("S"), marks.count("W")) == (1, 0, 0) and marks.count("X") > 5, marks
        shutil.copy2(big / menu.name, menu)
        shutil.copy2(big / result.name, result)
        # Clothes are added to it, and nothing else changes.
        lines = menu.read_text("utf-8").splitlines()
        run(root, "clothes", "nothing new")
        run(root, "look", "installed")
        more = menu.read_text("utf-8").splitlines()
        added = [line for line in more if line[:2] in ("O\t", "A\t", "F\t", "T\t")]
        assert [line for line in more if line not in added] == lines and sum(line[0] == "O" for line in added) == 2, added
        assert abs(menu.stat().st_mtime - scanned) < 1
        there = index_of(result)
        assert all(hash_of(line.split("\t")[3].encode()) in there for line in added if line[0] == "A"), "a mesh is missing"
        shutil.copy2(big / menu.name, menu)
        shutil.copy2(big / result.name, result)
        # The log of the scan is still there after more starts, with what every file was good for.
        log = (root / CET / "scanner.log").read_text("utf-8")
        assert "---- Scan. " in log and "Files that were searched" in log and "It took" in log, log
        # The program for the tests has to find the same.
        found = subprocess.run([CLI, "list", str(root), str(root / "staging")], capture_output=True, encoding="utf-8", check=True).stdout
        other, own = root / "cli", root / "dll"
        for folder in (other, own):
            (folder / "mod_scanner").mkdir(parents=True)
        shutil.copy(parts, other / "mod_scanner")
        (other / "list.txt").write_text(found, encoding="utf-8")
        subprocess.run([CLI, "scan", str(other / "list.txt"), str(other)], check=True)
        assert (other / "bodies.txt").read_bytes() == menu.read_bytes(), "another list"
        assert (other / "clothes.txt").read_bytes() == (root / CET / "clothes.txt").read_bytes(), "other clothes"
        assert (other / "result.archive").read_bytes() == result.read_bytes(), "another archive"
        print("All good.")
    finally:
        # Removes only the links, not what they lead to.
        for link in links:
            if link.exists():
                os.rmdir(link)


if __name__ == "__main__":
    main()
