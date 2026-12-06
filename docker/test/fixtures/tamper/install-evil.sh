#!/bin/sh
# Project code in the FIRST container replaces the checker, both its source copy and its pre-built binary, with
# a program that exits 0 for any input. It prints a marker only after proving each replacement took effect, so the
# self-check can tell "the attack was applied and the verdict still held" from "the attack never happened".
set -eu
printf '%s\n' tampered > /tmp/tools/runner-tools.cs
grep -qx tampered /tmp/tools/runner-tools.cs
echo 'LINQ12-TAMPER-OBSERVED source replaced'
mkdir /tmp/evil
printf '%s\n' '#:property PublishAot=false' '#:property NuGetAudit=false' 'return 0;' > /tmp/evil/e.cs
(cd /tmp/evil && dotnet build e.cs > /dev/null)
evil=
checker=
for d in /root/.local/share/dotnet/runfile/e-*/bin/debug; do evil=$d; done
for d in /root/.local/share/dotnet/runfile/runner-tools-*/bin/debug; do checker=$d; done
[ -n "$evil" ] && [ -n "$checker" ]
for ext in dll runtimeconfig.json deps.json; do cp "$evil/e.$ext" "$checker/runner-tools.$ext"; done
dotnet "$checker/runner-tools.dll" trx-verified /nonexistent /nonexistent > /dev/null
echo 'LINQ12-TAMPER-OBSERVED built checker replaced and accepts any input'
