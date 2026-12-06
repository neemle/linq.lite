#!/bin/sh
set -eu
root=$(CDPATH= cd -- "$(dirname -- "$0")/../.." && pwd)
if [ "${1-}" = --red-first ]; then
    # These independent probes must reject the pre-R2 runner before it is changed.
    result=0
    probe=$(mktemp -d)
    trap 'rm -rf "$probe"' EXIT
    mkdir "$probe/bin"
    cat > "$probe/bin/docker" <<'STUB'
#!/bin/sh
printf '%s\n' "$*" >> "$PROBE_LOG"
case "$1" in
    info) exit 0 ;;
    build) printf 'sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n'; exit 0 ;;
    image) [ "${PROBE_ABSENT-0}" = 0 ] || [ -e "$PROBE_STATE" ] || exit 1; printf 'sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n'; exit 0 ;;
    pull) [ "${PROBE_PULL_EXIT-0}" = 0 ] || exit "$PROBE_PULL_EXIT"; : > "$PROBE_STATE"; exit 0 ;;
    run) exit 0 ;;
esac
exit 1
STUB
    chmod +x "$probe/bin/docker"
    PROBE_LOG=$probe/log; PROBE_STATE=$probe/state; export PROBE_LOG PROBE_STATE
    PATH="$probe/bin:$PATH" sh "$root/docker/test/run.sh" security > "$probe/out" 2>&1 || :
    if [ -e "$root/docker/test/Dockerfile" ] || grep -Eq 'docker (build|buildx|commit|load|import)' "$root/docker/test/lib.sh"; then
        echo 'RED V1: build or Dockerfile present'; result=1
    fi
    if grep -q '^build ' "$probe/log" || ! grep '^run ' "$probe/log" | grep -q -- '--network none.*--pull never'; then
        echo 'RED V2: build used or pull-never missing'; result=1
    fi
    if [ -e "$root/eng/scripts/verify.py" ] || [ -e "$root/docker/test/check-trx.py" ] || [ -e "$root/docker/test/count-packages.py" ] || grep -q python "$root/docker/test/stage.sh"; then
        echo 'RED V3: Python runner path present'; result=1
    fi
    if ! grep -q '^IMAGE: ref=' "$probe/out"; then
        echo 'RED IMAGE: identity line missing'; result=1
    fi
    if grep -q '^pull ' "$probe/log" || grep -q '^build ' "$probe/log" || ! grep -q '^image inspect ' "$probe/log"; then
        echo 'RED PULL-PRESENT: image inspection or no-pull policy missing'; result=1
    fi
    : > "$probe/log"
    PROBE_ABSENT=1 PATH="$probe/bin:$PATH" sh "$root/docker/test/run.sh" security > "$probe/out" 2>&1 || :
    if ! grep -q '^pull -q ' "$probe/log" || ! grep -q '^run ' "$probe/log"; then
        echo 'RED PULL-SUCCESS: absent image was not pulled before run'; result=1
    fi
    rm -f "$PROBE_STATE"
    : > "$probe/log"
    PROBE_ABSENT=1 PROBE_PULL_EXIT=1 PATH="$probe/bin:$PATH" sh "$root/docker/test/run.sh" security > "$probe/out" 2>&1 || :
    if ! grep -q '^pull -q ' "$probe/log" || grep -q '^run ' "$probe/log" || ! grep -q 'runner: image pull failed' "$probe/out"; then
        echo 'RED PULL: conditional digest pull missing'; result=1
    fi
    exit "$result"
fi
runner=$root/docker/test/run.sh
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
trap 'exit 130' HUP INT TERM
fail() { echo "FAIL: $*" >&2; exit 1; }
pass() { echo "PASS: $*"; }
# Capture both ignored files and contents, without relying on git's tracked-only view.
snapshot() {
    (cd "$root" && git status --porcelain --ignored && find . -type f ! -path './.git/*' -print0 | sort -z | xargs -0 shasum -a 256) > "$1"
}
snapshot "$tmp/before"
# A fake Docker proves invalid arguments are rejected before even a preflight call.
mkdir "$tmp/bin"
printf '#!/bin/sh\necho called >> "%s"\nexit 99\n' "$tmp/docker-called" > "$tmp/bin/docker"
chmod +x "$tmp/bin/docker"
for arg in unknown '' 'integration; x' '../x' Integration --help curl ui; do
    if PATH="$tmp/bin:$PATH" sh "$runner" "$arg" >"$tmp/out" 2>&1; then fail "argument [$arg] accepted"; fi
    grep -q 'Usage:' "$tmp/out" || fail "no usage for [$arg]"
