# Where the C# runner differs from the shell runner and from its design

LINQ-12 AC-12 asks the C# runner to keep every stage, flag, `runner:` message, verdict rule and exit class of the shell
runner at commit `72efb3c` unless the language forces a difference, and to record each difference with its reason. This
file is that record. It also lists differences that the language did not force, and places where the runner differs from
the design of the port (LINQ-12 Architecture Decision R4 and R5, and the descriptions of the LINQ-12 leaves). "No reason
recorded" is a gap, not a justification.

The shell sources stay readable with `git show 72efb3c:docker/test/<file>` for `run.sh`, `lib.sh`, `stage.sh` and
`tools/runner-tools.cs`. No differential run against them exists. How to build and use the runner, and the residuals of
its verdict, are in `docker/test/README.md`. A change that makes a statement here wrong updates this file in the same
change.

## Kept

- One word from a closed vocabulary, checked before any process starts; anything else prints `Usage:` and exits 2.
- Image preparation: daemon check, one pull of the pinned digest only when the image is absent, image ID validation, the
  `IMAGE: ref=<ref> id=<id>` line, and the `runner:` messages of each step.
- The isolation flags and the two `DOTNET_` variables of every stage and verdict container, and the read-only
  `/source`. What the self-check establishes about these is limited (see "Self-check").
- The stage exit status as the process exit status, and `runner: docker run failed (exit N)` for an engine-level 125,
  126 or 127. Qualified: the message is not printed when the output of the stage holds the start marker, and the marker
  is plain text that any output can contain (see "Start marker" below). The exit status is still returned in that
  case.
- For `unit` and `security`: a private results parent with a writable leaf, and a verdict from a second, fresh container
  without the repository.
- The `CHECKED` and `NOT CHECKED` lines of `lint`, `unit`, `production` and `security`. The line of `integration` is not
  kept (see "`integration`" below).

## Entry and host side

- **Entry.** Was `sh docker/test/run.sh <stage>`; is `artifacts/runner/linq-runner <word>`, a binary built by the
  bootstrap command of the README. Reason: only C# is allowed as a script language (LINQ-12 AC-1, option C of R4).
- **Stale binary.** New refusal `runner: runner binary is stale; ...` before any container. Reason: a compiled entry can
  lag behind its source (R4.6).
- **Finding the checkout.** Was derived from the script path. The binary takes the first directory that holds
  `docker/test/runner/Pin.cs`, starting at its own directory and walking up a bounded number of parents, else
  `runner: cannot locate the checkout ...`. Reason: a binary has no script path.
- **Mount-unsafe paths.** New: a checkout path that is not absolute or holds a comma or a line break is refused
  (`runner: unsupported checkout path ...`) before any process; such a temporary path is refused with
  `runner: cannot create results directory`, after image preparation. Reason: `docker run --mount` splits on commas.
  The check names only those characters. A checkout path that holds a double quote is not refused: the engine client
  rejects the mount value, and the runner prints `runner: docker run failed (exit 125)`. The shell runner had no check
  and failed the same way. LINQ-69 asked for every character that changes the mount value to be refused; that is not
  done.
- **Docker client environment.** Was the whole environment of the invoking shell; is only `PATH`, `HOME`, `DOCKER_HOST`,
  `DOCKER_CONTEXT` and `DOCKER_CONFIG`. Dropped, among others: `DOCKER_TLS_VERIFY` and `DOCKER_CERT_PATH` (TLS endpoint
  set up by variables), `DOCKER_API_VERSION` (forced API version), `XDG_CONFIG_HOME`, and `SSH_AUTH_SOCK` (agent
  authentication of an `ssh://` host). Reason: the explicit minimal client environment of R4.3.
- **Finding `docker`.** The runner walks `PATH` itself. Empty entries are skipped (a shell reads them as the current
  directory), and the first existing file named `docker` is taken without checking that it is executable. Reason: R4.3
  resolves the client through `PATH` only. The shell skipped a file named `docker` that is not executable and used the
  next one on `PATH`. The runner starts the first existing file; when the operating system refuses to start it, the
  exception of the process start is not caught, so the run ends with an unhandled exception and its stack trace instead
  of a `runner:` line. No reason recorded for the missing handling.
