#!/bin/sh
image=linq-lite-test:10.0.100
prepare_image() {
    if ! docker info >/dev/null 2>&1; then
        echo 'runner: Docker daemon unavailable' >&2
        return 1
    fi
    if ! docker build -t "$image" - < "$root/docker/test/Dockerfile"; then
        echo 'runner: image build or pull failed' >&2
        return 1
    fi
}
run_container() {
    docker run --rm --network none --cap-drop ALL --security-opt no-new-privileges \
        --pids-limit 512 --memory 4g \
        -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 \
        --mount "type=bind,src=$root,dst=/source,readonly" "$image" "$@"
}
