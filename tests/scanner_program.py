"""The scanner as a program, built with tools/build.py, for the tests."""
import json
import subprocess
from pathlib import Path

SCANNER = Path(__file__).parents[1] / "scanner/cli/bin/publish/scanner.exe"


def ask(questions):
    """The answers of single functions of the scanner, as text. A question: the name in scanner/cli/Questions.cs and its values."""
    done = subprocess.run([SCANNER, "ask"], input="".join(json.dumps(question) + "\n" for question in questions), capture_output=True, encoding="utf-8", timeout=60)
    assert done.returncode == 0, done.stderr
    return done.stdout.splitlines()
