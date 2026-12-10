#!/usr/bin/env bash
# Writes global.json for an SDK channel such as 10.0.x or 11.0.x.
set -euo pipefail
channel=${1:?usage: use-sdk.sh <channel>}
cd "$(dirname "$0")/.."
printf '{"sdk":{"version":"%s","rollForward":"latestFeature"}}\n' "${channel/x/0}" > global.json
dotnet --version
