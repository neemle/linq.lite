# Container test runner

The runner is a C# program (`docker/test/runner/`, Architecture Decision LINQ-12 v5, option C). The host needs only `git`, the `docker` client with engine access, and the runner binary built once by the bootstrap below. No .NET SDK, no .NET runtime, no shell script and no Python is needed or used on the host. Stages run in containers of the digest-pinned SDK image with `--network none --pull never`, with the source mounted read-only and copied into the container. No Docker socket or host environment secrets are passed through.

There is no shell runner: this binary is the only entry for the stages, and `unit` and `security` run in it like every
other stage.

## Bootstrap (once per platform, and again whenever `docker/test/runner/**` changes)

One documented command, typed by the operator (the shell expands `$(id -u)`, `$(id -g)` and `$PWD`; no tracked script does). It is NOT runner time and NOT a stage: it is the one operator-initiated step that needs the network (it fetches the Microsoft runtime packs of the pinned SDK from nuget.org), and the container gets no engine socket, no secret and only the runner source, read-only:

<!-- runner-bootstrap-command: the line below is the command that ci.yml repeats with `linux-x64` -->

```text
mkdir -p artifacts/runner && docker run --rm --cap-drop ALL --security-opt no-new-privileges --pids-limit 512 --memory 4g --user "$(id -u):$(id -g)" -e HOME=/tmp -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 --mount type=bind,src="$PWD/docker/test/runner",dst=/src,readonly --mount type=bind,src="$PWD/artifacts/runner",dst=/out mcr.microsoft.com/dotnet/sdk:10.0.100@sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71 dotnet publish /src -c Release -r osx-arm64 --self-contained -p:PublishSingleFile=true --artifacts-path /tmp/a -o /out
```

A checkout path that contains a comma or a double quote breaks the `--mount` values of this command (docker parses them
as CSV); clone or move the checkout to a path without either before running it. The runner itself refuses such a path.

Choose `-r` by platform: `osx-arm64` (Apple silicon, proven on the operator host), `linux-x64` (GitHub hosted: `.github/workflows/ci.yml` runs this exact command with only this identifier; built here, first executed on the first hosted run, LINQ-25), `linux-arm64` (not tried). The result is `artifacts/runner/linq-runner` (about 80 MB, self-contained, not trimmed, not AOT; `artifacts/` is ignored and excluded from the source copy). The binary embeds a byte-exact copy of every file under `docker/test/runner/` and compares it with the checkout at every start: after any change to the runner source it refuses to run (`runner: runner binary is stale; rebuild with the bootstrap in docker/test/README.md`) until the bootstrap is repeated. This guards a forgotten rebuild, not a replaced binary.

## Use

`artifacts/runner/linq-runner <word>` with exactly one word from a closed vocabulary, validated before any process starts (anything else prints `Usage:` and exits 2):

- `lint`: warning-as-error build and format verification.
- `unit`: `dotnet test` followed by TRX, console-total and built-assembly checks and an executed result for each test
  project (below).
- `integration`: build the compiler host and run the whole core slice of `eng/scripts/Verify.cs` in one process (fixtures, every corpus shard, gate, strict-set, probe, efficiency, reflection gate; the local sequential run; a checkout that holds `eng/scripts/verify.slice` runs the slice that file names, which must be one of the slices of `Verify.cs`, and the `CHECKED` line names it). CI runs the same work as parallel jobs: `integration-1` ... (one job per corpus shard, each writes `artifacts/shards/shard-K.json`), `fixtures`, `strict-set`, `probe`, `measure`, `audit` (final-audit proofs and their planted mutants) and `integration-gate` (merges the shard files from `artifacts/shards/`, applies the substantive matrix rules and generates the conformance matrix and the corpus status report, which CI publishes beside the benchmark report); see `docs/ci.md`.
- `production`: Release build.
- `security`: offline dependency resolution consistency and resolved package count. This is not a security audit; vulnerability advisories, licenses, SAST, secrets and memory leaks are not checked.
- `self-check`: the runner's own checks (below), full; `self-check-core`: the slice that needs no engine; `self-check-verdict`: only the container checker controls (needs the engine and the pinned image; a fast slice for changes to `docker/test/runner/tools/RunnerTools.cs`).
- `tripwire`: scans the tracked files of the tip tree (below).
- `aot-demo`, `bench`, `bench-publish` (LINQ-97): build the targets of `docker/aot/Dockerfile` (the one Dockerfile in the tree, a recorded exception of the tripwire; the build stages have the network, every container that runs the demo is `--network none --read-only` from a `FROM scratch` image). `aot-demo` proves the NativeAOT result (negative control, equal output, one static file), `bench` measures the library against plain System.Linq, `bench-publish` additionally writes the report to the `benchmarks` branch and refuses anything but a push to main. They are the only commands that may run `docker build`.

