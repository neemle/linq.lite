# Where the C# runner differs from the shell runner and from its design

LINQ-12 AC-12 asks the C# runner to keep every stage, flag, `runner:` message, verdict rule and exit class of the shell
runner at commit `72efb3c` unless the language forces a difference, and to record each difference with its reason. This
file is that record. It also lists differences that the language did not force, and places where the runner differs from
the design of the port (LINQ-12 Architecture Decision R4 and R5, and the descriptions of the LINQ-12 leaves). Every
difference below states a reason that can be traced to the design, a code comment or the history of the change, or says
"No reason recorded". "No reason recorded" is a gap, not a justification. A reference to the design or a description of
what differs is not a reason.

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
  assertion true), and it does not show that a real container stops. Reason for the removal at once: the code comment
  of the cleanup says the signal thread and the main thread must both finish removing before the process ends. No
  reason recorded for the missing wait for the client or the container.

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
  links are kept; directory modes are not. No reason recorded: the code comment of the copy says the exclusions are the
  same as those of the `tar` copy, which they are not.
- **Special files in the checkout.** `tar` archived a named pipe (FIFO) as a pipe and the stage went on. The C# copy
  opens every entry that is neither a directory nor a link to copy its bytes, so a FIFO in the checkout blocks the copy
  without end: the stage never starts its work, and no timeout ends it. The copy has no case for other special files.
  No reason recorded.
- **Assembly list of `unit`.** `find /work -type f -path '*/bin/*' -name '*.dll'` listed regular files only and did not
  follow links. The C# listing takes every entry that is not a directory, whose name matches `*.dll` and whose path
  holds `/bin/`, and it follows symbolic links to directories. So it also lists symbolic links named `*.dll`, including
  links whose target does not exist, and a `.dll` reached through a link to a directory under a `bin` directory (the
  same name can appear twice). The assembly arm of the verdict (a TRX must name an assembly of this list) can therefore
  take a link, or a second path of the same file, as evidence of a built assembly, which the list of the shell runner
  would not have held. This weakens that arm. It does not by itself make a verdict pass: the other checks of the
  verdict stay, and the check of each test project (see "Verdict") takes its assembly names from the project files,
  not from this list. No reason recorded.
- **Assets of `security`.** `find . -name project.assets.json -path '*/obj/*'` copied every such file at any depth
  below an `obj` directory and did not follow links. The C# search copies only `project.assets.json` files whose
  directory is named `obj`, and it follows links to directories. The checker of both runners counts only the files whose
  directory is named `obj`, so the set of files that the checker counts is the same for a tree without links to
  directories; the effect of the copy selection on anything else is not assessed here. No reason recorded. The C# copy
  applies the same directory-name test as the checker.
- **`integration`.** Runs the `core` slice of `eng/scripts/Verify.cs`, or the slice named in `eng/scripts/verify.slice`
  when the checkout has that file. The shell stage ran `Verify.cs` without a slice name. The `CHECKED` and
  `NOT CHECKED` text is new: the shell line named the compiler host build and the POC verification of `Verify.cs`; the
  new line lists the slices of the core run. The self-check uses the file to shorten its runs; the `CHECKED` line names
  the whole core slice in both cases. **The `CHECKED` line is misleading when the file selects a narrower slice**: it
  still says that the fixtures, every corpus shard, the gate, the strict-set, the probe, the efficiency and the
  reflection gate were checked, while only the named slice ran, and the exit status can be 0. Coverage risk: a checkout
  that holds `eng/scripts/verify.slice` (the file is not ignored by git, and the runner does not warn or refuse) gets a
  partial integration run that reads as a full one, in a local run and in any job that runs the `integration` stage. The
  shard and slice stages of `docs/ci.md` do not read the file. Reasons: `Verify.cs` was split into slices when the CI
  became parallel jobs (LINQ-21), which is why the stage names a slice and the `CHECKED` line lists the core slice; the
  code comment of the stage says the self-check writes `verify.slice` to bound its own integration runs. No reason
  recorded for the `CHECKED` line staying fixed when the file narrows the slice.

## Verdict

The checks and messages of the old checker are kept. It is stricter than at `72efb3c` (review finding on LINQ-12),
because agreeing counters or a bare list of libraries are no evidence of a test run or a restore:

- `unit` requires a summary outcome of `Completed` or `Passed`, an outcome of `Passed` on every result row, and as many
  rows as the passed counter says.
- `security` requires every assets file to be a version 3 restore result with a target graph.
- The verdict container checks that `/tool`, like `/results`, is read-only.
- `unit` requires, for each test project of `Linq.Lite.slnx`, a TRX with executed tests that names that project's
  assembly and no other test assembly, and fails a stage whose test projects it cannot decide or whose `VSTest` target
  sits outside a project file (LINQ-40; the README describes it and its limits). Reason: a test project that runs
  nothing must not hide behind a sibling that does. The expected names come from the project files, not from the
  assembly list of the stage.

