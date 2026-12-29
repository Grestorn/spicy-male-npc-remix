"""The finder collects penis parts from every mod; the user says in the game which are erect and which are flaccid."""
import re
import unittest
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).parents[1]
REDS = ROOT / "mod/r6/scripts/spicy_male_npc_remix/BodyTweaks.reds"
BRIDGE = ROOT / "mod/r6/scripts/spicy_male_npc_remix/Bridge.reds"
LUA = ROOT / "mod/bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix/init.lua"
FINDER = ROOT / "mod/bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix/body_finder/BodyFinder.cs"


class GenitalsTest(unittest.TestCase):
    def test_finder_takes_any_part_of_the_right_shape(self):
        code = FINDER.read_text(encoding="utf-8")
        # A part is small and at hip height; bodies, hands and shorts are not.
        self.assertIn('mesh.Chunks.Count == 0 || mesh.Chunks.Count > 4', code)
        self.assertIn('x1 - x0 > 0.3f', code)
        # A mesh of the game must be named as a male base penis; the female organ and pubic hair are not penises.
        self.assertIn('if (!modMesh)', code)
        self.assertIn('text.Contains("basepenis")', code)
        # "female_penis" contains "male_penis", so the woman's parts are sent away before the male names are checked.
        self.assertIn('text.Contains("pwa_") || text.Contains("female_penis")', code)
        self.assertIn('!text.Contains("male_penis") && !text.Contains("pma_") && !text.Contains("ma_c__")', code)
        self.assertIn('hint = text.Contains("circumcised") ? "circumcised" : "uncircumcised"', code)
        # The size words are the game's own; the mesh text names all three, so they come from comparing the models.
        self.assertIn('parts.GroupBy(p => p.Type)', code)
        self.assertIn('now <= last * 115 / 100', code)
        self.assertIn('string word = i == 0 ? "small" : i == kinds.Count - 1 ? "big" : "default"', code)
        # A mesh from a mod is taken by its bones or the words in its materials. Belts are bound to the groin as well.
        self.assertIn('name.Contains("penis")', code)
        self.assertIn('!namedBone && !text.Contains("penis")', code)
        # The path is what the menu remembers, so it comes from the model and not from its place in the list.
        self.assertNotIn('genitals\\\\g" + number', code)
        self.assertEqual(code.count("Target(shape);"), 3)
        # Morph targets and meshes without materials cannot be shown.
        self.assertIn("!mesh.IsUsable ||", code)
        # The game comes first, so an exact copy in a mod does not hide the game's own model.
        self.assertLess(code.index("GameArchive archive in game)"), code.index("GameArchive archive in mods)"))
        self.assertIn("mesh.Chunks.Count > 4", code)
        self.assertIn("z1 < 0.5f || z0 > 1.5f", code)
        # The same shape in several mods is copied once. A mod archive does not always have a real digest per entry.
        self.assertIn("string shape = MeshShape(file);", code)
        self.assertIn("sha.ComputeHash(all)", code)
        # The game's several V penis variants are named by the words in the mesh text.
        self.assertIn('text.Contains("penis_" + word)', code)

    def test_no_model_hangs_on_joints_npcs_lack(self):
        code = FINDER.read_text(encoding="utf-8")
        self.assertEqual(len(re.findall(r"output\[Hash\.Path\(target\)\] = (?:groin\.Fit|copy;)", code)), 3)
        self.assertIn("return Steady(Mesh.OnJointsOf(joints, file));", code)
        self.assertIn("StoredFile copy = groin.Fit(", code)

    def test_the_game_parts_come_with_the_mod(self):
        code = FINDER.read_text(encoding="utf-8")
        # The game's meshes are shipped as a fixed list; what the scan finds in mods is written separately.
        self.assertIn('"game_parts.txt"', code)
        self.assertIn('"mod_parts.txt"', code)
        self.assertIn("bool rescanGame", code)
        self.assertIn('"Scan Mods -rescanGame"', code)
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
        # Only when naked, not for big men; the user's mode decides erect, flaccid or a mix.
        self.assertIn("this.m_clothing == 3 && !isBig", script)
        self.assertIn("PickGenital(seed, tone, erect)", script)
        self.assertIn('if this.m_genitalMode == 2', script)
        self.assertIn('n"_mnbt_gens"', script)
        # The plain tone, not the special skins these meshes do not have.
        self.assertIn("let tone: CName = BodyTweaksService.NearestTone(body.meshAppearance, headSkin)", script)
        self.assertIn("genitals added: \\(this.m_genitalsAdded), erect: \\(this.m_genitalsErect), flaccid: \\(this.m_genitalsFlaccid)", script)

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
