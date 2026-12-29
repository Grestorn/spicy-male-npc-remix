"""The Lua in the mod must work in CET, which runs LuaJIT 2.1.0-beta3 (Lua 5.1).

Our test harness uses a newer LuaJIT, which accepts things CET's does not - for
example a `continue` statement, which once made the whole mod fail to load with
the unhelpful message "sol: syntax error: init.lua:584: '=' expected near 'end'".
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).parents[1]
MOD = ROOT / "mod/bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix"

try:
    from lupa.luajit21 import LuaRuntime
except ImportError:
    LuaRuntime = None

NEWER_LUAJIT_ONLY = {
    "continue": "CET's LuaJIT has no continue; wrap the rest in 'if ... then ... end'.",
}


def without_comments_and_strings(text):
    text = re.sub(r"--[^\n]*", "", text)
    text = re.sub(r'"(?:\\.|[^"\\])*"', '""', text)
    text = re.sub(r"'(?:\\.|[^'\\])*'", "''", text)
    return text


class LuaSyntaxTest(unittest.TestCase):
    def files(self):
        return sorted(MOD.glob("*.lua"))

    def test_no_words_of_newer_luajit(self):
        for path in self.files():
            code = without_comments_and_strings(path.read_text(encoding="utf-8"))
            for word, hint in NEWER_LUAJIT_ONLY.items():
                for match in re.finditer(r"\b" + word + r"\b", code):
                    line = code[:match.start()].count("\n") + 1
                    self.fail("%s line %d uses '%s'. %s" % (path.name, line, word, hint))

    def test_the_lua_compiles(self):
        if LuaRuntime is None:
            self.skipTest("lupa is not installed")
        runtime = LuaRuntime()
        for path in self.files():
            try:
                runtime.compile(path.read_text(encoding="utf-8"))
            except Exception as problem:
                self.fail("%s does not compile: %s" % (path.name, problem))

    def test_no_line_is_only_a_single_word(self):
        """A line with nothing but one word is a slipped statement; only keywords may stand alone."""
        alone = {"end", "break", "return", "then", "do", "else", "elseif", "until", "in"}
        for path in self.files():
            code = without_comments_and_strings(path.read_text(encoding="utf-8"))
            for number, line in enumerate(code.splitlines(), 1):
                words = line.split()
                if len(words) == 1 and re.fullmatch(r"[a-zA-Z_][a-zA-Z0-9_]*", words[0]) and words[0] not in alone:
                    self.fail("%s line %d is just the word %r" % (path.name, number, words[0]))


if __name__ == "__main__":
    unittest.main()
