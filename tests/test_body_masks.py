import unittest
from pathlib import Path

SCRIPT = Path(__file__).parents[1] / "mod/r6/scripts/spicy_male_npc_remix/BodyTweaks.reds"
PARTS, DETAIL_LEVELS = 11, 4


def mask(*parts):
    return sum(1 << (part + PARTS * level) for part in parts for level in range(DETAIL_LEVELS))


class BodyMasksTest(unittest.TestCase):
    def test_masks_cover_their_parts_at_every_detail_level(self):
        script = SCRIPT.read_text(encoding="utf-8")
        self.assertIn(f"let visible: Uint64 = mask & {2 ** PARTS - 1}ul", script)
        # The factor repeats what is kept of the original body at every detail level.
        self.assertIn(f"mask & (kept * {mask(0)}ul)", script)
        self.assertIn(f"let torso: Uint64 = {mask(0, 1, 2)}ul", script)
        self.assertIn(f"let hips: Uint64 = {1 << 3}ul * {mask(0)}ul", script)
        for bit, part in ((1, 8), (2, 9), (4, 10)):
            self.assertIn(f"Has(gaps, {bit}) {{ arms = arms | {mask(part)}ul; }}", script)
            whole_arm = sum(1 << (part - 8 + 3 * level) for level in range(DETAIL_LEVELS))
            self.assertIn(f"part.chunkMask | {whole_arm}ul", script)
        without_hips = [part for part in range(8) if part != 3]
        self.assertIn(f"let legs: Uint64 = {mask(*without_hips)}ul", script)
        self.assertIn(f"let ownArms: Uint64 = {mask(8, 9, 10)}ul", script)
        # What a garment leaves visible is repeated at every detail level as well.
        self.assertIn(f"let levels: Uint64 = {mask(0)}ul", script)
        self.assertIn(f"levels = {sum(1 << (12 * level) for level in range(DETAIL_LEVELS))}ul", script)
        self.assertIn(f"{sum(1 << part for part in range(3, 8))} - (garment.m_hides & {sum(1 << part for part in range(3, 8))})", script)
        # The boxer body has twelve parts per detail level.
        twelve = sum(1 << (12 * level) for level in range(DETAIL_LEVELS))
        self.assertIn(f"* {twelve}ul", script)
        self.assertIn(f"hips = {1 << 3}ul * {twelve}ul", script)
        for name, parts in (("torso", (0, 1, 2)), ("legs", without_hips), ("ownArms", (8, 9, 10, 11))):
            self.assertIn(f"{name} = {sum(1 << part for part in parts)}ul *", script)


if __name__ == "__main__":
    unittest.main()
