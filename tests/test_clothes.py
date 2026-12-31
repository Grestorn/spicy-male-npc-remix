"""The finder lists clothes for any part of the body and copies those that were chosen."""
import math
import unittest

from scanner_program import SCANNER, ask


def tube(radius, low, high, sides=24, rings=12):
    """Triangles around both legs."""
    found = []
    for x in (-0.1, 0.1):
        at = lambda i, k: (x + radius * math.cos(2 * math.pi * i / sides), radius * math.sin(2 * math.pi * i / sides), low + (high - low) * k / rings)
        for i in range(sides):
            for k in range(rings):
                found += [[at(i, k), at(i + 1, k), at(i, k + 1)], [at(i + 1, k), at(i + 1, k + 1), at(i, k + 1)]]
    return found


@unittest.skipUnless(SCANNER.exists(), "the scanner is not built")
class ClothesTest(unittest.TestCase):
    def test_items_in_a_yaml_file(self):
        text = """# Items.not_this:
Items.my_shirt_${colour}:
  $instances:
    - { colour: black }
  $base: Items.TShirt
  entityName: my_factory
  appearanceName: My_Shirt_!${colour}   # a comment
  placementSlots:
    - !append OutfitSlots.TorsoInner
Items.my_shirt_gold:
  $base: Items.my_shirt_${colour}
Items.my_boots:
  $base: "Items.GenericFootClothing"
  appearanceName: my_boots_&male
  placementSlots: [ OutfitSlots.Feet, OutfitSlots.AnkleLeft ]
SomethingElse:
  appearanceName: other""".splitlines()
        self.assertEqual(ask([["Records", text]])[0].split("|"), [
            "my_shirt_${colour};my_shirt;Items.TShirt;TorsoInner",
            "my_shirt_gold;my_shirt;Items.TShirt;TorsoInner",
            "my_boots;my_boots;Items.GenericFootClothing;Feet,AnkleLeft"])

    def test_items_that_are_built_on_each_other(self):
        text = "Items.a:\n  $base: Items.b\nItems.b:\n  $base: Items.a".splitlines()
        self.assertEqual(ask([["Records", text]])[0].count("|"), 1)

    def test_rules_for_tags(self):
        text = """factories:
  - a.csv
overrides:
  tags:
    hide_sleeves:
      my_shirt: { hide: [2, 3] }
      my_coat:
        hide: [1]
    bulge:
      my_pants: { show: 4 }
other:
  tags:
    x:
      y: { hide: 0 }""".splitlines()
        self.assertEqual(ask([["Overrides", text]])[0], "hide_sleeves;my_shirt;hide;2,3|hide_sleeves;my_coat;hide;1|bulge;my_pants;show;4")

    def test_the_version_with_room_to_move(self):
        cases = [
            ([(3, 0, 5), (7, 0, 12), (12, 0, 20)], 1),  # the closest one that leaves enough room
            ([(3, 0, 5), (5, 1, 9)], 1),                # none does: the one with the most room
            ([(7, 5, 8), (6, 0, 14)], 1),               # too much of the first one is inside the body
        ]
        self.assertEqual(ask([["BestFit", versions] for versions, _ in cases]), [str(best) for _, best in cases])

    def test_legs_and_shoes(self):
        shoe = tube(0.07, 0, 0.35)
        inside, over, short = ask([["TuckRoom", shoe, tube(0.06, 0.02, 1)], ["TuckRoom", shoe, tube(0.09, 0.02, 1)], ["TuckRoom", shoe, tube(0.06, 0.6, 1)]])
        self.assertAlmostEqual(float(inside), 10, delta=1)
        self.assertAlmostEqual(float(over), -20, delta=1)
        self.assertIn(short, ("-Infinity", "-\u221e"))


if __name__ == "__main__":
    unittest.main()
