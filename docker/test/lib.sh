#!/bin/sh
prepare_image() {
    if ! docker info >/dev/null 2>&1; then
        echo 'runner: Docker daemon unavailable' >&2
        return 1
    fi
    if ! image=$(docker build -q - < "$root/docker/test/Dockerfile"); then
        echo 'runner: image build or pull failed' >&2
        return 1
    fi
    case $image in
        sha256:*) image_hex=${image#sha256:} ;;
        *) echo 'runner: unexpected image reference' >&2; return 1 ;;
    esac
    case $image_hex in
        ''|*[!0123456789abcdefABCDEF]*) echo 'runner: unexpected image reference' >&2; return 1 ;;
    esac
}
run_container() {
    docker run --rm --network none --cap-drop ALL --security-opt no-new-privileges \
        --pids-limit 512 --memory 4g \
        -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 \
        --mount "type=bind,src=$root,dst=/source,readonly" "$image" "$@"
}
