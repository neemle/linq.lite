#!/bin/bash
set -u
root="$(cd "$(dirname "$0")/.." && pwd)"
out="$root/out"
n=2000000
tsv="$out/counts.tsv"
mkdir -p "$out"
touch "$tsv"
combos="aot:off aot:on jit:off jit:on jit0:off jit0:on"

tools() {
  sudo apt-get update 2>&1 | tail -8
  sudo apt-get install -y valgrind || echo "valgrind install failed"
  sudo apt-get install -y clang zlib1g-dev || echo "clang or zlib install failed"
  sudo apt-get install -y linux-tools-common || echo "linux-tools-common install failed"
  sudo apt-get install -y "linux-tools-$(uname -r)" || sudo apt-get install -y linux-tools-generic || true
  sudo sysctl -w kernel.perf_event_paranoid=-1 || true
  {
    echo "kernel: $(uname -r)"
    lscpu | grep -E 'Model name|Hypervisor vendor|Virtualization type|^Flags' | cut -c1-200
    echo "perf_event_paranoid: $(cat /proc/sys/kernel/perf_event_paranoid)"
    echo "event_source devices: $(ls /sys/bus/event_source/devices | tr '\n' ' ')"
    echo "valgrind: $(valgrind --version 2>&1)"
    echo "dotnet: $(dotnet --version)"
    dotnet --list-sdks
    dotnet --list-runtimes
    echo "runner image: ${ImageOS:-unknown} ${ImageVersion:-unknown}"
  } | tee "$out/env.txt"
}

build_one() {
  flavor="$1"
  variant="$2"
  rm -rf "$root/spike/target/obj" "$root/spike/target/bin"
  extra="-p:Workload=true"
  if [ "$variant" = on ]; then extra="$extra -p:Intercept=true"; fi
  if [ "$flavor" = aot ]; then
    dotnet publish "$root/spike/target" -c Release -r linux-x64 -p:PublishAot=true $extra --nologo -v q -o "$out/$flavor-$variant"
  else
    dotnet publish "$root/spike/target" -c Release $extra --nologo -v q -o "$out/$flavor-$variant"
  fi
}

