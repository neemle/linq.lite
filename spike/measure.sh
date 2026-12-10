#!/bin/bash
# SPIKE (LINQ-198, throwaway): build the spike consumer as static musl NativeAOT for channel 10 and the latest channel, off and on,
# run the binaries in FROM scratch images (check + 3 benchmark runs each), and print one markdown table.
# usage: spike/measure.sh <results dir>
# env:   CHANNELS="10 11"   RUNS=3
# Variants of System.Linq in the AOT build: default (what the SDK picks), UseSizeOptimizedLinq=true, UseSizeOptimizedLinq=false.
set -u
here="$(cd "$(dirname "$0")" && pwd)"
res="$1"
CHANNELS="${CHANNELS:-10 11}"
RUNS="${RUNS:-3}"
VARIANTS="default: sizeopt-true:-p:UseSizeOptimizedLinq=true sizeopt-false:-p:UseSizeOptimizedLinq=false"
mkdir -p "$res"
exits="$res/exits.txt"
: > "$exits"

{
  echo "date: $(date -u +%Y-%m-%dT%H:%M:%SZ)"
  echo "uname: $(uname -a)"
  echo "arch: $(uname -m)  cpus: $(nproc 2>/dev/null || echo ?)"
  (lscpu 2>/dev/null | grep -E 'Model name|^CPU\(s\)') || true
  docker version --format 'docker client {{.Client.Version}} server {{.Server.Version}} {{.Server.Os}}/{{.Server.Arch}}' || true
} > "$res/host.txt" 2>&1
cat "$res/host.txt"

for c in ${BUILD_CHANNELS-$CHANNELS}; do
  for v in $VARIANTS; do
    name="${v%%:*}"; extra="${v#*:}"
    tag="$c-$name"; d="$res/$tag"; mkdir -p "$d"
    echo "=== build channel $c variant $name"
    docker build -f "$here/Dockerfile" --build-arg "CHANNEL=$c" --build-arg "MSBUILD_EXTRA=$extra" \
      --target evidence --output "type=local,dest=$d/evidence" "$here" > "$d/build-evidence.log" 2>&1
    echo "docker build evidence $tag exit=$?" >> "$exits"
    for t in off on probe; do
      docker build -f "$here/Dockerfile" --build-arg "CHANNEL=$c" --build-arg "MSBUILD_EXTRA=$extra" \
        --target "$t" -t "lq198-$t-$tag" "$here" > "$d/build-$t.log" 2>&1
      echo "docker build image $t $tag exit=$?" >> "$exits"
    done
    cat "$d/evidence/env.txt" 2>/dev/null
    for t in off on; do
      docker run --rm "lq198-$t-$tag" > "$d/check-$t.txt" 2>&1
      echo "run check $tag $t (FROM scratch) exit=$?" >> "$exits"
      i=1
      while [ "$i" -le "$RUNS" ]; do
        docker run --rm "lq198-$t-$tag" bench > "$d/bench-$t-$i.csv" 2> "$d/bench-$t-$i.err"
        echo "run bench $tag $t #$i exit=$?" >> "$exits"
        i=$((i + 1))
      done
    done
    docker run --rm "lq198-probe-$tag" > "$d/probe.txt" 2>&1
    echo "run probe $tag exit=$?" >> "$exits"
    for t in off on probe; do
      echo "image lq198-$t-$tag bytes=$(docker image inspect -f '{{.Size}}' "lq198-$t-$tag" 2>/dev/null)" >> "$d/image-sizes.txt"
    done
  done
done

