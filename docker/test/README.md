# Container test runner

The runner is a C# program (`docker/test/runner/`, Architecture Decision LINQ-12 v5, option C). The host needs only `git`, the `docker` client with engine access, and the runner binary built once by the bootstrap below. No .NET SDK, no .NET runtime, no shell script and no Python is needed or used on the host. Stages run in containers of the digest-pinned SDK image with `--network none --pull never`, with the source mounted read-only and copied into the container. No Docker socket or host environment secrets are passed through.

## Bootstrap (once per platform, and again whenever `docker/test/runner/**` changes)

One documented command, typed by the operator (the shell expands `$(id -u)`, `$(id -g)` and `$PWD`; no tracked script does). It is NOT runner time and NOT a stage: it is the one operator-initiated step that needs the network (it fetches the Microsoft runtime packs of the pinned SDK from nuget.org), and the container gets no engine socket, no secret and only the runner source, read-only:

```text
mkdir -p artifacts/runner && docker run --rm --cap-drop ALL --security-opt no-new-privileges --pids-limit 512 --memory 4g --user "$(id -u):$(id -g)" -e HOME=/tmp -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 --mount type=bind,src="$PWD/docker/test/runner",dst=/src,readonly --mount type=bind,src="$PWD/artifacts/runner",dst=/out mcr.microsoft.com/dotnet/sdk:10.0.100@sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71 dotnet publish /src -c Release -r osx-arm64 --self-contained -p:PublishSingleFile=true --artifacts-path /tmp/a -o /out
```

Choose `-r` by platform: `osx-arm64` (Apple silicon, proven on the operator host), `linux-x64` (GitHub hosted: `.github/workflows/ci.yml` runs this exact command with only this identifier; built here, first executed on the first hosted run, LINQ-25), `linux-arm64` (not tried). The result is `artifacts/runner/linq-runner` (about 80 MB, self-contained, not trimmed, not AOT; `artifacts/` is ignored and excluded from the source copy). The binary embeds a byte-exact copy of every file under `docker/test/runner/` and compares it with the checkout at every start: after any change to the runner source it refuses to run (`runner: runner binary is stale; rebuild with the bootstrap in docker/test/README.md`) until the bootstrap is repeated. This guards a forgotten rebuild, not a replaced binary.

## Use

`artifacts/runner/linq-runner <word>` with exactly one word from a closed vocabulary, validated before any process starts (anything else prints `Usage:` and exits 2):

- `lint`: warning-as-error build and format verification.
- `unit`: `dotnet test` followed by TRX, console-total and built-assembly checks.
- `integration`: build the compiler host and run `eng/scripts/Verify.cs` (differential corpus, efficiency fixtures) and check the generated spec conformance matrix `docs/spec-conformance.md`.
- `production`: Release build.
- `security`: offline dependency resolution consistency and resolved package count. This is not a security audit; vulnerability advisories, licenses, SAST, secrets and memory leaks are not checked.
- `self-check`: the runner's own checks (below), full; `self-check-core`: the slice that needs no engine; `self-check-verdict`: only the container checker controls (needs the engine and the pinned image; a fast slice for changes to `docker/test/runner/tools/RunnerTools.cs`).
- `tripwire`: scans the tracked files of the tip tree (below).
- `aot-bootstrap`, `aot-proof`: the LINQ-24 NativeAOT toolchain image (operator-initiated, needs the network for the image build only) and the offline proof run from that image id. These are the only commands that may run `docker build`, from `docker/aot/Dockerfile`, which is the one Dockerfile in the tree (a recorded exception of the tripwire).

The image reference is the constant `ImageRef` in `docker/test/runner/Pin.cs` (the bootstrap line above necessarily repeats the digest). The runner inspects the image locally and, only if absent, asks the daemon to pull exactly that digest. Each run prints `IMAGE: ref=<ref> id=<id>`. The container SDK must match `global.json`. Review any pin change and update the SDK, digest, `Pin.cs`, this README and `global.json` together through a recorded decision; the self-check asserts the three agree. Infrastructure errors carry a `runner:` prefix; every nonzero exit means the stage did not pass, and a stage that did not run is never success.

The runner starts the docker client by argument list (no shell), found through PATH only, with the environment reduced to `PATH`, `HOME`, `DOCKER_HOST`, `DOCKER_CONTEXT`, `DOCKER_CONFIG`. SIGHUP, SIGINT and SIGTERM stop the running container client and remove the results directory.

## Results exchange and the verdict

The stage logic and the checker are ONE C# file-based app, `docker/test/runner/tools/RunnerTools.cs`, embedded in the binary and delivered to both containers through a runner-owned temporary directory mounted READ-ONLY at `/tool` (never inside the writable results directory). The `unit` and `security` stages exchange results through a per-run directory under `${TMPDIR:-/tmp}`, removed on exit. The first container mounts it writable and runs the project; a fresh second container (no repository, no network, results and tool read-only, console text on stdin) checks TRX or package results and fails closed with `runner: writable results mount` or `runner: checker tool is writable`.

