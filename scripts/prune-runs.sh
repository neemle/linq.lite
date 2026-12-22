#!/usr/bin/env bash
# Deletes old workflow runs. Per workflow, a run is kept when it is among the newest KEEP runs of its workflow
# or was created less than WINDOW_DAYS days before NOW_UTC; the running run and runs that are not completed
# are never deleted. The rule is the awk program below, run on the listing text; DRY_RUN=1 deletes nothing.
set -uo pipefail
keep=${KEEP:-20}
window=${WINDOW_DAYS:-7}
now=${NOW_UTC:-$(date -u +%Y-%m-%dT%H:%M:%SZ)}
self=${GITHUB_RUN_ID:-0}
case $keep in '' | *[!0-9]*) echo "KEEP must be a non-negative integer, got: $keep" >&2; exit 1 ;; esac
case $window in '' | *[!0-9]*) echo "WINDOW_DAYS must be a non-negative integer, got: $window" >&2; exit 1 ;; esac
# One listing line: <created_at> <run id> <status> <workflow id> <workflow name as a JSON string>. The name is quoted
# by jq (tojson) so that it stays on its line; any line that does not parse stops the script before a delete, a
# blank line included. Verdict line: <verdict> <workflow id> <run id> <created_at> <status> <name without quotes>,
# the runs of every workflow numbered newest first.
IFS= read -r -d '' rule <<'AWK' || true
function leap(y) { return (y % 4 == 0 && y % 100 != 0) || y % 400 == 0 }
function dim(m, y) {
  if (m == 2) return (leap(y) ? 29 : 28)
  if (m == 4 || m == 6 || m == 9 || m == 11) return 30
  return 31
}
function quoted(s) {
  return s ~ /^"([^"\\]|\\(["\\bfnrt]|u[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]))*"$/
}
function valid(ts,   y, m, d) {
  if (ts !~ /^[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]T[0-9][0-9]:[0-9][0-9]:[0-9][0-9]Z$/) return 0
  y = substr(ts, 1, 4) + 0; m = substr(ts, 6, 2) + 0; d = substr(ts, 9, 2) + 0
  if (y < 1 || m < 1 || m > 12 || d < 1 || d > dim(m, y)) return 0
  return substr(ts, 12, 2) + 0 < 24 && substr(ts, 15, 2) + 0 < 60 && substr(ts, 18, 2) + 0 < 60
}
function epoch(ts,   y, m, d, era, yoe, doy, doe) {
  y = substr(ts, 1, 4) + 0; m = substr(ts, 6, 2) + 0; d = substr(ts, 9, 2) + 0
  if (m <= 2) y = y - 1
  era = int(y / 400)
  yoe = y - era * 400
  doy = int((153 * (m > 2 ? m - 3 : m + 9) + 2) / 5) + d - 1
  doe = yoe * 365 + int(yoe / 4) - int(yoe / 100) + doy
  return (era * 146097 + doe - 719468) * 86400 + substr(ts, 12, 2) * 3600 + substr(ts, 15, 2) * 60 + substr(ts, 18, 2)
}
BEGIN {
  if (!valid(now)) { print "NOW_UTC must look like 2026-12-22T12:00:00Z, got: " now > "/dev/stderr"; exit 1 }
  nowsec = epoch(now)
  span = days * 86400
}
{
  name = substr($0, length($1 $2 $3 $4) + 5)
  if ($0 !~ /^[0-9T:-]+Z [0-9]+ [A-Za-z_]+ [0-9]+ "/ || !valid($1) || !quoted(name)) {
    print "unparsable run line, nothing is deleted: " $0 > "/dev/stderr"
    exit 1
  }
  rank = ++seen[$4]
  name = substr(name, 2, length(name) - 2)
  if (($2 "") == (self "") || $3 != "completed") verdict = "busy"
  else if (rank <= keep + 0) verdict = "keep"
  else if (nowsec - epoch($1) < span) verdict = "keep"
  else verdict = "delete"
  print verdict, $4, $2, $1, $3, name
}
AWK
awk -v now="$now" </dev/null "$rule" || exit 1
repo=${GITHUB_REPOSITORY:-$(gh repo view --json nameWithOwner --jq .nameWithOwner)}
echo "keep: $keep per workflow, window: $window days, as of $now"
fields='"\(.created_at) \(.id) \(.status) \(.workflow_id) \(.name // "" | tojson)"'
list=$(gh api --paginate "repos/$repo/actions/runs?per_page=100" --jq ".workflow_runs[] | $fields") ||
  { echo "listing runs failed" >&2; exit 1; }
plan=
if [ -n "$list" ]; then
  plan=$(printf '%s\n' "$list" | LC_ALL=C sort -r |
    awk -v now="$now" -v days="$window" -v keep="$keep" -v self="$self" "$rule") ||
    { echo "no run was deleted" >&2; exit 1; }
fi
deleted=0
skipped=0
results=
nl='
'
while read -r verdict wf id created status name; do
  [ -n "$id" ] || continue
  outcome=kept
  if [ "$verdict" = busy ]; then
    skipped=$((skipped + 1))
    echo "kept $id ($status)"
  elif [ "$verdict" = keep ]; then
    :
  elif [ -n "${DRY_RUN:-}" ]; then
    deleted=$((deleted + 1))
    outcome=deleted
    echo "would delete $id $created"
  elif err=$(gh api -X DELETE "repos/$repo/actions/runs/$id" 2>&1 </dev/null); then
    deleted=$((deleted + 1))
    outcome=deleted
    echo "deleted $id $created"
  elif [[ $err == *"HTTP 404"* ]]; then
    outcome=gone
    echo "already gone $id"
  else
    echo "delete $id failed: $err" >&2
    exit 1
  fi
  results="$results$outcome $wf $name$nl"
done <<EOT
$plan
EOT
printf '%s' "$results" | awk '
{
  w = $2
  if (!(w in listed)) { order[++count] = w; label = $0; sub(/^[^ ]+ [^ ]+ /, "", label); title[w] = label }
  listed[w]++
  if ($1 == "kept") kept[w]++
  else if ($1 == "deleted") removed[w]++
  else gone[w]++
}
END {
  for (i = 1; i <= count; i++) {
    w = order[i]
    printf "workflow %s %s: listed %d, ", w, title[w], listed[w]
    printf "kept %d, deleted %d, already gone %d\n", kept[w], removed[w], gone[w]
  }
}'
echo "deleted: $deleted, kept running or queued: $skipped"
