"""Array operations directly on a function result compile, but see an empty array in the game. Store the result first."""
import re
import unittest
from pathlib import Path

ON_CALL_RESULT = re.compile(r"\bArray(?:Size|Contains|FindFirst)\([\w.]+\([^()]*\)|\w\([^()]*\)\[")


class RedscriptArraysTest(unittest.TestCase):
    def test_pattern_finds_the_mistake(self):
        self.assertTrue(ON_CALL_RESULT.search("Clamp(mode, 0, ArraySize(Service.Rigs()))"))
        self.assertTrue(ON_CALL_RESULT.search("let path: ResRef = Service.Rigs()[this.m_mode - 1];"))
        self.assertFalse(ON_CALL_RESULT.search("ArraySize(this.m_paths) + this.m_paths[i]"))

    def test_scripts_are_free_of_it(self):
        scripts = [path for path in Path(__file__).parents[1].rglob("*.reds")]
        self.assertTrue(scripts)
        for script in scripts:
            for number, line in enumerate(script.read_text(encoding="utf-8").splitlines(), 1):
                self.assertFalse(ON_CALL_RESULT.search(line), f"{script.name}:{number}: {line.strip()}")


if __name__ == "__main__":
    unittest.main()
