# Where the C# runner differs from the shell runner and from its design

LINQ-12 AC-12 asks the C# runner to keep every stage, flag, `runner:` message, verdict rule and exit class of the shell
runner at commit `72efb3c` unless the language forces a difference, and to record each difference with its reason. This
file is that record. It also lists differences that the language did not force, and places where the runner differs from
the design of the port (LINQ-12 Architecture Decision R4 and R5, and the descriptions of the LINQ-12 leaves). Every
difference below states what differs and the reason that can be traced to the design, the code or the history of the
change. Where the behaviour has a limit, the entry states the limit and the boundary that makes it acceptable: a hostile
checkout or a replaced binary is out of scope (README residuals, T11), and project code can write the results it
produces, so the verdict is evidence about accidents and not about adversaries. A behaviour for which no such reason
exists was changed in the runner and is not recorded here.

The shell sources stay readable with `git show 72efb3c:docker/test/<file>` for `run.sh`, `lib.sh`, `stage.sh` and
`tools/runner-tools.cs`. No differential run against them exists. How to build and use the runner, and the residuals of
its verdict, are in `docker/test/README.md`. A change that makes a statement here wrong updates this file in the same
change.

## Kept

- One word from a closed vocabulary, checked before any process starts; anything else prints `Usage:` and exits 2.
- Image preparation: daemon check, one pull of the pinned digest only when the image is absent, image ID validation, the
  `IMAGE: ref=<ref> id=<id>` line, the `runner:` messages of each step, and the error text of a failed pull or image ID
  query, printed before its `runner:` line without control characters (the one sanitizer that the lock file echoes use).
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
- **Finding the checkout.** Was derived from the script path. The binary takes the directory exactly two levels above
  its own directory (`<checkout>/artifacts/runner`) when that directory holds `docker/test/runner/Pin.cs`, else
  `runner: cannot locate the checkout ...` before any process starts. Nothing above that directory is searched. Reason:
  a binary has no script path; with a search upward, a binary whose own tree lacks `Pin.cs` could take an outer
  checkout and report a verdict about the wrong tree (Architecture Decision v6 R5.2).
- **Mount-unsafe paths.** New: a checkout path or a temporary directory that is not absolute or holds a comma, a double
  quote, a carriage return or a line feed is refused before any process starts (`runner: unsupported checkout path
  (must be absolute, without commas, double quotes or line breaks)`, and `runner: unsupported temporary directory
  (...)` with the same rule, before any docker call). The results directory, the tool directory and the package feed
  are created below the temporary directory, so the one check covers their paths. Reason: `docker run --mount` parses
  its value as CSV, and those four characters change its meaning (the engine client rejected a double quote with exit
  125). The shell runner had no check.
- **Docker client environment.** Was the whole environment of the invoking shell; is only `PATH`, `HOME`,
  `DOCKER_HOST`, `DOCKER_CONTEXT` and `DOCKER_CONFIG`. Reason: the explicit minimal client environment of R4.3, so
  that no other variable of the invoking shell reaches the client. What stops working for each variable that is
  dropped: `DOCKER_TLS_VERIFY` and `DOCKER_CERT_PATH`: a TLS endpoint that is set up by these variables cannot be
  reached; `DOCKER_API_VERSION`: the API version of the client cannot be forced; `XDG_CONFIG_HOME`: a client
  configuration that is located through it is not found (`DOCKER_CONFIG` still names one); `SSH_AUTH_SOCK`: an
  `ssh://` `DOCKER_HOST` cannot authenticate through the agent of the invoking shell.
- **Finding `docker`.** The runner walks `PATH` itself. Empty and relative entries are skipped, so a `docker` in the
  working directory or beside the binary is never chosen; the first existing file named `docker` in an absolute entry
  is taken without checking that it is executable. Reason: R4.3 resolves the client through `PATH` only, to an
  absolute path. The shell skipped a file named `docker` that is not executable and used the next one on `PATH`. When
  the operating system refuses to start the file taken, the run ends with
  `runner: docker client could not be started: <reason>` and `runner: Docker daemon unavailable`, exit 1, and no other
  file is tried. Limit: a non-executable file named `docker` early on `PATH` stops the run. Boundary: it stops with a
  `runner:` line and starts nothing; the operator corrects `PATH`.
