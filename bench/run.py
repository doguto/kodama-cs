#!/usr/bin/env python3
"""ベンチの Player を Mono と IL2CPP でビルドし、エンジンごとに別のプロセスで測る（Windows 用）.

結果は bench/results/results.csv と、集計した bench/results/summary.md に書く.
"""
import argparse
import ctypes
import csv
import pathlib
import statistics
import subprocess

ROOT = pathlib.Path(__file__).resolve().parent
RESULTS = ROOT / "results"
BACKENDS = {"mono": "Mono2x", "il2cpp": "IL2CPP"}
# プロセスごとのメモリの配置で 1 割ほど変わるので、起動し直して測り、中央値を取る
PROCESSES = 3
TABLES = {
    "時間（ns）": lambda metric: metric not in ("bytes", "delivered", "score"),
    "GC の確保（byte）": lambda metric: metric == "bytes",
    "配達した数・得点": lambda metric: metric in ("delivered", "score"),
}
FIELDS = ["backend", "engine", "group", "n", "metric", "value"]


def player_path(backend: str) -> pathlib.Path:
    return ROOT / "Build" / backend / "Bench.exe"


def build(unity: str, backend: str) -> None:
    player = player_path(backend)
    player.parent.mkdir(parents=True, exist_ok=True)
    log = ROOT / "Build" / f"{backend}.log"
    result = subprocess.run(
        [unity, "-batchmode", "-quit", "-projectPath", str(ROOT), "-executeMethod", "Bench.Editor.BenchBuild.Build",
         "-bench-backend", BACKENDS[backend], "-bench-output", str(player), "-logFile", str(log)])
    if result.returncode != 0:
        raise SystemExit(f"build failed: {log}")


def run_player(backend: str, affinity: int, *arguments: str) -> list[str]:
    player = player_path(backend)
    output = player.parent / "output.csv"
    output.unlink(missing_ok=True)
    log = player.parent / "player.log"
    process = subprocess.Popen(
        [str(player), "-batchmode", "-nographics", "-logFile", str(log), "-output", str(output), *arguments],
        stdout=subprocess.DEVNULL, creationflags=subprocess.HIGH_PRIORITY_CLASS)
    if affinity and not ctypes.windll.kernel32.SetProcessAffinityMask(ctypes.c_void_p(int(process._handle)), ctypes.c_size_t(affinity)):
        raise SystemExit("cannot set the affinity")
    if process.wait(timeout=1200) != 0:
        raise SystemExit(f"player failed: {log}")
    return output.read_text(encoding="utf-8").splitlines()


def write_summary(rows: list[dict]) -> None:
    values = {(row["backend"], row["group"], int(row["n"]), row["metric"], row["engine"]): float(row["value"]) for row in rows}
    engines = sorted({row["engine"] for row in rows}, key=lambda name: (not name.startswith("kodama"), name))
    lines = []
    for backend in BACKENDS:
        for title, is_shown in TABLES.items():
            keys = [key for key in dict.fromkeys(key[:4] for key in values) if key[0] == backend and is_shown(key[3])]
            if not keys:
                continue
            lines += [f"## {backend}: {title}", "", f"| ケース | n | 指標 | {' | '.join(engines)} |", "| --- | ---: | --- |" + " ---: |" * len(engines)]
            for key in keys:
                cells = [values.get((*key, engine)) for engine in engines]
                lines.append(f"| {key[1]} | {key[2]} | {key[3]} | {' | '.join('-' if cell is None else f'{cell:,.1f}' for cell in cells)} |")
            lines.append("")
    (RESULTS / "summary.md").write_text("\n".join(lines), encoding="utf-8", newline="\n")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("unity", help="Unity.exe のパス")
    parser.add_argument("engines", nargs="*", help="測り直すエンジン. 省略するとすべて")
    parser.add_argument("--no-build", action="store_true", help="前にビルドした Player を使う")
    parser.add_argument("--affinity", type=lambda text: int(text, 0), default=0, help="使う論理コアのマスク. P コアと E コアが混ざる CPU では P コアだけにする")
    options = parser.parse_args()

    if not options.no_build:
        for backend in BACKENDS:
            build(options.unity, backend)

    RESULTS.mkdir(exist_ok=True)
    path = RESULTS / "results.csv"
    rows = []
    if options.engines and path.exists():
        with path.open(encoding="utf-8", newline="") as file:
            rows = [row for row in csv.DictReader(file) if row["engine"] not in options.engines]

    for backend in BACKENDS:
        for engine in options.engines or run_player(backend, options.affinity):
            print(backend, engine, flush=True)
            samples = {}
            for _ in range(PROCESSES):
                for line in run_player(backend, options.affinity, "-engine", engine):
                    key, value = line.rsplit(",", 1)
                    samples.setdefault(key, []).append(float(value))
            rows += [dict(zip(FIELDS, [backend, *key.split(","), statistics.median(values)])) for key, values in samples.items()]

    with path.open("w", encoding="utf-8", newline="") as file:
        writer = csv.DictWriter(file, FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)
    write_summary(rows)


if __name__ == "__main__":
    main()
