# Where the C# runner differs from the shell runner and from its design

LINQ-12 AC-12 asks the C# runner to keep every stage, flag, `runner:` message, verdict rule and exit class of the shell runner at commit `72efb3c` unless the language forces a difference, and to record each difference with its reason. This file is that record. It also lists differences that the language did not force, and places where the runner differs from the design of the port (LINQ-12 Architecture Decision R4 and R5, and the descriptions of the LINQ-12 leaves). "No reason recorded" is a gap, not a justification.

The shell sources stay readable with `git show 72efb3c:docker/test/<file>` for `run.sh`, `lib.sh`, `stage.sh` and `tools/runner-tools.cs`. No differential run against them exists. How to build and use the runner, and the residuals of its verdict, are in `docker/test/README.md`. A change that makes a statement here wrong updates this file in the same change.

## Kept

- One word from a closed vocabulary, checked before any process starts; anything else prints `Usage:` and exits 2.
- Image preparation: daemon check, one pull of the pinned digest only when the image is absent, image ID validation, the `IMAGE: ref=<ref> id=<id>` line, and the `runner:` messages of each step.
- The isolation flags and the two `DOTNET_` variables of every stage and verdict container, and the read-only `/source`.
- The stage exit status as the process exit status, and `runner: docker run failed (exit N)` for an engine-level 125, 126 or 127.
- For `unit` and `security`: a private results parent with a writable leaf, and a verdict from a second, fresh container without the repository.
- The `CHECKED` and `NOT CHECKED` lines of `lint`, `unit`, `production` and `security`.

## Entry and host side

- **Entry.** Was `sh docker/test/run.sh <stage>`; is `artifacts/runner/linq-runner <word>`, a binary built by the bootstrap command of the README. Reason: only C# is allowed as a script language (LINQ-12 AC-1, option C of R4).
- **Stale binary.** New refusal `runner: runner binary is stale; ...` before any container. Reason: a compiled entry can lag behind its source (R4.6).
- **Finding the checkout.** Was derived from the script path. The binary takes the first directory that holds `docker/test/runner/Pin.cs`, starting at its own directory and walking up a bounded number of parents, else `runner: cannot locate the checkout ...`. Reason: a binary has no script path.
- **Mount-unsafe paths.** New: a checkout path that is not absolute or holds a comma or a line break is refused (`runner: unsupported checkout path ...`) before any process; such a temporary path is refused with `runner: cannot create results directory`, after image preparation. Reason: `docker run --mount` splits on commas.
- **Docker client environment.** Was the whole environment of the invoking shell; is only `PATH`, `HOME`, `DOCKER_HOST`, `DOCKER_CONTEXT` and `DOCKER_CONFIG`. Dropped, among others: `DOCKER_TLS_VERIFY` and `DOCKER_CERT_PATH` (TLS endpoint set up by variables), `DOCKER_API_VERSION` (forced API version), `XDG_CONFIG_HOME`, and `SSH_AUTH_SOCK` (agent authentication of an `ssh://` host). Reason: the explicit minimal client environment of R4.3.
- **Finding `docker`.** The runner walks `PATH` itself. Empty entries are skipped (a shell reads them as the current directory), and the first existing file named `docker` is taken without checking that it is executable. Reason: R4.3 resolves the client through `PATH` only.
- **Failed pull or inspect.** The error text of `docker pull` and of the image ID query used to reach the operator; it is now captured and dropped, and only the `runner:` line shows. No reason recorded.
- **Stage output.** Standard output of a stage was printed after the container ended; it is now echoed line by line as it arrives. No reason recorded.
- **Start marker.** The `docker run failed` message was suppressed only when `RUNNER-STAGE-START` was the first output line; now when any output line starts with it. No reason recorded.
- **Temporary directory.** Was created for `unit` and `security` only, by `mktemp -d`. Every stage now creates one, because the host delivers the stage tool from it. Its name is `linq12.` plus a short random suffix, creation does not fail when the directory already exists, and mode 0700 is requested at creation and not verified. No reason recorded for the weaker creation.
- **Signals.** HUP, INT and TERM were trapped (exit 130) for `unit` and `security`; now for every stage, because each has a temporary directory. The runner sends TERM to the docker client of the running stage or verdict container and removes the directory at once: it does not wait for the container and does not signal a client that is pulling the image. The commands that are not stages register no handler.

## Stage tool and containers

