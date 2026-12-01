#!/usr/bin/env python3
"""Aggregates the BenchmarkDotNet JSON reports of a run directory into report.md.

    scripts/report.py artifacts/runs/<run-id>

Each repetition (run-N) is one independent BenchmarkDotNet execution. The report shows the
mean of every repetition, their average, the ratio against the family baseline (Dapper) and,
where an AdoNet floor exists, the absolute overhead over it. A difference smaller than the
noise is reported as inconclusive instead of naming a winner.
"""
import glob
import json
import os
import statistics
import sys
from collections import defaultdict

BASELINES = ("Dapper", "DapperLoop")
FLOOR = "AdoNet"


def load(run_dir):
    """{(class, parameters): {method: [per-repetition dict]}} plus the repetition count."""
    cases = defaultdict(lambda: defaultdict(list))
    runs = [r for r in glob.glob(os.path.join(run_dir, "run-*")) if os.path.isdir(r)]
    runs.sort(key=lambda p: int(p.rsplit("-", 1)[1]))
    for run in runs:
        for path in glob.glob(os.path.join(run, "*", "results", "*-report-full.json")):
            with open(path, encoding="utf-8") as handle:
                for bench in json.load(handle)["Benchmarks"]:
                    stats = bench.get("Statistics")
                    if not stats:
                        continue
                    memory = bench.get("Memory") or {}
                    ops = memory.get("TotalOperations") or 0
                    cases[(bench["Type"], bench.get("Parameters", ""))][bench["Method"]].append({
                        "mean": stats["Mean"],
                        "median": stats["Median"],
                        "sd": stats["StandardDeviation"],
                        "n": stats["N"],
                        "bytes": memory.get("BytesAllocatedPerOperation"),
                        "gen0": 1000 * memory.get("Gen0Collections", 0) / ops if ops else None,
                    })
    return cases, len(runs)


def summarize(samples):
    means = [s["mean"] for s in samples]
    within = statistics.mean(s["sd"] for s in samples)
    across = statistics.stdev(means) if len(means) > 1 else 0.0
    return {
        "means": means,
        "mean": statistics.mean(means),
        "median": statistics.mean(s["median"] for s in samples),
        # Noise of one variant: the larger of the within-run deviation and the deviation
        # between repetitions.
        "noise": max(within, across),
        "bytes": samples[0]["bytes"],
        "gen0": statistics.mean(s["gen0"] for s in samples) if samples[0]["gen0"] is not None else None,
    }


def unit_for(nanoseconds):
    if nanoseconds >= 1e9:
        return 1e9, "s"
    if nanoseconds >= 1e6:
        return 1e6, "ms"
    return 1e3, "μs"


def fmt_bytes(value):
    if value is None:
        return "n/a"
    if value >= 1024 * 1024:
        return f"{value / 1048576:.2f} MB"
    return f"{value / 1024:.2f} KB"


def verdict(variant, reference):
    """Compares a variant against a reference; inconclusive when the gap is within the noise."""
    diff = variant["mean"] - reference["mean"]
    if abs(diff) < 2 * max(variant["noise"], reference["noise"]):
        return diff, "inconclusive"
    return diff, "slower" if diff > 0 else "faster"


