#!/usr/bin/env bash
# Prints the CI SDK matrix as JSON: the 10 LTS floor and the latest released channel of the dotnet releases index.
set -euo pipefail
index=https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json
latest=$(curl -fsSL --retry 3 "$index" | jq -r '[."releases-index"[]
  | select(."support-phase" == "active" or ."support-phase" == "maintenance")
  | ."channel-version"] | sort_by(split(".") | map(tonumber)) | last')
[[ $latest =~ ^[0-9]+\.[0-9]+$ ]] || { echo "no released channel in the releases index" >&2; exit 1; }
jq -cn --arg latest "$latest" '["10.0", $latest] | unique | map(. + ".x")'