- **Stage output.** Standard output of a stage was printed after the container ended; it is now echoed line by line as
  it arrives, and the whole text is also kept for the start-marker test and as the console text that the verdict
  container reads. Reason: a stage runs for minutes (the `integration` slice about a quarter of an hour on a hosted
  runner), and a job that is cancelled or times out would otherwise show nothing of it. Limit: the kept text has no size
  bound. Boundary: it is the output of the operator's own stage container, and a runner that runs out of memory ends
  without a verdict and so without a pass.
- **Start marker.** The `docker run failed` message was suppressed only when `RUNNER-STAGE-START` was the first output
  line; now when any line of the standard output of the container starts with it. Limit: the marker is text, not an
  authenticated signal. The stage tool prints it at its start, but so can anything else the container prints, including
  the code of the checkout that a stage builds or runs. When such a line is present and the status is 125, 126 or 127,
  the runner prints no `docker run failed` line, so an engine-level failure can go unannounced and look like a failure
  of the stage, which contradicts the Kept claim above. Standard error is not searched. Boundary: only the message is
  lost; the process still exits with that status, so a failure is never turned into a pass, and project code can write
  anything it produces (README residuals, T11).
- **Temporary directory.** Was created for `unit` and `security` only, by `mktemp -d`. Every stage now creates one,
  because the host delivers the stage tool from it (R4.4: no copy step inside a container). Its name is `linq12.` plus
  a short random hexadecimal suffix under `$TMPDIR` or `/tmp`. Creation is not exclusive: the call used does not fail
  for a directory that already exists (a symbolic link to a directory at that name is accepted too), and the mode 0700
  that is requested applies only to a directory that the call creates. The runner does not check afterwards that it
  created the directory, who owns it, or what its mode is, before it writes the tool files and the results directory
  into it. The shell runner used `mktemp -d`, which creates exclusively. A `$TMPDIR` that does not exist: `mktemp -d`
  refused it (`runner: cannot create results directory`, exit 1); the runner creates the missing ancestor directories
  (with the default mode of the process, not 0700) and removes only the directory it named, so the ancestors stay
  behind. Limit: on a host where another local user can create entries in the temporary base, a directory made first
  under the chosen name, or one the other user can still write to, is accepted; that user could read or replace what
  the containers mount, the tool files and the results. Boundary: no exclusive-creation or owner-check work is
  scheduled. The results path is handed to project code and is written by it, so it is not an integrity control
  (README residuals), and interference by another local user is outside what the verdict claims: it is evidence about
  accidents.
- **Signals.** HUP, INT and TERM were trapped (exit 130) for `unit` and `security`; now for every stage, because each
  has a temporary directory. The shell runner ran its trap only after the foreground container command had returned
  (the README of `72efb3c` records this as a residual), so an interrupted run waited for the container and removed
  the directory afterwards. The C# runner does not wait: it sends TERM to the docker client of the running stage or
  verdict container and removes the directory at once. The commands that are not stages register no handler. The signal
  thread and the main thread can both clean up; `CleanupGate` makes the second caller wait for the first removal, so
  that neither the signal handler nor the end of the run ends the process while the other is still deleting. The
  self-check asserts the wait in process, with a removal that blocks, and shows that a gate that claims the directory
  without waiting fails the same case. Limit: the runner does not check that the container stopped, and it does not
  signal a client that is pulling the image. After an interrupted run, the container can still be running and writing,
  and a started pull can still be running, after the operator has been told the run ended (exit 130). That the container
  stops depends on the client forwarding the signal to the engine, and `--rm` removes it once it has stopped. A signal
  that cannot be caught (KILL), or a crash of the runner, leaves the container and the directory behind. The signal
  check of the self-check runs against the docker stand-in, a process that only sleeps and records nothing about
  signals. It asserts that the runner exits 130 and that the temporary base is empty while the stand-in runs. It does
  not assert that the client received a signal (removing the call that sends TERM leaves every assertion true), and it
  does not show that a real container stops. Reason for not waiting: the container is started without a name or an ID
  file, so the runner has no handle to wait on or to stop (see "Stopping a container" below). Boundary: the README
  residual names the container and the directory left by a KILL (LINQ-18).

