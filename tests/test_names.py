"""The game looks up services and systems by name. A wrong name compiles, but nothing is found in the game."""
import re
import unittest
from pathlib import Path

MOD = Path(__file__).parents[1] / "mod"


class NamesTest(unittest.TestCase):
    def test_names_in_text_exist_as_classes(self):
        classes, used = set(), []
        for script in MOD.rglob("*.reds"):
            text = script.read_text(encoding="utf-8")
            module = re.match(r"module (\S+)", text).group(1)
            classes |= {f"{module}.{name}" for name in re.findall(r"^public class (\w+)", text, re.M)}
            used += re.findall(r'n"(SpicyMaleNpcRemix[\w.]+)"', text)
        menu = next(MOD.rglob("init.lua")).read_text(encoding="utf-8")
        used += re.findall(r"local SYSTEM = '([\w.]+)'", menu)
        self.assertGreaterEqual(len(used), 2)
        for name in used:
            self.assertIn(name, classes)


if __name__ == "__main__":
    unittest.main()