The image reference is the constant `ImageRef` in `docker/test/runner/Pin.cs` (the bootstrap line above necessarily repeats the digest). The runner inspects the image locally and, only if absent, asks the daemon to pull exactly that digest. Each run prints `IMAGE: ref=<ref> id=<id>`. The container SDK must match `global.json`. Review any pin change and update the SDK, digest, `Pin.cs`, this README and `global.json` together through a recorded decision; the self-check asserts the three agree. Infrastructure errors carry a `runner:` prefix; every nonzero exit means the stage did not pass, and a stage that did not run is never success.

The runner starts the docker client by argument list (no shell), found through PATH only, with the environment reduced to `PATH`, `HOME`, `DOCKER_HOST`, `DOCKER_CONTEXT`, `DOCKER_CONFIG`. SIGHUP, SIGINT and SIGTERM stop the running container client and remove the results directory.

## Results exchange and the verdict

The stage logic and the checker are ONE C# file-based app, `docker/test/runner/tools/RunnerTools.cs`, embedded in the binary and delivered to both containers through a runner-owned temporary directory mounted READ-ONLY at `/tool` (never inside the writable results directory). The `unit` and `security` stages exchange results through a per-run directory under `${TMPDIR:-/tmp}`, removed on exit. The first container mounts it writable and runs the project; a fresh second container (no repository, no network, results and tool read-only, console text on stdin) checks TRX or package results and fails closed with `runner: writable results mount` or `runner: checker tool is writable`.

Results directory permissions: a private parent (mode 0700, owned by the invoking user) holds `results` (mode 0777, the only writable mount), and `tool` (mode 0755, read-only mount). The first container runs as root with every capability dropped, so it has no `CAP_DAC_OVERRIDE` and cannot use a 0700 directory owned by a non-root invoker, which is the normal case on a hosted Linux runner; the world-writable leaf is acceptable only because its parent is private. The stage tool sets `umask 000` before writing so that files created by container root stay removable by the invoking user. Rejected: `--user` for the containers, adding `CAP_DAC_OVERRIDE`, a shared world-writable directory. Unit compares TRX executed, passed and failed counts with the captured test console summary and checks for a named test assembly in the built output; each cross-check arm has its own self-check case. Reassess the console and TRX formats for Microsoft.Testing.Platform when the first test framework is added.

**Expectation per test project (LINQ-40).** A test project that runs nothing must not hide behind a sibling that does. A
project of `Linq.Lite.slnx` is a test project if its project file declares a `Target` named `VSTest` or its restore
result (`obj/project.assets.json`) lists `Microsoft.NET.Test.Sdk`; there is no committed list or count and no MSBuild
evaluation. After `dotnet test` the first container writes the assembly file names to `test-assemblies.txt` beside
`assemblies.txt` and prints them (`TEST-ASSEMBLIES:`). The name is the project file name, or the one literal,
unconditional `AssemblyName` of the project file. What cannot be decided fails the stage with a `runner: unit:` line: an
unreadable solution, project or restore result, a project without a `VSTest` target and without a restore result, a
computed or conditional assembly name, two test projects with one name.