## Stage tool and containers

- **Delivery.** Was: `stage.sh` run from `/source`, the checker copied and built inside the first container
  (`runner: tools copy failed`, `runner: tool build failed`) and streamed to the second on standard input. Is: stage and
  checker logic in `tools/RunnerTools.cs`, embedded in the binary, written by the host and mounted read-only at `/tool`
  in both containers, started with `dotnet run`. Reason: no shell and no copy step (R4.4). The two messages are gone: a
  tool that does not compile shows the compiler errors and a non-zero status without a `runner:` line
  (`runner: result verification failed` in the verdict container), and a host write failure reports
  `runner: cannot create results directory`.
- **Source copy.** `tar` left out `.git`, `.claude` and `artifacts` at the repository root only, and `bin` and `obj`
  anywhere. The C# copy leaves out the same: the three names at the root of the checkout only, so a nested directory of
  one of those names reaches the stage, and `bin` and `obj` at every depth. File modes and symbolic links are kept;
  directory modes are not. Reason for the directory modes: the copy is where the stage writes (`bin`, `obj`, results of
  restore), so a directory is created with the default mode of the process and a checkout directory without write
  permission is writable in the copy; the checkout stays read-only at `/source`.
- **Special files in the checkout.** `tar` archived a named pipe (FIFO) as a pipe and the stage went on. The C# copy
  opens every entry that is neither a directory nor a link to copy its bytes, so a FIFO in the checkout blocks the copy
  without end: the stage never starts its work, and no timeout ends it. The copy has no case for other special files.
  Reason: the copy reads every entry that is not a directory or a link as a file, and no check for special files was
  added; a git checkout holds none, and one in a local working copy is an accident that the operator removes (README
  residuals). Boundary: a hang is not a pass (the runner starts the verdict container only after status 0), and a hosted
  job ends at its timeout.
- **Assembly list of `unit`.** `find /work -type f -path '*/bin/*' -name '*.dll'` listed regular files only and did not
  follow links. The C# listing takes every entry that is not a directory, whose name matches `*.dll` and whose path
  holds `/bin/`, and it follows symbolic links to directories. So it also lists symbolic links named `*.dll`, including
  links whose target does not exist, and a `.dll` reached through a link to a directory under a `bin` directory (the
  same name can appear twice). The assembly arm of the verdict (a TRX must name an assembly of this list) can therefore
  take a link, or a second path of the same file, as evidence of a built assembly, which the list of the shell runner
  would not have held. This weakens that arm. It does not by itself make a verdict pass: the other checks of the
  verdict stay, and the check of each test project (see "Verdict") takes its assembly names from the project files,
  not from this list. Reason: the file listing of .NET returns every entry that is not a directory and the runner takes
  it as it is. Boundary: the list, the TRX files and the console text are written where project code can write, so the
  check is forgeable by project code whatever the list holds (README residuals), and no new check is added for links.
- **Assets of `security`.** `find . -name project.assets.json -path '*/obj/*'` copied every such file at any depth
  below an `obj` directory and did not follow links. The C# search copies only `project.assets.json` files whose
  directory is named `obj`, and it follows links to directories. The checker of both runners counts only the files whose
  directory is named `obj`, so the set of files that the checker counts is the same for a tree without links to
  directories; the effect of the copy selection on anything else is not assessed here. Reason: the C# copy applies the
  same directory-name test as the checker and the file search of .NET follows links to directories; no check for links
  is added. Boundary: the files are results of the restore that the stage container itself writes (README residuals).
