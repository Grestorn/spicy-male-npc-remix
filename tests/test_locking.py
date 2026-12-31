"""Men are built in several jobs at once. A lock that is not released, or taken twice, freezes the game."""
import re
import unittest
from pathlib import Path

FOLDER = Path(__file__).parents[1] / "mod/r6/scripts/spicy_male_npc_remix"


def functions(name):
    text = re.sub(r"//[^\n]*", "", (FOLDER / name).read_text(encoding="utf-8"))
    return {m.group(1): m.group(0) for m in re.finditer(r"^  (?:\w+ )*func (\w+)\((?:[^\n]*\}$|.*?^  }$)", text, re.S | re.M)}


class LockingTest(unittest.TestCase):
    def test_every_lock_is_released(self):
        for name, code in functions("BodyTweaks.reds").items():
            if name in ("Locked", "Unlock"):
                continue
            for lock in ("m_lock", "m_peopleLock"):
                parts = re.split(r"RWLock\.(Acquire|Release)\(this\.%s\);" % lock, code)
                self.assertEqual(parts[1::2], ["Acquire", "Release"] * (len(parts) // 4), name)
                for held in parts[2::4]:
                    self.assertNotIn("return", held, name)

    def test_no_lock_is_taken_twice(self):
        code = functions("BodyTweaks.reds")
        takes = {n for n, c in code.items() if "Acquire(this.m_lock)" in c or n == "Locked"}
        self.assertEqual(takes, {"Locked", "Start", "OnEntityExtract", "OnEntityReassemble", "WatchRebuild", "Info", "Describe", "NoteStatus", "OnDistancesLoaded", "OnTableRead"})
        for name, text in code.items():
            for other in takes:
                self.assertIsNone(re.search(r"(?:this|BodyTweaksService)\.%s\(" % other, text), f"{name} calls {other}")
        for line in functions("Bridge.reds").values():
            if "Locked()" in line:
                self.assertEqual(line.count("service.Unlock();"), 1)
                for other in takes - {"Locked"}:
                    self.assertNotIn(f"service.{other}(", line)

    def test_every_change_from_the_menu_is_locked(self):
        for name, line in functions("Bridge.reds").items():
            if "-> Void" in line and name != "OnAttach":
                self.assertIn("Locked()", line, name)


if __name__ == "__main__":
    unittest.main()
