"""Simple structural checks on the redscript, so mistakes like the emptySources bug are caught before a game launch.

The game's own compiler (engine/tools/scc.exe) needs the whole base game to
resolve its types, so it cannot be run usefully on its own. These checks only
look at the shape of our own files.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).parents[1]
REDS_DIR = ROOT / "mod/r6/scripts/spicy_male_npc_remix"


def strip_comments(text):
    return re.sub(r"//[^\n]*", "", text)


def defined_functions(text):
    return set(re.findall(r"\bfunc\s+(\w+)\s*\(", text))


class RedscriptLintTest(unittest.TestCase):
    def files(self):
        return sorted(REDS_DIR.glob("*.reds"))

    def test_braces_and_parens_are_balanced(self):
        for path in self.files():
            text = strip_comments(path.read_text(encoding="utf-8"))
            text = re.sub(r'"[^"]*"', "", text)
            for open_c, close_c in (("{", "}"), ("(", ")")):
                self.assertEqual(
                    text.count(open_c), text.count(close_c),
                    "%s has unbalanced %s" % (path.name, open_c))

    def test_own_functions_are_always_called_through_the_class(self):
        """A function of the class must be called as this.name(...) or ClassName.name(...).
        A bare name(...) is a call to something that does not exist; the compiler
        reports it as UNRESOLVED_FN at game start. This is how emptySources failed."""
        for path in self.files():
            text = strip_comments(path.read_text(encoding="utf-8"))
            names = defined_functions(text)
            for name in names:
                for match in re.finditer(r"(?<!\.)\b" + name + r"\s*\(", text):
                    line_start = text.rfind("\n", 0, match.start()) + 1
                    line = text[line_start:match.start()]
                    if re.search(r"\bfunc\s+$", line):
                        continue  # the definition itself
                    self.fail(
                        "%s calls %s without 'this.' or the class name "
                        "(line %d): %s" % (path.name, name,
                                           text[:match.start()].count("\n") + 1,
                                           line.strip()))

    def test_no_entity_id_comes_from_the_menu(self):
        """IDs passed by the menu matched nobody, and men kept the wrong look (0.25.0)."""
        self.assertNotIn(": EntityID", REDS_DIR.joinpath("Bridge.reds").read_text(encoding="utf-8"))
        service = strip_comments(REDS_DIR.joinpath("BodyTweaks.reds").read_text(encoding="utf-8"))
        self.assertEqual(re.findall(r"EntityID\.ToHash\(([^)]*)", service), ["stored"])

    def test_no_function_is_defined_twice(self):
        for path in self.files():
            text = strip_comments(path.read_text(encoding="utf-8"))
            names = re.findall(r"\bfunc\s+(\w+)\s*\(", text)
            duplicates = {n for n in names if names.count(n) > 1}
            self.assertFalse(duplicates, "%s defines %s twice" % (path.name, duplicates))

    def test_every_generated_part_gets_a_dependency(self):
        """Parts added for genitals must be registered, like every other part."""
        text = REDS_DIR.joinpath("BodyTweaks.reds").read_text(encoding="utf-8")
        self.assertIn('AddPart(body, shownPath', text)
        self.assertIn('n"_mnbt_gens"', text)
        self.assertIn('AddDependency(part, dependencies)', text)
        # The jiggle test wires the mesh to its small skeleton by name, as the game does.
        self.assertIn('skin.bindName = dangleName', text)
        self.assertIn('genitals.skinning = skin', text)
        self.assertIn('source.m_dangleToken.IsLoaded()', text)


if __name__ == "__main__":
    unittest.main()
