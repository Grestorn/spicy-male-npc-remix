import re
import unittest
from pathlib import Path

SCRIPT = Path(__file__).parents[1] / "mod/r6/scripts/spicy_male_npc_remix/BodyTweaks.reds"


class OnlyMenTest(unittest.TestCase):
    def test_everyone_without_the_male_skeleton_is_left_alone_first(self):
        script = SCRIPT.read_text(encoding="utf-8")
        hook = re.search(r"func ChangeMan\(.*?\n  }\n", script, re.S).group()
        check = hook.index("if !isBig && !BodyTweaksService.HasRig(templateComponents, BodyTweaksService.AverageRig())")
        # A man whose torso is created in ShowBody is changed and counted there, so the flag must be cleared before.
        self.assertLess(hook.index("this.m_isCounted = false;"), hook.index("this.ShowBody("))
        # Big men may undress, but the new bodies do not fit them.
        change = re.search(r"private func ChangeBody\(.*?\n  }\n", script, re.S).group()
        self.assertLess(change.index("if isBig { return; }"), change.index("body.m_meshes[0].m_path"))
        self.assertIn("isBig ? BodyTweaksService.IsBigBody(part) : BodyTweaksService.IsBody(part)", change)
        for change in ("this.ShowBody(", "this.ChangeBodies(", "AddComponent("):
            self.assertLess(check, hook.index(change), change)
        # A rebuild skips the check in the hook, so it must have happened before the man is watched.
        why = re.search(r"func WhyNot\(.*?\n  }\n", script, re.S).group()
        for check in ("IsYoung(TDBID", "IsYoung(NameToString", "BodyTweaksService.AverageRig())"):
            self.assertIn(check, why)
        watch = re.search(r"func WatchRebuild\(.*?\n  }\n", script, re.S).group()
        self.assertLess(watch.index('if NotEquals(reason, "") { return reason; }'), watch.index("ArrayPush(this.m_watched"))
        self.assertEqual(re.findall(r"\w+_deformations\.rig", script), ["man_base_deformations.rig", "man_big_deformations.rig"])


if __name__ == "__main__":
    unittest.main()