- **Delivery.** Was: `stage.sh` run from `/source`, the checker copied and built inside the first container (`runner: tools copy failed`, `runner: tool build failed`) and streamed to the second on standard input. Is: stage and checker logic in `tools/RunnerTools.cs`, embedded in the binary, written by the host and mounted read-only at `/tool` in both containers, started with `dotnet run`. Reason: no shell and no copy step (R4.4). The two messages are gone: a tool that does not compile shows the compiler errors and a non-zero status without a `runner:` line (`runner: result verification failed` in the verdict container), and a host write failure reports `runner: cannot create results directory`.
- **Source copy.** `tar` left out `.git`, `.claude` and `artifacts` at the repository root only, and `bin` and `obj` anywhere. The C# copy leaves out all five names at every depth, so a stage does not see a nested directory called `.git`, `.claude` or `artifacts`. This is a defect against AC-12, not forced by the language. File modes and symbolic links are kept; directory modes are not.
- **Assembly list of `unit`.** `find -type f` listed regular files; the list now also holds symbolic links named `*.dll` under a `bin` directory. No reason recorded.
- **Assets of `security`.** Only `project.assets.json` files directly inside an `obj` directory are copied, not deeper ones. The checker counts only those in both runners, so the verdict is the same.
- **`integration`.** Runs the `core` slice of `eng/scripts/Verify.cs`, or the slice named in `eng/scripts/verify.slice` when the checkout has that file. The self-check uses the file to shorten its runs; the `CHECKED` line names the whole core slice in both cases.

## Verdict

The checks and messages of the old checker are kept. It is stricter than at `72efb3c` (review finding on LINQ-12), because agreeing counters or a bare list of libraries are no evidence of a test run or a restore:

- `unit` requires a summary outcome of `Completed` or `Passed`, an outcome of `Passed` on every result row, and as many rows as the passed counter says.
- `security` requires every assets file to be a version 3 restore result with a target graph.
- The verdict container checks that `/tool`, like `/results`, is read-only.

## Added beyond the shell runner

These are new features, not language differences.

- Stages that split `integration` for CI (`integration-<shard>`, `fixtures`, `strict-set`, `probe`, `measure`, `audit`, `integration-gate`; see `docs/ci.md`). The shard and gate stages write under `artifacts/` in the checkout, which is ignored.
- The commands `self-check`, `self-check-core`, `self-check-verdict`, `tripwire`, `aot-demo`, `bench` and `bench-publish`. The last three build images with the network on, an exception to the no-build rule of AC-11 (b).
- Packages (LINQ-16): when the checkout holds lock files, the host process downloads the listed packages, checks their licences and mounts them read-only at `/feed` for a locked restore. This is a networked operation beyond the two of AC-11 (c).

## Differences from the design of the port

- **Embedded files.** The leaf design (LINQ-66) names a closed list by extension without documentation. The binary embeds every file under `docker/test/runner/` outside `bin` and `obj`, as R4.6 words it. Editing this file, or any new file in the directory (an editor's metadata file too), makes the binary stale until the bootstrap is repeated. The design had one exclusion list for embedding and comparing: here the build leaves out `bin` and `obj` at the top of the directory only and the comparison skips them at every depth, so a nested one that is present at build time makes that binary always stale.
- **Project items.** Compiled: the `*.cs` files at the top of `docker/test/runner/` (default items are off, so `tools/` is not compiled in). Embedded: everything, as above. `TreatWarningsAsErrors` is not set, and the project is not in `Linq.Lite.slnx`, so no stage lints it.
- **One binary.** The design had a second self-check binary and an output directory per runtime identifier. There is one binary, `artifacts/runner/linq-runner`: the self-check is a command of it, it acts as the docker or host-tool stand-in when started under that file name, and a bootstrap for another platform overwrites it.
- **Checkout discovery.** The design takes the directory exactly two levels above that of the executable, without a walk. R5.2 rules that the walk is to be removed; it is still there.
- **Test variable.** `LINQ_RUNNER_TEST_CLEANUP_DELAY_MS` delays the removal of the temporary directory, although R4.3 allows no test hook in the shipped runner. R5.1 rules that it is to be removed; it is still there.
- **Relative `PATH` entries.** The design resolves `docker` to an absolute path; a relative entry is accepted (LINQ-69).
- **Tool directory.** The design wanted a fresh one per container and `runner: tool delivery failed`. Both containers mount the same directory, which holds every file of `tools/`, and that message does not exist.
- **Temporary names and rejection.** The design wanted a 128-bit exclusive name with a verified mode, and every mount-unsafe path refused before any process. See the two host-side entries above.
- **Stopping a container.** The design had a container handle (an ID file or a name), stop, a bounded wait, then removal, also during a pull. No handle or name is used, and the rest is as under "Signals".
- **Tripwire.** The design built the banned tokens and planted samples at run time, with an empty exemption list. `Tripwire.cs` skips the token rules for a fixed list of runner files that name the tokens, and exempts `docker/aot/Dockerfile` from the Dockerfile rule.
- **Bootstrap block of the README.** The design asked for a marker, a statement that the shell runner stays authoritative, and a note about commas. There is no separate marker (the self-check and the tripwire find the command by its leading text), no shell runner is left to name, and the note is missing there: a checkout path with a comma breaks the `--mount` values of the bootstrap command.

## Self-check

The shell self-check became the `self-check` commands. The self-check prints the assertions it does not port, with their reasons, as `OWED:` lines. Not on that list and also not ported, with no reason recorded: the mutants that add a secret environment variable or drop a capability flag, and the zero-count mutant of the TRX checker. The isolation probe looks for a variable that nothing sets, so that part of it cannot fail.
