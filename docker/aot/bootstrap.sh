#!/bin/sh
set -eu
root=$(CDPATH= cd -- "$(dirname -- "$0")/../.." && pwd -P)
tmp=$(mktemp)
trap 'rm -f "$tmp"' EXIT HUP INT TERM
docker build --iidfile "$tmp" - < "$root/docker/aot/Dockerfile"
image=$(cat "$tmp")
case "$image" in sha256:*) ;; *) echo 'Unexpected image ID' >&2; exit 1 ;; esac
mkdir -p "$root/docker/aot/obj"

printf '%s\n' "$image" > "$root/docker/aot/obj/image-id"
printf 'AOT image: %s\n' "$image"
