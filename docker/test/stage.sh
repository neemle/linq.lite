#!/bin/sh
set -eu
mkdir -p /work
cd /source
tar --exclude='./.git' --exclude='./.claude' --exclude='./artifacts' --exclude='bin' --exclude='obj' -cf - . | tar -xf - -C /work
cd /work
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
if [ "${LINQ_RUNNER_TEST_FAIL:-0}" = 1 ]; then
    echo 'Intentional runner test failure' >&2
    exit 42
fi
case "$1" in
    lint)
        dotnet build Linq.Lite.slnx -warnaserror
        dotnet format Linq.Lite.slnx --verify-no-changes --no-restore
        ;;
    unit)
        python3 docker/test/test-projects.py
        dotnet test Linq.Lite.slnx
        ;;
    integration)
        dotnet build src/Linq.Lite.Build/Linq.Lite.Build.csproj
        python3 eng/scripts/verify.py
        ;;
    production)
        dotnet build Linq.Lite.slnx -c Release
        ;;
    security)
        mkdir -p /tmp/empty-nuget-source
        dotnet restore Linq.Lite.slnx --source /tmp/empty-nuget-source -p:NuGetAudit=false --no-cache
        echo 'Offline dependency resolution passed; vulnerability advisories were not checked.'
        ;;
    *) echo "Unknown stage: $1" >&2; exit 2 ;;
esac
