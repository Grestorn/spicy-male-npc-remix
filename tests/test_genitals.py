"""The finder collects penis parts from every mod; the user says in the game which are erect and which are flaccid."""
import re
import unittest
from collections import Counter
from pathlib import Path

from scanner_program import SCANNER, ask

ROOT = Path(__file__).parents[1]
REDS = ROOT / "mod/r6/scripts/spicy_male_npc_remix/BodyTweaks.reds"
BRIDGE = ROOT / "mod/r6/scripts/spicy_male_npc_remix/Bridge.reds"
LUA = ROOT / "mod/bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix/init.lua"
FINDER = ROOT / "scanner/BodyFinder.cs"
RULES = ROOT / "mod/bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix/mod_scanner/scan_rules.txt"


class GenitalsTest(unittest.TestCase):
    def test_finder_takes_any_part_of_the_right_shape(self):
        code = FINDER.read_text(encoding="utf-8")
        # A part is small and at hip height; bodies, hands and shorts are not.
        rules = [line.split("\t") for line in RULES.read_text(encoding="utf-8").splitlines()]
        limits = {fields[1]: float(fields[2]) for fields in rules if fields[0] == "limit"}
        self.assertEqual([limits["penis " + name] for name in ("pieces", "points", "size", "lowest top", "highest base", "highest base in mods")], [4, 400, 0.3, 0.5, 1.5, 0.895])
        self.assertIn('if (mesh.Chunks.Count > rules.Limit("penis pieces"))', code)
        self.assertIn('x1 - x0 > most', code)
        # A mesh of the game must be named as a male base penis; the female organ and pubic hair are not penises.
        self.assertIn('if (!modMesh)', code)
        self.assertIn('text.Contains("basepenis")', code)
        # "female_penis" contains "male_penis", so the woman's parts are sent away before the male names are checked.
        self.assertIn('text.Contains("pwa_") || text.Contains("female_penis")', code)
        self.assertEqual([fields[1] for fields in rules if fields[0] == "woman word"], ["pwa_", "female_penis"])
        self.assertIn('!text.Contains("male_penis") && !text.Contains("pma_") && !text.Contains("ma_c__")', code)
        self.assertIn('hint = text.Contains("circumcised") ? "circumcised" : "uncircumcised"', code)
        # The size words are the game's own; the mesh text names all three, so they come from comparing the models.
        self.assertIn('parts.GroupBy(p => p.Type)', code)
        self.assertIn('now <= last * 115 / 100', code)
        self.assertIn('string word = i == 0 ? "small" : i == kinds.Count - 1 ? "big" : "default"', code)
        # A mesh from a mod is taken by its bones or the words in its materials. Belts are bound to the groin as well.
        self.assertEqual([fields[1] for fields in rules if fields[0] in ("joint word", "file word")], ["penis", "genital", "penis", "dick"])
        self.assertIn('bool isNamed = namedBone || rules.FileWords.Any(text.Contains)', code)
        # The path is what the menu remembers, so it comes from the model and not from its place in the list.
        self.assertNotIn('genitals\\\\g" + number', code)
        self.assertEqual(code.count("Target(shape);"), 4)
        # Morph targets and meshes without materials cannot be shown.
        self.assertIn("!mesh.IsUsable ||", code)
        # The game comes first, so an exact copy in a mod does not hide the game's own model.
        self.assertLess(code.index("GameArchive archive in game)"), code.index("GameArchive archive in mods)"))
        # The same shape in several mods is copied once. A mod archive does not always have a real digest per entry.
        self.assertIn("string shape = MeshShape(file);", code)
        self.assertIn("sha.ComputeHash(all)", code)
        # The game's several V penis variants are named by the words in the mesh text.
        self.assertIn('text.Contains("penis_" + word)', code)

    def test_no_model_hangs_on_joints_npcs_lack(self):
        code = FINDER.read_text(encoding="utf-8")
        self.assertEqual(len(re.findall(r"output\[Hash\.Path\(target\)\] = (?:groin\.Fit|copy;)", code)), 4)
        self.assertIn("return Steady(Mesh.OnJointsOf(joints, file));", code)
        self.assertIn("StoredFile copy = groin.Fit(", code)

    @unittest.skipUnless(SCANNER.exists(), "the scanner is not built")
    def test_only_models_on_the_joints_of_the_small_skeleton_jiggle(self):
        body = ["Hips", "l_thigh_0_JNT", "l_leg_buttock_mscl_JNT"]
        cases = [
            (body + ["dyng_penis_01", "dyng_penis_02", "dyng_penis_03"], True),
            (body + ["dyng_penis_04"], True),
            # Named in the mesh, but no point hangs on them: the used joints are only those of the body.
            (body, False),
            # River's. Its joints are not in the small skeleton, so the points would land on the floor.
            (body + ["dyng_penis_shaft_01", "dyng_penis_sack_02"], False),
            (body + ["dyng_penis_01", "dyng_penis_sack_02"], False),
        ]
        self.assertEqual(ask(["CanDangle", joints] for joints, _ in cases), [str(expected) for _, expected in cases])
        # Asked about the joints in use, not about the names the mesh lists.
        self.assertIn("return CanDangle(Mesh.UsedJoints(file));", FINDER.read_text(encoding="utf-8"))

    def test_mods_that_do_not_say_what_they_are(self):
        models = [line.split("\t")[1:] for line in RULES.read_text(encoding="utf-8").splitlines() if line.startswith("model\t")]
        self.assertEqual(len(models), 23)
        for column in (0, 1):
            self.assertEqual(len({m[column] for m in models}), 23)
        for path, name, colours in models:
            self.assertEqual(len(colours.split(",")), 6, name)
            # None for women or for other bodies, and not the piercing.
            self.assertTrue(path.endswith("_m_base_body.mesh") or name == "Rubber Cocksheath", path)
            self.assertNotIn("ring", path)
        names = [m[1] for m in models]
        for name in ("Morning and Night / shape 10", "Naughty Wishes / half erect", "Naughty Wishes / erect, left, smaller"):
            self.assertIn(name, names)
        # The script has the same six tones in the same order.
        tones = re.search(r"Tones = \{ (.*?) \};", FINDER.read_text(encoding="utf-8")).group(1).replace('"', "").split(", ")
        script = REDS.read_text(encoding="utf-8")
        self.assertEqual(re.findall(r'n"(\w+)"', script[script.index("func Tones()"):script.index("func SkinFor(")]), tones)
        self.assertIn("genitals.meshAppearance = BodyTweaksService.SkinFor(source, tone);", script)

    def test_the_information_window_knows_jiggling_models(self):
        """They show the copy that keeps the joints, which has a path of its own."""
        script = REDS.read_text(encoding="utf-8")
        info = script[script.index("public func Info("):script.index("public func Describe(")]
        self.assertIn("this.m_genitals[model].IsMesh(path)", info)
        self.assertNotIn("m_genitals[model].m_path", info)
        source = REDS.with_name("Bodies.reds").read_text(encoding="utf-8")
        self.assertIn("Equals(ResRef.FromString(this.m_dangle), path)", source)

    def test_the_game_parts_come_with_the_mod(self):
        code = FINDER.read_text(encoding="utf-8")
        # The game's meshes are shipped as a fixed list; what the scan finds in mods is written separately.
        self.assertIn('"game_parts.txt"', code)
        self.assertIn('"mod_parts.txt"', code)
        self.assertIn("bool rescanGame", code)
        # Only the bytes of the listed meshes are read, no parsing of the game files.
        self.assertIn("ulong.TryParse(f[2], out h) || !archive.Has(h)", code)
        # A listed mesh that is gone makes only that archive be read again.
        self.assertIn("no longer matches the fixed list, reading it again", code)

    def test_the_user_decides_what_is_used(self):
        script = REDS.read_text(encoding="utf-8")
        bridge = BRIDGE.read_text(encoding="utf-8")
        self.assertIn("ClearGenitals", bridge)
        self.assertIn("AddGenital", bridge)
        self.assertIn("MarkGenital", bridge)
        self.assertIn("SetGenitalMode", bridge)
        # Naked men, and men whose pants are open in front. Big men only get a model that was fitted to
        # their body. The user's mode decides erect, flaccid or a mix.
        self.assertIn("(clothing == 3 || (clothing == 2 && garment.m_open)) && !BodyTweaksService.IsSick", script)
        self.assertIn("PickGenital(seed, tone, erect, isBig, bigIndex)", script)
        self.assertIn('if this.m_genitalMode == 2', script)
        self.assertIn('n"_mnbt_gens"', script)
        # The plain tone, not the special skins these meshes do not have.
        self.assertIn("let tone: CName = BodyTweaksService.NearestTone(body.meshAppearance, headSkin)", script)
        self.assertIn("genitals added: \\(this.m_genitalsAdded), erect: \\(this.m_genitalsErect), flaccid: \\(this.m_genitalsFlaccid)", script)

    def test_big_men_use_only_copies_fitted_to_their_bodies(self):
        """The scan makes a copy of every model for each of the two big bodies; only those are used on big men."""
        script = REDS.read_text(encoding="utf-8")
        code = FINDER.read_text(encoding="utf-8")
        lua = LUA.read_text(encoding="utf-8")
        # Which of the game's two big bodies a man has decides which copy he gets.
        self.assertIn("BodyTweaksService.BigBoxer()) ? 1 : -1", script)
        self.assertIn("if !isBig || this.Fits(source, bigIndex) {", script)
        self.assertIn("this.GenitalPath(source, isBig, bigIndex, jiggle)", script)
        self.assertIn("public func IsMesh(path: ResRef) -> Bool", REDS.with_name("Bodies.reds").read_text(encoding="utf-8"))
        # The finder bends each model to the skin of the big body and writes a K line for the menu.
        self.assertIn('list.Add("K\\t" + target + "\\t" + Big[i] + "\\t" + copy', code)
        self.assertIn("BigPath(target, i)", code)
        self.assertIn("limit\tbig men gap\t0.007\n", RULES.read_text(encoding="utf-8"))
        # The copy that jiggles keeps its own joints but stands on the big man's skin.
        self.assertIn("if (dangles) hanging = groin.Adopt(file, points);", code)
        # A model that fits only one of the two bodies is kept for that one: the error is caught inside the loop.
        big = code[code.index("void AddBig("):code.index("StoredFile ReadGameFile(")]
        self.assertLess(big.index("for (int i = 0; i < bigGroins.Count; i++)"), big.index("try"))
        self.assertNotIn("return;", big)
        # The menu reads the K lines and sends the copies to the script.
        self.assertIn("fields[1] == 'K'", lua)
        self.assertIn("(found.big or { '', '' })[1]", lua)

    def test_big_men_are_never_left_naked_without_a_fitting_model(self):
        script = REDS.read_text(encoding="utf-8")
        self.assertIn("if clothing == 3 && !this.HasBigModel(bigIndex) { clothing = 2; }", script)
        # Only the ticked models count, if there are any. The others were switched off on purpose.
        self.assertIn("this.Fits(source, bigIndex) && (source.m_kind > 0 || !hasMarked)", script)
        self.assertIn("if this.HasMarked() { return null; }", script)
        # His copy is loaded with the choice, and he stays dressed until it is there: checked before anything about him changes.
        mark = script[script.index("func MarkGenital("):script.index("func LoadGenital(")]
        self.assertIn("this.LoadGenital(source);", mark)
        self.assertIn("this.GenitalReady(source, true, i);", script)
        show = script[script.index("func ShowBody("):script.index("func InsertBody(")]
        self.assertLess(show.index("!this.GenitalReady(model, isBig, bigIndex)"), show.index("body.meshAppearance ="))
        # Without pants to offer he keeps his own trousers; if he has none, he stays as the game made him.
        self.assertIn("if !IsDefined(garment) { clothing = 1; }", script)
        self.assertIn("if clothing == 1 && !hasTrousers", script)
        self.assertIn('Big men only get models marked "big men".', LUA.read_text(encoding="utf-8"))

    def test_every_ticked_model_is_used_with_every_body(self):
        script = REDS.read_text(encoding="utf-8")
        prime = int(re.search(r"\(seed % (\d+)ul\) \* factor", script).group(1))
        shape = int(re.search(r"Draw\(seed, (\d+)ul, 2\)", script).group(1))
        model = int(re.search(r"Draw\(seed, (\d+)ul, ArraySize\(pool\)\)", script).group(1))
        self.assertLess(prime * max(shape, model), 2 ** 64)
        draw = lambda seed, factor, count: seed % prime * factor % prime % count
        for start in (0, 0xCBF29CE484222325):
            for bodies in (1, 2, 3, 4):
                for models in (1, 2, 3, 4, 8):
                    # The body is chosen with the plain seed, see BodyFor.
                    seen = Counter((s % bodies, draw(s, shape, 2), draw(s, model, models)) for s in range(start, start + 20000))
                    expected = 20000 / (bodies * 2 * models)
                    self.assertEqual(len(seen), bodies * 2 * models)
                    self.assertGreater(min(seen.values()), expected * 0.6)
                    self.assertLess(max(seen.values()), expected * 1.4)

    def test_menu_lists_the_models_and_saves_the_choice(self):
        lua = LUA.read_text(encoding="utf-8")
        self.assertIn("if fields[1] == 'G' then", lua)
        self.assertIn("GENITAL_MODES", lua)
        self.assertIn("bridge:SetGenitalMode", lua)
        self.assertIn("bridge:MarkGenital", lua)
        self.assertIn("{ 'off', 'flaccid', 'erect' }", lua)
        self.assertIn("genitalmode=', genitalMode", lua)
        self.assertIn("for path, kind in pairs(genitalChoice) do file:write(kind, '=', path", lua)
        self.assertIn("if key == 'genitalmode'", lua)
        # A model is either erect or flaccid, never both; one table holds the choice.
        self.assertIn("local kind = genitalChoice[found.key]", lua)
        self.assertIn("if isTheGameOwn(found) then", lua)
        # On a fresh install the game's own meshes are marked flaccid, and the marker keeps the
        # deliberate "nothing ticked" apart from "never configured".
        self.assertIn("isTheGameOwn(found) and 'flaccid'", lua)
        self.assertIn("file:write('genitalsset=1", lua)


if __name__ == "__main__":
    unittest.main()