def main():
    run_dir = sys.argv[1].rstrip("/")
    cases, runs = load(run_dir)
    if not cases:
        sys.exit(f"error: no BenchmarkDotNet JSON reports under {run_dir}")

    out = [f"# Benchmark report: {os.path.basename(run_dir)}", ""]
    out += [
        f"Repetitions: {runs}. Times are the mean per operation of each repetition and their average.",
        "",
        "- **Ratio** = variant mean / baseline mean of the same family and parameters. Above 1 means the variant took longer in that scenario.",
        "- **Noise** = the larger of the average within-repetition standard deviation and the standard deviation between repetitions.",
        "- **vs. baseline** and **over AdoNet** are absolute differences. A difference below twice the noise of either side is **inconclusive**: no winner is named.",
        "- **Allocated** is managed memory allocated by the client process per operation; it is not SQL Server memory nor resident memory.",
        "- These are sequential measurements with warm caches. They say nothing about p95 latency or concurrent capacity, and averaging different operations into one winner is not valid.",
        "",
    ]

    by_class = defaultdict(list)
    for (cls, params), methods in cases.items():
        by_class[cls].append((params, methods))

    for cls in sorted(by_class):
        out += [f"## {cls.removesuffix('Benchmarks')}", ""]
        for params, methods in sorted(by_class[cls], key=lambda item: natural(item[0])):
            summaries = {m: summarize(s) for m, s in methods.items()}
            baseline_name = next((b for b in BASELINES if b in summaries), None)
            baseline = summaries.get(baseline_name)
            floor = summaries.get(FLOOR)
            scale, unit = unit_for(max(s["mean"] for s in summaries.values()))

            header = ["Variant"] + [f"Run {i + 1}" for i in range(runs)] + [f"Mean ({unit})", "Noise", "Ratio", "vs. baseline", "Allocated", "Alloc ratio", "Gen0 / 1k ops"]
            if floor:
                header.append("Over AdoNet")
            out += [f"**{params or 'no parameters'}**" + (f" (baseline: {baseline_name})" if baseline_name else ""), ""]
            out += ["| " + " | ".join(header) + " |", "|---|" + "---:|" * (len(header) - 1)]

            for name, s in summaries.items():
                row = [f"**{name}**" if name == baseline_name else name]
                row += [f"{m / scale:.2f}" for m in s["means"]] + [""] * (runs - len(s["means"]))
                row += [f"{s['mean'] / scale:.2f}", f"{s['noise'] / scale:.2f}"]
                if baseline and name != baseline_name:
                    diff, word = verdict(s, baseline)
                    row += [f"{s['mean'] / baseline['mean']:.2f}", f"{diff / scale:+.2f} ({word})"]
                else:
                    row += ["1.00" if baseline else "n/a", "n/a"]
                row.append(fmt_bytes(s["bytes"]))
                row.append(f"{s['bytes'] / baseline['bytes']:.2f}" if baseline and s["bytes"] and baseline["bytes"] else "n/a")
                row.append(f"{s['gen0']:.2f}" if s["gen0"] is not None else "n/a")
                if floor:
                    if name == FLOOR:
                        row.append("floor")
                    else:
                        diff, word = verdict(s, floor)
                        row.append(f"{diff / scale:+.2f}" + (" (inconclusive)" if word == "inconclusive" else ""))
                out.append("| " + " | ".join(row) + " |")

            if "EfSaveChanges" in summaries and "DapperTvp" in summaries:
                ef, tvp = summaries["EfSaveChanges"], summaries["DapperTvp"]
                diff, word = verdict(ef, tvp)
                out += ["", f"Direct comparison EfSaveChanges / DapperTvp: ratio {ef['mean'] / tvp['mean']:.2f}, difference {diff / scale:+.2f} {unit} ({word})."]
            out.append("")

    durations = os.path.join(run_dir, "durations.tsv")
    if os.path.exists(durations):
        with open(durations, encoding="utf-8") as handle:
            rows = [line.rstrip("\n").split("\t") for line in handle][1:]
        total = sum(int(r[2]) for r in rows)
        out += ["## Execution time", "", f"Total benchmark time: {total // 60} min {total % 60} s over {len(rows)} family executions.", ""]
        out += ["| Repetition | Family order |", "|---:|---|"]
        for run in sorted({r[0] for r in rows}, key=int):
            out.append(f"| {run} | " + ", ".join(f"{r[1]} ({r[2]} s)" for r in rows if r[0] == run) + " |")
        out.append("")

    target = os.path.join(run_dir, "report.md")
    with open(target, "w", encoding="utf-8") as handle:
        handle.write("\n".join(out))
    print(f"report written to {target}")


def natural(text):
    """Sorts 'Rows=1000' after 'Rows=100'."""
    import re
    return [int(part) if part.isdigit() else part for part in re.split(r"(\d+)", text)]


if __name__ == "__main__":
    main()
