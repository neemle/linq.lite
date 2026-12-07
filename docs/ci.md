# CI (GitHub Actions)

CI and every run longer than about two minutes happen ONLY on GitHub-hosted runners (`.github/workflows/ci.yml`, `ubuntu-24.04`; the repository is public, so hosted minutes are free). Locally, agents and hooks run only the fast changed slice through the runner (`artifacts/runner/linq-runner <stage>`, see `docker/test/README.md`) and read the PR checks for the rest; the full stage matrix and the roughly 13-minute `self-check` are not run locally when the hosted jobs cover them. There is no CD: no release, publish, tag, schedule, secret, cache or artifact.

## What runs

Triggers: `pull_request` to `main`, `push` to `main` and to `berserk-run` (the run branch that exists now; drop it when that branch is gone), `workflow_dispatch`. Never `pull_request_target`.

Six jobs, each its own required-check name: `lint` -> `unit` -> `integration` -> `production` -> `security` (each `needs` the previous one, stop at first failure) and `runner-self-check` in parallel. Every job is self-contained (no cache, no artifact exchange), in this order:

1. `actions/checkout` (the only action, pinned by full commit SHA, `persist-credentials: false`).
2. The documented bootstrap command of `docker/test/README.md`, with only the runtime identifier changed to `linux-x64`: it builds the runner binary in a container of the pinned SDK image (this is where the network is used, together with the checkout and the pull of the pinned image digest).
3. Facts of the hosted VM printed to the log: `docker version`, the storage driver, `uname -r` (the GITHUB_TOKEN permissions block is printed by Actions itself in the "Set up job" step).
4. Exactly one runner command: `artifacts/runner/linq-runner <stage>` or `artifacts/runner/linq-runner self-check`. The runner itself pulls the pinned image digest if it is absent; stage containers run with `--network none`.

`unit` is a plain pass/fail now (the library has a real test run). Every tracked file under `.github/workflows/` (an unreadable one, a second one, or none at all counts as a violation) is held to a closed grammar by `linq-runner tripwire` and by the self-check, which both use one shared path (`docker/test/runner/Workflow.cs`); `${{` may appear only on the two concurrency lines (comments inside a run block included), the byte order mark is rejected, and the `on:` lines must be exactly the expected ones in order: only the pinned checkout action, `permissions: contents: read` at workflow level and nowhere else, no secrets, caches, artifacts, `continue-on-error`, `if:`, self-hosted runners or `pull_request_target`, no `${{` inside a run block, a `timeout-minutes` on every job, a concurrency group with `github.ref` that cancels only pull requests, and a closed list of run commands. Each rule has planted-violation controls in the self-check.

## How to read the checks

- A red job is a real failure; downstream jobs of the chain are skipped. A SKIPPED job reports as success to a required check, so the failed upstream job must itself be a required check.
- The `runner-self-check` log ends with `SELF-CHECK: exit 0, N assertions, M skipped, K owed`. Compare N with the local count recorded for the same revision; a lower N or any SKIP means a probe did not run and is a finding.
- First hosted runs are also the first validation of the runner on Linux amd64 (overlay2, non-root invoker, `/tmp` bind mounts). A defect there is a finding in `docker/test/**` (LINQ-12 follow-up), never hidden by the workflow.

## What is NOT checked

- Advisories, licences, SAST, secret scanning (LINQ-20), the networked restore path (LINQ-16), release and publish (LINQ-11).
- The workflow rules defend against accidents, not against a pull-request author: for a PR, the author also writes `ci.yml` and the runner. Fork pull requests run with a read-only token and no secrets; stricter fork approval, a read-only default token, SHA-pinning enforcement, secret scanning/push protection and branch protection are repository SETTINGS (LINQ-25 Q2), not part of this file; until they are applied NOTHING blocks a merge except discipline.
- The pinned action (`actions/checkout`) goes stale with no owner; a follow-up item should review it.
- `unit` verdict limits and the runner's residuals: see `docker/test/README.md`.

## Merging

Merges happen via pull request only, by merge commit (no squash, no `--admin`), and only after (1) the PR checks are green on that exact head, (2) the item gates on that revision (QA, TL, section 802/803, section 603), and (3) an explicit recorded diff review of every changed path under `.github/**` and `docker/test/**`. A green check never replaces those gates. Waiver WV-001 (LINQ-36, F1): merges that touch `.github/**` or `docker/test/**` get this manual review before the first release.
