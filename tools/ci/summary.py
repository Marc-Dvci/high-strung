"""Turns a test run into a short table: how many tests, and how much of each file they cover.

python tools/ci/summary.py TestResults [least line coverage in percent]
"""
import glob
import os
import sys
import xml.etree.ElementTree as ET


def main(folder, least):
    space = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
    run = ET.parse(glob.glob(f"{folder}/**/*.trx", recursive=True)[0]).getroot().find(".//t:Counters", space)
    print(f"**{run.get('passed')} of {run.get('total')} tests passed.**\n")
    files = {}
    for path in glob.glob(f"{folder}/**/coverage.cobertura.xml", recursive=True):
        for c in ET.parse(path).getroot().iter("class"):
            name = os.path.basename(c.get("filename").replace("\\", "/"))
            lines, branches = files.setdefault(name, ({}, {}))
            for line in c.iter("line"):
                number, hits = line.get("number"), int(line.get("hits"))
                lines[number] = max(lines.get(number, 0), hits)
                if line.get("branch") == "True":
                    done, total = line.get("condition-coverage").split("(")[1].rstrip(")").split("/")
                    old = branches.get(number, (0, 0))
                    branches[number] = max(old, (int(done), int(total)))
    print("| File | Lines | Branches |\n|---|---|---|")
    hit = total = got = ways = 0
    for name, (lines, branches) in sorted(files.items()):
        h, n = sum(1 for v in lines.values() if v), len(lines)
        b, w = sum(v[0] for v in branches.values()), sum(v[1] for v in branches.values())
        hit, total, got, ways = hit + h, total + n, got + b, ways + w
        print(f"| {name} | {100 * h / n:.1f} % | {100 * b / w:.1f} % |" if w else f"| {name} | {100 * h / n:.1f} % | |")
    print(f"| **All of the core** | **{100 * hit / total:.1f} %** | **{100 * got / ways:.1f} %** |")
    return 0 if 100 * hit / total >= least else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1], float(sys.argv[2]) if len(sys.argv) > 2 else 90))
