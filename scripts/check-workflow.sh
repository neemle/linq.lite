#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
f=.github/workflows/ci.yml
jobs=$(awk '/^jobs:/{j=1;next} j&&/^  [a-z][a-z0-9-]*:$/{sub(/:$/,"");print $1}' "$f" | grep -vx history | sort)
listed=$(awk '/^  history:$/{h=1;next} h&&/^    needs:/{gsub(/[][,]|needs:/," ");for(i=1;i<=NF;i++)print $i;exit}' "$f" | sort)
if [ "$jobs" != "$listed" ]; then
  echo "needs of the history job differ from the job ids of $f:" >&2
  diff <(echo "$jobs") <(echo "$listed") >&2 || true
  exit 1
fi
bad=$(awk '/^      - /{if(u&&!r)print n;u=0;r=0} /uses: actions\/upload-artifact/{u=1;n=NR} /retention-days: 7$/{r=1} END{if(u&&!r)print n}' "$f")
if [ -n "$bad" ]; then
  echo "upload-artifact without retention-days: 7 at line(s) of $f: $bad" >&2
  exit 1
fi
awk '/^  units-table:$/{j=1;next} j&&/^  [a-z][a-z0-9-]*:$/{exit} j&&/^    continue-on-error: true$/{f=1} END{exit !f}' "$f" || {
  echo "job units-table is missing from $f or lacks continue-on-error: true (it reads the network, so it never gates)" >&2
  exit 1
}
