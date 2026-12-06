# ADR-001: P0 compiler-host experiment (proposed, gate not passed)

References: specification §§11–12, 19, 22–23, FR-010/011/013, NFR-001/010/011.

Use a controlled Roslyn compilation, run an independent generator before transforming complete query expressions, then emit portable PDBs. Original files are read only. The POC uses SDK 10.0.100 Roslyn binaries and a deliberately fixture-specific rewrite; it is not an SDK replacement. A terminal interceptor cannot establish elimination of upstream iterator allocations.

Rule POC-ARRAY-001 is limited to the exact fixture expression over `int[]` and binds all calls to `System.Linq.Enumerable`. It emits a direct safe loop with null validation and unchecked arithmetic. Its validity is tested only for this fixture; checked context, shadowing, overload variations, side effects, arbitrary input and source mapping inside the kernel are not proved. This rule must not be generalized or shipped as a production optimizer. Soft rollback is per observed root. Strict always rejects with LL9002 because the inventory and final audit are incomplete; unsupported roots also get LL1004. The prototype identifies invocation symbols, not every query syntax, method group, generated or opaque path required by FR-013. The report's audit field makes this explicit.

SDK integration, compiler options, final symbol/ABI rebind validation, analyzers, incremental and concurrent builds, source generators beyond the controlled one, interceptors, references/resources, signing, AOT and final diagnostics remain unverified. Full P0 gate therefore remains open. This design must not be offered as a trustworthy Strict build.
