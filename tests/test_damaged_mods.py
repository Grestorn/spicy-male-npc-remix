"""Damaged or unusual files of mods must not end the game, hang the scanner or cost more than the mod they belong to."""
import base64
import os
import struct
import subprocess
import tempfile
import unittest
from pathlib import Path

from scanner_program import SCANNER, ask

CET = "bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix"


def path_hash(path):
    value = 0xCBF29CE484222325
    for byte in path.encode():
        value = (value ^ byte) * 0x100000001B3 % 2 ** 64
    return value


def archive(files, segments=None):
    """files: path -> contents, stored without packing. segments: first and last one that every file claims to have, instead of its own."""
    entries, places, data, at = b"", b"", b"", 40
    for number, (path, content) in enumerate(sorted(files.items(), key=lambda f: path_hash(f[0]))):
        first, last = segments or (number, number + 1)
        entries += struct.pack("<QqIiiq20x", path_hash(path), 0, 0, first, last, 0)
        places += struct.pack("<qii", at + len(data), len(content), len(content))
        data += content
    index = struct.pack("<iiQiii", 8, 0, 0, len(files), len(files), 0) + entries + places
    return struct.pack("<IIqi20x", 0x52414452, 12, at + len(data), len(index)) + data + index


def resource(field_size):
    """One object with one field "a" that claims this size."""
    data = bytearray(400)
    for at, value in ((0, 0x57325243), (40, 160), (52, 170), (56, 2), (178, 1), (88, 200), (92, 1), (200, 1), (212, 240), (245, field_size)):
        struct.pack_into("<i", data, at, value)
    data[161] = ord("a")
    data[241] = data[243] = 1
    return base64.b64encode(data).decode()


def chain(length):
    """Materials, each of which refers to the next one."""
    name = "mod\\chain\\material_number_{:06}.mi".format
    files = {}
    for i in range(length):
        text = b"CR2W".ljust(200, b"\0") + (name(i + 1).encode() if i + 1 < length else b"")
        files[name(i)] = text.ljust(400, b"\0")
    return archive(files), name(0)


def wall(size, y=0.0, x=0.0, z=0.0):
    return [[[x, y, z], [x + size, y, z], [x, y, z + size]], [[x + size, y, z], [x + size, y, z + size], [x, y, z + size]]]


# A thin body with its skin on both sides, and cloth in front of it.
BODY = wall(1)


