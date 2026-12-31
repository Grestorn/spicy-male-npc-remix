"""The finder takes pants from mods for V and measures which version fits which body."""
import re
import unittest
from pathlib import Path

from scanner_program import SCANNER, ask

ROOT = Path(__file__).parents[1]
MOD = ROOT / "mod/bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix"
FINDER = ROOT / "scanner/BodyFinder.cs"
REDS = ROOT / "mod/r6/scripts/spicy_male_npc_remix/BodyTweaks.reds"
UNDIES = r"base\pkd_dadstore\garment\legs\pkd_l1_001_undies_"


@unittest.skipUnless(SCANNER.exists(), "the scanner is not built")
class PantsTest(unittest.TestCase):
    def test_the_version_that_fits_best(self):
        # Depths and gaps in mm of the original, the Adonis refit and the Gymfiend refit, as measured. usual: what the game's body gets.
        cases = [
            ((-1.6, 8.1, 4.4), (4.1, 2.2, 5.7), -1, 0),    # boxer on the game's body
            ((-2.2, 0.7, -1.8), (7.5, 5.4, 9.2), 0, 1),    # on Adonis: all stay outside, the refit is closest
            ((8.7, 10.9, 0.5), (1.9, 0.1, 3.5), 0, 2),     # on Gymfiend: only the refit stays outside
            ((-2.4, 0.8, -0.6), (6.9, 6.6, 12.4), 0, 0),   # underpants on Atlas: hardly closer, but it sinks in at the waist
            ((4.6, 5.6, 1.4), (5.5, 2.9, 6.6), 0, 2),      # on the game's muscular body: none is clean, the least bad one
        ]
        out = ask(["Best", d, g, usual] for d, g, usual, _ in cases)
        self.assertEqual([int(x) for x in out], [expected for *_, expected in cases])

    def test_names_and_versions(self):
        kinds = [UNDIES + r"boxer\l1_001_pma_boxer_classic_nobulge.mesh", UNDIES + r"boxer\l1_001_pma_boxer_pride_bulge.mesh",
                 r"x\meshes\l1__gym_shorts_pma_base_body_1.mesh"]
        paths = [r"*x\l1__gym_p{gender}a_{body}_1.mesh", UNDIES + r"boxer\l1_001_pma_boxer_classic_bulge.mesh", r"*x\{other}.mesh", r"x\l1_001_pwa_skirt.mesh", r"x\a.mlsetup"]
        out = ask([["Describe", kind, "Some Mod"] for kind in kinds] + [["Versions", path] for path in paths])
        found = [line.split("\t") if line else [] for line in out]
        # One checkbox for all editions of a type.
        self.assertEqual(found[0], ["undies_boxer", "Boxer (Undies)", "boxer classic", "0"])
        self.assertEqual(found[1], ["undies_boxer", "Boxer (Undies)", "boxer pride", "1"])
        self.assertEqual(found[2][1:], ["Gym shorts (Some Mod)", "gym shorts", ""])
        self.assertEqual(found[3], [r"x\l1__gym_pma_%s_1.mesh" % b for b in ("base_body", "adonis", "gymfiend", "atlas")])
        self.assertEqual(found[4], [paths[1]])
        self.assertEqual(found[5:], [[], [], []])

    def test_only_pants_that_are_worn_at_the_waist(self):
        ring = lambda top, low, width=0.16: [(x * width, y * 0.12, z) for x in (-1, 0, 1) for y in (-1, 0, 1) if x or y for z in (top, (top + low) / 2, low)]
        fly = [p for p in ring(1.04, 0.78) if not (p[0] == 0 and p[1] > 0 and p[2] < 1)] + [(0.08, 0.12, 0.9), (-0.08, 0.12, 0.9)]
        # A coarse mesh: the same without points in the middle of the front, but with a triangle across it.
        across = [[(-0.08, 0.12, 0.9), (0.08, 0.12, 0.9), (0.08, 0.12, 1.0)]]
        beside = [[(0.02, 0.12, 0.9), (0.08, 0.12, 0.9), (0.08, 0.12, 1.0)]]
        cases = [
            (ring(1.04, 0.78), True, False),
            (ring(1.05, 0.05) + [(0, 0.12, 0.9)], True, False),
            (ring(1.5, 0.9), False, False),                                             # a top or a whole outfit
            (ring(1.04, 0.9, 0.05), False, False),                                      # nothing around the hips
            ([p for p in ring(1.04, 0.78) if not (p[1] > 0 and p[2] > 0.95)], False, False),  # lowered in front
            (fly, False, True),                                                        # an open fly: worn, but NSFW
            (fly, False, True, beside),
            (fly, True, False, across),                                                # closed, only coarse
            ([p for p in fly if not (p[0] > 0 and p[1] > 0 and p[2] < 0.94)], False, False),  # cloth on one side only
        ]
        out = ask([name, case[0], case[3] if len(case) > 3 else []] for case in cases for name in ("AreWorn", "IsOpen"))
        self.assertEqual(out, [str(expected) for case in cases for expected in case[1:3]])

    def test_paths_that_archivexl_completes(self):
        # The material's name goes into the path. Anything else depends on V, so NPCs cannot use it.
        out = ask(["Fill", t, "Pool"] for t in (r"*mod\d_{material}.xbm", r"*mod\n.xbm", r"*mod\{body}\d_{material}.xbm"))
        self.assertEqual(out, [r"mod\d_pool.xbm", r"mod\n.xbm", ""])

    def test_the_material_decides_about_the_path(self):
        """As in ArchiveXL: the name before the @ and not that of the skin, and each template only gets the names of its own parts."""
        chunks = lambda *looks: ["Chunks", [[name, parts] for name, *parts in looks]]
        entry = lambda chunk, *entries: ["EntryOf", chunk, entries]
        out = ask([
            # Skins that only exist for V's items need no files.
            chunks(("black_long", "black@cloth", "gold@metal"), ("@context", "x@cloth"), ("a,b", "y@cloth")),
            # A skin without materials gets those of the first one, under its own name.
            chunks(("black", "black@cloth", "black", "zip"), ("red",)),
            entry("black@cloth", "@cloth", "@metal"), entry("zip", "zip", "@material"), entry("red", "zip", "@material"), entry("red@other", "@cloth"),
        ])
        self.assertEqual(out, ["black@cloth,gold@metal", "black@cloth,black,zip,red@cloth,red", "@cloth|black", "zip|zip", "@material|red", "|red"])

    def test_templates_below_a_mesh_are_followed(self):
        code = FINDER.read_text(encoding="utf-8")
        # Every file goes through the same function, so a template in an .mi file is copied or reported as well.
        self.assertIn("var changes = Changes(known, p => materials);", code)
        self.assertIn("var changes = Changes(known, new Materials(file).For);", code)
        self.assertIn("string key = Key(path, materials), result;", code)

    def test_big_men_who_cannot_be_naked_find_their_pants_loaded(self):
        script = REDS.read_text(encoding="utf-8")
        shares = re.search(r"func SetShares\(.*?^  }", script, re.S | re.M).group(0)
        self.assertRegex(shares, r"else if this\.m_naked > 0 \{[^}]*if garment\.m_isBig \{ this\.GarmentToken\(garment\.m_path\);")

    def test_a_broken_refit_does_not_cost_the_original(self):
        reader = re.search(r"Model ReadPants\(.*?\n        }", FINDER.read_text(encoding="utf-8"), re.S).group(0)
        self.assertIn("if (model == null || model.Versions.Count == 0) throw;", reader)

    def test_the_script_waits_for_every_version(self):
        script = REDS.read_text(encoding="utf-8")
        self.assertIn("else if !this.IsGarmentLoaded(garment) {", script)
        self.assertIn("AddPart(body, this.FittedGarment(garment, body, seed), garment.m_mask", script)
        # The same rule as for the pubic hair decides which body he will have.
        fitted = re.search(r"func FittedGarment\(.*?^  }", script, re.S | re.M).group(0)
        self.assertIn("this.BodyToCome(body, false, seed, entry)", fitted)

    def test_open_fly_pants_get_a_penis(self):
        script = REDS.read_text(encoding="utf-8")
        # Men with pants that are open in front do get genitals, although they do not count as naked.
        self.assertIn("(clothing == 3 || (clothing == 2 && garment.m_open))", script)
        # The pubic hair stays with the men who are really naked: it would lie in the cloth.
        self.assertRegex(script, r"if clothing == 3 \{\n        let hair")


if __name__ == "__main__":
    unittest.main()
