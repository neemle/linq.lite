# P0 experiment report

Requirements: specification §§12.5, 19, 22.1–22.2; decisions: ADR-001 and ADR-002. Status: **P0 incomplete; Strict audit and provider gates remain open**.

Environment: .NET SDK 10.0.100, net10.0, local machine only. `global.json` pins the SDK; no compatibility claims for other SDKs, platforms, RIDs, trimming or AOT. The host uses Roslyn assemblies supplied by the SDK, not a NuGet package. Standard fixture build and host compilation are different pipelines.

Reproduce from repository root:

```sh
export DOTNET_CLI_HOME=/tmp/linqlite-dotnet DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBuildEnableWorkloadResolver=false
dotnet build Linq.Lite.slnx -p:RestoreSources= -p:NuGetAudit=false -m:1 --disable-build-servers
dotnet test Linq.Lite.slnx --no-restore -m:1 --disable-build-servers
python3 eng/scripts/verify.py
```

The solution build passed with zero warnings and errors. `dotnet test` exited 0 but discovers **no test projects**; the actual executable integration assertions are in `verify.py` and passed. Host baseline and Soft produce matching fixture results, including null `ArgumentNullException.ParamName` and generator output. The tested empty, boundary, positive and overflow inputs agree. The Soft unsupported-provider path produces the original provider exception; Strict rejects it and removes stale binary output. Strict also rejects the supported case with LL9002: audit incomplete. `verify.py` checks deterministic report bytes across repeated Soft runs, generated replacement source, PDB document references and no Strict executable. PDB sequence-point documents were inspected, not interactive debugger stepping or precise source equivalence of the generated kernel.

Warm current-thread measurements for 10,000 calls on the recorded run: baseline 1,040,000 bytes; Soft 0 bytes. This is a narrow measurement, not a benchmark, cold-start result, cross-thread guarantee, or throughput claim. The typed plan example makes a direct typed call without Expression construction; it does not establish the requested IQueryable provider path.

Host reports in `artifacts/*/report.json` have fixed schema/order and contain no runtime parameters. They deliberately report incomplete audit; they do not yet meet the full FR-050 schema. Generated output is under ignored `artifacts/`. The source generator is hosted by the experiment and reads its input from the fixture; it is not independently loaded as an SDK analyzer. Original C# files are untouched by the host.

Open blockers: reliable full-compilation inventory and independent final audit, SDK/MSBuild transparency, production semantic proof and negative rewrite tests, a genuine typed IQueryable provider path, full PDB mapping and the §12.5 compatibility matrix. No v1 coverage, full allocation, AOT or performance claim follows. Git initialization in the workspace failed with `Operation not permitted` because `.git` is read-only under the supplied sandbox; normal in-place commits are blocked.