### What the verdict proves

The verdict proves that the evidence the first container left (TRX, console summary, assembly list) is internally consistent and that the checker container read it without write access (read-only mounts). It does not detect a replacement of that evidence on the host between the two containers: no digest is taken at the end of the first container. It does not prove that any test ran: every input of the cross-check is produced by project-controlled code in the first container, so a program that executes no test and writes a coherent passing TRX, summary and assembly name keeps `unit` green. The self-check characterizes this (`KnownLimitHollowProgramStaysGreen`). Proving execution needs the tests to run under a harness the runner owns, which is not designed.

The `LINQ12-TAMPER-OBSERVED` marker lines of the tamper fixture are a self-report: project-controlled code prints them
into output the first container controls, so they cannot be told from forged lines. The self-check requires both exact
lines and checks the text of the fixture (each marker call stands directly after its refusal or read-back check, each
marker text occurs once, the refusal flag is set in one place only, the fixture prints no console output of its
own). Those checks pin the text of the fixture; they say nothing about which branch ran, and a refusal flag set by
other means than that one catch is rejected only as text.

## Added beyond the shell runner

These are new features, not language differences.

- Stages that split `integration` for CI (`integration-<shard>`, `fixtures`, `strict-set`, `probe`, `measure`, `audit`,
  `integration-gate`; see `docs/ci.md`). The shard and gate stages write under `artifacts/` in the checkout, which is
  ignored. Reason: the CI runs `integration` as parallel jobs (LINQ-21).
- The commands `self-check`, `self-check-core`, `self-check-verdict`, `tripwire`, `aot-demo`, `bench` and
  `bench-publish`. `aot-demo`, `bench` and `bench-publish` build images with the network on, an exception to the
  no-build rule of AC-11 (b). Reasons: the self-check commands replace the shell self-check, the tripwire is the
  accident detector of R4.8 and AC-11, and `aot-demo`, `bench` and `bench-publish` belong to the NativeAOT demo and the
  benchmark report of LINQ-97.
- The tripwire also holds every tracked file under `.github/workflows/` to a closed grammar (`Workflow.cs`), and fails
  closed when `.github/workflows/ci.yml` is not tracked. Every line must match a known shape: the top-level lines, the
  set of jobs and their needs and timeouts, the steps of each job, actions pinned by a commit hash, a read-only token
  except for the one publishing job, hosted `ubuntu-24.04` only, no secrets, cache or conditions, no expression inside
  a run block, and a closed list of run commands (the bootstrap command equal to the README line with the `linux-x64`
  identifier, three fact commands, exactly one runner command per job). A change of the workflow therefore needs a
  change of `Workflow.cs`. The shell runner had no such check. Reason: the code comment of `Workflow.cs` names LINQ-25
  (the hosted CI) and its threat model.
- Packages (LINQ-16): when the checkout holds lock files, the host process downloads the listed packages, checks their
  licences and mounts them read-only at `/feed` for a locked restore. This is a networked operation beyond the two of
  AC-11 (c). Reason: a project can reference a package while the stage containers keep no network (LINQ-16).

## Differences from the design of the port

