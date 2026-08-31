#!/usr/bin/env python3
"""Make the file paths linked from .resx files match the on-disk casing.

External/Aga.Controls/Properties/Resources.resx links some of its bitmaps as
`..\\resources\\leaf.bmp` while the files are `../Resources/Leaf.bmp`. Windows does not
care, but the resource compiler cannot find them on a case-sensitive file system, so a
Linux build (or a Linux CI lint job) of the net48 projects fails. Rewrite each link to
the real name; content and resource names are untouched.

Idempotent: running it again on a corrected file is a no-op.
"""
import os
import re
import sys

RESX_FILES = ("External/Aga.Controls/Properties/Resources.resx",)


def actual_case(root: str, relative: str) -> str:
    """Resolve `relative` against `root` case-insensitively, returning the real path."""
    current = root
    parts = []
    for part in relative.split("/"):
        if part in ("", "."):
            continue
        if part == "..":
            current = os.path.dirname(current)
            parts.append(part)
            continue
        if os.path.exists(os.path.join(current, part)):
            match = part
        else:
            lowered = part.lower()
            candidates = [e for e in os.listdir(current) if e.lower() == lowered]
            if len(candidates) != 1:
                raise SystemExit("error: cannot resolve %s under %s" % (relative, root))
            match = candidates[0]
        current = os.path.join(current, match)
        parts.append(match)
    return "/".join(parts)


def main() -> int:
    changed = 0
    for resx in RESX_FILES:
        if not os.path.exists(resx):
            print("error: %s not found" % resx, file=sys.stderr)
            return 1
        root = os.path.dirname(resx)
        # newline="" keeps the file's CRLF endings out of the diff.
        with open(resx, encoding="utf-8-sig", newline="") as handle:
            original = handle.read()

        def repl(match: "re.Match[str]") -> str:
            link = match.group(1)
            resolved = actual_case(root, link.replace("\\", "/"))
            return "<value>" + resolved.replace("/", "\\") + ";"

        patched = re.sub(r"<value>(\.\.\\[^;<]*);", repl, original)
        if patched != original:
            with open(resx, "w", encoding="utf-8-sig", newline="") as handle:
                handle.write(patched)
            print("fixed linked resource casing in " + resx)
            changed += 1

    if changed == 0:
        print("linked resource casing already correct")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
