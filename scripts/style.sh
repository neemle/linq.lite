#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet format LinqLite.slnx --verify-no-changes
