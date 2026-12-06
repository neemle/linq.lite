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