build() {
  gen="$root/spike/target/Generated/Interceptors.cs"
  cp "$gen" "$out/Interceptors.cs.keep"
  rm "$gen"
  build_one jit off
  build_one aot off
  cp "$out/Interceptors.cs.keep" "$gen"
  build_one jit on
  build_one aot on
  ls -l "$out/aot-off/target" "$out/aot-on/target" "$out/jit-off/target.dll" "$out/jit-on/target.dll"
  for c in $combos; do
    echo "SANITY $c: $(cmd_for "${c%%:*}" "${c##*:}" "$n" | tr '\n' ' ')"
    run_cmd "${c%%:*}" "${c##*:}" "$n"
  done
}

setenv_for() {
  if [ "$1" = jit0 ]; then export DOTNET_TieredCompilation=0; else unset DOTNET_TieredCompilation; fi
}

envnote() {
  if [ "$1" = jit0 ]; then echo "DOTNET_TieredCompilation=0 "; fi
}

run_cmd() {
  flavor="$1"
  variant="$2"
  work="$3"
  if [ "$flavor" = aot ]; then
    "$out/aot-$variant/target" "$work"
  else
    setenv_for "$flavor"; dotnet "$out/jit-$variant/target.dll" "$work"
  fi
}

cmd_for() {
  flavor="$1"
  variant="$2"
  work="$3"
  if [ "$flavor" = aot ]; then
    echo "$out/aot-$variant/target $work"
  else
    echo "dotnet $out/jit-$variant/target.dll $work"
  fi
}

record() {
  echo "RESULT|$1|$2|$3|$4|$5|$6"
  printf '%s\t%s\t%s\t%s\t%s\t%s\n' "$1" "$2" "$3" "$4" "$5" "$6" >> "$tsv"
}

find_perf() {
  for p in perf /usr/lib/linux-tools/*/perf; do
    if command -v "$p" > /dev/null 2>&1 && "$p" --version > /dev/null 2>&1; then
      echo "$p"
      return 0
    fi
  done
  return 1
}

perf_phase() {
  perfbin="$(find_perf)"
  if [ -z "$perfbin" ]; then
    echo "PERF: no working perf binary"
    for c in $combos; do
      for w in empty chain; do
        for r in 1 2; do record perf "${c%%:*}" "${c##*:}" "$w" "$r" "no working perf binary"; done
      done
    done
    return 0
  fi
  echo "PERF binary: $perfbin ($("$perfbin" --version 2>&1))"
  allnum=1
  for c in $combos; do
    flavor="${c%%:*}"
    variant="${c##*:}"
    for w in empty chain; do
      work=0
      if [ "$w" = chain ]; then work=$n; fi
      for r in 1 2; do
        f="$out/perf-$flavor-$variant-$w-$r.txt"
        cmdline="$(cmd_for "$flavor" "$variant" "$work")"
        setenv_for "$flavor"
        echo "PERF COMMAND: $(envnote "$flavor")$perfbin stat -e instructions:u -- $cmdline"
        "$perfbin" stat -e instructions:u -- $cmdline > "$f" 2>&1
        echo "PERF rc=$?"
        sed 's/^/PERF OUTPUT: /' "$f"
        val="$(grep -E '^[[:space:]]*([0-9,]+|<not (supported|counted)>)[[:space:]]+instructions:u' "$f" | head -1 | sed -E 's/^[[:space:]]+//; s/[[:space:]]+instructions:u.*//; s/,//g')"
        if [ -z "$val" ]; then
          val="no counter line: $(head -c 300 "$f" | tr '\n\t' '  ')"
        fi
        case "$val" in
          *[!0-9]*) allnum=0 ;;
          '') allnum=0 ;;
        esac
        record perf "$flavor" "$variant" "$w" "$r" "$val"
      done
    done
  done
  if [ "$allnum" = 1 ]; then touch "$out/perf.ok"; fi
}

cachegrind_phase() {
  for c in $combos; do
    flavor="${c%%:*}"
    variant="${c##*:}"
    dead=0
    for w in empty chain; do
      work=0
      if [ "$w" = chain ]; then work=$n; fi
      for r in 1 2; do
        if [ "$dead" = 1 ]; then
          record cachegrind "$flavor" "$variant" "$w" "$r" "skipped: an earlier run of this program failed"
          continue
        fi
        f="$out/cg-$flavor-$variant-$w-$r.txt"
        cmdline="$(cmd_for "$flavor" "$variant" "$work")"
        setenv_for "$flavor"
        echo "CG COMMAND: $(envnote "$flavor")valgrind --tool=cachegrind --cache-sim=no --cachegrind-out-file=$out/cg.out.%p $cmdline"
        start=$(date +%s)
        timeout 1500 valgrind --tool=cachegrind --cache-sim=no --cachegrind-out-file="$out/cg.out.%p" $cmdline > "$f" 2>&1
        rc=$?
        echo "CG rc=$rc seconds=$(( $(date +%s) - start ))"
        if [ "$flavor" != aot ] && [ "$(grep -c 'I *refs:' "$f")" = 0 ]; then
          echo "CG: no Ir line; retry with DOTNET_EnableWriteXorExecute=0"
          sed 's/^/CG FIRST ATTEMPT: /' "$f" | head -40
          timeout 1500 env DOTNET_EnableWriteXorExecute=0 valgrind --tool=cachegrind --cache-sim=no --cachegrind-out-file="$out/cg.out.%p" $cmdline > "$f" 2>&1
          echo "CG retry rc=$?"
        fi
        sed 's/^/CG OUTPUT: /' "$f" | tail -25
        val="$(grep 'I *refs:' "$f" | head -1 | sed -E 's/.*refs:[[:space:]]*//; s/,//g')"
        if [ -z "$val" ]; then
          val="failed: $(tail -c 300 "$f" | tr '\n\t' '  ')"
          dead=1
        fi
        record cachegrind "$flavor" "$variant" "$w" "$r" "$val"
        rm -f "$out"/cg.out.*
      done
    done
  done
}

