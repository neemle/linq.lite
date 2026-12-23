#!/usr/bin/env bash
# Publishes a console project (default samples/Demo) as a static musl NativeAOT binary alone in a scratch image, per mode, and compares its run with the expected file; usage: demo-aot.sh <channel> [off|on|both] [name] [run args]; env OPTIMIZATION, MSBUILD_EXTRA, DEMO_OUT (absolute dir that receives <mode>/<binary> and <mode>/output.txt), DEMO_GEN (absolute dir that receives on/gen, the generated sources of the generator-on build), AOT_PROJECT, AOT_BIN, AOT_EXPECT (empty skips the comparison).
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: demo-aot.sh <channel> [off|on|both] [name] [run args]}
channel=${channel%.x}
mode=${2:-both}
name=${3:-demo-aot}
shift $(( $# < 3 ? $# : 3 ))
project=${AOT_PROJECT-samples/Demo} bin=${AOT_BIN-Demo} expect=${AOT_EXPECT-samples/Demo/expected.txt}
version=$(scripts/demo-version.sh)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
build() {
  docker build -f docker/demo-aot.Dockerfile --progress=plain --build-arg CHANNEL="$channel" --build-arg LINQLITE_VERSION="$version" \
    --build-arg LINQLITE_ENABLED="$enabled" --build-arg OPTIMIZATION="${OPTIMIZATION-Size}" --build-arg MSBUILD_EXTRA="${MSBUILD_EXTRA-}" --build-arg PROJECT="$project" --build-arg BIN="$bin" "$@" . >> "$work/$m.log" 2>&1 || { cat "$work/$m.log" >&2; exit 1; }
}
aot() {
  local m=$1 enabled=false img layer files; shift
  [ "$m" = on ] && enabled=true
  img=$name-$m-${channel//./-}
  build --target app -t "$img"
  build --target info --output "type=local,dest=$work/$m"
  if [ -n "${DEMO_GEN-}" ] && [ "$m" = on ]; then build --target gen --output "type=local,dest=$DEMO_GEN/$m/gen"; fi
  mkdir "$work/$m-image"
  docker save "$img" | tar -x -C "$work/$m-image"
  layer=$work/$m-image/$(jq -r '.[0].Layers | if length == 1 then .[0] else empty end' "$work/$m-image/manifest.json")
  files=$(tar -tf "$layer" | grep -vc '/$' || true)
  [ "$files" -eq 1 ] || { echo "$m: image holds $files files, expected 1" >&2; exit 1; }
  tar -xOf "$layer" app | file -b - | grep -Eq 'statically linked|static-pie linked' || { echo "$m: binary is not static" >&2; exit 1; }
  if [ -n "${DEMO_OUT-}" ]; then mkdir -p "$DEMO_OUT/$m"; tar -xOf "$layer" app > "$DEMO_OUT/$m/$bin"; chmod +x "$DEMO_OUT/$m/$bin"; fi
  docker run --rm "$img" "$@" > "$work/$m.out"
  [ -z "${DEMO_OUT-}" ] || cp "$work/$m.out" "$DEMO_OUT/$m/output.txt"
  if [ $# -eq 0 ] && [ -n "$expect" ]; then
    cmp "$work/$m.out" "$expect" || { echo "$m: output differs from $expect" >&2; diff "$work/$m.out" "$expect" >&2 || true; exit 1; }
  fi
  echo "$channel $m: $(cat "$work/$m/info.txt")"
}
for m in off on; do
  [ "$mode" = both ] || [ "$mode" = "$m" ] || continue
  aot "$m" "$@"
done
