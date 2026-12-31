"""Check the shrink command with the result of a real scan: check_shrink.py <game folder> <result folder of a scan> <empty folder>

Every file is unpacked and searched for paths. None may lead to a file that was removed, and no file may have changed. This does not use
the scanner's own way of following them. With everything ticked, only files that nothing refers to may disappear: the scan leaves a few."""
import ctypes
import os
import random
import re
import shutil
import struct
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

CLI = Path(__file__).resolve().parents[1] / "scanner/cli/bin/publish/scanner.exe"
FAKE = "B\tNot in the archive\nP\tmnb\\nothing.mesh\n"


def hash_of(path):
    value = 0xCBF29CE484222325
    for byte in path:
        value = (value ^ byte) * 0x100000001B3 & 0xFFFFFFFFFFFFFFFF
    return value


def index_of(path):
    """Path hash -> the stored parts: position, packed size, size."""
    with open(path, "rb") as file:
        _, _, position, size = struct.unpack("<4sIQI", file.read(20))
        file.seek(position)
        index = file.read(size)
    count = struct.unpack_from("<I", index, 16)[0]
    found = {}
    for i in range(count):
        key, first, last = struct.unpack_from("<Q", index, 28 + 56 * i)[0], *struct.unpack_from("<II", index, 28 + 56 * i + 20)
        found[key] = [struct.unpack_from("<QII", index, 28 + 56 * count + 16 * part) for part in range(first, last)]
    return found


def paths_in(archive, oodle):
    """Every path of ours in the files, except in textures, which hold none and are most of the archive."""
    found, templates, names = set(), set(), set()
    with open(archive, "rb") as file:
        for parts in index_of(archive).values():
            texts = []
            for position, packed, size in parts:
                file.seek(position)
                data = file.read(packed)
                if packed != size and data[:4] == b"KARK":
                    target = ctypes.create_string_buffer(size + 64)
                    assert oodle.OodleLZ_Decompress(data[8:], ctypes.c_int64(packed - 8), target, ctypes.c_int64(size), 1, 0, 0, None, ctypes.c_int64(0), None, None, None, ctypes.c_int64(0), 3) == size
                    data = target.raw[:size]
                if not texts and b"CBitmapTexture\0" in data:
                    break
                texts.append(data)
            here = {match.lower() for data in texts for match in re.findall(rb"\*?mnb\\[^\0]{4,240}\.[a-z]{2,7}(?=\0)", data)}
            stars = {path[1:] for path in here if path.startswith(b"*")}
            found |= here - {b"*" + path for path in stars}
            templates |= stars
            if stars:
                names.update(word.lower() for data in texts if data[:4] == b"CR2W" for word in re.findall(rb"(?<=\0)[A-Za-z0-9_]{1,60}(?=[\0@])", data))
    # ArchiveXL puts the name of a material into these while the game runs.
    filled = {path.replace(b"{material}", name) for path in templates for name in (names if b"{material}" in path else [b""])}
    return found | filled, len(templates)


def contents(file, index, key):
    for position, packed, size in index[key]:
        file.seek(position)
        yield size, file.read(packed)


def shrink(game, folder, target, request):
    done = subprocess.run([CLI, "shrink", game, folder, target, request], capture_output=True, encoding="utf-8")
    assert done.returncode == 0, done.stderr
    return done.stdout.splitlines()[-1]


def main():
    game, scan, root = map(Path, sys.argv[1:4])
    assert not root.exists() or not any(root.iterdir()), "The folder for the results must be empty."
    source = root / "scan"
    source.mkdir(parents=True)
    old = source / "result.archive"
    os.link(scan / "result.archive", old)
    lines = (scan / "bodies.txt").read_text("utf-8")
    # Something has to be missing, or nothing is written.
    (source / "bodies.txt").write_text(FAKE + lines, encoding="utf-8", newline="\n")
    fields = [line.split("\t") for line in lines.splitlines()]
    names = sorted({("body", f[1]) for f in fields if f[0] in "BS"} | {("model", f[2]) for f in fields if f[0] == "G"} | {("pants", f[1]) for f in fields if f[0] == "W"} | {("clothes", f[1]) for f in fields if f[0] == "O"})
    oodle = ctypes.CDLL(str(next((game / "bin/x64").glob("oo2ext_*_win64.dll"))))
    before = index_of(old)

    def check(name, wanted):
        request, target = root / f"{name}.txt", root / name
        request.write_text("shrink\n" + "".join(f"{key}={value}\n" for key, value in wanted), encoding="utf-8")
        said = shrink(game, source, target, request)
        result = target / "result.archive"
        after = index_of(result)
        with open(old, "rb") as one, open(result, "rb") as two:
            assert all(list(contents(one, before, key)) == list(contents(two, after, key)) for key in after), "a file has changed"
        paths, templates = paths_in(old if name == "all" else result, oodle)
        # What the list names, and the hair for each penis model.
        kept = [line.split("\t") for line in (target / "bodies.txt").read_text("utf-8").splitlines()]
        for f in kept:
            paths.update(field.encode() for field in f if field.startswith("mnb\\") and field.endswith(".mesh"))
        models = [f[2].rsplit("\\", 1)[1] for f in kept if f[0] == "G"] + ["none.mesh"]
        paths.update((f[2] + model).encode() for f in kept if f[0] == "H" for model in models)
        lost = [path for path in paths if (key := hash_of(path)) in before and key not in after]
        assert not lost, (name, len(lost), lost[:5])
        if name == "all":
            assert (target / "bodies.txt").read_text("utf-8") == lines + "X\tB\tNot in the archive\n"
        return (f"{name}: {len(wanted)} of {len(names)} entries, {len(after)} of {len(before)} files, {result.stat().st_size >> 20} MB, {said}, "
                f"{len(paths)} paths ({templates} templates), none lost")

    # The same choices every time.
    dice = random.Random(1)
    choices = {"all": names, "none": [], "few": dice.sample(names, 6), "some": dice.sample(names, 20), "half": dice.sample(names, len(names) // 2)}
    with ThreadPoolExecutor(3) as pool:
        for text in pool.map(lambda item: check(*item), choices.items()):
            print(text)
    for name in choices:
        shutil.rmtree(root / name)
        (root / f"{name}.txt").unlink()
    print("All good.")


if __name__ == "__main__":
    main()
