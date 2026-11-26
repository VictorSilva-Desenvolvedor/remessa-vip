#!/usr/bin/env python3
"""Cost curve: a linear regression "cost <- stats" and the cards off the curve.

Usage:
  python cost_curve.py data/cards.csv --cost cost --name name --features attack,health,taunt,charge
  python cost_curve.py data/cards.json --cost mana --exclude rarity --threshold 0.75 --json curve.json

Input: a CSV with a header row or a JSON array of objects. One row is one card, unit or item.
Features are numeric columns; keywords are encoded 0/1 (true/false and yes/no are understood too),
a blank feature cell counts as zero. A decimal comma is allowed ("1,5"); the CSV delimiter is a
comma or a semicolon. Columns without variation are skipped: their price cannot be told apart from
the intercept. A feature present on only one row "eats" that row's deviation: the curve will not
flag such a row. Without --features every numeric column except --cost, --name and --exclude is used.

What it prints:
  - the price of each stat in cost units (regression coefficients, like "1 attack ~ 0.5 mana");
  - R^2 - how much of the cost the curve explains (a low R^2 means the price has unmodeled effects);
  - cards off the curve: residual = predicted - actual cost.
    > +threshold - the card gives more than it costs (nerf candidate, or deliberately above the curve);
    < -threshold - the card overpays (buff candidate, or hidden value not in the features).
This is Schreiber's "cost curve" method (Game Balance Concepts, Level 3) automated: the curve finds
outliers, it does not set prices. Exit code: 0 success, 2 input error.
"""

import argparse
import csv
import io
import json
import math
import sys

TRUE_WORDS = {"true", "yes"}
FALSE_WORDS = {"false", "no"}


def to_number(value):
    if isinstance(value, bool):
        return float(value)
    if isinstance(value, (int, float)):
        return float(value) if math.isfinite(value) else None
    text = str(value).strip().lower()
    if text in TRUE_WORDS:
        return 1.0
    if text in FALSE_WORDS:
        return 0.0
    try:
        number = float(text.replace(",", "."))
    except ValueError:
        return None
    return number if math.isfinite(number) else None


def is_blank(value):
    return value is None or str(value).strip() == ""


def read_rows(path):
    try:
        with open(path, encoding="utf-8-sig", newline="") as stream:
            text = stream.read()
    except (OSError, UnicodeDecodeError) as err:
        raise SystemExit(f"error: {path}: {err}")
    if path.lower().endswith(".json"):
        try:
            rows = json.loads(text)
        except ValueError as err:
            raise SystemExit(f"error: {path}: {err}")
        if not isinstance(rows, list) or not all(isinstance(r, dict) for r in rows):
            raise SystemExit(f"error: {path}: expected a JSON array of objects")
        return rows
    first = text.splitlines()[0] if text else ""
    delimiter = ";" if first.count(";") > first.count(",") else ","
    return list(csv.DictReader(io.StringIO(text), delimiter=delimiter))


def solve(matrix, vector):
    """Gaussian elimination with partial pivoting; None if the system is singular."""
    n = len(vector)
    a = [row[:] + [vector[i]] for i, row in enumerate(matrix)]
    tolerance = 1e-10 * max(abs(matrix[i][i]) for i in range(n))  # relative to the data scale
    for col in range(n):
        pivot = max(range(col, n), key=lambda r: abs(a[r][col]))
        if abs(a[pivot][col]) <= tolerance:
            return None
        a[col], a[pivot] = a[pivot], a[col]
        for r in range(n):
            if r != col:
                factor = a[r][col] / a[col][col]
                a[r] = [x - factor * y for x, y in zip(a[r], a[col])]
    return [a[i][n] / a[i][i] for i in range(n)]


def fit(xs, ys):
    """Least squares with an intercept: normal equations (X^T X)b = X^T y."""
    design = [[1.0] + row for row in xs]
    k = len(design[0])
    xtx = [[sum(r[i] * r[j] for r in design) for j in range(k)] for i in range(k)]
    xty = [sum(r[i] * y for r, y in zip(design, ys)) for i in range(k)]
    return solve(xtx, xty)


def pick_features(rows, cost, name, exclude):
    columns = [c for c in rows[0] if c not in {cost, name} | exclude]
    return [c for c in columns if any(not is_blank(r.get(c)) for r in rows)
            and all(is_blank(r.get(c)) or to_number(r.get(c)) is not None for r in rows)]


def constant_columns(rows, features):
    """Columns without variation: indistinguishable from the intercept, they make the system singular."""
    values = {c: {0.0 if is_blank(r.get(c)) else to_number(r.get(c)) for r in rows} for c in features}
    return [c for c in features if len(values[c]) <= 1]


