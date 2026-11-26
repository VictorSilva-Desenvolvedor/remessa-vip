#!/usr/bin/env python3
"""Summarizes simulation or playtest logs (JSONL) into design metrics.

Usage:
  python design_metrics.py runs.jsonl --rate win --num turns --by pick --by pick,opp_pick \
      --meta sim=v3 --meta seeds=1-5000 --out metrics/before.json

Input: one JSONL line = one match, run or session. The project chooses the fields.
  --rate FIELD  rate: true/false or 1/0 values (for example win, completed, finished_tutorial)
  --num FIELD   number: median, quartiles, p10/p90 (for example turns, duration_s, attempts, gold)
  --by FIELDS   slice by one field or a comma-separated pair (pick, level, character;
                pick,opp_pick - the matchup matrix)
  --meta K=V    run conditions: simulator version, bots, seed range. metrics_compare.py
                warns if they differ between the baseline and the re-measurement.
  --min-n N     groups smaller than N are flagged low_n (default 30)

Output: JSON for metrics_compare.py. Metric keys:
  rate:win, rate:win@pick=Aggro, num:turns@pick=Aggro,opp_pick=Control, rate:completed@level=1-3,
  spread:win@pick - the difference between the best and the worst group by rate.
Rates come with a 95% Wilson confidence interval. Exit code: 0 success, 2 input error.
"""

import argparse
import io
import json
import math
import sys

Z95 = 1.959964


def wilson(k, n, z=Z95):
    if n == 0:
        return [0.0, 1.0]
    p = k / n
    denom = 1 + z * z / n
    center = (p + z * z / (2 * n)) / denom
    half = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / denom
    return [max(0.0, center - half), min(1.0, center + half)]


def percentile(sorted_values, q):
    """Linear interpolation, like numpy.percentile by default."""
    if not sorted_values:
        return None
    pos = (len(sorted_values) - 1) * q
    lo = math.floor(pos)
    hi = math.ceil(pos)
    return sorted_values[lo] + (sorted_values[hi] - sorted_values[lo]) * (pos - lo)


def as_rate(value):
    if isinstance(value, bool):
        return int(value)
    if isinstance(value, (int, float)) and value in (0, 1):
        return int(value)
    return None


def as_num(value):
    if isinstance(value, bool) or not isinstance(value, (int, float)):
        return None
    return value if math.isfinite(value) else None


def read_records(path):
    """Reads UTF-8 (with or without BOM). UTF-16 from `>` in Windows PowerShell 5 is an input error."""
    records = []
    if path == "-":
        stream = io.TextIOWrapper(sys.stdin.buffer, encoding="utf-8-sig")
    else:
        stream = open(path, encoding="utf-8-sig")
    with stream:
        try:
            lines = list(stream)
        except UnicodeDecodeError as err:
            raise SystemExit(f"error: {path}: not UTF-8 ({err.reason}); re-save the file as UTF-8")
    for line_no, line in enumerate(lines, 1):
        line = line.strip()
        if not line:
            continue
        try:
            record = json.loads(line)
        except json.JSONDecodeError as err:
            raise SystemExit(f"error: {path}:{line_no}: invalid JSON: {err}")
        if not isinstance(record, dict):
            raise SystemExit(f"error: {path}:{line_no}: expected a JSON object")
        records.append(record)
    return records


def group_key(record, fields):
    parts = []
    for field in fields:
        if field not in record:
            return None
        value = record[field]
        parts.append(f"{field}={value if isinstance(value, str) else json.dumps(value)}")
    return ",".join(parts)


def rate_metric(values, min_n):
    n = len(values)
    k = sum(values)
    return {
        "kind": "rate",
        "n": n,
        "k": k,
        "value": k / n if n else None,
        "ci95": wilson(k, n),
        "low_n": n < min_n,
    }


def num_metric(values, min_n):
    values = sorted(values)
    n = len(values)
    return {
        "kind": "num",
        "n": n,
        "mean": sum(values) / n if n else None,
        "median": percentile(values, 0.5),
        "q1": percentile(values, 0.25),
        "q3": percentile(values, 0.75),
        "p10": percentile(values, 0.10),
        "p90": percentile(values, 0.90),
        "min": values[0] if values else None,
        "max": values[-1] if values else None,
        "low_n": n < min_n,
        "values": values,
    }