**A `VSTest` target outside a project file fails the stage.** Discovery reads a target only in the project file, so one
written elsewhere is refused. Every file of the working copy outside path components `bin` and `obj` whose name does not
end in `.csproj` is read the way MSBuild was observed to read an import: the bytes are decoded as UTF-8 unless a byte
order mark says UTF-16 or UTF-32, the encoding named in the XML declaration is ignored, and the text is parsed with DTD
processing ignored and no resolver. The scan uses no `XmlReader.Create` (on a path it obeys the declared encoding,
rejects bytes MSBuild replaces and, by default, rejects characters MSBuild accepts) and registers no code page provider.
Each file is opened ONCE, with the operating system's open call and its non-blocking flag (a second libc function of the
tool, beside `umask`; the flag is `0x800` on Linux and `0x4` on macOS and BSD, and another platform needs its value
added), and the handle is wrapped in a stream. What is checked is the opened handle, never the path: a stream that
cannot seek (a FIFO, a pipe, a terminal) is not read; one that can seek is read for at most one byte more than one
constant of the tool (a design limit far above any MSBuild file of the tree, changed only by a reviewed code change),
and a longer file is oversized. A file that is empty, cannot seek or is oversized is treated like one the reading cannot
parse: refused with the line below if it is named `.props` or `.targets`, skipped otherwise. A link to a directory is
not followed (one back to the root would not end; what it reaches inside the working copy is scanned where it is); a
link to a file is opened like a file. A file with root element `Project` that declares a `Target` named `VSTest`
(conditions and imports are not read, so an unused file fails too) is reported as `runner: unit: <path> declares a
VSTest target outside a project file: declare it in the test project's file`. A file or directory that cannot be opened
or read (a dangling link or a link loop included), and a `.props` or `.targets` file that cannot be parsed, fail with
`runner: unit: cannot read the test-project facts of <path>`; any other file this reading cannot parse is skipped. That
skip rests on the reading accepting whatever MSBuild imports, which was observed on the cases of the self-check and is
not proven. Test projects therefore declare their own `VSTest` target; sharing one needs a new architecture decision
(LINQ-16, trigger T-L16-14).

A `Target` is named `VSTest`, in discovery and in the scan alike, if its `Name` equals `VSTest` ignoring case after one
pass of percent-unescaping (a percent sign and two hexadecimal digits become that character, as MSBuild does; any other
percent sign stays) and with no trimming: `VS%54est` is `VSTest`; `VSTest%20` and `VS%5Gest` are not. No property, item
or condition is expanded. An `AssemblyName` spelled with an escape is not decoded (the listed name then matches no TRX
and the stage fails). Guarantee: after a green `unit` run, every `Target` in a file of the working copy outside `bin`
and `obj`, reached without a directory link, opened once by the scan, within the bound above and parseable by the
reading above, whose `Name` is `VSTest` after XML parsing and one pass of percent-unescaping (ignoring case) is in a
`.csproj`; a target MSBuild would run as `VSTest` through any other spelling is outside the guarantee, and so is a file
that project code changes between the listing and the open, or after the open. The check can fail a harmless tree; it
never credits an assembly.

The verdict requires, for each listed assembly, a TRX with `executed` greater than zero that names that assembly and no
other, and fails with `runner: unit: test assembly <name> has no executed test result`; a missing or empty list fails
(`runner: unit: test assembly list is missing or empty`). Results are attributed per TRX file. The names of a TRX are
the distinct file names, case ignored, of the `storage` and `codeBase` attributes on its `UnitTest`, `UnitTestResult`
and `TestMethod` elements, listed or not: a TRX that names two or more assemblies credits none of them, and if two or
more of those names are listed it also fails the stage (`names more than one test assembly`), even when each has a TRX
of its own. The type that does this is also compiled into `linq-runner`, so `self-check-core` runs it without an engine;
the full self-check runs the verdict entry itself.

Limits. Not recognised: a `VSTest` target from outside the scanned files (the build files of a restored package that
does not bring `Microsoft.NET.Test.Sdk`, an MSBuild SDK, the dotnet installation or user extension directories, a file
under `bin` or `obj`); one in a file reached only through a link to a directory outside the working copy or into `bin`
or `obj`; one in a file MSBuild imports and the reading above cannot parse (none observed; other differences are not
excluded); one whose name MSBuild resolves to `VSTest` in a way other than XML parsing and one pass of
percent-unescaping (none known); one in a file longer than the bound, unless it is named `.props` or `.targets` (no file
of the tree is near it); one in a FIFO, pipe or other stream that cannot seek and yields content only when a writer
feeds it (never read; needs project code); one in a file that project code changes while the scan runs (the tree is not
a snapshot); one declared in a `.csproj` that another project imports; a project that runs its tests by a target of
another name (one hooked to `VSTest` included) or carries neither marker. The open call depends on two platform values
(macOS and BSD, and Linux on the architectures of the hosted and operator machines); a wrong value makes the arms hang
rather than pass. A mount that blocks on a plain open (a hung network file system) is not covered. The inputs that the
stage's own tools write or that the solution names (the solution and project files, `project.assets.json`, the list, the
TRX files) are read without a bound: a hostile one can block or exhaust the container, which ends the stage without a
verdict and so without a pass (the runner starts the verdict container only after status 0). A definition or result with
neither `storage` nor `codeBase` is not seen as another assembly. An `AssemblyName` set outside the project file is not
read (the listed name then matches no TRX and the stage fails). The scanned files, the list and the TRX files are
written where project code can write, so the check is forgeable.