- **Failed pull or inspect.** The error text of `docker pull` and of the image ID query used to reach the operator;
  it is now captured and dropped, and only the `runner:` line shows. No reason recorded.
- **Stage output.** Standard output of a stage was printed after the container ended; it is now echoed line by line
  as it arrives. No reason recorded.
- **Start marker.** The `docker run failed` message was suppressed only when `RUNNER-STAGE-START` was the first output
  line; now when any line of the standard output of the container starts with it. No reason recorded. Risk: the marker
  is text, not an authenticated signal. The stage tool prints it at its start, but so can anything else the container
  prints, including the code of the checkout that a stage builds or runs. When such a line is present and the status is
  125, 126 or 127, the runner prints no `docker run failed` line, so an engine-level failure can go unannounced and look
  like a failure of the stage, which contradicts the Kept claim above. Only the message is lost: the process still exits
  with that status. Standard error is not searched.
- **Temporary directory.** Was created for `unit` and `security` only, by `mktemp -d`. Every stage now creates one,
  because the host delivers the stage tool from it. Its name is `linq12.` plus a short random hexadecimal suffix under
  `$TMPDIR` or `/tmp`. Creation is not exclusive: the call used does not fail for a directory that already exists (a
  symbolic link to a directory at that name is accepted too), and the mode 0700 that is requested applies only to a
  directory that the call creates. The runner does not check afterwards that it created the directory, who owns it, or
  what its mode is, before it writes the tool files and the results directory into it. No reason recorded for the
  weaker creation. Risk (not covered by any assertion of the self-check): on a host where another local user can create
  entries in the temporary base, a directory made first under the chosen name, or one the other user can still write
  to, is accepted. That user could then read or replace what the containers mount, the tool files and the results,
  which is local interference and a threat to the integrity of the stage and verdict result. UNRESOLVED requirements:
  exclusive creation (refuse a name that exists), verification of owner and mode 0700 before use, and a longer random
  name. The shell runner used `mktemp -d`, which creates exclusively. A `$TMPDIR` that does not exist: `mktemp -d`
  refused it (`runner: cannot create results directory`, exit 1); the runner creates the missing ancestor directories
  (with the default mode of the process, not 0700) and removes only the directory it named, so the ancestors stay
  behind.
- **Signals.** HUP, INT and TERM were trapped (exit 130) for `unit` and `security`; now for every stage, because each
  has a temporary directory. The shell runner ran its trap only after the foreground container command had returned
  (the README of `72efb3c` records this as a residual), so an interrupted run waited for the container and removed
  the directory afterwards. The C# runner does not wait: it sends TERM to the docker client of the running stage or
  verdict container and removes the directory at once. It does not check that the container stopped, and it does not
  signal a client that is pulling the image. The commands that are not stages register no handler. Residual risk:
  after an interrupted run, the container can still be running and writing, and a started pull can still be running,
  after the operator has been told the run ended (exit 130). That the container stops depends on the client forwarding
  the signal to the engine; the runner does not know a container name or ID, so it cannot stop or remove it itself. A
  signal that cannot be caught (KILL), or a crash of the runner, leaves the container and the directory behind. The
  signal check of the self-check runs against the docker stand-in, a process that only sleeps and records nothing about
  signals. It asserts that the runner exits 130 and that the temporary base is empty while the stand-in runs, also with
  a slow removal. It does not assert that the client received a signal (removing the call that sends TERM leaves every
  assertion true), and it does not show that a real container stops.

## Stage tool and containers

- **Delivery.** Was: `stage.sh` run from `/source`, the checker copied and built inside the first container
  (`runner: tools copy failed`, `runner: tool build failed`) and streamed to the second on standard input. Is: stage and
  checker logic in `tools/RunnerTools.cs`, embedded in the binary, written by the host and mounted read-only at `/tool`
  in both containers, started with `dotnet run`. Reason: no shell and no copy step (R4.4). The two messages are gone: a
  tool that does not compile shows the compiler errors and a non-zero status without a `runner:` line
  (`runner: result verification failed` in the verdict container), and a host write failure reports
  `runner: cannot create results directory`.
