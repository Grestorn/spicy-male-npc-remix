"""Compile the mod's redscript together with everything installed, without starting the game and without an error window.

scc.exe always opens a window on errors. This calls scc_lib.dll itself, which can switch that off (redscript 0.5.28 or later).
The DLL prints the errors. The result is thrown away: the game's folder is only read. Exit code 0: it compiles, 1: it does not, 2: it could not be tried.

    python tools/check_redscript.py "<game folder>" [--scripts folder]
"""
import argparse
import ctypes
import shutil
import sys
import tempfile
from pathlib import Path

MOD = Path(__file__).resolve().parents[1] / "mod/r6/scripts/spicy_male_npc_remix"


def load(dll):
    lib = ctypes.CDLL(str(dll))
    pointer, text = ctypes.c_void_p, ctypes.c_char_p
    for name, result, arguments in (
            ("scc_settings_new", pointer, [text]),
            ("scc_settings_set_custom_cache_file", None, [pointer, text]),
            ("scc_settings_set_output_cache_file", None, [pointer, text]),
            ("scc_settings_add_script_path", None, [pointer, text]),
            ("scc_settings_disable_error_popup", None, [pointer]),
            ("scc_compile", pointer, [pointer]),
            ("scc_get_success", pointer, [pointer]),
            ("scc_free_result", None, [pointer])):
        function = getattr(lib, name)
        function.restype, function.argtypes = result, arguments
    return lib


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("game", type=Path, help="the folder of Cyberpunk 2077")
    parser.add_argument("--scripts", type=Path, default=MOD, help="folder to check instead of its installed version")
    options = parser.parse_args()
    game, scripts = options.game, options.scripts.resolve()
    unmodded = game / "r6/cache/final.redscripts"
    for needed in (game / "engine/tools/scc_lib.dll", unmodded, scripts):
        if not needed.exists():
            print("not found:", needed)
            return 2

    # The installed copy of the folder being checked would define everything twice.
    installed = [p for p in (game / "r6/scripts").iterdir() if p.name != MOD.name and (p.is_dir() or p.suffix == ".reds")]
    sources = [scripts] + installed + list((game / "red4ext/plugins").glob("*/Scripts"))
    lib = load(game / "engine/tools/scc_lib.dll")
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as folder:
        r6 = Path(folder) / "r6"
        (r6 / "scripts").mkdir(parents=True)
        (r6 / "cache").mkdir()
        cache = r6 / "cache/final.redscripts"
        shutil.copyfile(unmodded, cache)
        settings = lib.scc_settings_new(str(r6).encode())
        lib.scc_settings_disable_error_popup(settings)
        lib.scc_settings_set_custom_cache_file(settings, str(cache).encode())
        lib.scc_settings_set_output_cache_file(settings, str(r6 / "cache/result.redscripts").encode())
        for source in sources:
            lib.scc_settings_add_script_path(settings, str(source).encode())
        result = lib.scc_compile(settings)
        good = bool(lib.scc_get_success(result))
        lib.scc_free_result(result)
    print("compiles" if good else "DOES NOT COMPILE")
    return 0 if good else 1


if __name__ == "__main__":
    sys.exit(main())