def main(argv=None):
    parser = argparse.ArgumentParser(description="Fit a cost curve and list cards off the curve.")
    parser.add_argument("data", help="CSV with a header row or a JSON array of objects")
    parser.add_argument("--cost", default="cost", help="cost column (default: cost)")
    parser.add_argument("--name", default="name", help="name column (default: name)")
    parser.add_argument("--features", help="comma-separated feature columns (default: all numeric)")
    parser.add_argument("--exclude", default="", help="comma-separated columns to ignore")
    parser.add_argument("--threshold", type=float, default=0.75,
                        help="report cards whose |residual| exceeds this many cost units (default 0.75)")
    parser.add_argument("--json", help="also write coefficients and residuals as JSON")
    args = parser.parse_args(argv)

    rows = read_rows(args.data)
    if not rows:
        raise SystemExit(f"error: {args.data}: no rows")
    if args.cost not in rows[0]:
        raise SystemExit(f"error: no cost column {args.cost!r}; columns: {', '.join(rows[0])}")
    exclude = {c.strip() for c in args.exclude.split(",") if c.strip()}
    if args.features:
        features = [c.strip() for c in args.features.split(",") if c.strip()]
        missing = [c for c in features if c not in rows[0]]
        if missing:
            raise SystemExit(f"error: unknown feature columns: {', '.join(missing)}")
    else:
        features = pick_features(rows, args.cost, args.name, exclude)
    constant = constant_columns(rows, features)
    if constant:
        if args.features:
            raise SystemExit(f"error: columns without variation cannot be priced: {', '.join(constant)}")
        print(f"Skipped columns without variation: {', '.join(constant)}")
        features = [c for c in features if c not in constant]
    if not features:
        raise SystemExit("error: no numeric feature columns found; pass --features")

    names, xs, ys, skipped = [], [], [], 0
    for i, row in enumerate(rows, 1):
        y = to_number(row.get(args.cost))
        # a blank feature cell = "no keyword" (0); a blank cost skips the row
        x = [0.0 if is_blank(row.get(c)) else to_number(row.get(c)) for c in features]
        if y is None or any(v is None for v in x):
            skipped += 1
            continue
        names.append(f"row {i}" if is_blank(row.get(args.name)) else str(row.get(args.name)))
        xs.append(x)
        ys.append(y)
    if len(ys) <= len(features) + 1:
        raise SystemExit(f"error: need more than {len(features) + 1} complete rows, got {len(ys)}")

    coef = fit(xs, ys)
    if coef is None:
        raise SystemExit("error: features are collinear (one is a combination of others); drop one with --exclude")
    # second pass: outliers skew the curve, so it is refitted without them,
    # and then every card is re-scored against it
    first = [coef[0] + sum(b * v for b, v in zip(coef[1:], x)) - y for x, y in zip(xs, ys)]
    inliers = [i for i, r in enumerate(first) if abs(r) <= args.threshold]
    refit = None
    if len(inliers) < len(ys) and len(inliers) > len(features) + 1:
        refit = fit([xs[i] for i in inliers], [ys[i] for i in inliers])
    if refit is not None:
        coef = refit
    predicted = [coef[0] + sum(b * v for b, v in zip(coef[1:], x)) for x in xs]
    residuals = [p - y for p, y in zip(predicted, ys)]
    fit_rows = inliers if refit is not None else range(len(ys))
    fit_y = [ys[i] for i in fit_rows]
    mean_y = sum(fit_y) / len(fit_y)
    ss_tot = sum((y - mean_y) ** 2 for y in fit_y)
    ss_res = sum(residuals[i] ** 2 for i in fit_rows)
    r2 = 1 - ss_res / ss_tot if ss_tot else 1.0
    rmse = math.sqrt(ss_res / len(fit_y))

    print(f"Cost curve: {args.cost} ~ {' + '.join(features)}  (n={len(ys)}, skipped {skipped})")
    if refit is not None:
        print(f"Refit without {len(ys) - len(inliers)} first-pass outliers")
    elif len(inliers) < len(ys):
        print("Refit skipped: without the outliers the curve cannot be fitted (too few rows or a feature "
              "present only on outliers); the first pass is shown")
    print(f"R^2 = {r2:.3f}, RMSE = {rmse:.2f} cost units (on the rows the curve was fitted to)")
    print(f"{'intercept':<24} {coef[0]:+.3f}")
    for feature, value in zip(features, coef[1:]):
        print(f"{feature:<24} {value:+.3f} per unit")
    off = sorted(((r, n, y, p) for r, n, y, p in zip(residuals, names, ys, predicted)
                  if abs(r) > args.threshold), reverse=True)
    print(f"\nOff the curve (|predicted - actual| > {args.threshold}):")
    if not off:
        print("  none")
    for r, name, y, p in off:
        verdict = "gives more than it costs" if r > 0 else "overpays"
        print(f"  {name:<28} actual {y:g}, curve {p:.2f}, {r:+.2f}  {verdict}")
    if args.json:
        result = {"features": features, "intercept": coef[0], "coefficients": dict(zip(features, coef[1:])),
                  "r2": r2, "rmse": rmse,
                  "items": [{"name": n, "actual": y, "predicted": p, "residual": r}
                            for n, y, p, r in zip(names, ys, predicted, residuals)]}
        try:
            with open(args.json, "w", encoding="utf-8") as stream:
                json.dump(result, stream, ensure_ascii=False, indent=1)
        except OSError as err:
            raise SystemExit(f"error: {args.json}: {err}")
    return 0


if __name__ == "__main__":
    for stream in (sys.stdout, sys.stderr):
        if isinstance(stream, io.TextIOWrapper):
            stream.reconfigure(errors="backslashreplace")
    try:
        sys.exit(main())
    except SystemExit as exit_:
        if isinstance(exit_.code, str):
            print(exit_.code, file=sys.stderr)
            sys.exit(2)
        raise
