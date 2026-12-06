#!/bin/sh
set -eu
awk '($5 == "/source" || index($5, "/source/") == 1) && ("," $6 "," !~ /,ro,/) { bad=1 } END { exit bad }' /proc/self/mountinfo
mkdir -p /work
cd /source
if ! tar --exclude='./.git' --exclude='./.claude' --exclude='./artifacts' --exclude='./docker/aot/.image-id' --exclude='bin' --exclude='obj' -cf /tmp/source.tar .; then echo 'source archive failed' >&2; exit 1; fi
if ! tar --no-same-owner -xf /tmp/source.tar -C /work; then echo 'source extraction failed' >&2; exit 1; fi
cd /work
case "$(uname -m)" in aarch64) rid=linux-arm64 ;; x86_64) rid=linux-x64 ;; *) echo 'unsupported architecture' >&2; exit 1 ;; esac
printf 'RID: %s\n' "$rid"
dotnet --info
clang --version
dpkg-query -W clang zlib1g-dev
printf 'Cached AOT packages:\n'
find /opt/aot-feed -maxdepth 1 -type f -name '*ilcompiler*' -o -name '*illink*'
dotnet build src/Linq.Lite.Build/Linq.Lite.Build.csproj -c Release --source /opt/aot-feed -p:NuGetAudit=false

# Restore uses only the baked, flat local feed; networking is disabled by docker.
dotnet build tests/ConsumerSampleBaseline/ConsumerSampleBaseline.csproj -c Release --source /opt/aot-feed -p:NuGetAudit=false
 dotnet tests/ConsumerSampleBaseline/bin/Release/net10.0/ConsumerSampleBaseline.dll > /tmp/baseline.out
publish() {
  project=$1
  log=$2
  if dotnet publish "$project" -c Release -r "$rid" --source /opt/aot-feed -p:NuGetAudit=false -p:PublishAot=true -p:LinqLiteAotAnalyzers=true -p:TreatWarningsAsErrors=true -p:LinqLiteMode=Soft -p:LinqLiteUseExistingHost=true > "$log" 2>&1; then status=0; else status=$?; fi
  cat "$log"
  printf 'publish exit: %s\n' "$status"
  return "$status"
}
publish tests/ConsumerSample/ConsumerSample.csproj /tmp/consumer.log
if grep -Ei '(warning|error)[[:space:]]+(IL[23][0-9]{3}|NETSDK[0-9]+)' /tmp/consumer.log; then echo 'AOT/trim/SDK diagnostic found' >&2; exit 1; fi
binary="tests/ConsumerSample/bin/Release/net10.0/$rid/publish/ConsumerSample"
test -x "$binary"
"$binary" > /tmp/native.out
printf 'Native output:\n'; cat /tmp/native.out
diff -u /tmp/baseline.out /tmp/native.out
printf 'Native size (bytes): '; wc -c < "$binary"
ldd "$binary" > /tmp/ldd.out
cat /tmp/ldd.out
if grep -i libcoreclr /tmp/ldd.out; then echo 'managed runtime dependency found' >&2; exit 1; fi
provider_status=0
if publish tests/ProviderContracts/ProviderContracts.csproj /tmp/provider.log; then
  if grep -Ei '(warning|error)[[:space:]]+(IL[23][0-9]{3}|NETSDK[0-9]+)' /tmp/provider.log; then provider_status=1; fi
  provider_binary="tests/ProviderContracts/bin/Release/net10.0/$rid/publish/ProviderContracts"
  if [ ! -x "$provider_binary" ]; then
    echo "ProviderContracts native binary missing" >&2; provider_status=1
  else
    printf "ProviderContracts native output:\n"
    if ! "$provider_binary"; then provider_status=1; fi
    ldd "$provider_binary" > /tmp/provider-ldd.out
    cat /tmp/provider-ldd.out
    if grep -i libcoreclr /tmp/provider-ldd.out; then echo "managed runtime dependency found" >&2; provider_status=1; fi
  fi
else
  provider_status=1
fi
printf '%s\n' 'namespace AotNegativeControl; public static class Mutant { public static System.Type Unsafe(System.Type t) => typeof(System.Collections.Generic.List<>).MakeGenericType(t); }' > src/Linq.Lite/AotNegativeControl.cs
if publish tests/ProviderContracts/ProviderContracts.csproj /tmp/negative.log; then echo 'Negative control unexpectedly passed' >&2; exit 1; fi
if ! grep -E 'AotNegativeControl.cs.*error IL(2|3)[0-9]{3}' /tmp/negative.log; then echo 'Negative control failed without the expected IL error' >&2; exit 1; fi
rm src/Linq.Lite/AotNegativeControl.cs
if [ "$provider_status" -ne 0 ]; then echo 'ProviderContracts proof failed' >&2; exit 1; fi
printf '%s\n' 'PASS: offline NativeAOT proof and negative control'
