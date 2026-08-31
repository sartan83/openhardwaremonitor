#!/usr/bin/env python3
"""Verify that SDK-style globbing embeds exactly the resources the legacy projects did.

Compares the evaluated EmbeddedResource items of each converted project against
scripts/modernization/expected-embedded-resources.txt (captured from the legacy
ToolsVersion="4.0" project files before the conversion).
"""
import collections
import json
import os
import subprocess
import sys

EXPECTED = os.path.join("scripts", "modernization", "expected-embedded-resources.txt")


def evaluated(project: str) -> set:
    result = subprocess.run(
        ["dotnet", "msbuild", project, "-nologo", "-getItem:EmbeddedResource"],
        capture_output=True,
        text=True,
    )
    if result.returncode != 0:
        sys.stderr.write(result.stdout + result.stderr)
        raise SystemExit("error: could not evaluate %s" % project)

    payload = json.loads(result.stdout[result.stdout.index("{"):])
    items = payload.get("Items", {}).get("EmbeddedResource", [])
    return {item["Identity"].replace("\\", "/").lstrip("./") for item in items}


def main() -> int:
    expected = collections.defaultdict(set)
    with open(EXPECTED, encoding="utf-8") as handle:
        for line in handle:
            line = line.strip()
            if not line or line.startswith("#"):
                continue
            project, item = line.split("|", 1)
            expected[project].add(item)

    failures = 0
    for project, wanted in sorted(expected.items()):
        actual = evaluated(project)
        missing = sorted(wanted - actual)
        extra = sorted(actual - wanted)
        if missing or extra:
            failures += 1
            print("FAIL %s" % project)
            for item in missing:
                print("  dropped by SDK globbing: %s" % item)
            for item in extra:
                print("  newly embedded: %s" % item)
        else:
            print("OK   %s (%d embedded resources preserved)" % (project, len(wanted)))

    if failures:
        print(
            "\nEmbedded resources changed. Fix the globs/excludes in the project file, or\n"
            "update scripts/modernization/expected-embedded-resources.txt deliberately.",
            file=sys.stderr,
        )
        return 1

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