## Self-check and tripwire

`linq-runner self-check` is the C# port of the 40-assertion shell self-check of commit 72efb3c (no shell; the docker stand-in is this same binary copied to `<dir>/docker`, which logs one length-safe record per call and answers from a scenario file; the tamper payload is an MSBuild inline task, because MSBuild's Exec runs through `/bin/sh`). `self-check-core` needs no engine. The full run is long (it runs every stage several times, with mutants); use `self-check-core` for a quick check. The self-check prints each assertion, the skipped ones and the OWED list of assertions that are not ported, with the reason.

`linq-runner tripwire` fails if any tracked file in the tip tree is `.sh` or `.py` (any letter case), a Dockerfile (`Dockerfile` or `*.Dockerfile` in any letter case, other than `docker/aot/Dockerfile`), starts with `#!`, or if an executable-bearing file (`*.cs`, `*.csproj`, `*.props`, `*.targets`, `*.json`, `*.yml`, `*.yaml`, `*.slnx`) names python or pip, an embedded-Python package, starts a shell from C#, or uses an MSBuild `Exec` or `Command=` (Exec runs through `/bin/sh`). Documentation is not scanned for tokens. Each rule has a planted-violation positive control in the self-check. It is a detector of accidents, not a proof that no hidden interpreter exists. The `.claude/settings.json` hook file is not tracked because it names python hooks (decision recorded on LINQ-37).

## Packages (LINQ-16)

A tree without a `packages.lock.json` is package-free and runs exactly as before: stage containers are `--network none --pull never`, `security` restores against an empty local feed. The first package is `Neemle.CSharpComposer` 0.7.1 (MIT), used by `tests/ComposerRestore`.

- **Lock file.** A project that references a package sets `RestorePackagesWithLockFile` and commits `packages.lock.json` next to its project file (written by NuGet: `dotnet restore --force-evaluate` in that project, then review the diff). Package references belong in project files only: a `.props` or `.targets` file that lists packages, or a project that references a package and has no lock file, fails the stage. Lock file versions are the supply-chain control, not a pin of a test or a document.
- **Fetch (host, before any container).** For every stage the runner reads every committed `packages.lock.json` AS DATA (no MSBuild or NuGet runs over repository files with the network), checks each entry of type Direct, Transitive or CentralTransitive against strict patterns (id, version, SHA-512 content hash in base64), skips entries of type Project, and downloads exactly those `.nupkg` files from the constant `https://api.nuget.org/v3-flatcontainer/` (no redirect, no other host, bounded size and time) into a per-run directory under the results parent that holds no repository file. Any non-conforming entry, status other than 200, redirect, oversized or empty answer fails closed with a `runner:` line before the first container starts. The feed address is not configurable: no option, no variable (the self-check calls the client with a loopback address in process).
- **Licence check (host).** The nuspec of every fetched package must carry an SPDX expression that names only MIT, Apache-2.0, BSD-2-Clause or BSD-3-Clause (OR is satisfied by any operand, AND needs all). `WITH`, a trailing `+`, an unknown identifier, a licence file, a `licenseUrl` alone and a malformed expression are refused naming the package; a licence outside that set is a decision of the user and a reviewed change of `Restore.AcceptedLicences`.
- **Stage.** The directory is mounted READ-ONLY at `/feed` in the first container of every stage (never in the verdict container). The stage runs ONE `dotnet restore Linq.Lite.slnx --source /feed --locked-mode` (no network, no other source); NuGet compares the content hash of every package with the lock file (NU1403 on a mismatch; the SHA-512 of the `.nupkg` is NOT that hash, so the runner makes no claim about it). `lint`, `unit` and `production` then build and test with `--no-restore`; `security` counts the packages of that restore. Locked mode alone is not trusted (a repository file can switch it off), so afterwards every `packages.lock.json` of the working copy is compared with the one in `/source`: one created, changed or removed by the restore fails the stage.
- **Updating a lock file** is an operator action outside the runner: run the restore with the network in the project, review the diff of the lock file like code, and commit it. Nothing under `docker/test` starts a networked restore of repository code.
- **Not covered.** The fetch process has the host's privileges and no container boundary (it never runs repository code;
  it reads the lock files as data). Package signatures are not verified by the runner. Advisories (LINQ-20) and a
  dispatch-only lock-update job are not part of this change. `docker/aot/Dockerfile` keeps its own networked restore of
  the ILCompiler packs, outside any lock file.

