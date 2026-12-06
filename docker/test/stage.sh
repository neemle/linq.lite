#!/bin/sh
set -eu
echo 'RUNNER-STAGE-START'
awk '
    ($5 == "/source" || index($5, "/source/") == 1) && ("," $6 "," !~ /,ro,/) {
        print "runner: writable mount under /source: " $5 > "/dev/stderr"
        bad = 1
    }
    END { if (bad) exit 1 }
' /proc/self/mountinfo
mkdir -p /work
cd /source
if ! tar --exclude='./.git' --exclude='./.claude' --exclude='./artifacts' --exclude='bin' --exclude='obj' -cf /tmp/source.tar .; then
    echo 'runner: source copy failed' >&2
    exit 1
fi
if ! tar --no-same-owner -xf /tmp/source.tar -C /work; then
    echo 'runner: source copy failed' >&2
    exit 1
fi
mkdir /tmp/tools
if ! cp /source/docker/test/tools/runner-tools.cs /tmp/tools/; then
    echo 'runner: tools copy failed' >&2
    exit 1
fi
if ! (cd /tmp/tools && dotnet build runner-tools.cs); then
    echo 'runner: tool build failed' >&2
    exit 1
fi
if ! (cd /tmp/tools && dotnet run --no-build runner-tools.cs -- sdk-version /work/global.json > /tmp/sdk-version-output); then
    cat /tmp/sdk-version-output >&2
    exit 1
fi
expected=$(cat /tmp/sdk-version-output)
[ -n "$expected" ] || { echo 'runner: global.json missing, malformed or lacks sdk.version' >&2; exit 1; }
cd /work
actual=$(dotnet --version) || { echo 'runner: unable to determine SDK version' >&2; exit 1; }
if [ "$actual" != "$expected" ]; then
    echo "runner: SDK mismatch: expected $expected, got $actual" >&2
    exit 1
fi
case "$1" in
    lint)
        echo 'CHECKED: warning-as-error build and format. NOT CHECKED: tests, dependency advisories.'
        dotnet build Linq.Lite.slnx -warnaserror
        dotnet format Linq.Lite.slnx --verify-no-changes --no-restore
        ;;
    unit)
        echo 'CHECKED: unit tests and executed count. NOT CHECKED: integration, advisory audit.'
        # Everything this container writes into the results directory must stay removable by the invoking user, who is not root.
        umask 000
        dotnet test Linq.Lite.slnx --logger trx --results-directory "$2"
        find /work -type f -path '*/bin/*' -name '*.dll' -printf '%f\n' > "$2/assemblies.txt"
        ;;
    integration)
        echo 'CHECKED: compiler host build and eng/scripts/Verify.cs POC verification. NOT CHECKED: unit tests, advisory audit.'
        dotnet build src/Linq.Lite.Build/Linq.Lite.Build.csproj
        dotnet run eng/scripts/Verify.cs -- /work
        ;;
    production)
        echo 'CHECKED: Release build. NOT CHECKED: deployment, tests, advisory audit.'
        dotnet build Linq.Lite.slnx -c Release
        ;;
    security)
        echo 'CHECKED: offline dependency resolution consistency.'
        echo 'NOT CHECKED: vulnerability advisories, license inventory, SAST, secret scan (host-side in ci.sh), memory-leak audit.'
        echo 'A successful exit is not a security audit pass.'
        umask 000
        mkdir -p /tmp/local-nuget-source
        dotnet restore Linq.Lite.slnx --source /tmp/local-nuget-source -p:NuGetAudit=false --no-cache
        find . -name project.assets.json -path '*/obj/*' -exec sh -c 'dest=$1; shift; for f do mkdir -p "$dest/$(dirname "$f")"; cp "$f" "$dest/$f"; done' sh "$2" {} +
        ;;
    *) echo "Unknown stage: $1" >&2; exit 2 ;;
esac
