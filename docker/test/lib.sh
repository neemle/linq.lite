#!/bin/sh
IMAGE_REF='mcr.microsoft.com/dotnet/sdk:10.0.100@sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71'
prepare_image() {
    if ! docker info >/dev/null 2>&1; then
        echo 'runner: Docker daemon unavailable' >&2
        return 1
    fi
    if ! docker image inspect "$IMAGE_REF" >/dev/null 2>&1; then
        if ! docker pull -q "$IMAGE_REF" >/dev/null; then
            echo 'runner: image pull failed' >&2
            return 1
        fi
    fi
    image=$(docker image inspect --format '{{.Id}}' "$IMAGE_REF") || { echo 'runner: image inspect failed' >&2; return 1; }
    case $image in
        sha256:*) image_hex=${image#sha256:} ;;
        *) echo 'runner: unexpected image reference' >&2; return 1 ;;
    esac
    case $image_hex in
        ''|*[!0123456789abcdefABCDEF]*) echo 'runner: unexpected image reference' >&2; return 1 ;;
    esac
    if [ "${#image_hex}" -ne 64 ]; then echo 'runner: unexpected image reference' >&2; return 1; fi
    printf 'IMAGE: ref=%s id=%s\n' "$IMAGE_REF" "$image"
}
run_container() {
    docker run --rm --network none --pull never --cap-drop ALL --security-opt no-new-privileges \
        --pids-limit 512 --memory 4g \
        -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 \
        --mount "type=bind,src=$root,dst=/source,readonly" "$IMAGE_REF" "$@"
}