Results directory permissions: a private parent (mode 0700, owned by the invoking user) holds `results` (mode 0777, the only writable mount), and `tool` (mode 0755, read-only mount). The first container runs as root with every capability dropped, so it has no `CAP_DAC_OVERRIDE` and cannot use a 0700 directory owned by a non-root invoker, which is the normal case on a hosted Linux runner; the world-writable leaf is acceptable only because its parent is private. The stage tool sets `umask 000` before writing so that files created by container root stay removable by the invoking user. Rejected: `--user` for the containers, adding `CAP_DAC_OVERRIDE`, a shared world-writable directory. Unit compares TRX executed, passed and failed counts with the captured test console summary and checks for a named test assembly in the built output; each cross-check arm has its own self-check case. Reassess the console and TRX formats for Microsoft.Testing.Platform when the first test framework is added.

## Self-check and tripwire

`linq-runner self-check` is the C# port of the 40-assertion shell self-check of commit 72efb3c (no shell; the docker stand-in is this same binary copied to `<dir>/docker`, which logs one length-safe record per call and answers from a scenario file; the tamper payload is an MSBuild inline task, because MSBuild's Exec runs through `/bin/sh`). `self-check-core` needs no engine. The full run is long (it runs every stage several times, with mutants); use `self-check-core` for a quick check. The self-check prints each assertion, the skipped ones and the OWED list of assertions that are not ported, with the reason.

`linq-runner tripwire` fails if any tracked file in the tip tree is `.sh` or `.py` (any letter case), a Dockerfile (`Dockerfile` or `*.Dockerfile` in any letter case, other than `docker/aot/Dockerfile`), starts with `#!`, or if an executable-bearing file (`*.cs`, `*.csproj`, `*.props`, `*.targets`, `*.json`, `*.yml`, `*.yaml`, `*.slnx`) names python or pip, an embedded-Python package, starts a shell from C#, or uses an MSBuild `Exec` or `Command=` (Exec runs through `/bin/sh`). Documentation is not scanned for tokens. Each rule has a planted-violation positive control in the self-check. It is a detector of accidents, not a proof that no hidden interpreter exists. The `.claude/settings.json` hook file is not tracked because it names python hooks (decision recorded on LINQ-37).

The empty local feed is sufficient only for the current package-free tree. Before adding a package, LINQ-16 must deliver the architecture's separate restore path and lockfile; never enable network in stage containers. `docs/p0-report.md` is updated separately under LINQ-15.

## Residuals

- A consistent forgery turns `unit` green. A project that makes `dotnet test` exit 0, executes no test, and writes a TRX with matching counters, prints one VSTest-shaped summary line and leaves one file whose name the TRX cites gets `Executed 1 tests; failed 0.` with zero tests run. The checker rejects inconsistent forgeries, each arm being tested on its own (passed counter, executed and failed counters, per-result outcomes and their number against the passed counter, summary outcome, console summary present, console versus TRX, assembly name; `security` also requires a version 3 assets file with a target graph), but not a consistent one: every input of the cross-check is project-controlled. Closing the gap needs the tests to run under a harness the runner owns (T17 in the Architecture Decision); that is not designed. `security` has the same limit.
- The verdict is evidence about accidents, not adversaries. A single matching assembly name in a single TRX satisfies the assembly arm for the whole run; there is no per-project expectation (LINQ-16).
- The results path is handed to project code, so it is visible to it and is not an integrity control.
- The positive control, `fixtures/real`, is a console program that writes its own TRX; it is not a test-framework run (LINQ-16).
- There is no results quota. A SIGKILL of the runner skips its cleanup: the results directory stays, and so does the running container (random name, no label, no timeout, LINQ-18).
- The binary runs on the host with the operator's engine access; a replaced binary or a hostile checkout is out of scope (T11). The embedded .NET runtime is the pack version of the pinned SDK (10.0.0); runtime patches need an SDK pin bump and a re-bootstrap. The bootstrap evaluates the runner project with the network on (reviewed, mounted alone and read-only, no package reference, no custom target); the Microsoft packs are trusted by nuget.org over HTTPS (NuGet signature enforcement not configured, locked-restore coverage of runtime packs not verified); the sha512 intake record (section 804.1) and the S2 reproducibility check on the real runner are OWED.
- Base-image advisories are not checked (LINQ-20); review of changes to the digest is the pin control.
- The `CHECKED` line states scope before commands run, not success; use the exit code and output for the result.
- The stage checks `/source` and nested mounts are read-only. Kernels older than 5.12 were only simulated with a writable submount.
- An OOM kill or daemon death after startup may have no `runner:` marker; any nonzero exit means not passed.
- The whole repository root, including ignored files, is mounted and copied; LINQ-17 tracks replacing that boundary.
- Validated on aarch64 and the containerd image store on Docker Desktop for macOS only; amd64, native Linux and hosted CI (LINQ-25) remain unchecked. The non-root results exchange was emulated by the shell self-check on a Docker volume; that emulation is NOT ported (owed) and the first hosted Linux run is its real test.
- The SIGTERM check of the self-check (core slice) injects a slow results-directory removal through the test seam `LINQ_RUNNER_TEST_CLEANUP_DELAY_MS`; the runner honours no other test variable. A hosted run once failed that check (exit 130 with the results directory left behind) because the signal thread and the main thread both cleaned up and the second caller returned while the first was still deleting; cleanup is now serialized by a lock.
- `aot-bootstrap` refuses a symlink at any of `docker`, `docker/aot`, `docker/aot/obj` or `image-id` before and after the build and writes the record by creating a new file and renaming it; a link planted between the last check and the rename by a concurrent local process is not excluded (no no-follow directory handle is used).
- The file-based C# tools and the runner project are not style-checked by `lint`.
- The network isolation probe has an invalid-command control, but no network-enabled positive control.