def collect(records, field, convert, groupings):
    """Returns all values of the field and {slice index: {group key: [values]}}."""
    overall = []
    grouped = {i: {} for i in range(len(groupings))}
    for record in records:
        value = convert(record.get(field))
        if value is None:
            continue
        overall.append(value)
        for i, fields in enumerate(groupings):
            key = group_key(record, fields)
            if key is not None:
                grouped[i].setdefault(key, []).append(value)
    return overall, grouped


def spread_metric(groups, min_n):
    """Rate difference between the best and the worst group; low_n groups are ignored."""
    rates = {key: rate_metric(values, min_n) for key, values in groups.items()}
    rates = {key: m for key, m in rates.items() if not m["low_n"]}
    if len(rates) < 2:
        return None
    best = max(rates, key=lambda key: rates[key]["value"])
    worst = min(rates, key=lambda key: rates[key]["value"])
    return {
        "kind": "spread",
        "value": rates[best]["value"] - rates[worst]["value"],
        "max_group": best,
        "min_group": worst,
        "groups": len(rates),
    }


def build_metrics(records, rates, nums, groupings, min_n):
    metrics = {}
    for field in rates:
        overall, grouped = collect(records, field, as_rate, groupings)
        metrics[f"rate:{field}"] = rate_metric(overall, min_n)
        for i, fields in enumerate(groupings):
            for key, values in sorted(grouped[i].items()):
                metrics[f"rate:{field}@{key}"] = rate_metric(values, min_n)
            spread = spread_metric(grouped[i], min_n)
            if spread:
                metrics[f"spread:{field}@{','.join(fields)}"] = spread
    for field in nums:
        overall, grouped = collect(records, field, as_num, groupings)
        metrics[f"num:{field}"] = num_metric(overall, min_n)
        for i in range(len(groupings)):
            for key, values in sorted(grouped[i].items()):
                metrics[f"num:{field}@{key}"] = num_metric(values, min_n)
    return metrics


def parse_meta(items):
    meta = {}
    for item in items:
        key, sep, value = item.partition("=")
        if not sep or not key:
            raise SystemExit(f"error: --meta expects KEY=VALUE, got {item!r}")
        meta[key] = value
    return meta


def main(argv=None):
    parser = argparse.ArgumentParser(description="Aggregate JSONL game runs into design metrics.")
    parser.add_argument("runs", help="JSONL file, one match/run/session per line; '-' for stdin")
    parser.add_argument("--rate", action="append", default=[], help="boolean field to report as a rate")
    parser.add_argument("--num", action="append", default=[], help="numeric field to summarize")
    parser.add_argument("--by", action="append", default=[], help="group by FIELD or FIELD,FIELD")
    parser.add_argument("--meta", action="append", default=[], help="run conditions as KEY=VALUE")
    parser.add_argument("--min-n", type=int, default=30, help="flag groups smaller than this")
    parser.add_argument("--out", help="write JSON here instead of stdout")
    args = parser.parse_args(argv)
    if not args.rate and not args.num:
        parser.error("pass at least one --rate or --num field")

    groupings = [[f.strip() for f in spec.split(",") if f.strip()] for spec in args.by]
    if not all(groupings):
        parser.error("--by expects FIELD or FIELD,FIELD")
    records = read_records(args.runs)
    if not records:
        raise SystemExit(f"error: {args.runs}: no records")
    result = {
        "tool": "design_metrics",
        "format": 1,
        "source": args.runs,
        "records": len(records),
        "meta": parse_meta(args.meta),
        "metrics": build_metrics(records, args.rate, args.num, groupings, args.min_n),
    }
    if args.out:
        with open(args.out, "w", encoding="utf-8") as out:
            out.write(json.dumps(result, ensure_ascii=False, indent=1) + "\n")
    else:
        # ASCII escaping: output to a Windows console (cp1251/cp1252) does not crash on any group name
        print(json.dumps(result, indent=1))
    for key, metric in result["metrics"].items():
        if metric["kind"] in ("rate", "num") and metric["n"] == 0:
            print(f"warning: {key}: no values (field missing or wrong type)", file=sys.stderr)


if __name__ == "__main__":
    if isinstance(sys.stderr, io.TextIOWrapper):
        sys.stderr.reconfigure(errors="backslashreplace")
    try:
        main()
    except OSError as err:
        print(f"error: {err}", file=sys.stderr)
        sys.exit(2)
    except SystemExit as exit_:
        if isinstance(exit_.code, str):
            print(exit_.code, file=sys.stderr)
            sys.exit(2)
        raise
