# Changelog

This project uses semantic versioning (MAJOR.MINOR.PATCH); the package version is set in one place, `src/Package/Package.csproj`.

## Unreleased

First release of `Neemle.LinqLite`. Consumer impact: ADDITIVE, as there is no earlier release. Discovery source: the nuget.org package index; the project has published no version there.

### Added

- A build-time source generator for System.Linq chains, with no runtime library. It needs .NET SDK 10 or later and a net10.0 or later target.
- Rewriting of chains over arrays, `List<T>`, `Range`, `Repeat` and many other collections, including chains in generic code.
- Filtering, projection, partitioning, set, ordering, grouping and joining operators, and the calls that end a chain.
- Query syntax with `from`, `where` and `select`, through a build step.
- Report diagnostics that show which chains were rewritten.
- `LinqLiteEnabled=false` to switch the package off.

The exact list, the limits and the known allocation exceptions are in the [package README](src/Package/README.md).

### Note for applications

The package sets `UseSizeOptimizedLinq` to false when you set no value. This changes which System.Linq the whole application runs, mainly under NativeAOT and trimming.