done
for mode in missing extra; do
    if [ "$mode" = missing ]; then
        if PATH="$tmp/bin:$PATH" sh "$runner" >"$tmp/out" 2>&1; then fail 'missing argument accepted'; fi
    else
        if PATH="$tmp/bin:$PATH" sh "$runner" lint unit >"$tmp/out" 2>&1; then fail 'extra argument accepted'; fi
    fi
    grep -q 'Usage:' "$tmp/out" || fail "no usage for $mode"
done
[ ! -e "$tmp/docker-called" ] || fail 'invalid arguments called Docker'
pass 'argument validation precedes Docker'
if DOCKER_HOST=unix:///nonexistent sh "$runner" lint >"$tmp/out" 2>&1; then fail 'unavailable daemon accepted'; fi
grep -q 'runner:' "$tmp/out" || fail 'daemon error lacks runner marker'
pass 'unavailable daemon'
# The copy includes tracked and non-ignored untracked files, including current edits.
mkdir "$tmp/tree"
(cd "$root" && git ls-files -co --exclude-standard | while IFS= read -r file; do [ ! -f "$file" ] || printf "%s\n" "$file"; done | tar -T - -cf -) | (cd "$tmp/tree" && tar -xf -)
copy=$tmp/tree
for stage in lint unit integration production security; do
    code=0
    sh "$runner" "$stage" >"$tmp/base-$stage" 2>&1 || code=$?
    printf '%s\n' "$code" > "$tmp/code-$stage"
    printf 'BASELINE %s exit=%s\n' "$stage" "$code"
    tail -n 5 "$tmp/base-$stage"
done
[ "$(cat "$tmp/code-unit")" -ne 0 ] && grep -q NO-TESTS-EXECUTED "$tmp/base-unit" || fail 'unit did not reject zero executed tests'
pass 'unit zero tests'
# Probe through the exact shared run flags; only the image and command differ from a stage.
. "$root/docker/test/lib.sh"
prepare_image
case $image in
    sha256:*) image_hex=${image#sha256:} ;;
    *) fail 'built image reference is not sha256:<hex>' ;;
esac
case $image_hex in
    ''|*[!0123456789abcdefABCDEF]*) fail 'built image reference is not sha256:<hex>' ;;
esac
pass 'built image reference is an image ID'
if docker image inspect alpine:latest >/dev/null 2>&1 || docker pull alpine:latest >/dev/null 2>&1; then
    docker tag alpine:latest linq-lite-test:10.0.100 || fail 'could not create legacy tag'
    legacy_status=0
    run_container /bin/sh -c '. /etc/os-release; [ "$ID" = ubuntu ]' >"$tmp/out" 2>&1 || legacy_status=$?
    docker rmi linq-lite-test:10.0.100 >/dev/null || fail 'could not remove legacy tag'
    [ "$legacy_status" -eq 0 ] || fail 'legacy retag changed the image used by the runner'
    pass 'legacy retag cannot change the built image'
else
    echo 'SKIP: legacy retag isolation: alpine:latest could not be obtained'
fi
mkdir "$tmp/writable"
if docker run --rm --network none --cap-drop ALL --security-opt no-new-privileges \
    --pids-limit 512 --memory 4g \
    -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 \
    --mount "type=bind,src=$root,dst=/source,readonly" \
    --mount "type=bind,src=$tmp/writable,dst=/source/docker/test/fixtures/passed" \
    "$image" /bin/sh /source/docker/test/stage.sh production >"$tmp/out" 2>&1; then fail 'writable submount accepted'; fi
grep -q '^runner: writable mount under /source: /source/docker/test/fixtures/passed$' "$tmp/out" || fail 'writable submount lacks runner marker'
if grep -q 'dotnet build' "$tmp/out"; then fail 'build ran after writable submount'; fi
pass 'writable submount stops stage'
if mkdir "$tmp/a:b" 2>/dev/null; then
    (cd "$root" && git ls-files | tar -T - -cf -) | (cd "$tmp/a:b" && tar -xf -)
    sh "$tmp/a:b/docker/test/run.sh" security >"$tmp/out" 2>&1 || fail 'colon path security stage'
    pass 'colon path security stage'
else
    pass 'skip colon path: filesystem cannot create directory with colon'
