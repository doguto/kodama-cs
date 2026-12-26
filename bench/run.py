#!/usr/bin/env python3
"""ベンチの Player を Mono と IL2CPP で、エンジンごとに別のプロセスで測る（Windows 用）. 普段は bench.sh から使う.

結果は bench/results/results.csv と、集計した bench/results/summary.md に書く.
"""
import argparse
import ctypes
import csv
import pathlib
import random
import shutil
import statistics
import subprocess

import numpy

ROOT = pathlib.Path(__file__).resolve().parent
RESULTS = ROOT / "results"
BACKENDS = {"mono": "Mono2x", "il2cpp": "IL2CPP"}
TABLES = {
    "時間（ns）": lambda metric: metric not in ("bytes", "delivered", "score"),
    "GC の確保（byte）": lambda metric: metric == "bytes",
    "配達した数・得点": lambda metric: metric in ("delivered", "score"),
}
FIELDS = ["backend", "engine", "group", "n", "metric", "value"]
PERCENTILES = {"p50": 0.5, "p99": 0.99}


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


class Player:
    def __init__(self, path: pathlib.Path, affinity: int, core: int | None) -> None:
        self.path = path
        self.affinity = affinity
        self.core = [] if core is None else ["-core", str(core)]
        self.reference, *self.engines = self._run()

    # 計測ごとの値と、外乱が収まらないまま採用した計測の数を返す
    def measure(self, engine: str, samples: pathlib.Path | None = None) -> tuple[dict[str, float], int]:
        arguments = []
        if samples:
            samples.mkdir(parents=True)
            arguments = ["-samples", str(samples)]
        values = {}
        for line in self._run("-engine", engine, "-reference", self.reference, *arguments):
            key, value = line.rsplit(",", 1)
            values[key] = float(value)
        return values, int(values.pop(f"{engine},environment,1,unstable"))

    def _run(self, *arguments: str) -> list[str]:
        output = ROOT / "Build" / "output.csv"
        output.unlink(missing_ok=True)
        log = ROOT / "Build" / "player.log"
        process = subprocess.Popen(
            [str(self.path), "-batchmode", "-nographics", "-logFile", str(log), "-output", str(output), *self.core, *arguments],
            stdout=subprocess.DEVNULL, creationflags=subprocess.HIGH_PRIORITY_CLASS)
        try:
            if self.affinity and not ctypes.windll.kernel32.SetProcessAffinityMask(
                    ctypes.c_void_p(int(process._handle)), ctypes.c_size_t(self.affinity)):
                raise SystemExit("cannot set the affinity")
            if process.wait(timeout=1200) != 0:
                raise SystemExit(f"player failed: {log}")
        finally:
            if process.poll() is None:
                process.kill()
        return output.read_text(encoding="utf-8").splitlines()


# 同じ tick を全回から集め、上下 1/4 を除いた平均をその tick の時間とする.
# 割り込みは毎回違う tick に入るので除かれ、時計の刻みは平均でならされる
def percentiles(directory: pathlib.Path, engine: str) -> dict[str, float]:
    values = {}
    for name in {path.name for path in directory.glob("*/*")}:
        runs = numpy.sort([numpy.fromfile(path, numpy.float32) for path in directory.glob(f"*/{name}")], axis=0)
        trimmed = len(runs) // 4
        ticks = numpy.sort(runs[trimmed:len(runs) - trimmed].mean(axis=0, dtype=numpy.float64))
        for metric, fraction in PERCENTILES.items():
            values[f"{engine},{name.replace('-', ',')},{metric}"] = round(float(ticks[int(len(ticks) * fraction)]), 2)
    return values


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


def add_measurement_arguments(parser: argparse.ArgumentParser) -> None:
    parser.add_argument("--runs", type=int, default=10, help="Player を起動し直して測る回数")
    parser.add_argument("--affinity", type=lambda text: int(text, 0), default=0, help="Player が使う論理コアのマスク. P コアと E コアが混ざる CPU では P コアだけにする")
    parser.add_argument("--core", type=int, help="計測するスレッドを固定する論理コアの番号")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("engines", nargs="*", help="測り直すエンジン. 省略するとすべて")
    parser.add_argument("--build", metavar="UNITY", help="Unity.exe のパス. Player をビルドするだけで、計測しない")
    add_measurement_arguments(parser)
    options = parser.parse_args()

    if options.build:
        for backend in BACKENDS:
            build(options.build, backend)
        return

    RESULTS.mkdir(exist_ok=True)
    path = RESULTS / "results.csv"
    rows = []
    if options.engines and path.exists():
        with path.open(encoding="utf-8", newline="") as file:
            rows = [row for row in csv.DictReader(file) if row["engine"] not in options.engines]

    players = {backend: Player(player_path(backend), options.affinity, options.core) for backend in BACKENDS}
    targets = [(backend, engine) for backend, player in players.items() for engine in options.engines or player.engines]
    samples = {target: {} for target in targets}
    unstable = 0
    directory = ROOT / "Build" / "samples"
    shutil.rmtree(directory, ignore_errors=True)
    # 数秒から数分続く外乱が 1 つのエンジンに偏らないよう、1 回ずつ順番を変えて回す
    with (ROOT / "Build" / "samples.csv").open("w", encoding="utf-8", newline="") as file:
        writer = csv.writer(file, lineterminator="\n")
        writer.writerow(["run", *FIELDS])
        for run in range(options.runs):
            for backend, engine in random.sample(targets, len(targets)):
                print(f"{run + 1}/{options.runs}", backend, engine, flush=True)
                values, count = players[backend].measure(engine, directory / backend / engine / str(run))
                unstable += count
                for key, value in values.items():
                    samples[backend, engine].setdefault(key, []).append(value)
                    writer.writerow([run, backend, *key.split(","), value])
                file.flush()
    print("unstable measurements:", unstable)
    for (backend, engine), values in samples.items():
        results = {key: statistics.median(value) for key, value in values.items()} | percentiles(directory / backend / engine, engine)
        rows += [dict(zip(FIELDS, [backend, *key.split(","), value])) for key, value in results.items()]
    shutil.rmtree(directory)

    with path.open("w", encoding="utf-8", newline="") as file:
        writer = csv.DictWriter(file, FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)
    write_summary(rows)


if __name__ == "__main__":
    main()