- **Embedded files.** The leaf design (LINQ-66) names a closed list by extension without documentation. The binary
  embeds every file under `docker/test/runner/` outside `bin` and `obj`, as R4.6 words it. Editing this file, or any new
  file in the directory (an editor's metadata file too), makes the binary stale until the bootstrap is repeated. The
  design had one exclusion list for embedding and comparing: here the build leaves out `bin` and `obj` at the top of the
  directory only and the comparison skips them at every depth, so a nested one that is present at build time makes that
  binary always stale. Reason for embedding everything: R4.6. No reason recorded for the unequal exclusion lists.
- **Project items.** Compiled: the `*.cs` files at the top of `docker/test/runner/` and `tools/RunnerTools.cs`; the
  other files of `tools/` are not compiled in. Embedded: everything, as above. Reasons: default items are off so that
  the file-based programs of `tools/`, which have top-level statements, do not become a second entry point of the
  project (the description of LINQ-65 gives this reason for keeping `tools/` out); `tools/RunnerTools.cs` is compiled
  without its program (the symbol `LINQ_RUNNER_LIBRARY`) so that the self-check can run its type `TestExpectation`
  without an engine (the comment of `Runner.csproj`, LINQ-40). `TreatWarningsAsErrors` is not set although the
  definition of done of LINQ-65 asks for it; no reason recorded. The project is not in `Linq.Lite.slnx` (the
  description of LINQ-65 says it is not to be added; the bootstrap builds the project alone), so no stage lints it; the
  README lists this as a residual.
- **One binary.** The design had a second self-check binary and an output directory per runtime identifier. There is one
  binary, `artifacts/runner/linq-runner`: the self-check is a command of it, it acts as the docker or host-tool stand-in
  when started under that file name, and a bootstrap for another platform overwrites it. No reason recorded.
- **Checkout discovery.** The design takes the directory exactly two levels above that of the executable, without a
  walk. R5.2 rules that the walk is to be removed; it is still there. No reason recorded for the walk: the code comment
  above it still says "two levels up".
- **Test variable.** `LINQ_RUNNER_TEST_CLEANUP_DELAY_MS` delays the removal of the temporary directory, although R4.3
  allows no test hook in the shipped runner. R5.1 rules that it is to be removed; it is still there. Reason for the
  variable: the code comment says a slow removal makes the signal thread and the main thread overlap deterministically
  in the self-check. No reason recorded for keeping it against R4.3 and R5.1.
- **Relative `PATH` entries.** The design resolves `docker` to an absolute path; a relative entry is accepted (LINQ-69).
  No reason recorded; LINQ-69 names this as a gap.
- **Tool directory.** The design wanted a fresh one per container and `runner: tool delivery failed`. Both containers
  mount the same directory, which holds every file of `tools/`, and that message does not exist. No reason recorded.
- **Temporary names and rejection.** The design wanted a 128-bit exclusive name with a verified mode, and every
  mount-unsafe path refused before any process. See the entries "Mount-unsafe paths" and "Temporary directory" above.
  No reason recorded.
- **Stopping a container.** The design had a container handle (an ID file or a name), stop, a bounded wait, then
  removal, also during a pull. No handle or name is used, and the rest is as under "Signals". No reason recorded.
- **Tripwire.** The design built the banned tokens and planted samples at run time, with an empty exemption list.
  `Tripwire.cs` skips the token rules (Python or pip names, MSBuild `Exec` or `Command=`, a shell started from C#) for
  a fixed list of runner files that name the tokens (the self-check parts that plant tokens: `SelfCheck.cs`, `.Engine`, `.Entry`, `.Static` and `.Tamper`; another file named `SelfCheck*.cs` is scanned like any other), and exempts `docker/aot/Dockerfile` from the Dockerfile rule.
  Reasons (the code comments): the listed files hold the tokens as data, as the rules of the scan itself or as planted
  samples and probes of the self-check; the Dockerfile is the NativeAOT demo recipe of LINQ-97, a build recipe and not
  a script. Consequence: the exempt files are a coverage gap of those rules. A banned token added to one of the exempt
  runner files is not detected by the token rules, and any content of `docker/aot/Dockerfile` is accepted by the
  Dockerfile rule. The other rules still apply to them (a tracked script, an interpreter line).
- **Bootstrap block of the README.** The design asked for a marker, a statement that the shell runner stays
  authoritative, and a note about commas. The README now holds a marker line before the command (the self-check and the
  tripwire still find the command by its leading text, not by the marker), a statement that no shell runner exists
  (the earlier statement that it stays authoritative no longer applies), and the comma note. Reason: the definition of
  done of LINQ-65; the three edits waited for the merge of the pull request that also edits that file.

## Self-check

The shell self-check became the `self-check` commands. The self-check prints the assertions it does not port, with their
reasons, as `OWED:` lines. That list is a constant array in `SelfCheck.cs`, not part of this document, and it does not
hold the gaps below. They are owed in the same sense and are to be added to that list so that they are disclosed there;
this document may not edit that file, so they are recorded here until then. Ported since
(LINQ-12 pull request 100): the mutants of the dynamic argument-list check that add a secret environment variable (in
every Docker option spelling) or drop a capability flag, and the zero-count arm of the TRX checker. The isolation probe looks for a variable named `FAKE_SECRET` that nothing in the runner code sets, so
its variable part cannot fail.

A passing self-check does not establish that no secret environment variable reaches a container from the host: the
variable probe inside the container is still blind. The argument-list check for the constant flags and the `DOTNET_`
allowlist now has mutants (an added secret variable and a dropped capability flag fail it), and a probe of the
effective capabilities and of no-new-privileges runs inside a container. Treat the host-to-container variable
isolation as unverified by the self-check. Listing the gaps under `OWED:` only
discloses them and verifies nothing. The properties count as verified only when the self-check holds effective
assertions and tests that demonstrably detect the regressions: a run with an added secret variable and a run with a
dropped capability flag must each fail the self-check, and the variable probe must be able to fail.