# ---- aggregate: median over the RUNS runs of the per-run median ns; bytes: median over runs of the per-run max over rounds
tmp="$res/all.txt"
: > "$tmp"
for f in "$res"/*/bench-*-*.csv; do
  [ -f "$f" ] || continue
  tag="$(basename "$(dirname "$f")")"; b="$(basename "$f" .csv)"
  mode="$(echo "$b" | cut -d- -f2)"; run="$(echo "$b" | cut -d- -f3)"
  awk -F, -v tag="$tag" -v mode="$mode" -v run="$run" 'NR > 1 { print tag, mode, run, $1, $2, $3, $4, $5 }' "$f" >> "$tmp"
done

median() { # stdin: numbers, one per line
  sort -g | awk '{ v[NR] = $1 } END { if (NR == 0) print "NA"; else if (NR % 2) printf "%s", v[(NR + 1) / 2]; else printf "%.2f", (v[NR / 2] + v[NR / 2 + 1]) / 2 }'
}
cell() { # tag mode case n field(7=bytes,8=ns)
  awk -v t="$1" -v m="$2" -v c="$3" -v n="$4" -v f="$5" '$1 == t && $2 == m && $4 == c && $5 == n { print $f }' "$tmp" | median
}
result() { awk -v t="$1" -v m="$2" -v c="$3" -v n="$4" '$1 == t && $2 == m && $4 == c && $5 == n { print $6 }' "$tmp" | sort -u | tr '\n' '/' ; }

out="$res/table.md"
{
  echo "## LINQ-198 spike B measurements"
  echo
  echo "Host: $(uname -m), $(nproc 2>/dev/null) cpus; $(grep -E 'Model name' "$res/host.txt" | head -1 | sed 's/  */ /g'). Shared hosted runner: timings are noisy. Each cell = median of $RUNS process runs (each run itself is the median of 7 alternating rounds x 500000 calls after warm-up); bytes = GC.GetAllocatedBytesForCurrentThread per call (median over runs of the max over rounds)."
  echo
  echo "Columns: chain = the extension-method chain at the call site (off build: System.Linq; on build: intercepted); ref = the same chain written as static Enumerable.X(...) calls (never intercepted = System.Linq). ratio = chain-on ns / ref-on ns."
  for v in $VARIANTS; do
    name="${v%%:*}"
    echo
    echo "### System.Linq variant: $name"
    echo
    echo "| SDK | shape | n | result | ref B/call (off) | chain B/call off | chain B/call on | ref B/call (on) | ref ns off | chain ns off | ref ns on | chain ns on | ratio on/ref-on | ratio on/ref-off |"
    echo "|---|---|---|---|---|---|---|---|---|---|---|---|---|---|"
    for c in $CHANNELS; do
      tag="$c-$name"
      for row in "NonCapturing 0" "NonCapturing 1" "NonCapturing 100" "Capturing 100" "MethodGroup 100" "Generic 100"; do
        s="${row% *}"; n="${row#* }"
        rb=$(cell "$tag" off "${s}Ref" "$n" 7); cb0=$(cell "$tag" off "$s" "$n" 7); cb1=$(cell "$tag" on "$s" "$n" 7); rb1=$(cell "$tag" on "${s}Ref" "$n" 7)
        rn0=$(cell "$tag" off "${s}Ref" "$n" 8); cn0=$(cell "$tag" off "$s" "$n" 8); rn1=$(cell "$tag" on "${s}Ref" "$n" 8); cn1=$(cell "$tag" on "$s" "$n" 8)
        r1=$(awk -v a="$cn1" -v b="$rn1" 'BEGIN { if (b + 0 > 0) printf "%.2f", a / b; else print "NA" }')
        r2=$(awk -v a="$cn1" -v b="$rn0" 'BEGIN { if (b + 0 > 0) printf "%.2f", a / b; else print "NA" }')
        res_="$(result "$tag" off "$s" "$n")$(result "$tag" on "$s" "$n")"
        echo "| $c | $s | $n | $res_ | $rb | $cb0 | $cb1 | $rb1 | $rn0 | $cn0 | $rn1 | $cn1 | $r1 | $r2 |"
      done
    done
  done
  echo
  echo "### Exit codes and same-result checks (FROM scratch)"
  echo
  echo '```'
  cat "$exits"
  for c in $CHANNELS; do
    for v in $VARIANTS; do
      tag="$c-${v%%:*}"
      if diff <(grep -v '^mode=' "$res/$tag/check-off.txt") <(grep -v '^mode=' "$res/$tag/check-on.txt") > /dev/null 2>&1; then echo "check $tag: off output == on output"; else echo "check $tag: off output DIFFERS from on output"; fi
    done
  done
  echo '```'
  echo
  echo "### Static linking evidence, binary and image sizes, publish warnings"
  echo
  echo '```'
  for c in $CHANNELS; do
    for v in $VARIANTS; do
      tag="$c-${v%%:*}"
      echo "--- $tag"
      cat "$res/$tag/evidence/env.txt" "$res/$tag/evidence/evidence.txt" "$res/$tag/image-sizes.txt" 2>/dev/null
    done
  done
  echo '```'
  echo
  echo "### System.Linq baseline probe (static-form chains; order of lambda calls, allocation)"
  echo
  echo '```'
  for c in $CHANNELS; do
    for v in $VARIANTS; do
      tag="$c-${v%%:*}"
      echo "--- $tag"
      cat "$res/$tag/probe.txt" 2>/dev/null
    done
  done
  echo '```'
} > "$out"
cat "$out"
