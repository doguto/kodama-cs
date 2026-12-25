#!/usr/bin/env python3
"""IL2CPP の Player から、kodama の実行系の x64 命令数を関数ごとに数える（Windows 用）.

  python bench/run.py <Unity.exe のパス> kodama
  python bench/instructions.py --save before.csv
  （コードを変えて、もう一度ビルドしたあと）
  python bench/instructions.py --compare before.csv

数えるのは関数に含まれる命令の数で、実行される回数は数えない. インライン化された関数は、呼び出し元の数に入る.
dumpbin が要るので、Visual Studio の x64 Native Tools Command Prompt から実行する. 関数名は GameAssembly.pdb から取る.
"""
import argparse
import collections
import csv
import pathlib
import re
import subprocess

ROOT = pathlib.Path(__file__).resolve().parent
RUNTIME = ROOT.parent / "Packages" / "com.doguto.kodama" / "Runtime"
# tick の間に動くもの
FOLDERS = ["Tree", "Builtin", "Component", "Blackboard", "Script/Evaluation"]

LABEL = re.compile(r"^(\S.*):$")
INSTRUCTION = re.compile(r"^\s+[0-9A-F]{8,16}: ([a-z]\w*)")
# 例: Strand_Tick_m0123…（40 桁のハッシュ）. ジェネリックな型は Read_1_Evaluate_m…_gshared
METHOD = re.compile(r"^(\w+?)_m[0-9A-F]{40}(\w*)$")


def count(lines, types: set[str]) -> collections.Counter:
    counts = collections.Counter()
    name = None
    for line in lines:
        if label := LABEL.match(line):
            method = METHOD.match(label[1])
            is_kodama = method and any(method[1].startswith((f"{type_}_", f"{type_}_1_")) for type_ in types)
            name = method[1] + method[2] if is_kodama else None
        elif name and (instruction := INSTRUCTION.match(line)) and instruction[1] not in ("int", "nop"):
            counts[name] += 1
    return counts


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("dll", nargs="?", default=str(ROOT / "Build" / "il2cpp" / "GameAssembly.dll"))
    parser.add_argument("--save", help="結果を書く CSV")
    parser.add_argument("--compare", help="前に --save した CSV と比べる")
    options = parser.parse_args()

    types = {path.stem for folder in FOLDERS for path in (RUNTIME / folder).rglob("*.cs")}
    # Port.cs の中の型
    types |= {"In", "Out"}
    process = subprocess.Popen(
        ["dumpbin", "/nologo", "/disasm:nobytes", options.dll], stdout=subprocess.PIPE, text=True, errors="replace")
    counts = count(process.stdout, types)
    if process.wait() != 0:
        raise SystemExit("dumpbin failed")
    if not counts:
        raise SystemExit("no kodama functions found. is GameAssembly.pdb available?")

    if options.save:
        with open(options.save, "w", encoding="utf-8", newline="") as file:
            csv.writer(file).writerows(sorted(counts.items()))

    before = {}
    if options.compare:
        with open(options.compare, encoding="utf-8", newline="") as file:
            before = {name: int(value) for name, value in csv.reader(file)}
    for name in sorted(before.keys() | counts.keys(), key=lambda name: (-counts[name], name)):
        if not options.compare:
            print(f"{counts[name]:6}  {name}")
        elif before.get(name, 0) != counts[name]:
            print(f"{before.get(name, 0):6} -> {counts[name]:6}  {name}")


if __name__ == "__main__":
    main()
