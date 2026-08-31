#!/usr/bin/env python3
"""Adapt GUI/PlotPanel.cs to the NuGet OxyPlot 2.x API (Part 1, step 2).

The vendored External/OxyPlot copy is OxyPlot 2013.1; the published packages renamed the
Windows Forms control (Plot -> PlotView), made DataPoint an immutable struct and made
Axis.ViewMinimum/ViewMaximum protected (ActualMinimum/ActualMaximum are the public ones).

Idempotent: running it again on an already patched file is a no-op.
"""
import re
import sys

PATH = "GUI/PlotPanel.cs"


def main() -> int:
    # newline="" keeps the file's CRLF endings out of the diff.
    with open(PATH, encoding="utf-8-sig", newline="") as handle:
        original = handle.read()

    patched = original
    newline = "\r\n" if "\r\n" in original else "\n"

    # OxyPlot.WindowsForms.Plot was renamed to PlotView.
    patched = re.sub(r"\breadonly Plot plot\b", "readonly PlotView plot", patched)
    patched = re.sub(r"\bnew Plot\(\)", "new PlotView()", patched)

    # DataPoint is an immutable struct in OxyPlot 2.x, so the object initializers that
    # set X and Y have to become constructor calls.
    patched = re.sub(
        r"new DataPoint \{\s*X = (.*?),\s*Y = (.*?)\s*\}",
        lambda m: ("new DataPoint(%s              %%s,%s              %%s)" % (newline, newline))
        % (" ".join(m.group(1).split()), " ".join(m.group(2).split())),
        patched,
        flags=re.DOTALL,
    )

    # Axis.ViewMinimum/ViewMaximum are no longer public; the public current-view range is
    # ActualMinimum/ActualMaximum.
    patched = re.sub(r"\.ViewMinimum\b", ".ActualMinimum", patched)
    patched = re.sub(r"\.ViewMaximum\b", ".ActualMaximum", patched)

    if "new DataPoint {" in patched or re.search(r"\bnew Plot\(\)", patched):
        print("error: GUI/PlotPanel.cs still uses the vendored OxyPlot API", file=sys.stderr)
        return 1

    if patched != original:
        with open(PATH, "w", encoding="utf-8-sig", newline="") as handle:
            handle.write(patched)
        print("patched GUI/PlotPanel.cs for the OxyPlot 2.x NuGet API")
    else:
        print("GUI/PlotPanel.cs already uses the OxyPlot 2.x API")

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