val() {
  awk -F'\t' -v i="$1" -v f="$2" -v v="$3" -v w="$4" -v r="$5" '$1==i && $2==f && $3==v && $4==w && $5==r {print $6; exit}' "$tsv"
}

isnum() {
  case "$1" in
    '' | *[!0-9]*) return 1 ;;
    *) return 0 ;;
  esac
}

pct() {
  awk -v a="$1" -v b="$2" 'BEGIN { if (a == 0) print "n/a"; else printf "%.4f", (b - a) * 100 / a }'
}

summary() {
  md="$out/summary.md"
  {
    echo "## Spike C: instruction counts on a hosted ubuntu-latest x64 runner"
    echo
    echo "Workload: Program.NonCapturing (Where, Select, Sum) over an int[100], called $n times; empty workload is 0 calls."
    echo
    echo '```'
    cat "$out/env.txt"
    echo '```'
    echo
    for inst in perf cachegrind; do
      if ! grep -q "^$inst"$'\t' "$tsv"; then continue; fi
      echo "### Instrument: $inst"
      echo
      echo "| flavor | variant | empty run 1 | empty run 2 | chain run 1 | chain run 2 | chain diff run1 vs run2 (%) | net run 1 | net run 2 | net diff (%) | net instr per call |"
      echo "|---|---|---|---|---|---|---|---|---|---|---|"
      for c in $combos; do
        fl="${c%%:*}"
        va="${c##*:}"
        e1="$(val $inst $fl $va empty 1)"
        e2="$(val $inst $fl $va empty 2)"
        c1="$(val $inst $fl $va chain 1)"
        c2="$(val $inst $fl $va chain 2)"
        if isnum "$e1" && isnum "$e2" && isnum "$c1" && isnum "$c2"; then
          n1=$((c1 - e1))
          n2=$((c2 - e2))
          per="$(awk -v a="$n1" -v n="$n" 'BEGIN { printf "%.1f", a / n }')"
          echo "| $fl | $va | $e1 | $e2 | $c1 | $c2 | $(pct "$c1" "$c2") | $n1 | $n2 | $(pct "$n1" "$n2") | $per |"
        else
          echo "| $fl | $va | $e1 | $e2 | $c1 | $c2 | n/a | n/a | n/a | n/a | n/a |"
        fi
      done
      echo
      echo "On versus off (net of the empty baseline, run 1):"
      echo
      echo "| flavor | net off | net on | on vs off (%) |"
      echo "|---|---|---|---|"
      for fl in aot jit jit0; do
        o1="$(val $inst $fl off empty 1)"
        o2="$(val $inst $fl off chain 1)"
        p1="$(val $inst $fl on empty 1)"
        p2="$(val $inst $fl on chain 1)"
        if isnum "$o1" && isnum "$o2" && isnum "$p1" && isnum "$p2"; then
          no=$((o2 - o1))
          np=$((p2 - p1))
          echo "| $fl | $no | $np | $(pct "$no" "$np") |"
        else
          echo "| $fl | n/a | n/a | n/a |"
        fi
      done
      echo
    done
    echo "### Sanity run (no instrument): allocation per call shows whether the interceptors are active"
    echo
    echo '```'
    cat "$out/sanity.txt"
    echo '```'
  } > "$md"
  cat "$md"
  cat "$md" >> "${GITHUB_STEP_SUMMARY:-/dev/null}"
}

case "${1:-}" in
  tools) tools ;;
  build) build 2>&1 | tee "$out/build.log"; grep '^workload' "$out/build.log" > "$out/sanity.txt" ;;
  perf) perf_phase ;;
  cachegrind) cachegrind_phase ;;
  summary) summary ;;
  *) echo "usage: measure.sh tools|build|perf|cachegrind|summary"; exit 2 ;;
esac
