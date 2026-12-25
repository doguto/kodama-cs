#!/usr/bin/env python3
"""results.csv から、ケースごとのグラフ（IL2CPP・Mono）と README 用の tick_latency.svg（IL2CPP）を描く（matplotlib が必要）.

usage: python bench/plot.py
"""
import csv
import pathlib

from plotting.charts import charts, tick_latency_chart

RESULTS = pathlib.Path(__file__).resolve().parent / "results"
BACKENDS = {"il2cpp": "IL2CPP", "mono": "Mono"}


def main() -> None:
    with (RESULTS / "results.csv").open(encoding="utf-8", newline="") as file:
        rows = list(csv.DictReader(file))

    for backend, name in BACKENDS.items():
        directory = RESULTS / "charts" / backend
        directory.mkdir(parents=True, exist_ok=True)
        charts([row for row in rows if row["backend"] == backend], name, str(directory))
    tick_latency_chart([row for row in rows if row["backend"] == "il2cpp"], str(RESULTS / "tick_latency.svg"))


if __name__ == "__main__":
    main()
