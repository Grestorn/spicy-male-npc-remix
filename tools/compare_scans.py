"""Compare two results of the scanner: compare.py <folder> <folder>. Exit code 1 if they differ."""
import hashlib
import struct
import sys
from pathlib import Path


def entries(path):
    """Path hash -> digest of everything the archive says about this file, and its contents."""
    with open(path, "rb") as file:
        _, _, position, size = struct.unpack("<4sIQI", file.read(20))
        file.seek(position)
        index = file.read(size)
        count = struct.unpack_from("<I", index, 16)[0]
        found = {}
        for i in range(count):
            at = 28 + 56 * i
            key, first, last = struct.unpack_from("<Q", index, at)[0], *struct.unpack_from("<II", index, at + 20)
            digest = hashlib.sha1(index[at + 8:at + 20] + index[at + 36:at + 56])
            for part in range(first, last):
                start, packed, plain = struct.unpack_from("<QII", index, 28 + 56 * count + 16 * part)
                file.seek(start)
                digest.update(struct.pack("<II", packed, plain) + file.read(packed))
            found[key] = digest.hexdigest()
        return found


def main():
    one, two = map(Path, sys.argv[1:])
    good = True
    for name in ("bodies.txt", "mod_scanner/mod_parts.txt", "mod_scanner/game_parts.txt", "log.txt"):
        a, b = ([line for line in (folder / name).read_text("utf-8-sig").splitlines() if "result.archive" not in line] for folder in (one, two))
        different = [(x, y) for x, y in zip(a, b) if x != y]
        good &= a == b
        print(name, "same" if a == b else f"DIFFERENT: {len(a)} and {len(b)} lines, {len(different)} differ")
        for x, y in different[:5]:
            print("   ", x[:180], "\n   ", y[:180])
    a, b = entries(one / "result.archive"), entries(two / "result.archive")
    changed = [key for key in a.keys() & b.keys() if a[key] != b[key]]
    good &= a == b
    print("archive", f"same, {len(a)} files" if a == b else f"DIFFERENT: only first {len(a.keys() - b.keys())}, only second {len(b.keys() - a.keys())}, changed {len(changed)}")
    sys.exit(not good)


main()
