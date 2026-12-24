#!/usr/bin/env bash
# The NativeAOT demo pair with the compact System.Linq (-p:UseSizeOptimizedLinq=true): builds it and fails when
# generator on takes more bytes or executes more instructions than off, or when no scenario takes fewer bytes: the
# generated code then left every chain to System.Linq; usage: measure-compact.sh <channel> <dir>.
# Needs the nupkg in artifacts, docker and valgrind. The output is compared off against on and not with
# samples/Demo/expected.txt, whose zero-byte rows hold for the speed-optimised System.Linq only.
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: measure-compact.sh <channel> <dir>}
dir=${2:?usage: measure-compact.sh <channel> <dir>}
MSBUILD_EXTRA=-p:UseSizeOptimizedLinq=true AOT_EXPECT='' DEMO_OUT="$dir" \
  scripts/demo-aot.sh "$channel" both demo-compact
cmp "$dir/off/output.txt" "$dir/on/output.txt" ||
  { echo "compact: on differs from off" >&2; diff "$dir/off/output.txt" "$dir/on/output.txt" >&2 || true; exit 1; }
cut -d: -f1 samples/Demo/expected.txt > "$dir/names"
for m in off on; do
  env -i DOTNET_gcConcurrent=0 "$dir/$m/Demo" --measure > /dev/null 2> "$dir/$m/measure.err" ||
    { cat "$dir/$m/measure.err" >&2; echo "compact, generator $m: the demo run failed" >&2; exit 1; }
  for line in 'gcmode concurrent=False server=False' 'context System.Linq.Enumerable.IsSizeOptimized=True'; do
    grep -qx "$line" "$dir/$m/measure.err" ||
      { echo "compact, generator $m: the run did not print: $line" >&2; exit 1; }
  done
  grep -Ev '^(gcmode|context) ' "$dir/$m/measure.err" > "$dir/$m/measure.lines"
  cut -d' ' -f1 "$dir/$m/measure.lines" | cmp - "$dir/names" ||
    { echo "compact, generator $m: scenarios differ from expected.txt" >&2; exit 1; }
done
paste -d' ' "$dir/off/measure.lines" <(cut -d' ' -f2 "$dir/on/measure.lines") > "$dir/bytes"
{
  echo "### $channel: compact System.Linq, static NativeAOT, bytes per call"
  echo
  echo "| scenario | off | gate | on |"
  echo "|---|---|---|---|"
  sed 's/ / | /g; s/^/| /; s/$/ |/' "$dir/bytes"
} | tee -a "${GITHUB_STEP_SUMMARY:-/dev/null}"
awk '$3 != "info" && $4 > $2 { print "FAIL more bytes with the generator on than off: " $0 }
     $4 < $2 { fewer = 1 }
     $1 == "varying-capture-where-select-sum" {
       seen = 1
       if ($2 <= 0 || $4 <= 0)
         print "FAIL positive control: the varying-capture scenario reported no allocation in a run: " $0
     }
     END {
       if (!seen) print "FAIL positive control: the varying-capture scenario was not measured"
       if (!fewer) print "FAIL positive control: no scenario takes fewer bytes with the generator on than off"
     }' "$dir/bytes" > "$dir/fail"
cat "$dir/fail" >&2
[ ! -s "$dir/fail" ]
dotnet run --project tools/Neemle.LinqLite.Tools -c Release -- instr-compact "$channel" \
  "$dir/off/Demo" "$dir/on/Demo"
