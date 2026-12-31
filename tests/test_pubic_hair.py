"""Pubic hair: the game's patch, fitted by the finder and chosen by the script."""
import re
import unittest
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).parents[1]
REDS = ROOT / "mod/r6/scripts/spicy_male_npc_remix/BodyTweaks.reds"
FINDER = ROOT / "scanner/BodyFinder.cs"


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
        block = script[script.index("(clothing == 3 || (clothing == 2 && garment.m_open)) && !BodyTweaksService.IsSick(body.meshAppearance) {"):]
        # The body's skin is final by then.
        self.assertLess(script.index("body.meshAppearance = BodyTweaksService.SkinToCome("), script.index("BodyTweaksService.IsSick(body"))
        self.assertLess(block.index("penis = source.m_file;"), block.index("this.PubicHair(body, components, isBig, seed, penis"))

    def test_big_men_get_their_own_fitted_patch(self):
        code = FINDER.read_text(encoding="utf-8")
        # The patch is moved to the skin of each big body first, and only laid on models that fit there;
        # every big body that gets a patch also gets an H line.
        self.assertIn('lines.Add("H\\t" + Big[i] + "\\t" + start)', code)
        self.assertIn('l.StartsWith("K\\t") && l.Contains("\\t" + Big[i] + "\\t")', code)
        self.assertIn("No pubic hair for big men", code)
        # The choice for big men counts, and a body made for average men never decides about them.
        script = REDS.read_text(encoding="utf-8")
        come = re.search(r"func BodyToCome\(.*?^  }", script, re.S | re.M).group(0)
        self.assertIn("this.BodyFor(isBig, false, seed)", come)
        self.assertLess(come.index("if isBig && !body.IsSkin() { return path; }"), come.index("return body.m_meshes[0].m_path;"))
        self.assertIn("(isBig ? body.m_big : body.m_average) && body.m_isHairy", script)
        self.assertIn("this.PenisFiles(BodyTweaksService.BigIndex(fit.m_body))", script)

    def test_the_draws_do_not_depend_on_each_other(self):
        script = REDS.read_text(encoding="utf-8")
        prime = int(re.search(r"\(seed % (\d+)ul\) \* factor", script).group(1))
        factors = [int(f) for f in re.findall(r"Draw\(seed, (\d+)ul", script)]
        self.assertEqual(len(factors), 7)
        self.assertEqual(len(set(factors)), 7)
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
        # Which share a man belongs to says nothing about his body or whether he is erect.
        share = int(re.search(r"Draw\(seed, (\d+)ul, 100\)", script).group(1))
        erect = int(re.search(r"Draw\(seed, (\d+)ul, 2\) == 0 \{ pool = erect", script).group(1))
        for start in (0, 0xCBF29CE484222325):
            seen = Counter((draw(s, share, 100) // 34, s % 4, draw(s, erect, 2)) for s in range(start, start + 40000))
            self.assertEqual(len(seen), 24)
            self.assertGreater(min(seen.values()), 40000 / 24 * 0.8)
            self.assertLess(max(seen.values()), 40000 / 24 * 1.2)
        # The category of trousers, its colour and the body.
        category = int(re.search(r"Draw\(seed, (\d+)ul, ArraySize\(categories\)", script).group(1))
        colour = int(re.search(r"Draw\(seed, (\d+)ul, ArraySize\(colours\)", script).group(1))
        for start in (0, 0xCBF29CE484222325):
            for bodies, categories, colours in ((1, 9, 11), (2, 9, 9), (3, 4, 5), (4, 2, 10)):
                seen = Counter((s % bodies, draw(s, category, categories), draw(s, colour, colours)) for s in range(start, start + 40000))
                expected = 40000 / (bodies * categories * colours)
                self.assertEqual(len(seen), bodies * categories * colours)
                self.assertGreater(min(seen.values()), expected * 0.5)
                self.assertLess(max(seen.values()), expected * 1.5)


if __name__ == "__main__":
    unittest.main()
