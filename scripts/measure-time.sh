#!/usr/bin/env bash
# Times every demo scenario, generator off and on, JIT and static NativeAOT, median of alternating passes, repeats a failing scenario once and gates on at most off times the tolerance; usage: measure-time.sh <channel>; env TIME_MS, TIME_PASSES, TIME_TOLERANCE, TIME_RUNTIMES.
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: measure-time.sh <channel>}
tolerance=${TIME_TOLERANCE:-1.10} passes=${TIME_PASSES:-5} ms=${TIME_MS:-100} runtimes=${TIME_RUNTIMES:-jit aot}
export LC_ALL=C
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
failing="\$2 != \"info\" && \$1 !~ /^empty-/ && (\$4 > \$3 * t || \$6 > \$5 * t)"
case " $runtimes " in *" aot "*) DEMO_OUT=$work/aot scripts/demo-aot.sh "$channel" both time ;; esac
for m in off:false on:true; do scripts/consumer.sh samples/Demo Demo "jit-${m%:*}" "${m#*:}" "$work/jit-${m%:*}"; done
run() { if [ "$1" = jit ]; then DOTNET_TieredCompilation=0 DOTNET_TieredPGO=0 dotnet "$work/jit-$2/bin/Demo.dll" --time "$3" "$ms"; else "$work/aot/$2/Demo" --time "$3" "$ms"; fi; }
cell() { case " $runtimes " in *" $1 "*) sort -n "$work/t-$1-$2" | sed -n "$(( (passes + 1) / 2 ))p" ;; *) echo 0 ;; esac; }
attempt() {
  rm -f "$work"/t-*
  for f in $runtimes; do
    for p in $(seq 1 "$passes"); do
      order="off on"; [ $((p % 2)) -eq 0 ] && order="on off"
      for m in $order; do run "$f" "$m" "$1" | tee "$work/o" | cut -d' ' -f3 >> "$work/t-$f-$m"; done
    done
  done
  echo "$1 $(cut -d' ' -f2 "$work/o") $(cell jit off) $(cell jit on) $(cell aot off) $(cell aot on)"
}
passvalues() { for f in $runtimes; do for m in off on; do echo "$1 attempt $2 $f $m: $(paste -s -d' ' "$work/t-$f-$m")"; done; done | tee -a "$work/repeats" >&2; }
while read -r name; do
  row=$(attempt "$name")
  if echo "$row" | awk -v t="$tolerance" "$failing" | grep -q .; then
    passvalues "$name" 1; row=$(attempt "$name"); passvalues "$name" 2
  fi
  echo "$row"
done < <(cut -d: -f1 samples/Demo/expected.txt) > "$work/rows"
cpu=$( { lscpu | sed -n 's/^Model name: *//p'; } 2>/dev/null || sysctl -n machdep.cpu.brand_string )
{
  printf '### %s: time per call in ns, median of %s passes of about %s ms (JIT untiered, static NativeAOT size-optimised)\n\nHost CPU: %s. Gate: generator on at most off x %s in JIT and in NativeAOT, compared only inside this run (the off and on binaries alternate pass by pass); a failing scenario is repeated once and fails only if the second median fails too; info and empty- scenarios are printed only.\n\n| scenario | gate | off JIT | on JIT | on/off JIT | off NativeAOT | on NativeAOT | on/off NativeAOT |\n|---|---|---|---|---|---|---|---|\n' "$channel" "$passes" "$ms" "$cpu" "$tolerance"
  awk '{ printf "| %s | %s | %s | %s | %.3f | %s | %s | %.3f |\n", $1, $2, $3, $4, ($3 > 0 ? $4/$3 : 0), $5, $6, ($5 > 0 ? $6/$5 : 0) }' "$work/rows"
  [ ! -s "$work/repeats" ] || { printf '\nRepeated once, ns per call of every pass in pass order:\n\n'; sed 's/^/    /' "$work/repeats"; }
} | tee -a "${GITHUB_STEP_SUMMARY:-/dev/null}"
awk -v t="$tolerance" "$failing"' { print "FAIL generator on slower than off x " t ": " $0 }' "$work/rows" | tee "$work/fail" >&2
[ ! -s "$work/fail" ]
