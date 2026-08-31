#!/usr/bin/env python3
"""Remove the runtime DLL-name checks from Program.cs (Part 1, step 3).

Program.cs uses CRLF line endings and a UTF-8 BOM; both are preserved. Running the
script again on an already patched file is a no-op.
"""
import re
import sys

PATH = "Program.cs"
METHODS = ("IsFileAvailable", "AllRequiredFilesAvailable")


def remove_method(text: str, name: str) -> str:
    """Delete `private static ... <name>(...) { ... }` by matching braces."""
    match = re.search(r"[ \t]*private static [^\n]*\b" + re.escape(name) + r"\s*\([^)]*\)[^\n{]*\{", text)
    if not match:
        return text

    depth = 0
    for index in range(match.end() - 1, len(text)):
        if text[index] == "{":
            depth += 1
        elif text[index] == "}":
            depth -= 1
            if depth == 0:
                end = index + 1
                break
    else:
        raise SystemExit("error: unbalanced braces while removing " + name)

    while end < len(text) and text[end] in " \t":
        end += 1
    if text.startswith("\n", end):
        end += 1
    start = text.rfind("\n", 0, match.start())
    head, tail = text[: start + 1], text[end:]
    # Collapse the blank lines that used to surround the method into a single one.
    return re.sub(r"\n{2,}$", "\n", head) + re.sub(r"^\n+", "\n", tail)


def main() -> int:
    with open(PATH, "rb") as handle:
        raw = handle.read()

    bom = raw.startswith(b"\xef\xbb\xbf")
    original = raw.decode("utf-8-sig")
    crlf = "\r\n" in original
    patched = original.replace("\r\n", "\n")

    patched = patched.replace(
        "if (!AllRequiredFilesAvailable() || !IsNetFramework45Installed())",
        "if (!IsNetFramework45Installed())",
    )
    for name in METHODS:
        patched = remove_method(patched, name)

    # System.IO was only used by the removed file-existence checks.
    if not re.search(r"\b(Path|File|Directory|Stream)\b\.", patched):
        patched = patched.replace("using System.IO;\n", "")

    for name in METHODS:
        if name in patched:
            print("error: Program.cs still references " + name, file=sys.stderr)
            return 1

    if crlf:
        patched = patched.replace("\n", "\r\n")
    if patched == original:
        print("Program.cs already patched")
        return 0

    with open(PATH, "wb") as handle:
        handle.write((b"\xef\xbb\xbf" if bom else b"") + patched.encode("utf-8"))
    print("patched Program.cs: removed AllRequiredFilesAvailable()/IsFileAvailable()")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
