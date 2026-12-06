#!/bin/sh
set -eu
root=$(CDPATH= cd -- "$(dirname -- "$0")/../.." && pwd -P)
image=$(cat "$root/docker/aot/obj/image-id")
case "$image" in sha256:*) ;; *) echo 'Invalid image ID; run bootstrap.sh' >&2; exit 1 ;; esac
docker run --rm --pull never --network none --cap-drop ALL --security-opt no-new-privileges \
  --pids-limit 512 --memory 4g -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 \
  --mount "type=bind,src=$root,dst=/source,readonly" "$image" /bin/sh /source/docker/aot/proof.sh
