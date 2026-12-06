# Container test runner

Run `docker/test/run.sh <stage>` with exactly one of `lint`, `unit`, `integration`, `production`, or `security`. The host needs shell, Docker, git and core utilities; builds, tests and Python run only in Docker. The first image build needs network access to pull the pinned SDK and install Python. Every stage runs with `--network none`, with source mounted read-only and copied into the container. No Docker socket or host environment secrets are passed through.

The base image is `mcr.microsoft.com/dotnet/sdk:10.0.100` pinned to the multi-architecture digest in the Dockerfile. The runner compares the container SDK with `global.json`; update both the SDK and digest together through a recorded decision. Infrastructure errors carry a `runner:` prefix; all nonzero exits mean the stage did not pass.

Each build is untagged and the runner starts the resulting image by its immutable ID. Untagged images accumulate in Docker; running `docker image prune` is the operator's call (LINQ-18).

- `lint`: build with warnings as errors, then format verification.
- `unit`: `dotnet test` plus TRX executed-count verification. The current P0 tree has no test projects and must fail with `NO-TESTS-EXECUTED`.
- `integration`: build the compiler host and run the POC checks.
- `production`: Release build.
- `security`: offline dependency resolution consistency and resolved package count. This is not a security audit. It does not check vulnerability advisories, licenses, SAST, secrets, or memory leaks.

Run `docker/test/check-runner.sh` for argument, mutant, isolation, SDK mismatch and tree-integrity checks. Its TRX fixtures are hand-authored from the TRX counters schema; they prove the checker, not execution of a real test. Reassess the checker for Microsoft.Testing.Platform when the first test framework is added. A real positive unit run remains to be demonstrated then.

The empty local feed is sufficient only for the current package-free tree. Before adding a package, introduce the architecture's separate restore-only phase, named volume and committed lockfile; never enable network in stage containers. The Python apt layer is not version-pinned. `docs/p0-report.md` is updated separately under LINQ-15.

## Residuals

- Image builds have an empty context. The networked apt Python installation remains an accepted residual; its unpinned layer is tracked in LINQ-20.
- The `CHECKED` line appears before stage commands and states scope, not success; check the exit code and output for the result.
- The stage checks at runtime that `/source` and every nested mount are read-only, including on kernels where recursive read-only binds are not enforced.
- LINQ-18 covers the remaining runner hygiene work.
- An OOM kill or Docker daemon death after a successful build may have no `runner:` marker; any nonzero exit means not passed.
- `check-trx.py` does not yet reject nonzero error, timeout, aborted or notExecuted counters; `dotnet test` fails first. This is tracked in LINQ-16.
- `stage.sh` copies the mounted repo root, including ignored files. A follow-up must replace the whole-root mount with a `git ls-files` snapshot, amending architecture D5.
