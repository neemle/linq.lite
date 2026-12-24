#!/usr/bin/env bash
# Builds samples/Stack from the packed Neemle.LinqLite with the generator off and on, in JIT and static NativeAOT, and
# compares the stack of every row on this machine; usage: measure-stack.sh <channel> <empty dir>. No figure is stored:
# off and on are built and read here, and a row that takes more stack with the generator on fails the script.
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: measure-stack.sh <channel> <empty dir>}
out=${2:?usage: measure-stack.sh <channel> <empty dir>}
scripts/consumer.sh samples/Stack Stack off false "$out/jit/off"
scripts/consumer.sh samples/Stack Stack on true "$out/jit/on"
AOT_PROJECT=samples/Stack AOT_BIN=Stack AOT_EXPECT='' DEMO_OUT="$out/aot" \
  scripts/demo-aot.sh "$channel" both stack-aot
dotnet run --project tools/Neemle.LinqLite.Tools -c Release -- stack-compare "$(uname -m), $channel" \
  "$out/jit/off/bin/Stack.dll" "$out/jit/on/bin/Stack.dll" "$out/aot/off/Stack" "$out/aot/on/Stack"
