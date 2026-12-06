# Container test runner

Run `docker/test/run.sh <stage>` with exactly one of `lint`, `unit`, `integration`, `production`, or `security`. The host needs shell, Docker and git; builds, tests and self-check utilities run in Docker. Stages run with `--network none --pull never`, with source mounted read-only and copied into the container. No Docker socket or host environment secrets are passed through.

The image reference in `lib.sh` is `mcr.microsoft.com/dotnet/sdk:10.0.100@sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71`. The runner inspects it locally and, only if absent, asks the daemon to pull that digest. Operators may pre-pull the same reference. Each run prints `IMAGE: ref=<ref> id=<id>`; the stage uses the digest reference, not a mutable tag. Review any pin change and update the SDK and digest together through a recorded decision. The container SDK must match `global.json`. Infrastructure errors carry a `runner:` prefix; every nonzero exit means the stage did not pass.

- `lint`: warning-as-error build and format verification.
- `unit`: `dotnet test` followed by TRX, console-total and built-assembly checks. The current tree has no test projects and fails with `NO-TESTS-EXECUTED`.
- `integration`: build the compiler host and run `eng/scripts/Verify.cs` for the POC checks.
- `production`: Release build.
- `security`: offline dependency resolution consistency and resolved package count. This is not a security audit; vulnerability advisories, licenses, SAST, secrets and memory leaks are not checked.

Run `sh docker/test/check-runner.sh` for argument, mutant, isolation, SDK mismatch and tree-integrity checks. The unit and security stages exchange results through a per-run directory under `${TMPDIR:-/tmp}`, removed on exit. The first container mounts it writable and runs the project; a fresh second container mounts only that directory read-only, receives the helper text from the checkout separately, and checks TRX or package results without repository access.

Results directory permissions: `mktemp -d` makes a private parent (mode 0700, owned by the invoking user) and the runner creates a `results` directory inside it with mode 0777; only that leaf is mounted. The first container runs as root with every capability dropped, so it has no `CAP_DAC_OVERRIDE` and cannot use a 0700 directory owned by a non-root invoker, which is the normal case on a hosted Linux runner. The world-writable leaf is acceptable only because its parent is private: no other local user can enter the parent, so none can pre-create, replace or race the results, and the containers see nothing above the leaf. The stage scripts set `umask 000` before writing so that files and subdirectories created by container root stay removable by the invoking user; if something still cannot be removed the runner prints `runner: results directory not removed`. Rejected: `--user` for the containers (an unprivileged user needs a writable home, `/work` and tool caches, and it changes every stage), adding `CAP_DAC_OVERRIDE` (weakens the isolation), and a shared world-writable directory (raceable). The self-check emulates this on a Docker volume owned by uid 1000 with the modes the real run created; the first hosted Linux run is the only real test of it. Unit compares TRX executed, passed and failed counts with the captured test console summary and checks for a named test assembly in the built output. Reassess the console and TRX formats for Microsoft.Testing.Platform when the first test framework is added.

The empty local feed is sufficient only for the current package-free tree. Before adding a package, LINQ-16 must deliver the architecture's separate restore path and lockfile; never enable network in stage containers. `docs/p0-report.md` is updated separately under LINQ-15.

## Residuals

- The verdict is evidence about accidents, not adversaries: a hostile test project that reports matching success can forge the console, TRX and built assembly evidence. The offline positive control uses a small executable test and writes its own test report.
- Base-image advisories are not checked (LINQ-20); review of changes to the digest is the pin control.
- The `CHECKED` line states scope before commands run, not success; use the exit code and output for the result.
- The stage checks `/source` and nested mounts are read-only. Kernels older than 5.12 were only simulated with a writable submount.
- An OOM kill or daemon death after startup may have no `runner:` marker; any nonzero exit means not passed.
- The whole repository root, including ignored files, is mounted and copied; LINQ-17 tracks replacing that boundary.
- Validation has covered aarch64 and the containerd image store only; amd64, native Linux and hosted CI remain unchecked.
- The two file-based C# tools are not style-checked by `lint`.
- The network isolation probe has an invalid-command control, but no network-enabled positive control.