fi
if run_container /bin/sh -c 'mkdir /tmp/stub; printf "#!/bin/sh\nexit 3\n" > /tmp/stub/tar; chmod +x /tmp/stub/tar; PATH=/tmp/stub:$PATH /bin/sh /source/docker/test/stage.sh production' >"$tmp/out" 2>&1; then fail 'source copy failure accepted'; fi
grep -q '^runner: source copy failed$' "$tmp/out" || fail 'source copy failure lacks runner marker'
if grep -q 'dotnet build' "$tmp/out"; then fail 'build ran after source copy failure'; fi
if grep -q '^CHECKED:' "$tmp/out"; then fail 'stage ran after source copy failure'; fi
pass 'source copy failure stops stage'
FAKE_SECRET=linq12-secret; export FAKE_SECRET
run_container /bin/sh -c '[ -z "${FAKE_SECRET+x}" ] && [ ! -S /var/run/docker.sock ] && ! touch /source/.linq12-probe && ! python3 -c "import socket; socket.create_connection((\"1.1.1.1\", 53), 3)"' >"$tmp/probe" 2>&1 || fail 'network/env/read-only/socket probe'
pass 'network, environment, source and socket isolation'
for fixture in passed zero malformed failed missing; do
    code=0
    run_container python3 /source/docker/test/check-trx.py "/source/docker/test/fixtures/$fixture" >"$tmp/out" 2>&1 || code=$?
    if [ "$fixture" = passed ]; then [ "$code" -eq 0 ] || fail 'passing TRX fixture'; else [ "$code" -ne 0 ] || fail "$fixture TRX fixture"; fi
done
pass 'TRX fixtures'
# Mutate only copies of the tree and compare the restored result to the live baseline.
sed "s/assert 'null:source' in outputs\[0\]/assert 'LINQ12-impossible' in outputs[0]/" "$root/eng/scripts/verify.py" > "$copy/eng/scripts/verify.py"
code=0
sh "$copy/docker/test/run.sh" integration >"$tmp/mutant" 2>&1 || code=$?
[ "$code" -ne 0 ] && grep -q AssertionError "$tmp/mutant" || fail 'integration mutant'
cp "$root/eng/scripts/verify.py" "$copy/eng/scripts/verify.py"
code=0
sh "$copy/docker/test/run.sh" integration >"$tmp/restored" 2>&1 || code=$?
[ "$code" -eq "$(cat "$tmp/code-integration")" ] || fail 'integration restore differs from baseline'
pass 'integration mutant red and restored baseline'
# The copied tree has no .git; select a source file directly.
source_file=$(cd "$copy" && find src -name '*.cs' | head -n 1)
cp "$copy/$source_file" "$tmp/source-original"
printf '\nthis is not valid C sharp syntax\n' >> "$copy/$source_file"
for stage in production lint; do
    code=0
    sh "$copy/docker/test/run.sh" "$stage" >"$tmp/mutant" 2>&1 || code=$?
    [ "$code" -ne 0 ] || fail "$stage compile mutant"
done
cp "$tmp/source-original" "$copy/$source_file"
for stage in production lint; do
    code=0
    sh "$copy/docker/test/run.sh" "$stage" >"$tmp/restored" 2>&1 || code=$?
    [ "$code" -eq "$(cat "$tmp/code-$stage")" ] || fail "$stage restore differs from baseline"
done
pass 'compile mutant red and restored baselines'
sed 's/10\.0\.100/10.0.999/' "$root/global.json" > "$copy/global.json"
if sh "$copy/docker/test/run.sh" production >"$tmp/out" 2>&1; then fail 'SDK mismatch accepted'; fi
grep -q 'runner:' "$tmp/out" || fail 'SDK mismatch lacks runner marker'
pass 'SDK mismatch'
printf '%s\n' '{"sdk":{"rollForward":"disable"}}' > "$copy/global.json"
if sh "$copy/docker/test/run.sh" production >"$tmp/out" 2>&1; then fail 'missing SDK version accepted'; fi
grep -q 'runner:' "$tmp/out" || fail 'missing SDK version lacks runner marker'
pass 'missing SDK version'
rm "$copy/global.json"
if sh "$copy/docker/test/run.sh" production >"$tmp/out" 2>&1; then fail 'missing global.json accepted'; fi
grep -q 'runner:' "$tmp/out" || fail 'missing global.json lacks runner marker'
pass 'missing global.json'
cp "$root/global.json" "$copy/global.json"
snapshot "$tmp/after"
cmp -s "$tmp/before" "$tmp/after" || fail 'host tree changed'
pass 'host tree unchanged'
