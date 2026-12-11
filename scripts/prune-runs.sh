#!/usr/bin/env bash
# Keeps the newest KEEP (20) workflow runs of the repository (every workflow and event, pull_request runs too) and deletes older completed ones; DRY_RUN=1 only prints the plan.
set -uo pipefail
repo=${GITHUB_REPOSITORY:-$(gh repo view --json nameWithOwner --jq .nameWithOwner)}
keep=${KEEP:-20}
self=${GITHUB_RUN_ID:-0}
list=$(gh api --paginate "repos/$repo/actions/runs?per_page=100" --jq '.workflow_runs[] | "\(.created_at) \(.id) \(.status)"') || { echo "listing runs failed" >&2; exit 1; }
older=$(printf '%s\n' "$list" | sort -r | tail -n +$((keep + 1)))
echo "runs listed: $(printf '%s\n' "$list" | wc -l | tr -d ' '), newest kept: $keep"
deleted=0
skipped=0
while read -r created id status; do
  [ -n "$id" ] || continue
  if [ "$id" = "$self" ] || [ "$status" != completed ]; then
    skipped=$((skipped + 1))
    echo "kept $id ($status)"
  elif [ -n "${DRY_RUN:-}" ]; then
    deleted=$((deleted + 1))
    echo "would delete $id $created"
  elif err=$(gh api -X DELETE "repos/$repo/actions/runs/$id" 2>&1); then
    deleted=$((deleted + 1))
    echo "deleted $id $created"
  elif [[ $err == *"HTTP 404"* ]]; then
    echo "already gone $id"
  else
    echo "delete $id failed: $err" >&2
    exit 1
  fi
done <<EOT
$older
EOT
echo "deleted: $deleted, kept running or queued: $skipped"
