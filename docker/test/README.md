# Container test runner

Run `docker/test/run.sh <stage>` with exactly one of `lint`, `unit`, `integration`, `production`, or `security`. The host needs shell, Docker and git; builds, tests and self-check utilities run in Docker. Stages run with `--network none --pull never`, with source mounted read-only and copied into the container. No Docker socket or host environment secrets are passed through.

The image reference in `lib.sh` is `mcr.microsoft.com/dotnet/sdk:10.0.100@sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71`. The runner inspects it locally and, only if absent, asks the daemon to pull that digest. Operators may pre-pull the same reference. Each run prints `IMAGE: ref=<ref> id=<id>`; the stage uses the digest reference, not a mutable tag. Review any pin change and update the SDK and digest together through a recorded decision. The container SDK must match `global.json`. Infrastructure errors carry a `runner:` prefix; every nonzero exit means the stage did not pass.

- `lint`: warning-as-error build and format verification.
- `unit`: `dotnet test` followed by TRX, console-total and built-assembly checks. The current tree has no test projects and fails with `NO-TESTS-EXECUTED`.
- `integration`: build the compiler host and run `eng/scripts/Verify.cs` for the POC checks.
- `production`: Release build.
- `security`: offline dependency resolution consistency and resolved package count. This is not a security audit; vulnerability advisories, licenses, SAST, secrets and memory leaks are not checked.

Run `sh docker/test/check-runner.sh` for argument, mutant, isolation, SDK mismatch and tree-integrity checks. The unit and security stages use a runner-created random temporary results directory, removed on exit. The first container mounts it writable and runs the project; a fresh second container mounts only that directory read-only, receives the runner-owned helper separately, and checks TRX or package results without repository access. Unit compares TRX executed, passed and failed counts with the captured test console summary and checks for a named test assembly in the built output. Reassess the console and TRX formats for Microsoft.Testing.Platform when the first test framework is added.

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
