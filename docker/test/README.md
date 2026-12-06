# Container test runner

Run `docker/test/run.sh <stage>` from any directory. Docker must be running; the first invocation builds a local image from SDK 10.0.100 and installs Python in that image, which requires network access. Each stage runs with networking disabled against a disposable copy of the checkout; generated files do not modify the checkout. The SDK version matches `global.json`.

- `lint`: Debug solution build with warnings treated as errors, then `dotnet format --verify-no-changes`.
- `unit`: requires a declared test project and runs `dotnet test`; reports `NO-TESTS-FOUND` and fails if none is declared. Projects must declare `IsTestProject=true` or reference `Microsoft.NET.Test.Sdk` directly.
- `integration`: builds the compiler host and runs `eng/scripts/verify.py`.
- `production`: builds the solution in Release configuration.
- `security`: resolves dependencies against an empty local source with networking disabled. This detects dependencies unavailable in the clean container, not vulnerable packages, secrets, or malicious code; vulnerability advisory auditing requires a separate network-enabled process.

Stages stop on the first failure and propagate a non-zero exit status. Run `docker/test/check-runner.sh` to check rejection of unknown stages and propagation of a deliberate container failure. Its `LINQ_RUNNER_TEST_FAIL` flag is for that self-check only and forces a non-zero exit before the selected stage runs.