## Residuals

- The verdict proves that the evidence the first container left (TRX, console summary, assembly list) is internally consistent and that the checker container read it without write access (read-only mounts). It does not detect a replacement of that evidence on the host between the two containers: no digest is taken at the end of the first container. It does not prove that any test ran: every input of the cross-check is produced by project-controlled code in the first container, so a program that executes no test and writes a coherent passing TRX, summary and assembly name keeps `unit` green. The self-check characterizes this (`KnownLimitHollowProgramStaysGreen`). Proving execution needs the tests to run under a harness the runner owns (T17 in the Architecture Decision), which is not designed. A project that makes `dotnet test` exit 0, executes no test, and writes a TRX with matching counters, prints one VSTest-shaped summary line and leaves one file whose name the TRX cites gets `Executed 1 tests; failed 0.` with zero tests run. The checker rejects inconsistent forgeries, each arm being tested on its own (passed counter, executed and failed counters, per-result outcomes and their number against the passed counter, summary outcome, console summary present, console versus TRX, assembly name; `security` also requires a version 3 assets file with a target graph), but not a consistent one. `security` has the same limit.
- The `LINQ12-TAMPER-OBSERVED` lines of the tamper fixture are a self-report of project-controlled code in output the first container controls. The self-check requires both exact lines and checks the text of the fixture (each marker call directly follows its refusal or read-back check, each marker text occurs once, the refusal flag is set in one place only, the fixture prints no console output of its own); that pins the text of the fixture, not which branch ran.
- The bootstrap line uses the default network on purpose (it fetches the runtime packs); the self-check refuses any `--network` or `--net` option on it, in any spelling, so host, container, custom and `none` networks are all flagged.
- The verdict is evidence about accidents, not adversaries. The expectation per test project (above) catches a test
  project that silently runs nothing, not one that writes the result itself.
- The results path is handed to project code, so it is visible to it and is not an integrity control.
- The positive control, `fixtures/real`, is a console program that writes its own TRX; it is not a test-framework run (LINQ-16).
- There is no results quota. A SIGKILL of the runner skips its cleanup: the results directory stays, and so does the running container (random name, no label, no timeout, LINQ-18).
- The binary runs on the host with the operator's engine access; a replaced binary or a hostile checkout is out of scope (T11). The embedded .NET runtime is the pack version of the pinned SDK (10.0.0); runtime patches need an SDK pin bump and a re-bootstrap. The bootstrap evaluates the runner project with the network on (reviewed, mounted alone and read-only, no package reference, no custom target); the Microsoft packs are trusted by nuget.org over HTTPS (NuGet signature enforcement not configured, locked-restore coverage of runtime packs not verified); the sha512 intake record (section 804.1) and the S2 reproducibility check on the real runner are OWED.
- Base-image advisories are not checked (LINQ-20); review of changes to the digest is the pin control.
- The `CHECKED` line states scope before commands run, not success; use the exit code and output for the result.
- The stage checks `/source` and nested mounts are read-only. Kernels older than 5.12 were only simulated with a writable submount.
- An OOM kill or daemon death after startup may have no `runner:` marker; any nonzero exit means not passed.
- The whole repository root, including ignored files, is mounted and copied; LINQ-17 tracks replacing that boundary.
- The copy of the working tree into the first container blocks on a FIFO of the checkout (a git checkout holds none; a
  local working copy can); that copy is outside the expectation check and is not changed by it.
- Validated on aarch64 and the containerd image store on Docker Desktop for macOS only; amd64, native Linux and hosted CI (LINQ-25) remain unchecked. The non-root results exchange was emulated by the shell self-check on a Docker volume; that emulation is NOT ported (owed) and the first hosted Linux run is its real test.
- The runner honours no test variable. The wait of the second cleanup caller is asserted in process: the signal thread
  and the main thread both clean up, and a cleanup gate built by the self-check around a removal that blocks must keep
  the second caller waiting (a gate that claims the directory without waiting fails the same case). The SIGTERM check
  runs the real process with no delay (exit 130, nothing left in the temporary base), so the overlap of the two
  threads is no longer forced in a signalled process. A hosted run once failed that check (exit 130 with the results
  directory left behind) because the second caller returned while the first was still deleting; cleanup is now
  serialized by a lock.
- The file-based C# tools and the runner project are not style-checked by `lint`.
- The network isolation probe has an invalid-command control, but no network-enabled positive control.
