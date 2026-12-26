#!/usr/bin/env python3
"""2 つの Player を交互に測り、時間の比（B / A）と 95% 信頼区間を出す（Windows 用）.

A を 1 周に 2 回測り、同じ Player どうしでどれだけ差が出るかも示す.
"""
import argparse
import math
import pathlib
import random
import statistics

from run import Player, add_measurement_arguments

# 自由度 1 から 30 までの t 分布の 97.5% 点
T = [12.706, 4.303, 3.182, 2.776, 2.571, 2.447, 2.365, 2.306, 2.262, 2.228, 2.201, 2.179, 2.160, 2.145, 2.131,
     2.120, 2.110, 2.101, 2.093, 2.086, 2.080, 2.074, 2.069, 2.064, 2.060, 2.056, 2.052, 2.048, 2.045, 2.042]
TIMES = ("ns", "p50", "p99")
EXACT = ("bytes", "delivered", "score")


def ratio(before: list[float], after: list[float]) -> tuple[float, float, float]:
    logs = [math.log(b / a) for a, b in zip(before, after)]
    mean = statistics.mean(logs)
    margin = T[min(len(logs) - 1, len(T)) - 1] * statistics.stdev(logs) / math.sqrt(len(logs))
    return math.exp(mean), math.exp(mean - margin), math.exp(mean + margin)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("a", type=pathlib.Path, help="変更前の Bench.exe")
    parser.add_argument("b", type=pathlib.Path, help="変更後の Bench.exe")
    parser.add_argument("--engine", default="kodama")
    add_measurement_arguments(parser)
    options = parser.parse_args()
    if options.runs < 2:
        parser.error("--runs must be 2 or more")

    before = Player(options.a.resolve(), options.affinity, options.core)
    after = Player(options.b.resolve(), options.affinity, options.core)
    players = {"a": before, "b": after, "again": before}
    samples = {name: {} for name in players}
    unstable = 0
    for run in range(options.runs):
        for name in random.sample(list(players), len(players)):
            values, count = players[name].measure(options.engine)
            unstable += count
            for key, value in values.items():
                samples[name].setdefault(key, []).append(value)
        print(f"{run + 1}/{options.runs}", flush=True)

    print(f"\n{'':28}{'A':>12}{'B':>12}{'B/A':>8}  95% CI")
    noises = []
    for key, a in samples["a"].items():
        _, group, size, metric = key.split(",")
        b = samples["b"].get(key)
        if b is None:
            continue
        name = f"{group} {size} {metric}"
        if metric in EXACT and not math.isclose(statistics.median(a), statistics.median(b), rel_tol=0.02):
            print(f"{name:28}{statistics.median(a):12,.1f}{statistics.median(b):12,.1f}")
        if metric in TIMES:
            center, low, high = ratio(a, b)
            noises.append(abs(ratio(a, samples["again"][key])[0] - 1))
            mark = "" if low <= 1 <= high else " *"
            print(f"{name:28}{statistics.median(a):12,.1f}{statistics.median(b):12,.1f}{center:8.3f}  {low:.3f} - {high:.3f}{mark}")

    noises.sort()
    print(f"\nA/A difference: median {statistics.median(noises):.1%}, p95 {noises[math.ceil(len(noises) * 0.95) - 1]:.1%}")
    print(f"unstable measurements: {unstable}")


if __name__ == "__main__":
    main()
