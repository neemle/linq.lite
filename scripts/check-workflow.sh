#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
f=.github/workflows/ci.yml
jobs=$(awk '/^jobs:/{j=1;next} j&&/^  [a-z][a-z0-9-]*:$/{sub(/:$/,"");print $1}' "$f" | grep -vx history | sort)
listed=$(awk '/^  history:$/{h=1;next}
  h&&/^    needs:/{gsub(/[][,]|needs:/," ");for(i=1;i<=NF;i++)print $i;exit}' "$f" | sort)
if [ "$jobs" != "$listed" ]; then
  echo "needs of the history job differ from the job ids of $f:" >&2
  diff <(echo "$jobs") <(echo "$listed") >&2 || true
  exit 1
fi
bad=$(awk '/^      - /{if(u&&!r)print n;u=0;r=0} /uses: actions\/upload-artifact/{u=1;n=NR}
  /retention-days: 7$/{r=1} END{if(u&&!r)print n}' "$f")
if [ -n "$bad" ]; then
  echo "upload-artifact without retention-days: 7 at line(s) of $f: $bad" >&2
  exit 1
fi
awk '/^  units-table:$/{j=1;next} j&&/^  [a-z][a-z0-9-]*:$/{exit}
  j&&/^    continue-on-error: true$/{f=1} END{exit !f}' "$f" || {
  echo "job units-table is missing from $f or lacks continue-on-error: true" \
    "(it reads the network, so it never gates)" >&2
  exit 1
}
gate() {
  awk -v job="$1" -v needs="    needs: [$2, channels]" '$0 == "  " job ":" {j=1;next}
    j&&/^  [a-z][a-z0-9-]*:$/{exit} j&&$0 == needs{n=1} j&&/^    if: \$\{\{ !cancelled\(\) \}\}$/{c=1}
    END{exit !(n&&c)}' "$f" || {
    echo "job $1 is missing from $f or does not need $2 and run if not cancelled" \
      "(it is the gate of the legs, a skipped leg must turn it red)" >&2
    exit 1
  }
}
gate oracle "oracle-leg"
gate oracle-aot "oracle, oracle-aot-leg"
gate measure "measure-leg"
awk '$0 == "  measure:" {j=1;next} j&&/^  [a-z][a-z0-9-]*:$/{exit}
  j&&/^          test "\$RESULT" = success$/{t=1}
  j&&/^          RESULT: \$\{\{ needs\.measure-leg\.result \}\}$/{r=1} END{exit !(t&&r)}' "$f" || {
  echo "job measure of $f does not fail unless every measure-leg succeeded" >&2
  exit 1
}
for job in demo-aot measure-leg instr-leg stack; do
  awk -v job="$job" '$0 == "  " job ":" {j=1;next} j&&/^  [a-z][a-z0-9-]*:$/{exit}
    j&&/^        arch: \[x64, arm64\]$/{a=1} END{exit !a}' "$f" || {
    echo "job $job is missing from $f or does not run on both x64 and arm64" >&2
    exit 1
  }
done
for job in measure-leg instr-leg; do
  awk -v job="$job" '$0 == "  " job ":" {j=1;next} j&&/^  [a-z][a-z0-9-]*:$/{exit}
    j&&/^    needs: \[test, demo-aot, demo-jit, channels\]$/{n=1}
    j&&/^    if: \$\{\{ !cancelled\(\) && needs\.test\.result == .success. \}\}$/{c=1} END{exit !(n&&c)}' "$f" || {
    echo "job $job is missing from $f or does not need test, demo-aot and demo-jit and run if test succeeded" \
      "(a failed or skipped producer must fail the consumer by name, never skip it)" >&2
    exit 1
  }
  if awk -v job="$job" '$0 == "  " job ":" {j=1;next} j&&/^  [a-z][a-z0-9-]*:$/{exit} j{b=b " " $0}
    END{exit !(b ~ /docker[[:space:]]+(buildx[[:space:]]+)?build|dotnet[[:space:]]+(build|publish|pack|msbuild)/ ||
    b ~ /samples\/Demo|demo-aot\.sh|demo-jit\.sh|consumer\.sh/)}' "$f"; then
    echo "job $job builds the Demo; only demo-aot and demo-jit build it, the consumers download and verify" >&2
    exit 1
  fi
done