@unittest.skipUnless(SCANNER.exists(), "the scanner is not built")
class DamagedModsTest(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.folder = Path(temporary.name).resolve()

    def put(self, name, data):
        (self.folder / name).write_bytes(data)
        return str(self.folder / name)

    def test_long_chains_of_files(self):
        """Every file in a row takes some of the memory for calls. When that runs out, no error can be caught."""
        questions = []
        for length in (50, 5000):
            data, first = chain(length)
            questions.append(["Copy", self.put(f"{length}.archive", data), first])
        self.assertEqual(ask(questions), ["copied", "! too many files refer to each other in a row"])

    def test_fields_that_lead_back(self):
        self.assertEqual(ask([["Fields", resource(size)] for size in (20, 3, 0, -4)]), ["a"] + ["! damaged file"] * 3)

    def test_parts_outside_of_the_archive(self):
        files = {"a.mesh": b"x" * 2000, "b.mesh": b"x" * 2000, "c.mesh": b"x" * 2000}
        cases = {(0, 3): "3,3", (-100, -97): "0,0", (2 ** 30, 2 ** 30 + 3): "0,0", (-2 ** 31, 2 ** 31 - 1): "0,0", (2 ** 31 - 2, -2 ** 31): "0,0"}
        self.assertEqual(ask([["Candidates", self.put(f"{n}.archive", archive(files, case))] for n, case in enumerate(cases)]), list(cases.values()))

    def test_huge_triangles(self):
        """Only the part near the body counts, whatever the size."""
        near, far, away = wall(3, -0.03, -1, -1), wall(1e9, -0.03, -1, -1), wall(1e9, 50)
        covered = ask([["Covered", BODY, cloth] for cloth in (near, far, away)])
        self.assertEqual(covered[0], covered[1])
        self.assertGreater(int(covered[0]) + int(ask([["Covered", BODY, wall(3, 0.03, -1, -1)]])[0]), 90)
        self.assertEqual(covered[2], "0")
        self.assertEqual(ask([["Grid", wall(1e9, 0, -1, 0), 0.0, 1.0], ["Grid", wall(0.2, 0, 0, 0.9), 0.1, 1.0], ["Grid", wall(0.2, 0, 0, 0.9), 0.4, 1.0]]), ["2", "2", "0"])

    def test_too_many_huge_triangles(self):
        self.assertEqual(ask([["Grid", wall(1e9, 0, -1, 0) * 1000, 0.0, 1.0]]), ["! its triangles are too large"])

    def test_items_that_go_round_in_circles(self):
        text = "Items.a:\n  $base: Items.b\nItems.b:\n  $base: Items.c\n  appearanceName: look\nItems.c:\n  $base: Items.b".splitlines()
        self.assertTrue(ask([["Records", text]])[0].startswith("a;look;"))

    def test_many_items(self):
        """ask gives up after a minute. Comparing each item with every other one would take far longer."""
        count = 50000
        text = [line for i in range(count) for line in (f"Items.item_{i}:", "  $base: Items.GenericInnerChestClothing")]
        self.assertEqual(ask([["Records", text]])[0].count("|"), count - 1)

    def test_names_with_tabs_and_line_breaks(self):
        self.assertEqual(ask([["Row", ["O", "a\tb\r\nc", "\u00e4 b"]]]), ["O\ta b  c\t\u00e4 b"])

    def test_bodies_with_other_parts(self):
        """Hidden parts are numbered like those of the game's body. Here the only part of a mod's body stands for part 3."""
        cloth = [[x / 10, 0.005, z / 10] for x in range(1, 9) for z in range(1, 9)]
        self.assertEqual(ask([["Touches", BODY, 3, hidden, cloth] for hidden in (0, 1 << 0, 1 << 3)]), ["True", "True", "False"])
        self.assertEqual(ask([["Numbers", [1, 2, 1], ["C\t4\t16", "C\t4\t16", "C\t0\t1"]]]), ["4,0"])

    def test_start_without_a_folder_for_archives(self):
        """Nothing was waiting, so there is nothing to complain about."""
        mod = self.folder / CET
        mod.mkdir(parents=True)
        (mod / "init.lua").touch()
        done = subprocess.run([SCANNER, "start", self.folder], capture_output=True, encoding="utf-8", timeout=60, env={**os.environ, "LOCALAPPDATA": str(self.folder)})
        self.assertEqual(done.returncode, 0, done.stderr)
        self.assertIn("installed=nothing new", done.stdout.splitlines())

    def test_start_with_a_result(self):
        mod, archives = self.folder / CET, self.folder / "archive/pc/mod"
        mod.mkdir(parents=True)
        archives.mkdir(parents=True)
        (mod / "init.lua").touch()
        (mod / "bodies.next.txt").write_text("new")
        (archives / "spicy-male-npc-remix.archive.next").write_text("new")
        (archives / "spicy-male-npc-remix.archive.next.work").write_text("rest")
        done = subprocess.run([SCANNER, "start", self.folder], capture_output=True, encoding="utf-8", timeout=60, env={**os.environ, "LOCALAPPDATA": str(self.folder)})
        self.assertIn("installed=installed", done.stdout.splitlines())
        self.assertEqual([file.name for file in archives.iterdir()], ["spicy-male-npc-remix.archive"])
        self.assertEqual((mod / "bodies.txt").read_text(), "new")


if __name__ == "__main__":
    unittest.main()
