#!/usr/bin/env bash
# Publishes samples/Demo as a static musl NativeAOT binary alone in a scratch image, per mode, and compares its run with expected.txt; usage: demo-aot.sh <channel> [off|on|both] [name] [run args]; env OPTIMIZATION, MSBUILD_EXTRA, and DEMO_OUT (absolute dir that receives <mode>/Demo, the extracted binary).
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: demo-aot.sh <channel> [off|on|both] [name] [run args]}
channel=${channel%.x}
mode=${2:-both}
name=${3:-demo-aot}
shift $(( $# < 3 ? $# : 3 ))
version=$(scripts/demo-version.sh)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
build() {
  docker build -f docker/demo-aot.Dockerfile --progress=plain --build-arg CHANNEL="$channel" --build-arg LINQLITE_VERSION="$version" \
    --build-arg LINQLITE_ENABLED="$enabled" --build-arg OPTIMIZATION="${OPTIMIZATION-Size}" --build-arg MSBUILD_EXTRA="${MSBUILD_EXTRA-}" "$@" . >> "$work/$m.log" 2>&1 || { cat "$work/$m.log" >&2; exit 1; }
}
aot() {
  local m=$1 enabled=false img layer files; shift
  [ "$m" = on ] && enabled=true
  img=$name-$m-${channel//./-}
  build --target app -t "$img"
  build --target info --output "type=local,dest=$work/$m"
  mkdir "$work/$m-image"
  docker save "$img" | tar -x -C "$work/$m-image"
  layer=$work/$m-image/$(jq -r '.[0].Layers | if length == 1 then .[0] else empty end' "$work/$m-image/manifest.json")
  files=$(tar -tf "$layer" | grep -vc '/$' || true)
  [ "$files" -eq 1 ] || { echo "$m: image holds $files files, expected 1" >&2; exit 1; }
  tar -xOf "$layer" Demo | file -b - | grep -Eq 'statically linked|static-pie linked' || { echo "$m: binary is not static" >&2; exit 1; }
  if [ -n "${DEMO_OUT-}" ]; then mkdir -p "$DEMO_OUT/$m"; tar -xOf "$layer" Demo > "$DEMO_OUT/$m/Demo"; chmod +x "$DEMO_OUT/$m/Demo"; fi
  docker run --rm "$img" "$@" > "$work/$m.out"
  if [ $# -eq 0 ]; then
    cmp "$work/$m.out" samples/Demo/expected.txt || { echo "$m: output differs from expected.txt" >&2; diff "$work/$m.out" samples/Demo/expected.txt >&2 || true; exit 1; }
  fi
  echo "$channel $m: $(cat "$work/$m/info.txt")"
}
for m in off on; do
  [ "$mode" = both ] || [ "$mode" = "$m" ] || continue
  aot "$m" "$@"
done