- **`integration`.** Runs the `core` slice of `eng/scripts/Verify.cs`, or the slice named in
  `eng/scripts/verify.slice` when the checkout has that file; the file must hold one of the slices of `Verify.cs`
  (`all`, `core`, `audit`, `fixtures`, `gate`, `strict-set`, `probe`, `measure`, `shard:1` to `shard:4`), anything
  else is refused with `runner: eng/scripts/verify.slice is not one of the slices of eng/scripts/Verify.cs` before the
  line is printed or `Verify.cs` runs. The shell stage ran `Verify.cs` without a slice name. The `CHECKED` and
  `NOT CHECKED` text is new: the shell line named the compiler host build and the POC verification of `Verify.cs`. The
  new line names the slice that ran: for `core` it lists the slices of the core run; for a slice named by the file it
  says which slice that is and what that slice leaves out, worded per slice, so a narrowed run does not read as a full
  one. Reasons: `Verify.cs` was split into slices when the CI became parallel jobs (LINQ-21), which is why the stage
  names a slice; the self-check writes `verify.slice` to bound its own integration runs and asserts the narrowed line
  in one of them. Limit: a checkout that holds `eng/scripts/verify.slice` (the file is not ignored by git, and the
  runner does not refuse it) gets a partial integration run, in a local run and in any job that runs the `integration`
  stage, and the exit status can be 0; the `CHECKED` line is the place that says so. The shard and slice stages of
  `docs/ci.md` do not read the file.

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
  binary always stale. Reason for embedding everything: R4.6. Limit: the two exclusion lists are unequal. Boundary: the
  difference can only make the check report a binary as stale (it fails closed), never accept a changed tree, and it
  needs a nested `bin` or `obj` inside `docker/test/runner`; the bootstrap writes its build output outside that
  directory (`--artifacts-path`).
- **Project items.** Compiled: the `*.cs` files at the top of `docker/test/runner/` and `tools/RunnerTools.cs`; the
  other files of `tools/` are not compiled in. Embedded: everything, as above. Reasons: default items are off so that
  the file-based programs of `tools/`, which have top-level statements, do not become a second entry point of the
  project (the description of LINQ-65 gives this reason for keeping `tools/` out); `tools/RunnerTools.cs` is compiled
  without its program (the symbol `LINQ_RUNNER_LIBRARY`) so that the self-check can run its type `TestExpectation`
  without an engine (the comment of `Runner.csproj`, LINQ-40). `TreatWarningsAsErrors` is not set although the
  definition of done of LINQ-65 asks for it. Limit: a compiler warning in the runner does not fail the bootstrap.
  Boundary: the bootstrap prints the warnings to the operator who runs it, and what the binary does is established by
  the self-check that runs on every pull request (the hosted `runner-self-check` job), not by a build without warnings.
  The project is not in `Linq.Lite.slnx` (the
  description of LINQ-65 says it is not to be added; the bootstrap builds the project alone), so no stage lints it; the
  README lists this as a residual.
- **One binary.** The design had a second self-check binary and an output directory per runtime identifier. There is one
  binary, `artifacts/runner/linq-runner`: the self-check is a command of it, it acts as the docker or host-tool stand-in
  when started under that file name, and a bootstrap for another platform overwrites it. Reason: the self-check runs in
  the binary that it checks, so what is checked is what ships (Architecture Decision v6 R5.1 rejects a second test-only
  build because the tested binary would differ from the shipped one). Limit: a checkout holds one platform's binary at
  a time.
- **Tool directory.** The design wanted a fresh one per container and `runner: tool delivery failed`. Both containers
  mount the same directory, which holds every file of `tools/`, and that message does not exist. Reason: the directory
  is mounted read-only in both containers and the verdict container checks that it is (`runner: checker tool is
  writable`), so neither container can change what the other runs; a host write failure reports `runner: cannot create
  results directory`.
- **Temporary names.** The design wanted a 128-bit exclusive name with a verified mode. See "Temporary directory" above
  for what the name and the creation are, and for the limit and the boundary. Every mount-unsafe path is refused before
  any process (see "Mount-unsafe paths").
- **Stopping a container.** The design had a container handle (an ID file or a name), stop, a bounded wait, then
  removal, also during a pull. No handle or name is used: the runner signals the docker client and removes its own
  directory, and the rest is as under "Signals", with its limit and boundary. The README residuals name the container
  that a KILL leaves behind (random name, no label, no timeout, LINQ-18).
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
