#!/usr/bin/env python3
"""results.csv の IL2CPP の結果から、ケースごとのグラフと README 用の tick_latency.svg を描く（matplotlib が必要）.

usage: python bench/plot.py
"""
import csv
import pathlib

from plotting.charts import charts, tick_latency_chart

RESULTS = pathlib.Path(__file__).resolve().parent / "results"


def main() -> None:
    with (RESULTS / "results.csv").open(encoding="utf-8", newline="") as file:
        rows = [row for row in csv.DictReader(file) if row["backend"] == "il2cpp"]

    (RESULTS / "charts").mkdir(exist_ok=True)
    charts(rows, str(RESULTS / "charts"))
    tick_latency_chart(rows, str(RESULTS / "tick_latency.svg"))


if __name__ == "__main__":
    main()