- **Source copy.** `tar` left out `.git`, `.claude` and `artifacts` at the repository root only, and `bin` and `obj`
  anywhere. The C# copy leaves out all five names at every depth, so a stage does not see a nested directory called
  `.git`, `.claude` or `artifacts`. This is a defect against AC-12, not forced by the language. File modes and symbolic
  links are kept; directory modes are not.
- **Special files in the checkout.** `tar` archived a named pipe (FIFO) as a pipe and the stage went on. The C# copy
  opens every entry that is neither a directory nor a link to copy its bytes, so a FIFO in the checkout blocks the copy
  without end: the stage never starts its work, and no timeout ends it. The copy has no case for other special files.
  No reason recorded.
- **Assembly list of `unit`.** `find /work -type f -path '*/bin/*' -name '*.dll'` listed regular files only and did not
  follow links. The C# listing takes every entry that is not a directory, whose name matches `*.dll` and whose path
  holds `/bin/`, and it follows symbolic links to directories. So it also lists symbolic links named `*.dll`, including
  links whose target does not exist, and a `.dll` reached through a link to a directory under a `bin` directory (the
  same name can appear twice). The verdict accepts any name in this list as a built assembly for its assembly arm, so
  such a link counts as one. No reason recorded.
- **Assets of `security`.** Only `project.assets.json` files directly inside an `obj` directory are copied, not deeper
  ones. The checker counts only those in both runners, so the verdict is the same.
- **`integration`.** Runs the `core` slice of `eng/scripts/Verify.cs`, or the slice named in `eng/scripts/verify.slice`
  when the checkout has that file. The shell stage ran `Verify.cs` without a slice name. The `CHECKED` and
  `NOT CHECKED` text is new: the shell line named the compiler host build and the POC verification of `Verify.cs`; the
  new line lists the slices of the core run. The self-check uses the file to shorten its runs; the `CHECKED` line names
  the whole core slice in both cases. **The `CHECKED` line is misleading when the file selects a narrower slice**: it
  still says that the fixtures, every corpus shard, the gate, the strict-set, the probe, the efficiency and the
  reflection gate were checked, while only the named slice ran, and the exit status can be 0. Coverage risk: a checkout
  that holds `eng/scripts/verify.slice` (the file is not ignored by git, and the runner does not warn or refuse) gets a
  partial integration run that reads as a full one, in a local run and in any job that runs the `integration` stage. The
  shard and slice stages of `docs/ci.md` do not read the file.

## Verdict

The checks and messages of the old checker are kept. It is stricter than at `72efb3c` (review finding on LINQ-12),
because agreeing counters or a bare list of libraries are no evidence of a test run or a restore:

- `unit` requires a summary outcome of `Completed` or `Passed`, an outcome of `Passed` on every result row, and as many
  rows as the passed counter says.
- `security` requires every assets file to be a version 3 restore result with a target graph.
- The verdict container checks that `/tool`, like `/results`, is read-only.

## Added beyond the shell runner

These are new features, not language differences.

- Stages that split `integration` for CI (`integration-<shard>`, `fixtures`, `strict-set`, `probe`, `measure`, `audit`,
  `integration-gate`; see `docs/ci.md`). The shard and gate stages write under `artifacts/` in the checkout, which is
  ignored.
- The commands `self-check`, `self-check-core`, `self-check-verdict`, `tripwire`, `aot-demo`, `bench` and
  `bench-publish`. `aot-demo`, `bench` and `bench-publish` build images with the network on, an exception to the
  no-build rule of AC-11 (b).
- The tripwire also holds every tracked file under `.github/workflows/` to a closed grammar (`Workflow.cs`), and fails
  closed when `.github/workflows/ci.yml` is not tracked. Every line must match a known shape: the top-level lines, the
  set of jobs and their needs and timeouts, the steps of each job, actions pinned by a commit hash, a read-only token
  except for the one publishing job, hosted `ubuntu-24.04` only, no secrets, cache or conditions, no expression inside
  a run block, and a closed list of run commands (the bootstrap command equal to the README line with the `linux-x64`
  identifier, three fact commands, exactly one runner command per job). A change of the workflow therefore needs a
  change of `Workflow.cs`. The shell runner had no such check.
