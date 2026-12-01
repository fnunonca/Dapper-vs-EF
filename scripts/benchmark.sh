#!/usr/bin/env bash
# Prepares the lab and runs the benchmark families sequentially.
#
#   scripts/benchmark.sh [--mode smoke|full] [--profile smoke|standard|large] [--runs N]
#                        [--families "A B ..."] [--run-id ID] [--reset] [--skip-tests]
#
# --mode smoke   every case runs once: validates execution, never use it for conclusions.
# --mode full    BenchmarkDotNet calibration; repeat with --runs 3 for a publishable result.
# --reset        allows dropping and recreating the lab databases when their state differs.
#
# Each run rotates the family order, so a drift over time shows up as a difference between
# runs instead of always penalizing the same families. Any functional failure stops the script.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."
# shellcheck disable=SC1091
source scripts/env.sh

ALL_FAMILIES=(ProductByIdDto ProductByIdEntity ProductsByName ProductsByIds ProductPage VolumeDto VolumeEntity
  IdenticalSql OrderWithItems InsertSingle InsertBatch UpdateSingle UpdateSet DeleteSet)

MODE=smoke
PROFILE=smoke
RUNS=1
RUN_ID="$(date -u +%Y%m%dT%H%M%SZ)"
RESET=()
SKIP_TESTS=0
FAMILIES=("${ALL_FAMILIES[@]}")

while [[ $# -gt 0 ]]; do
  case "$1" in
    --mode) MODE="$2"; shift 2 ;;
    --profile) PROFILE="$2"; shift 2 ;;
    --runs) RUNS="$2"; shift 2 ;;
    --families) read -r -a FAMILIES <<< "$2"; shift 2 ;;
    --run-id) RUN_ID="$2"; shift 2 ;;
    --reset) RESET=(--reset); shift ;;
    --skip-tests) SKIP_TESTS=1; shift ;;
    *) echo "error: unknown option $1" >&2; exit 64 ;;
  esac
done

case "$MODE" in smoke|full) ;; *) echo "error: --mode must be smoke or full" >&2; exit 64 ;; esac

OUT="artifacts/runs/$RUN_ID"
TOOL=tools/DapperVsEf.Database/bin/Release/net10.0/DapperVsEf.Database.dll
RUNNER=benchmarks/DapperVsEf.Benchmarks/bin/Release/net10.0/DapperVsEf.Benchmarks.dll
mkdir -p "$OUT"

# Keeps the runner off the CPUs reserved for the SQL Server container.
pinned() {
  if [[ -n "$RUNNER_CPUSET" ]] && command -v taskset > /dev/null; then
    taskset -c "$RUNNER_CPUSET" "$@"
  else
    "$@"
  fi
}

echo "== infrastructure"
docker compose up -d --wait

echo "== build"
dotnet restore DapperVsEf.slnx --locked-mode
dotnet build DapperVsEf.slnx -c Release --no-restore --nologo -v quiet

if [[ "$SKIP_TESTS" -eq 0 ]]; then
  echo "== equivalence tests"
  dotnet "$TOOL" prepare --target tests --profile smoke "${RESET[@]}"
  dotnet test DapperVsEf.slnx -c Release --no-build --nologo
fi

echo "== dataset"
dotnet "$TOOL" prepare --target bench --profile "$PROFILE" "${RESET[@]}"

scripts/manifest.sh "$RUN_ID" "$MODE" "$PROFILE" "$RUNS" "${FAMILIES[*]}" > "$OUT/manifest.md"

printf 'run\tfamily\tseconds\n' > "$OUT/durations.tsv"
count=${#FAMILIES[@]}

for ((run = 1; run <= RUNS; run++)); do
  for ((i = 0; i < count; i++)); do
    family="${FAMILIES[$(((i + run - 1) % count))]}"
    echo "== run $run/$RUNS: $family"
    started=$SECONDS
    BENCH_MODE="$MODE" pinned dotnet "$RUNNER" --filter "*${family}*" --artifacts "$OUT/run-$run/$family" > "$OUT/run-$run-$family.log" 2>&1 \
      || { echo "error: $family failed; see $OUT/run-$run-$family.log" >&2; tail -n 25 "$OUT/run-$run-$family.log" >&2; exit 1; }
    printf '%s\t%s\t%s\n' "$run" "$family" "$((SECONDS - started))" >> "$OUT/durations.tsv"
  done

  # Write benchmarks must leave the dataset exactly as prepared.
  dotnet "$TOOL" verify --target bench
done

echo "== diagnostics"
pinned dotnet "$RUNNER" diagnose --out "$OUT"
dotnet "$TOOL" verify --target bench

echo "== report"
python3 scripts/report.py "$OUT"

echo "== done: $OUT"
