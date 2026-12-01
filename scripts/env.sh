#!/usr/bin/env bash
# Source this file: it loads the local .env and exports the connection strings that the
# database tool, the tests and the benchmark runner (and its child processes) read.
# Compose loading .env does not export anything to .NET processes; this script does.
# It never prints the password.

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

if [[ -f "$REPO_ROOT/.env" ]]; then
  set -a
  # shellcheck disable=SC1091
  source "$REPO_ROOT/.env"
  set +a
fi

if [[ -z "${MSSQL_SA_PASSWORD:-}" ]]; then
  echo "error: MSSQL_SA_PASSWORD is not set. Create .env (see docs/RUNNING.md)." >&2
  return 1 2>/dev/null || exit 1
fi

export MSSQL_HOST_PORT="${MSSQL_HOST_PORT:-14433}"
export MSSQL_CPUSET="${MSSQL_CPUSET:-0,1}"
export RUNNER_CPUSET="${RUNNER_CPUSET:-}"

# Lab-only TLS settings: the container uses a self-signed certificate.
_lab_base="Server=127.0.0.1,${MSSQL_HOST_PORT};User Id=sa;Password=${MSSQL_SA_PASSWORD};Encrypt=True;TrustServerCertificate=True"
export BENCHMARK_CONNECTION_STRING="${_lab_base};Database=DapperVsEfBench"
export TEST_CONNECTION_STRING="${_lab_base};Database=DapperVsEfTests"
unset _lab_base
