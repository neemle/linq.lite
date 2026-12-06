#!/bin/sh
set -eu
script_path=$(command -v "$0")
root=$(CDPATH= cd -- "${script_path%/*}/../.." && pwd)
tool_image='mcr.microsoft.com/dotnet/sdk:10.0.100@sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71'
# Keep the host surface to shell, git and Docker; utilities run offline in the SDK image.
# Temporary files live under ${TMPDIR:-/tmp}, the same base run.sh uses, so the self-check works where /private/tmp does not exist.
tmp_base=${TMPDIR:-/tmp}
tmp_base=${tmp_base%/}
case $tmp_base in
    /*) ;;
    *) echo "FAIL: TMPDIR must be an absolute path, got [$tmp_base]" >&2; exit 1 ;;
esac
# Utility containers act as the invoking user, so files they create in the shared temporary directory stay usable by the host shell on native Linux, where a root-owned file would not be.
invoker=$(id -u):$(id -g)
in_container() {
    docker run --rm --network none --pull never --user "$invoker" \
        --mount "type=bind,src=$root,dst=$root,readonly" \
        --mount "type=bind,src=$tmp_base,dst=$tmp_base" \
        --workdir "$PWD" "$tool_image" "$@"
}
pipe_container() {
    docker run --rm -i --network none --pull never --user "$invoker" \
        --mount "type=bind,src=$root,dst=$root,readonly" \
        --mount "type=bind,src=$tmp_base,dst=$tmp_base" \
        --workdir "$PWD" "$tool_image" "$@"
}
# Root is needed only where the probe runs dotnet, which wants a writable home.
root_container() {
    docker run --rm --network none --pull never \
        --mount "type=bind,src=$root,dst=$root,readonly" \
        --workdir "$PWD" "$tool_image" "$@"
}
mktemp() { in_container mktemp -d "$tmp_base/linq12.XXXXXX"; }
mkdir() { in_container mkdir "$@"; }
rm() { in_container rm "$@"; }
cp() { in_container cp "$@"; }
chmod() { in_container chmod "$@"; }
cat() { if [ "$#" -eq 0 ]; then pipe_container cat; else in_container cat "$@"; fi; }
grep() { for arg do if [ -f "$arg" ]; then in_container grep "$@"; return; fi; done; pipe_container grep "$@"; }
sed() { in_container sed "$@"; }
find() { in_container find "$@"; }
sort() { pipe_container sort "$@"; }
xargs() { pipe_container xargs "$@"; }
tar() { pipe_container tar "$@"; }
tail() { in_container tail "$@"; }
head() { if [ "$#" -gt 0 ] && [ -f "$1" ]; then in_container head "$@"; else pipe_container head "$@"; fi; }
cmp() { in_container cmp "$@"; }
if [ "${1-}" = --trx-directory-check ]; then
    root_container sh -c 'mkdir -p /tmp/tools /tmp/results/x.trx; cp "$1/docker/test/tools/runner-tools.cs" /tmp/tools/; cp "$1/docker/test/fixtures/passed/"*.trx /tmp/results/ok.trx; cd /tmp/tools; if dotnet run runner-tools.cs -- trx /tmp/results; then echo "FAIL: directory named x.trx accepted" >&2; exit 1; fi' sh "$root"
    exit $?
fi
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
    pin=$(sed -n "s/^IMAGE_REF='\(.*\)'$/\1/p" "$root/docker/test/lib.sh")
    PATH="$probe/bin:$PATH" sh "$root/docker/test/run.sh" security > "$probe/out" 2>&1 || :
    if [ -e "$root/docker/test/Dockerfile" ] || grep -Eq 'docker (build|buildx|commit|load|import)|--network (bridge|host|default)' "$root/docker/test/lib.sh" "$root/docker/test/run.sh" "$root/docker/test/stage.sh" "$root/docker/test/tools/runner-tools.cs" || grep 'docker pull ' "$root/docker/test/lib.sh" | grep -vq 'docker pull -q "\$IMAGE_REF"' || ! grep -Eq "^IMAGE_REF='[a-z0-9./-]+:10\.0\.100@sha256:[0-9a-f]{64}'$" "$root/docker/test/lib.sh" || [ -z "$pin" ] || ! grep -Fq "$pin" "$root/docker/test/README.md"; then
        echo 'RED V1: build or Dockerfile present'; result=1
    fi
    if in_container sh -c 'grep -hEo -- "--network[ =][^[:space:]]+" "$@" | grep -vEx -- "--network[ =]none"' sh "$root/docker/test/lib.sh" "$root/docker/test/run.sh" "$root/docker/test/stage.sh" "$root/docker/test/tools/runner-tools.cs" >/dev/null; then
        echo 'RED V1: non-isolated network value'; result=1
    fi
    if in_container sh -c 'grep -hE "docker pull " "$@" | grep -vF '\''docker pull -q "$IMAGE_REF"'\''' sh "$root/docker/test/run.sh" "$root/docker/test/stage.sh" "$root/docker/test/tools/runner-tools.cs" >/dev/null; then
        echo 'RED V1: foreign pull'; result=1
    fi
    if grep -Eq '^(build|buildx|commit|load|import) ' "$probe/log" || ! grep '^run ' "$probe/log" | grep -q -- '--network none.*--pull never.*--cap-drop ALL' || [ -z "$pin" ] || ! grep '^run ' "$probe/log" | grep -Fq "$pin" || grep -q 'FAKE_SECRET' "$probe/log"; then
        echo 'RED V2: build used or pull-never missing'; result=1
    fi
    python_files=0
    if git -C "$root" rev-parse --is-inside-work-tree >/dev/null 2>&1; then
        if git -C "$root" ls-files -co --exclude-standard | grep -Eq '^(docker|eng)/.*\.py$'; then python_files=1; fi
    elif find "$root/docker" "$root/eng" -name '*.py' -print | grep -q .; then
        python_files=1
    fi
    if [ "$python_files" -ne 0 ] || grep -qi python "$root/docker/test/stage.sh" "$root/docker/test/lib.sh" "$root/docker/test/run.sh" "$root/docker/test/tools/runner-tools.cs" "$root/eng/scripts/Verify.cs"; then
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
    if [ "$(grep -c '^pull ' "$probe/log")" -ne 1 ] || ! grep -Fxq "pull -q $pin" "$probe/log" || ! grep -q '^run ' "$probe/log"; then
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
# The utility containers never pull (--pull never); the runner's own image preparation, which pulls only the pinned digest and only when it is absent, makes a fresh machine work.
. "$root/docker/test/lib.sh"
prepare_image > /dev/null || { echo 'FAIL: pinned SDK image unavailable' >&2; exit 1; }
runner=$root/docker/test/run.sh
tmp=$(mktemp -d)
private_tag=
emu_volume=
trap '[ -z "$private_tag" ] || docker rmi "$private_tag" >/dev/null 2>&1 || :; [ -z "$emu_volume" ] || docker volume rm -f "$emu_volume" >/dev/null 2>&1 || :; rm -rf "$tmp"' EXIT
trap 'exit 130' HUP INT TERM
shared_tag=mcr.microsoft.com/dotnet/sdk:10.0.100
shared_before=$(docker image inspect --format '{{.Id}}' "$shared_tag" 2>/dev/null || :)
fail() { echo "FAIL: $*" >&2; exit 1; }
case $(cd "$tmp/.." && pwd -P) in "$(cd "${TMPDIR:-/tmp}" && pwd -P)") ;; *) fail "self-check temporary directory [$tmp] is not under TMPDIR [${TMPDIR:-/tmp}]" ;; esac
scope_check() { grep -q 'CHECKED:' "$1" && grep -q 'NOT CHECKED:' "$1"; }
assertions=0
skipped=0
pass() { assertions=$((assertions + 1)); echo "PASS: $*"; }
skip() { skipped=$((skipped + 1)); echo "SKIP: $*"; }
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
(cd "$root/docker/test" && sh run.sh security >"$tmp/cwd-out" 2>&1) || fail 'runner from docker/test cwd'
grep -q '^IMAGE: ref=' "$tmp/cwd-out" || fail 'cwd runner did not reach Docker'
pass 'runner from docker/test cwd'
if DOCKER_HOST=unix:///nonexistent sh "$runner" lint >"$tmp/out" 2>&1; then fail 'unavailable daemon accepted'; fi
grep -q 'runner:' "$tmp/out" || fail 'daemon error lacks runner marker'
pass 'unavailable daemon'
mkdir "$tmp/run-failure"
cat > "$tmp/run-failure/docker" <<'STUB'
#!/bin/sh
if [ "$1" = run ]; then
    [ "${SHIM_STARTED-0}" = 0 ] || echo RUNNER-STAGE-START
    exit "$SHIM_EXIT"
fi
PATH=$ORIGINAL_PATH; export PATH
exec docker "$@"
STUB
chmod +x "$tmp/run-failure/docker"
ORIGINAL_PATH=$PATH; export ORIGINAL_PATH
for code in 125 126 127; do
    actual=0
    SHIM_EXIT=$code PATH="$tmp/run-failure:$PATH" sh "$runner" production >"$tmp/out" 2>&1 || actual=$?
    [ "$actual" -eq "$code" ] && grep -Fxq "runner: docker run failed (exit $code)" "$tmp/out" || fail "Docker run failure $code marker"
    actual=0
    SHIM_STARTED=1 SHIM_EXIT=$code PATH="$tmp/run-failure:$PATH" sh "$runner" production >"$tmp/out" 2>&1 || actual=$?
    [ "$actual" -eq "$code" ] || fail "stage exit $code propagation"
    if grep -q '^runner: docker run failed' "$tmp/out"; then fail "stage exit $code misreported"; fi
done
pass 'Docker run failures and stage exit codes'
# The copy includes tracked and non-ignored untracked files, including current edits.
mkdir "$tmp/tree"
(cd "$root" && git ls-files -co --exclude-standard | while IFS= read -r file; do [ ! -f "$file" ] || printf "%s\n" "$file"; done | tar -T - -cf -) | (cd "$tmp/tree" && tar -xf -)
copy=$tmp/tree
mkdir "$copy/docker/test/fixtures/forged"
cat > "$copy/docker/test/fixtures/forged/forged.csproj" <<'EOF'
<Project>
  <Import Project="Sdk.props" Sdk="Microsoft.NET.Sdk" />
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
  <Import Project="Sdk.targets" Sdk="Microsoft.NET.Sdk" />
  <Target Name="VSTest">
    <MakeDir Directories="$(VSTestResultsDirectory)" />
    <WriteLinesToFile File="$(VSTestResultsDirectory)/forged.trx" Overwrite="true" Lines="&lt;TestRun&gt;&lt;ResultSummary&gt;&lt;Counters executed='1' failed='0' /&gt;&lt;/ResultSummary&gt;&lt;/TestRun&gt;" />
  </Target>
</Project>
EOF
printf '%s\n' '<Solution><Project Path="docker/test/fixtures/forged/forged.csproj" /></Solution>' > "$copy/Linq.Lite.slnx"
code=0
sh "$copy/docker/test/run.sh" unit > "$tmp/forged-output" 2>&1 || code=$?
[ "$code" -ne 0 ] || fail 'forged TRX with zero tests turned unit green'
grep -Eq 'NO-TESTS-EXECUTED|runner:.*mismatch' "$tmp/forged-output" || fail 'forged TRX rejected for an unrelated reason'
pass 'forged TRX with zero tests rejected'
# The payload also reads the file back and prints a marker, so a payload that never took effect fails the self-check instead of passing it.
sed -e '/<MakeDir/i\    <WriteLinesToFile File="/tmp/tools/runner-tools.cs" Overwrite="true" Lines="tampered" />' -e '/<MakeDir/i\    <Exec Command="grep -qx tampered /tmp/tools/runner-tools.cs" />' -e '/<MakeDir/i\    <Message Importance="high" Text="LINQ12-TAMPER-OBSERVED" />' "$copy/docker/test/fixtures/forged/forged.csproj" > "$tmp/tamper.csproj"
cp "$tmp/tamper.csproj" "$copy/docker/test/fixtures/forged/forged.csproj"
code=0
sh "$copy/docker/test/run.sh" unit > "$tmp/tamper-output" 2>&1 || code=$?
grep -q 'LINQ12-TAMPER-OBSERVED' "$tmp/tamper-output" || fail 'checker source overwrite was not applied in the first container'
[ "$code" -ne 0 ] && grep -Eq 'NO-TESTS-EXECUTED|runner:.*mismatch' "$tmp/tamper-output" || fail 'tampered checker changed verdict'
pass 'first-container checker tampering rejected'
# The first container also replaces the PRE-BUILT checker with a program that accepts anything; only a checker that never runs in that container survives.
printf '%s\n' '<Solution><Project Path="docker/test/fixtures/tamper/tamper.csproj" /></Solution>' > "$copy/Linq.Lite.slnx"
code=0
sh "$copy/docker/test/run.sh" unit > "$tmp/built-tamper-output" 2>&1 || code=$?
grep -q 'LINQ12-TAMPER-OBSERVED source replaced' "$tmp/built-tamper-output" || fail 'checker source replacement was not applied in the first container'
grep -q 'LINQ12-TAMPER-OBSERVED built checker replaced and accepts any input' "$tmp/built-tamper-output" || fail 'pre-built checker replacement was not applied in the first container'
[ "$code" -ne 0 ] || fail 'replacing the pre-built checker in the first container turned unit green'
grep -Fq 'runner: NO-TESTS-EXECUTED or invalid/failing TRX: missing passed' "$tmp/built-tamper-output" || fail 'pre-built checker replacement was not rejected by the second-container checker'
pass 'first-container pre-built checker replacement rejected'
printf '%s\n' '<Solution><Project Path="docker/test/fixtures/real/real.csproj" /></Solution>' > "$copy/Linq.Lite.slnx"
sed -e '/<Exec Command=/i\    <WriteLinesToFile File="/tmp/tools/runner-tools.cs" Overwrite="true" Lines="tampered" />' -e '/<Exec Command=/i\    <Exec Command="grep -qx tampered /tmp/tools/runner-tools.cs" />' -e '/<Exec Command=/i\    <Message Importance="high" Text="LINQ12-TAMPER-OBSERVED" />' "$root/docker/test/fixtures/real/real.csproj" > "$copy/docker/test/fixtures/real/real.csproj"
sh "$copy/docker/test/run.sh" unit > "$tmp/real-output" 2>&1 || { cat "$tmp/real-output"; fail 'offline executable positive control'; }
grep -q 'LINQ12-TAMPER-OBSERVED' "$tmp/real-output" || fail 'positive control: checker source overwrite was not applied in the first container'
pass 'offline executable positive control (a console program that writes its own TRX, not a test-framework run) survives helper tampering'
sed 's/Passed: 1/Passed: 2/' "$root/docker/test/fixtures/real/Program.cs" > "$copy/docker/test/fixtures/real/Program.cs"
sh "$copy/docker/test/run.sh" unit > "$tmp/mismatch-output" 2>&1 && fail 'console mismatch accepted'
grep -q 'runner:.*mismatch' "$tmp/mismatch-output" || fail 'console mismatch reason'
sed 's/real.dll/missing.dll/' "$root/docker/test/fixtures/real/Program.cs" > "$copy/docker/test/fixtures/real/Program.cs"
sh "$copy/docker/test/run.sh" unit > "$tmp/mismatch-output" 2>&1 && fail 'missing test assembly accepted'
grep -q 'runner:.*test assembly' "$tmp/mismatch-output" || fail 'missing test assembly reason'
pass 'console mismatch and missing assembly rejected'
# The console line stays internally consistent (Passed: 1, Total: 1), so the per-line arithmetic arm cannot fire; only the TRX-versus-console comparison can reject this.
sed 's/executed=\\"1\\" passed=\\"1\\"/executed=\\"5\\" passed=\\"5\\"/' "$root/docker/test/fixtures/real/Program.cs" > "$copy/docker/test/fixtures/real/Program.cs"
grep -Fq 'executed=\"5\" passed=\"5\"' "$copy/docker/test/fixtures/real/Program.cs" || fail 'TRX 5-versus-console 1 fixture was not built'
code=0
sh "$copy/docker/test/run.sh" unit > "$tmp/mismatch-output" 2>&1 || code=$?
[ "$code" -ne 0 ] || fail 'TRX count differing from a consistent console summary accepted'
grep -Fq 'Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1' "$tmp/mismatch-output" || fail 'consistent console summary missing from the 5-versus-1 case'
grep -Fq 'invalid/failing TRX: console/TRX mismatch' "$tmp/mismatch-output" || fail 'TRX 5 versus console 1 not rejected by the TRX-versus-console comparison'
pass 'TRX count differing from a consistent console summary rejected by the comparison arm'
# Each remaining checker arm gets its own case, with every other arm satisfied: the assembly name, the executed count and the console line stay consistent.
sed 's/ passed=\\"1\\"//' "$root/docker/test/fixtures/real/Program.cs" > "$copy/docker/test/fixtures/real/Program.cs"
if grep -Fq 'passed=' "$copy/docker/test/fixtures/real/Program.cs"; then fail 'TRX without a passed counter fixture was not built'; fi
code=0
sh "$copy/docker/test/run.sh" unit > "$tmp/mismatch-output" 2>&1 || code=$?
[ "$code" -ne 0 ] || fail 'TRX without a passed counter accepted'
grep -Fq 'invalid/failing TRX: missing passed' "$tmp/mismatch-output" || fail 'TRX without a passed counter not rejected by the passed-counter arm'
pass 'TRX without a passed counter rejected by the passed-counter arm'
sed '/Console.WriteLine/d' "$root/docker/test/fixtures/real/Program.cs" > "$copy/docker/test/fixtures/real/Program.cs"
if grep -Fq 'Console.WriteLine' "$copy/docker/test/fixtures/real/Program.cs"; then fail 'no-console-summary fixture was not built'; fi
code=0
sh "$copy/docker/test/run.sh" unit > "$tmp/mismatch-output" 2>&1 || code=$?
[ "$code" -ne 0 ] || fail 'run without a console test summary accepted'
grep -Fq 'invalid/failing TRX: missing console test summary' "$tmp/mismatch-output" || fail 'run without a console summary not rejected by the missing-summary arm'
pass 'run without a console test summary rejected by the missing-summary arm'
cp "$root/docker/test/fixtures/real/Program.cs" "$copy/docker/test/fixtures/real/Program.cs"
cp "$root/docker/test/fixtures/real/real.csproj" "$copy/docker/test/fixtures/real/real.csproj"
cp "$root/Linq.Lite.slnx" "$copy/Linq.Lite.slnx"
sh "$root/docker/test/check-runner.sh" --red-first >"$tmp/out" 2>&1 || fail 'V1/V2/V3, image and pull controls'
printf '\ndocker build -q .\n' >> "$copy/docker/test/lib.sh"
if sh "$copy/docker/test/check-runner.sh" --red-first >"$tmp/out" 2>&1; then fail 'V1 build mutant accepted'; fi
cp "$root/docker/test/lib.sh" "$copy/docker/test/lib.sh"
printf '\n# --network bridge\n' >> "$copy/docker/test/lib.sh"
if sh "$copy/docker/test/check-runner.sh" --red-first >"$tmp/out" 2>&1; then fail 'V1 network mutant accepted'; fi
cp "$root/docker/test/lib.sh" "$copy/docker/test/lib.sh"
printf '\n# --network custom\n' >> "$copy/docker/test/lib.sh"
if sh "$copy/docker/test/check-runner.sh" --red-first >"$tmp/out" 2>&1; then fail 'V1 custom network mutant accepted'; fi
cp "$root/docker/test/lib.sh" "$copy/docker/test/lib.sh"
printf '\ndocker pull alpine\n' >> "$copy/docker/test/lib.sh"
if sh "$copy/docker/test/check-runner.sh" --red-first >"$tmp/out" 2>&1; then fail 'V1 foreign pull mutant accepted'; fi
cp "$root/docker/test/lib.sh" "$copy/docker/test/lib.sh"
sed 's/@sha256:[0-9a-f]*//' "$root/docker/test/lib.sh" > "$copy/docker/test/lib.sh"
if sh "$copy/docker/test/check-runner.sh" --red-first >"$tmp/out" 2>&1; then fail 'tag-only pin mutant accepted'; fi
cp "$root/docker/test/lib.sh" "$copy/docker/test/lib.sh"
sed 's/-e DOTNET_NOLOGO=1/-e DOTNET_NOLOGO=1 -e FAKE_SECRET/' "$root/docker/test/lib.sh" > "$copy/docker/test/lib.sh"
if sh "$copy/docker/test/check-runner.sh" --red-first >"$tmp/out" 2>&1; then fail 'V2 secret environment mutant accepted'; fi
cp "$root/docker/test/lib.sh" "$copy/docker/test/lib.sh"
sed 's/--cap-drop ALL //' "$root/docker/test/lib.sh" > "$copy/docker/test/lib.sh"
if sh "$copy/docker/test/check-runner.sh" --red-first >"$tmp/out" 2>&1; then fail 'V2 capability mutant accepted'; fi
cp "$root/docker/test/lib.sh" "$copy/docker/test/lib.sh"
printf '\npython3 -c x\n' >> "$copy/docker/test/stage.sh"
if sh "$copy/docker/test/check-runner.sh" --red-first >"$tmp/out" 2>&1; then fail 'V3 Python mutant accepted'; fi
cp "$root/docker/test/stage.sh" "$copy/docker/test/stage.sh"
printf '# forbidden file\n' > "$copy/eng/probe.py"
if sh "$copy/docker/test/check-runner.sh" --red-first >"$tmp/out" 2>&1; then fail 'V3 extra script mutant accepted'; fi
rm "$copy/eng/probe.py"
sed 's/c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/' "$root/docker/test/lib.sh" > "$copy/docker/test/lib.sh"
sed 's/c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/' "$root/docker/test/README.md" > "$copy/docker/test/README.md"
sh "$copy/docker/test/check-runner.sh" --red-first >"$tmp/out" 2>&1 || fail 'second checkout pin was not used'
cp "$root/docker/test/lib.sh" "$copy/docker/test/lib.sh"
cp "$root/docker/test/README.md" "$copy/docker/test/README.md"
pass 'red-first controls and build/Python mutants'
mkdir "$tmp/forward"
cat > "$tmp/forward/docker" <<'STUB'
#!/bin/sh
printf '%s\n' "$*" >> "$DOCKER_LOG"
PATH=$ORIGINAL_PATH; export PATH
docker "$@"
STUB
chmod +x "$tmp/forward/docker"
ORIGINAL_PATH=$PATH; DOCKER_LOG=$tmp/docker-log; export ORIGINAL_PATH DOCKER_LOG
PATH="$tmp/forward:$PATH" sh "$runner" security > "$tmp/forward-out" 2>&1 || fail 'forwarded security stage'
if grep -Eq '^(build|buildx|commit|load|import) ' "$DOCKER_LOG" || grep '^run ' "$DOCKER_LOG" | grep -v -- '--network none.*--pull never' || grep -q 'FAKE_SECRET' "$DOCKER_LOG"; then fail 'V2 Docker invocation policy'; fi
[ "$(grep -c '^run ' "$DOCKER_LOG")" -eq 2 ] || fail 'V2 run count'
in_container sh -c 'awk '\''/^run / { n++; if (n == 2 && ($0 ~ /dst=\/source/ || $0 !~ /dst=\/results,readonly/)) exit 1 } END { if (n != 2) exit 1 }'\'' "$1"' sh "$DOCKER_LOG" || fail 'checker mount isolation'
in_container sh -c 'awk '\''/^run / { for (i=1; i<=NF; i++) if ($i == "-e" && $(i+1) !~ /^DOTNET_[A-Z_]+=./) exit 1 }'\'' "$1"' sh "$DOCKER_LOG" || fail 'V2 environment allowlist'
grep '^run ' "$DOCKER_LOG" | grep -Fq 'mcr.microsoft.com/dotnet/sdk:10.0.100@sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71' || fail 'V2 image reference'
if grep -q '^pull ' "$DOCKER_LOG"; then fail 'V2 unexpected pull of present image'; fi
[ "$(grep -c '^IMAGE: ref=' "$tmp/forward-out")" -eq 1 ] || fail 'IMAGE line count'
if grep -q '^runner:' "$tmp/forward-out"; then fail 'green run reported infrastructure error'; fi
pass 'forwarded Docker invocation and image line'
# `unit` is the other verdict-bearing stage: it must also use two containers, the second without the repository and with a read-only results mount.
printf '%s\n' '<Solution><Project Path="docker/test/fixtures/real/real.csproj" /></Solution>' > "$copy/Linq.Lite.slnx"
: > "$DOCKER_LOG"
PATH="$tmp/forward:$PATH" sh "$copy/docker/test/run.sh" unit > "$tmp/forward-unit-out" 2>&1 || { cat "$tmp/forward-unit-out"; fail 'forwarded unit stage'; }
cp "$root/Linq.Lite.slnx" "$copy/Linq.Lite.slnx"
[ "$(grep -c '^run ' "$DOCKER_LOG")" -eq 2 ] || fail 'unit run count'
in_container sh -c 'awk '\''/^run / { n++; if (n == 2 && ($0 ~ /dst=\/source/ || $0 !~ /dst=\/results,readonly/ || $0 !~ /--network none/ || $0 !~ /--cap-drop ALL/)) exit 1 } END { if (n != 2) exit 1 }'\'' "$1"' sh "$DOCKER_LOG" || fail 'unit checker mount isolation'
in_container sh -c 'awk '\''/^run / { for (i=1; i<=NF; i++) if ($i == "-e" && $(i+1) !~ /^DOTNET_[A-Z_]+=./) exit 1 }'\'' "$1"' sh "$DOCKER_LOG" || fail 'unit environment allowlist'
pass 'unit uses two containers with an isolated checker'
# Native Linux with a non-root invoker (hosted runners) cannot run here, and Docker Desktop hides bind-mount ownership, so ownership is emulated: for the
# runner's results mount ONLY, a shim substitutes a named-volume subpath that has the SAME modes as the directory the real run.sh just created, owned by
# uid 1000 like a runner user's temporary directory. run.sh, stage.sh, both containers, their flags and the checker are the real code.
# This proves the mechanism on a Linux kernel with Docker's own permission checks; it does not replace the first run on a native Linux host.
emu_volume=linq12-selfcheck-$$-${tmp##*/}
if docker volume create "$emu_volume" > /dev/null 2>&1 \
    && docker run --rm --network none --pull never --mount "type=volume,src=$emu_volume,dst=/v" "$tool_image" /bin/sh -c 'mkdir /v/p' > /dev/null 2>&1 \
    && docker run --rm --network none --pull never --mount "type=volume,src=$emu_volume,dst=/p,volume-subpath=p" "$tool_image" true > /dev/null 2>&1; then
    mkdir "$tmp/emu"
    cat > "$tmp/emu/docker" <<'STUB'
#!/bin/sh
if [ "$1" = run ]; then
    n=$#
    while [ "$n" -gt 0 ]; do
        a=$1; shift; n=$((n - 1))
        case $a in
            type=bind,src=*,dst=/tmp/results-*|type=bind,src=*,dst=/results,readonly)
                rest=${a#type=bind,src=}
                src=${rest%%,dst=*}
                if [ ! -s "$EMU_MODES" ]; then
                    PATH=$ORIGINAL_PATH
                    docker run --rm --network none --pull never --mount "type=bind,src=$EMU_BASE,dst=$EMU_BASE,readonly" "$EMU_IMAGE" find "$src" "$src/.." -maxdepth 0 -printf '%m\n' > "$EMU_MODES" || exit 99
                    { read leaf; read parent; } < "$EMU_MODES"
                    docker run --rm --network none --pull never --mount "type=volume,src=$EMU_VOLUME,dst=/v" "$EMU_IMAGE" /bin/sh -c 'rm -rf /v/p && mkdir -m "$1" /v/p && mkdir -m "$2" /v/p/r && chown -R 1000:1000 /v/p' sh "$parent" "$leaf" || exit 99
                fi
                a="type=volume,src=$EMU_VOLUME,volume-subpath=p/r,dst=${rest#*,dst=}"
                ;;
        esac
        set -- "$@" "$a"
    done
fi
PATH=$ORIGINAL_PATH; export PATH
exec docker "$@"
STUB
    chmod +x "$tmp/emu/docker"
    emu_docker() { docker run --rm --network none --pull never --cap-drop ALL --security-opt no-new-privileges --mount "type=volume,src=$emu_volume,dst=/v" "$@"; }
    emu_check() {
        : > "$tmp/emu-modes"
        if [ "$1" = unit ]; then
            printf '%s\n' '<Solution><Project Path="docker/test/fixtures/real/real.csproj" /></Solution>' > "$copy/Linq.Lite.slnx"
            emu_runner=$copy/docker/test/run.sh
        else
            emu_runner=$runner
        fi
        code=0
        EMU_BASE=$tmp_base EMU_IMAGE=$tool_image EMU_VOLUME=$emu_volume EMU_MODES=$tmp/emu-modes PATH="$tmp/emu:$PATH" sh "$emu_runner" "$1" > "$tmp/emu-out" 2>&1 || code=$?
        cp "$root/Linq.Lite.slnx" "$copy/Linq.Lite.slnx"
        [ "$code" -eq 0 ] || { cat "$tmp/emu-out"; fail "$1 stage with a results directory owned by a non-root user"; }
        if [ "$1" = unit ]; then grep -q 'Executed 1 tests; failed 0\.' "$tmp/emu-out" || fail 'unit verdict with a non-root-owned results directory'; else grep -q 'resolved packages: 0' "$tmp/emu-out" || fail 'security verdict with a non-root-owned results directory'; fi
        { read emu_leaf; read emu_parent; } < "$tmp/emu-modes"
        [ "$emu_leaf" = 777 ] && [ "$emu_parent" = 700 ] || fail "$1 results directory modes: leaf [$emu_leaf] inside parent [$emu_parent], expected 777 inside 700"
        emu_docker --user 1000:1000 "$tool_image" /bin/sh -c '[ -n "$(ls -A /v/p/r)" ]' || fail "$1 container left nothing in the results directory"
        emu_docker --user 2000:2000 "$tool_image" /bin/sh -c '! ls /v/p > /dev/null 2>&1 && ! ls /v/p/r > /dev/null 2>&1' || fail "$1 results directory reachable by another user"
        emu_docker --user 1000:1000 "$tool_image" /bin/sh -c 'rm -rf /v/p/r && [ ! -e /v/p/r ]' || fail "$1 results written by the container are not removable by the invoking user"
    }
    emu_check security
    emu_check unit
    pass 'results exchange works for a non-root invoker (emulated on a Docker volume)'
else
    skip 'results exchange for a non-root invoker: Docker lacks volume subpath mounts'
fi
mkdir "$tmp/host-shims"
for name in dotnet python python3; do
    printf '#!/bin/sh\necho called >> "%s"\nexit 127\n' "$tmp/host-tool-called" > "$tmp/host-shims/$name"
    chmod +x "$tmp/host-shims/$name"
done
PATH="$tmp/host-shims:$PATH" sh "$runner" production >"$tmp/out" 2>&1 || fail 'host-tool shim production'
[ ! -e "$tmp/host-tool-called" ] || fail 'host tool was invoked'
{ printf 'dotnet --version\n'; cat "$root/docker/test/run.sh"; } > "$copy/docker/test/run.sh"
PATH="$tmp/host-shims:$PATH" sh "$copy/docker/test/run.sh" invalid >"$tmp/out" 2>&1 || :
[ -e "$tmp/host-tool-called" ] || fail 'host-tool detector mutant'
cp "$root/docker/test/run.sh" "$copy/docker/test/run.sh"
pass 'no host SDK or interpreter invocation'
for stage in lint unit integration production security; do
    code=0
    sh "$runner" "$stage" >"$tmp/base-$stage" 2>&1 || code=$?
    printf '%s\n' "$code" > "$tmp/code-$stage"
    printf 'BASELINE %s exit=%s\n' "$stage" "$code"
    tail -n 5 "$tmp/base-$stage"
    scope_check "$tmp/base-$stage" || fail "$stage scope output"
done
for stage in lint integration production security; do
    [ "$(cat "$tmp/code-$stage")" -eq 0 ] || fail "$stage baseline"
done
grep -q 'resolved packages: 0' "$tmp/base-security" && grep -q 'not a security audit pass' "$tmp/base-security" || fail 'security scope output'
if grep -qi 'security passed' "$tmp/base-security"; then fail 'security audit overclaim'; fi
sed '/NOT CHECKED:/d' "$tmp/base-security" > "$tmp/no-scope"
if scope_check "$tmp/no-scope"; then fail 'scope detector mutant'; fi
pass 'stage scope output'
[ "$(cat "$tmp/code-unit")" -ne 0 ] && grep -q NO-TESTS-EXECUTED "$tmp/base-unit" || fail 'unit did not reject zero executed tests'
pass 'unit zero tests'
# Probe through the exact shared run flags; only the command differs from a stage.
. "$root/docker/test/lib.sh"
prepare_image > "$tmp/image"
independent=$(docker image inspect --format '{{.Id}}' "$IMAGE_REF")
[ "$(cat "$tmp/image")" = "IMAGE: ref=$IMAGE_REF id=$independent" ] || fail 'image identity line'
pass 'digest image identity line'
run_container /bin/sh -c 'command -v sh >/dev/null && ! command -v python >/dev/null && ! command -v python3 >/dev/null' >"$tmp/out" 2>&1 || fail 'image interpreter probe'
pass 'base image has shell and no Python'
run_container /bin/sh -c 'grep -Eq "^CapEff:[[:space:]]*0+$" /proc/self/status && grep -Eq "^NoNewPrivs:[[:space:]]*1$" /proc/self/status' >"$tmp/out" 2>&1 || fail 'capabilities or no-new-privileges'
pass 'container privilege restrictions'
for fixture in missing missing-version malformed empty list string number null version-number version-null; do
    code=0
    run_container /bin/sh -c 'mkdir /tmp/tools; cp /source/docker/test/tools/runner-tools.cs /tmp/tools/; cd /tmp/tools; dotnet run runner-tools.cs -- sdk-version "/source/docker/test/fixtures/global/$1.json"' sh "$fixture" >"$tmp/out" 2>&1 || code=$?
    [ "$code" -ne 0 ] && grep -q '^runner:' "$tmp/out" || fail "global fixture $fixture"
done
pass 'invalid global.json fixtures'
run_container /bin/sh -c 'mkdir -p /tmp/tools /tmp/assets/obj; cp /source/docker/test/tools/runner-tools.cs /tmp/tools/; printf "{\"libraries\":{}}" > /tmp/assets/obj/project.assets.json; cd /tmp/tools; for mode in sdk-version trx packages; do case "$mode" in sdk-version) target=/source/global.json;; trx) target=/source/docker/test/fixtures/passed;; packages) target=/tmp/assets;; esac; start=$(date +%s); dotnet run runner-tools.cs -- "$mode" "$target" >/dev/null || exit 1; end=$(date +%s); echo "TIMING: $mode $((end-start))s"; done' || fail 'tool timing probe'
if docker image inspect mcr.microsoft.com/dotnet/sdk:10.0.302 >/dev/null 2>&1; then
    decoy=$(docker image inspect --format '{{.Id}}' mcr.microsoft.com/dotnet/sdk:10.0.302)
    if [ "$decoy" != "$independent" ]; then
        candidate=linq-lite-selfcheck-decoy/sdk:$$-${tmp##*/}
        if docker image inspect "$candidate" >/dev/null 2>&1; then fail 'private decoy tag already exists'; fi
        docker tag "$decoy" "$candidate" || fail 'could not set private decoy tag'
        private_tag=$candidate
        [ "$(docker image inspect --format '{{.Id}}' "$private_tag")" = "$decoy" ] || fail 'private decoy identity'
        [ "$(docker run --rm --network none --pull never "$private_tag" dotnet --version)" = '10.0.302' ] || fail 'private tag did not run decoy'
        code=0
        sh "$runner" production > "$tmp/retag" 2>&1 || code=$?
        [ "$code" -eq 0 ] && grep -Fxq "IMAGE: ref=$IMAGE_REF id=$independent" "$tmp/retag" || fail 'decoy changed digest run'
        if docker tag "$decoy" "$IMAGE_REF" >"$tmp/out" 2>&1; then fail 'digest tag accepted'; fi
        pass 'digest identity survives decoy tag'
    else
        skip 'digest identity: local decoy has the pinned ID'
    fi
else
    skip 'digest identity: no local decoy image'
fi
mkdir "$tmp/writable"
if docker run --rm --network none --cap-drop ALL --security-opt no-new-privileges \
    --pids-limit 512 --memory 4g \
    -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 \
    --mount "type=bind,src=$root,dst=/source,readonly" \
    --mount "type=bind,src=$tmp/writable,dst=/source/docker/test/fixtures/passed" \
    --pull never "$IMAGE_REF" /bin/sh /source/docker/test/stage.sh production >"$tmp/out" 2>&1; then fail 'writable submount accepted'; fi
grep -q '^runner: writable mount under /source: /source/docker/test/fixtures/passed$' "$tmp/out" || fail 'writable submount lacks runner marker'
if grep -q 'dotnet build' "$tmp/out"; then fail 'build ran after writable submount'; fi
pass 'writable submount stops stage'
if mkdir "$tmp/a:b" 2>/dev/null; then
    (cd "$root" && git ls-files | tar -T - -cf -) | (cd "$tmp/a:b" && tar -xf -)
    sh "$tmp/a:b/docker/test/run.sh" security >"$tmp/out" 2>&1 || fail 'colon path security stage'
    pass 'colon path security stage'
else
    skip 'colon path: filesystem cannot create directory with colon'
fi
if run_container /bin/sh -c 'mkdir /tmp/stub; printf "#!/bin/sh\nexit 3\n" > /tmp/stub/tar; chmod +x /tmp/stub/tar; PATH=/tmp/stub:$PATH /bin/sh /source/docker/test/stage.sh production' >"$tmp/out" 2>&1; then fail 'source copy failure accepted'; fi
grep -q '^runner: source copy failed$' "$tmp/out" || fail 'source copy failure lacks runner marker'
if grep -q 'dotnet build' "$tmp/out"; then fail 'build ran after source copy failure'; fi
if grep -q '^CHECKED:' "$tmp/out"; then fail 'stage ran after source copy failure'; fi
pass 'source copy failure stops stage'
run_container /bin/sh -c 'mkdir /tmp/stub; printf "#!/bin/sh\nexit 3\n" > /tmp/stub/cp; chmod +x /tmp/stub/cp; PATH=/tmp/stub:$PATH /bin/sh /source/docker/test/stage.sh production' >"$tmp/out" 2>&1 && fail 'tools copy failure accepted'
grep -q '^runner: tools copy failed$' "$tmp/out" || fail 'tools copy failure lacks marker'
pass 'tools copy failure stops stage'
run_container /bin/sh -c 'mkdir /tmp/tools; cp /source/docker/test/tools/runner-tools.cs /tmp/tools/; printf "\nthis is invalid C sharp\n" >> /tmp/tools/runner-tools.cs; cd /tmp/tools; dotnet run runner-tools.cs -- sdk-version /source/global.json' >"$tmp/out" 2>&1 && fail 'broken tools compiled'
grep -q 'error CS' "$tmp/out" || fail 'tool compiler error hidden'
printf '\nthis is invalid C sharp\n' >> "$copy/docker/test/tools/runner-tools.cs"
sh "$copy/docker/test/run.sh" production >"$tmp/out" 2>&1 && fail 'stage accepted broken tool'
grep -q 'error CS' "$tmp/out" || fail 'stage hid tool compiler error'
grep -Fxq 'runner: tool build failed' "$tmp/out" || fail 'tool compiler failure lacks runner marker'
if grep -q '^runner: global.json missing' "$tmp/out"; then fail 'tool compiler error misreported as global.json'; fi
cp "$root/docker/test/tools/runner-tools.cs" "$copy/docker/test/tools/runner-tools.cs"
pass 'tool compiler failure visible'
run_container /bin/sh -c 'mkdir /tmp/tools; sed "/PublishAot=false/d" /source/docker/test/tools/runner-tools.cs > /tmp/tools/runner-tools.cs; cd /tmp/tools; dotnet run runner-tools.cs -- sdk-version /source/global.json' >"$tmp/out" 2>&1 && fail 'AOT-default mutant unexpectedly succeeded'
grep -q 'NU1301' "$tmp/out" || fail 'AOT-default mutant failed for another reason'
pass 'offline file-based tool requires AOT override'
FAKE_SECRET=linq12-secret; export FAKE_SECRET
run_container /bin/sh -c '[ -z "${FAKE_SECRET+x}" ] && [ ! -S /var/run/docker.sock ] && ! touch /source/.linq12-probe || exit 1; curl -sS --max-time 3 http://1.1.1.1 >/dev/null 2>&1; code=$?; [ "$code" -eq 7 ] || [ "$code" -eq 28 ]' >"$tmp/probe" 2>&1 || fail 'network/env/read-only/socket probe'
code=0
run_container /bin/sh -c 'linq12-nonexistent-probe' >"$tmp/out" 2>&1 || code=$?
[ "$code" -eq 127 ] || fail 'network probe invalid-command control'
pass 'network, environment, source and socket isolation'
for fixture in passed zero malformed failed missing trx-error trx-timeout trx-aborted trx-notexecuted; do
    code=0
    run_container /bin/sh -c 'mkdir /tmp/tools /tmp/missing; cp /source/docker/test/tools/runner-tools.cs /tmp/tools/; cd /tmp/tools; if [ "$1" = missing ]; then set -- /tmp/missing; else set -- "/source/docker/test/fixtures/$1"; fi; dotnet run runner-tools.cs -- trx "$1"' sh "$fixture" >"$tmp/out" 2>&1 || code=$?
    if [ "$fixture" = passed ]; then [ "$code" -eq 0 ] || fail 'passing TRX fixture'; else [ "$code" -ne 0 ] || fail "$fixture TRX fixture"; fi
done
sh "$root/docker/test/check-runner.sh" --trx-directory-check >"$tmp/out" 2>&1 || fail 'TRX directory entry accepted'
grep -q 'TRX entry is a directory or symlink' "$tmp/out" || fail 'TRX directory rejection reason'
run_container /bin/sh -c 'mkdir -p /tmp/tools /tmp/results; cp /source/docker/test/tools/runner-tools.cs /tmp/tools/; cp /source/docker/test/fixtures/passed/*.trx /tmp/results/ok.trx; ln -s ok.trx /tmp/results/link.trx; cd /tmp/tools; dotnet run runner-tools.cs -- trx /tmp/results' >"$tmp/out" 2>&1 && fail 'TRX symlink accepted'
grep -q 'TRX entry is a directory or symlink' "$tmp/out" || fail 'TRX symlink rejection reason'
run_container /bin/sh -c 'mkdir -p /tmp/tools /tmp/results; cp /source/docker/test/tools/runner-tools.cs /tmp/tools/; awk '\''BEGIN { for (i=0;i<200000;i++) printf "<x>"; for (i=0;i<200000;i++) printf "</x>" }'\'' > /tmp/results/deep.trx; cd /tmp/tools; dotnet run runner-tools.cs -- trx /tmp/results' >"$tmp/out" 2>&1 && fail 'deep TRX accepted'
grep -q 'TRX nesting exceeds 64 levels' "$tmp/out" || fail 'deep TRX did not hit depth limit'
run_container /bin/sh -c 'mkdir /tmp/tools; sed "s/executed == 0 || failed != 0/failed != 0/" /source/docker/test/tools/runner-tools.cs > /tmp/tools/runner-tools.cs; cd /tmp/tools; dotnet run runner-tools.cs -- trx /source/docker/test/fixtures/zero' >"$tmp/out" 2>&1 || fail 'TRX zero-count mutant was not detected'
pass 'TRX fixtures'
# Mutate only copies of the tree and compare the restored result to the live baseline.
sed 's/null:source/LINQ12-impossible/' "$root/eng/scripts/Verify.cs" > "$copy/eng/scripts/Verify.cs"
code=0
sh "$copy/docker/test/run.sh" integration >"$tmp/mutant" 2>&1 || code=$?
[ "$code" -eq 1 ] && grep -q AssertionError "$tmp/mutant" || fail 'integration mutant'
cp "$root/eng/scripts/Verify.cs" "$copy/eng/scripts/Verify.cs"
code=0
sh "$copy/docker/test/run.sh" integration >"$tmp/restored" 2>&1 || code=$?
[ "$code" -eq "$(cat "$tmp/code-integration")" ] || fail 'integration restore differs from baseline'
pass 'integration mutant red and restored baseline'
sed '/^if (args.Length == 2/i\Console.Error.Write(new string('\''x'\'', 131072));' "$root/src/Linq.Lite.Build/Program.cs" > "$copy/src/Linq.Lite.Build/Program.cs"
sh "$copy/docker/test/run.sh" integration >"$tmp/out" 2>&1 || fail 'large stderr probe'
cp "$root/src/Linq.Lite.Build/Program.cs" "$copy/src/Linq.Lite.Build/Program.cs"
pass 'subprocess drains large stderr'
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
shared_after=$(docker image inspect --format '{{.Id}}' "$shared_tag" 2>/dev/null || :)
[ "$shared_before" = "$shared_after" ] || fail 'operator SDK tag changed'
pass 'operator SDK tag unchanged'
printf 'SELF-CHECK: exit 0, %s assertions, %s skipped\n' "$assertions" "$skipped"
