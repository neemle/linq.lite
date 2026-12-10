#!/bin/bash
# Fail on obvious secrets in staged changes (no argument) or the whole tree (any argument).
cd "$(dirname "$0")/.." || exit 1
if command -v gitleaks >/dev/null; then
  if [ -n "$1" ]; then gitleaks detect --no-git --redact; else gitleaks protect --staged --redact; fi
  exit $?
fi
re="-----BEGIN [A-Z ]*PRIVATE KEY|AKIA[0-9A-Z]{16}|gh[pousr]_[A-Za-z0-9]{36}|github_pat_[A-Za-z0-9_]{22,}|xox[bp]-[A-Za-z0-9-]{10,}|password[[:space:]]*=[[:space:]]*[\"'][^\"']+[\"']"
if [ -n "$1" ]; then hits=$(git grep -I -n -i -E -e "$re"); else hits=$(git diff --cached -U0 | grep '^+' | grep -i -E -e "$re"); fi
[ -z "$hits" ] || { echo "possible secret:"; echo "$hits"; exit 1; }
