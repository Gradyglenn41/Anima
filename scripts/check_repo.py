"""Offline checks for the public Anima repository. Run from any directory."""

from pathlib import Path
import posixpath
import re
import subprocess
import sys
from urllib.parse import unquote, urlsplit

ROOT = Path(__file__).resolve().parents[1]


def tracked(*options):
    # Use the same ignore rules on Windows and Linux, independent of global Git settings.
    data = subprocess.check_output(
        ["git", "-c", "core.ignorecase=true", "ls-files", "-z", "--cached", *options],
        cwd=ROOT,
    )
    return set(data.decode("utf-8").split("\0")) - {""}


def main():
    files = tracked()
    errors = []
    ignored = tracked("--ignored", "--exclude-per-directory=.gitignore")
    if ignored:
        errors.append(f"{len(ignored)} tracked file(s) match repository ignore rules. Review locally.")

    # Check simple inline links to files in this checkout. External URLs stay offline.
    docs = sorted(name for name in files if name.endswith(".md"))
    for name in docs:
        path = ROOT / name
        if not path.is_file():
            errors.append(f"Missing tracked document {name}")
            continue
        for number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            for target in re.findall(r"\]\(([^)\s]+)\)", line):
                url = urlsplit(target)
                if url.scheme or url.netloc or not url.path:
                    continue
                dest = posixpath.join(posixpath.dirname(name), unquote(url.path))
                if posixpath.normpath(dest) not in files:
                    errors.append(f"{name} line {number} links to an untracked file {target}")

    if errors:
        print("\n".join(errors), file=sys.stderr)
        return 1
    print(f"Checked {len(files)} tracked paths and local file links in {len(docs)} documents.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