- Packages (LINQ-16): when the checkout holds lock files, the host process downloads the listed packages, checks their
  licences and mounts them read-only at `/feed` for a locked restore. This is a networked operation beyond the two of
  AC-11 (c).

## Differences from the design of the port

- **Embedded files.** The leaf design (LINQ-66) names a closed list by extension without documentation. The binary
  embeds every file under `docker/test/runner/` outside `bin` and `obj`, as R4.6 words it. Editing this file, or any new
  file in the directory (an editor's metadata file too), makes the binary stale until the bootstrap is repeated. The
  design had one exclusion list for embedding and comparing: here the build leaves out `bin` and `obj` at the top of the
  directory only and the comparison skips them at every depth, so a nested one that is present at build time makes that
  binary always stale.
- **Project items.** Compiled: the `*.cs` files at the top of `docker/test/runner/` (default items are off, so `tools/`
  is not compiled in). Embedded: everything, as above. `TreatWarningsAsErrors` is not set, and the project is not in
  `Linq.Lite.slnx`, so no stage lints it.
- **One binary.** The design had a second self-check binary and an output directory per runtime identifier. There is one
  binary, `artifacts/runner/linq-runner`: the self-check is a command of it, it acts as the docker or host-tool stand-in
  when started under that file name, and a bootstrap for another platform overwrites it.
- **Checkout discovery.** The design takes the directory exactly two levels above that of the executable, without a
  walk. R5.2 rules that the walk is to be removed; it is still there.
- **Test variable.** `LINQ_RUNNER_TEST_CLEANUP_DELAY_MS` delays the removal of the temporary directory, although R4.3
  allows no test hook in the shipped runner. R5.1 rules that it is to be removed; it is still there.
- **Relative `PATH` entries.** The design resolves `docker` to an absolute path; a relative entry is accepted (LINQ-69).
- **Tool directory.** The design wanted a fresh one per container and `runner: tool delivery failed`. Both containers
  mount the same directory, which holds every file of `tools/`, and that message does not exist.
- **Temporary names and rejection.** The design wanted a 128-bit exclusive name with a verified mode, and every
  mount-unsafe path refused before any process. See the entries "Mount-unsafe paths" and "Temporary directory" above.
- **Stopping a container.** The design had a container handle (an ID file or a name), stop, a bounded wait, then
  removal, also during a pull. No handle or name is used, and the rest is as under "Signals".
- **Tripwire.** The design built the banned tokens and planted samples at run time, with an empty exemption list.
  `Tripwire.cs` skips the token rules for a fixed list of runner files that name the tokens, and exempts
  `docker/aot/Dockerfile` from the Dockerfile rule.
- **Bootstrap block of the README.** The design asked for a marker, a statement that the shell runner stays
  authoritative, and a note about commas. There is no separate marker (the self-check and the tripwire find the command
  by its leading text), no shell runner is left to name, and the note is missing there: a checkout path with a comma
  breaks the `--mount` values of the bootstrap command.

## Self-check

The shell self-check became the `self-check` commands. The self-check prints the assertions it does not port, with their
reasons, as `OWED:` lines. That list is a constant array in `SelfCheck.cs`, not part of this document, and it does not
hold the gaps below. They are owed in the same sense and are to be added to that list; this document may not edit that
file, so they are recorded here until then. Not ported, with no reason recorded: the mutants that add a secret
environment variable or drop a capability flag, and the zero-count mutant of the TRX checker. The isolation probe looks
for a variable named `FAKE_SECRET` that nothing in the runner code sets, so its variable part cannot fail.

A passing self-check therefore does not establish that no secret environment variable reaches a container, nor that the
capability restrictions stay in force. Assertions exist for both (a check of the recorded argument list for the constant
flags and the `DOTNET_` allowlist, and a probe of the effective capabilities and of no-new-privileges inside a
container), but no mutant shows that they fail when a variable is added or a flag is dropped, and the one variable probe
is blind. Treat these two isolation properties as unverified by the self-check until the mutants are ported or the gaps
are on the `OWED:` list.
