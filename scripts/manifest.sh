#!/usr/bin/env bash
# Prints the environment manifest of a run as Markdown. Called by scripts/benchmark.sh.
#   scripts/manifest.sh <run-id> <mode> <profile> <runs> "<families>"
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."
# shellcheck disable=SC1091
source scripts/env.sh

RUN_ID="$1"; MODE="$2"; PROFILE="$3"; RUNS="$4"; FAMILIES="$5"
TOOL=tools/DapperVsEf.Database/bin/Release/net10.0/DapperVsEf.Database.dll
CONTAINER="$(docker compose ps -q sqlserver)"

dirty=""
[[ -n "$(git status --porcelain --untracked-files=no)" ]] && dirty=" (with uncommitted changes)"

cat <<EOF
# Run manifest: $RUN_ID

## Run

- Date (UTC): $(date -u +%Y-%m-%dT%H:%M:%SZ)
- Command: \`scripts/benchmark.sh --mode $MODE --profile $PROFILE --runs $RUNS\`
- Mode: $MODE (smoke = one invocation per case, not comparable; full = BenchmarkDotNet default job)
- Repetitions: $RUNS, family order rotated by one position per repetition
- Families, first repetition order: $FAMILIES
- Code: commit \`$(git rev-parse HEAD)\`$dirty

## Measurement

- BenchmarkDotNet default job for reads (automatic pilot, warm-up and iteration counts); writes use InvocationCount=1 and UnrollFactor=1 with the reserved partition restored before every iteration.
- Release build, no debugger, families executed sequentially. Warm state: JIT, EF model, query caches and SQL Server caches are warmed and never flushed between methods.
- Measured boundary: create or acquire and dispose the context or connection, open it from the pool, execute and materialize the full result.
- MemoryDiagnoser reports allocations of the client process only; not SQL Server memory.
- Runner CPU affinity: \`${RUNNER_CPUSET:-not pinned}\`

## Client

- SDK: $(dotnet --version)
- Runtime: $(dotnet --list-runtimes | awk '$1 == "Microsoft.NETCore.App" && $2 ~ /^10\./ {v = $1 " " $2} END {print v}')
- OS: $(. /etc/os-release && echo "$PRETTY_NAME"), kernel $(uname -r), $(uname -m)
- CPU: $(LC_ALL=C lscpu | awk -F': +' '/Model name/ {print $2; exit}'), $(nproc) logical CPUs
- CPU governor: $(cat /sys/devices/system/cpu/cpu0/cpufreq/scaling_governor 2>/dev/null || echo unknown)
- RAM: $(free -g | awk 'NR==2 {print $2}') GiB total
- Docker: $(docker version --format '{{.Server.Version}}'), Compose $(docker compose version --short)

## Packages (resolved)

$(python3 - <<'PY'
import json
for project in ("src/DapperVsEf.Data", "benchmarks/DapperVsEf.Benchmarks"):
    lock = json.load(open(f"{project}/packages.lock.json"))
    for name, info in sorted(next(iter(lock["dependencies"].values())).items()):
        if info["type"] in ("Direct", "CentralTransitive") and not name.startswith("DapperVsEf"):
            print(f"- {project.split('/')[-1]}: {name} {info['resolved']}")
PY
)

## SQL Server container

- Image: \`$(docker inspect --format '{{.Config.Image}}' "$CONTAINER")\`
- CPUs (cpuset): \`$(docker inspect --format '{{.HostConfig.CpusetCpus}}' "$CONTAINER")\`
- Memory limit: $(( $(docker inspect --format '{{.HostConfig.Memory}}' "$CONTAINER") / 1048576 )) MiB
- Runner and container share the host; they are pinned to disjoint CPUs.

$(dotnet "$TOOL" info --target bench | awk '{print "- " $0}')
EOF
