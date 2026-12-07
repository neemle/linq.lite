# MSBuild integration

For a project in this checkout, import `build/Linq.Lite.props` before the project properties and `build/Linq.Lite.targets` after them. Set `LinqLiteMode` to `Soft` or `Strict`. Imports enable rewriting by default; set `LinqLiteEnabled` to `false` to disable it. The props add a non-reference project dependency that builds the host. For a separately built host, set `LinqLiteUseExistingHost=true` and `LinqLiteHostDll` to its absolute path. No code runs at restore time.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <Import Project="../../build/Linq.Lite.props" />
  <PropertyGroup><LinqLiteMode>Soft</LinqLiteMode></PropertyGroup>
  <Import Project="../../build/Linq.Lite.targets" />
</Project>
```

Before compilation the target supplies resolved reference assemblies, defines and compile inputs to the host. Soft preserves queries the planner cannot prove; Strict emits LL9002 and fails the build if a bound LINQ operation, query expression or LINQ method group remains. The report and rewritten sources are under `obj/<configuration>/<framework>/linqlite/`. Rewrites are cached against source and reference timestamps, the host, mode, defines and input lists. Cleaning removes the tracked generated files. `#line` maps the copied source to the original document; generated helpers have their own document. A rewrite spanning multiple source lines can shift later line numbers within that file.

The host currently assumes C# 14 for its proof step; custom language versions, analyzers/source generators added later in compilation, unusual compiler options, project-specific reference aliases and multi-targeting require further validation. The planner supports a subset of LINQ, recorded in the report; Soft is the appropriate mode when fallback is acceptable. Paths passed to the command must not contain shell metacharacters or quotes. This is checkout integration, not a packaged build asset.

`artifacts/runner/linq-runner production` (the C# runner; see docker/test/README.md) builds the sample and its linked baseline, runs both and compares stdout. The sample is POSIX-container oriented because the comparison target uses `diff`.

## Final audit of the emitted assembly (LINQ-13)

`LinqLiteFinalAudit` runs after `CoreCompile` and before `CopyFilesToOutputDirectory`, on every build (it has no Inputs/Outputs, so an up-to-date assembly cannot skip it). It starts the host once (`dotnet <host> audit <Soft|Strict> <assembly> <report.json> <target-framework> [stale-file...]`) and reads the compiled metadata, with no Roslyn compilation and no code execution, for member references whose parent is `System.Linq.Enumerable`, `Queryable`, `ParallelEnumerable` or `AsyncEnumerable` of a framework assembly with the Microsoft key token (`src/Linq.Lite.Build/FrameworkLinq.cs`, the one identity shared by the source audit, this audit and `eng/scripts/Verify.cs`). Whoever wrote the call (a source tree the rewrite saw, a source generator, a symbol the host could not bind) leaves the same reference; a project's own `System.Linq.Enumerable` resolves to its own module and is not counted.

- Strict: any reference is `LL9002` (naming the type and member). The host then deletes the intermediate assembly, its PDB and the previous output, so no stale successful result remains and a second build cannot pass from an old file. A Strict build for any target framework other than `net10.0` is `LL9003` (a facade such as netstandard or System.Core would hide LINQ from the identity rule).
- Soft: never fails on a use; a use whose operator no report site names is added to the report as Fallback with the reason `not rewritten: origin outside the audited sources (generator output or unbound symbol)`.
- Both modes fail closed (`LL9002`, non-zero) when the assembly or the report is missing or unreadable. The rewrite writes `finalAudit: pending` into the report; the audit sets `finalAudit: complete` and `finalAuditReferences`, so a build in which the target did not run is visible.
- Source audit (Strict, before `CoreCompile`): all four classes count. An operator of a family without a lowering (Queryable, PLINQ, async) is `LL1001` with the report reason `family-not-lowered` and a `family` field (`sync`, `queryable`, `parallel`, `async`); an unchanged chain of those families is not a compiled query. Soft keeps the call.
- The code the host generates for a rewrite never calls framework LINQ (the `ToDictionary` helper sizes its table itself), so a fully lowered Strict project has zero references; the fixture host audits its emitted assembly with the same scan.

Residuals: LINQ added by an IL weaver that runs after the audit target, reflection or dynamic invocation of LINQ, and external DLLs are outside FR-013 as the specification says; the audit names the type and member, not the source line (a PDB lookup is a second step); third-party LINQ-like libraries (System.Linq.Async, Ix.NET) are not framework LINQ and are neither audited nor rewritten. The fixtures R1 to R7 and the mutants live in `tests/StrictAudit` and run in the integration stage.
