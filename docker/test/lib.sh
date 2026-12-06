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
run_results_container() {
    docker run --rm --network none --pull never --cap-drop ALL --security-opt no-new-privileges \
        --pids-limit 512 --memory 4g \
        -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 \
        --mount "type=bind,src=$root,dst=/source,readonly" \
        --mount "type=bind,src=$results,dst=$results_path" "$IMAGE_REF" "$@"
}
check_results() {
    {
        while IFS= read -r line || [ -n "$line" ]; do printf '%s\n' "$line"; done < "$root/docker/test/tools/runner-tools.cs"
        printf '%s\n' 'RUNNER-END-OF-TOOL'
        printf '%s\n' "$output"
    } | docker run --rm -i --network none --pull never --cap-drop ALL --security-opt no-new-privileges \
        --pids-limit 512 --memory 4g \
        -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 \
        --mount "type=bind,src=$results,dst=/results,readonly" "$IMAGE_REF" \
        /bin/sh -c '
            set -eu
            awk '\''($5 == "/results" || index($5, "/results/") == 1) && ("," $6 "," !~ /,ro,/) { bad=1 } END { if (bad) exit 1 }'\'' /proc/self/mountinfo || { echo "runner: writable results mount" >&2; exit 1; }
            mkdir /tmp/tools
            while IFS= read -r line; do
                [ "$line" = RUNNER-END-OF-TOOL ] && break
                printf "%s\n" "$line"
            done > /tmp/tools/runner-tools.cs
            cat > /tmp/console
            chmod 444 /tmp/tools/runner-tools.cs
            if ( : >> /tmp/tools/runner-tools.cs ) 2>/dev/null; then
                echo "runner: checker tool is writable" >&2
                exit 1
            fi
            cd /tmp/tools
            dotnet run runner-tools.cs -- "$1" /results /tmp/console
        ' sh "$1"
}
