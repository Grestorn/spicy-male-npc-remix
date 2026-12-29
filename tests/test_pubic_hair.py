"""Pubic hair: the game's patch, fitted by the finder and chosen by the script."""
import re
import unittest
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).parents[1]
REDS = ROOT / "mod/r6/scripts/spicy_male_npc_remix/BodyTweaks.reds"
FINDER = ROOT / "mod/bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix/body_finder/BodyFinder.cs"


class PubicHairTest(unittest.TestCase):
    def test_script_and_finder_agree_on_the_names(self):
        code = FINDER.read_text(encoding="utf-8")
        script = REDS.read_text(encoding="utf-8")
        self.assertIn('{ "none.mesh", null }', code)
        self.assertIn('let penises: array<String> = ["none.mesh"];', script)
        self.assertIn('let penis: String = "none.mesh";', script)
        self.assertIn("ResRef.FromString(fit.m_start + penis)", script)

    def test_only_on_naked_men_and_after_the_penis(self):
        script = REDS.read_text(encoding="utf-8")
        block = script[script.index("if this.m_clothing == 3 && !isBig && !BodyTweaksService.IsSick(body.meshAppearance) {"):]
        # The body's skin is final by then.
        self.assertLess(script.index("body.meshAppearance = headSkin;"), script.index("BodyTweaksService.IsSick(body"))
        self.assertLess(block.index("penis = source.m_file;"), block.index("this.PubicHair(body, components, seed, penis"))

    def test_the_draws_do_not_depend_on_each_other(self):
        script = REDS.read_text(encoding="utf-8")
        prime = int(re.search(r"\(seed % (\d+)ul\) \* factor", script).group(1))
        factors = [int(f) for f in re.findall(r"Draw\(seed, (\d+)ul", script)]
        self.assertEqual(len(factors), 4)
        self.assertEqual(len(set(factors)), 4)
        self.assertLess(prime * max(factors), 2 ** 64)
        some = int(re.search(r"m_pubicMode == 1 && BodyTweaksService.Draw\(seed, (\d+)ul, 2\)", script).group(1))
        shape = int(re.search(r"Draw\(seed, (\d+)ul, ArraySize\(this.m_pubicShapes\)", script).group(1))
        draw = lambda seed, factor, count: seed % prime * factor % prime % count
        for start in (0, 0xCBF29CE484222325):
            for bodies in (1, 2, 3, 4):
                for shapes in (1, 2, 3, 5):
                    seen = Counter((s % bodies, draw(s, some, 2), draw(s, shape, shapes)) for s in range(start, start + 20000))
                    expected = 20000 / (bodies * 2 * shapes)
                    self.assertEqual(len(seen), bodies * 2 * shapes)
                    self.assertGreater(min(seen.values()), expected * 0.6)
                    self.assertLess(max(seen.values()), expected * 1.4)


if __name__ == "__main__":
    unittest.main()
