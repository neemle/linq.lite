#!/usr/bin/env bash
# What call sites that are never called cost at start-up: startup.sh <channel> <jit|aot> <label> <absolute dir>.
# Builds tests/Startup with 1, 10 and 100 sites, generator off and on, and with the statics of the sites alone, then
# counts them. Needs the nupkg in artifacts and valgrind; aot needs docker too.
set -euo pipefail
cd "$(dirname "$0")/.."
usage='usage: startup.sh <channel> <jit|aot> <label> <absolute dir>'
channel=${1:?$usage}
kind=${2:?$usage}
label=${3:?$usage}
dir=${4:?$usage}
tools=tools/Neemle.LinqLite.Tools
build() {
  local program=$1 mode=$2 enabled=false
  [ "$mode" = off ] || enabled=true
  if [ "$kind" = aot ]; then
    MSBUILD_EXTRA="-p:StartupProgram=$program" AOT_PROJECT=tests/Startup AOT_BIN=Startup AOT_EXPECT='' \
      DEMO_OUT="$dir/$program" scripts/demo-aot.sh "$channel" "$mode" startup-aot
  else
    scripts/consumer.sh tests/Startup Startup "$program-$mode" "$enabled" "$dir/$program/$mode" \
      "-p:StartupProgram=$program"
  fi
}
dotnet run --project "$tools" -c Release -- startup-sources
for sites in 1 10 100; do
  build "Chains-$sites" off
  build "Chains-$sites" on
  build "Statics-$sites" off
done
dotnet run --project "$tools" -c Release -- startup-compare "$label" "$kind" "$dir"
