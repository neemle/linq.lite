# The rewrite engine: components and decisions in force

This page replaces the run-by-run log of the first runs of LINQ-21 (it kept counts, commit ids and a pinned status table that no longer exist). The history is in `git log`; the live numbers are in the generated reports of every CI run (`corpus-status.md`, `spec-conformance.md`, the benchmark report; see `docs/ci.md` and `docs/benchmarks.md`). Nothing here is compared with a committed copy.

## What it does

`src/Linq.Lite.Build` is the compiler host. It reads the C# sources of a project, finds every call of `System.Linq.Enumerable` (and query syntax), plans the chain it belongs to, and replaces it with a call of a generated method that does the same work in one loop, without iterator objects, closures or intermediate buffers where the .NET operators have them. There are three modes: `Baseline` (test only: build the sources unchanged), `Soft` (rewrite what is proven, keep the BCL call for the rest) and `Strict` (a LINQ call left in user code, a query expression or a method group is an `LL9002` build error, and a final audit of the emitted assembly looks for references to framework LINQ). `RewriteCommand.cs` is the MSBuild entry (`docs/msbuild-integration.md`); `Program.cs` is the fixture host used by the corpus.

## Components

| File | Role |
|---|---|
| `RewriteEngine.cs` | the one rewrite loop of both hosts: sites are taken from the end of each file, every replacement is trial-compiled (binding only the member that holds it, the support types and the new helper), a site that contains another site is planned again after the inner one was rewritten, and every site is recorded in the report |
| `QueryPlanner.cs` and its partials | plans a terminal chain over an array, a `List<T>` or an `IEnumerable<T>` and emits the helper: stages, heads (joins, GroupBy, orderings, set operators, SelectMany), terminals and the cases where the BCL answers a terminal from an iterator's own override (count, first, last, element) |
| `DeferredPlanner.cs`, `DeferredStages.cs` | chains that escape (returned, stored, passed on): one carrier object per chain that behaves like the BCL iterator |
| `KeyedProducerPlanner.cs` | `CountBy` and `AggregateBy` as a producer that reproduces the BCL iterator; the rest of the chain is planned over its call |
| `QuerySyntaxLowering.cs` | query syntax to method chains (multi-`from` as SelectMany with tuple range variables) |
| `src/Linq.Lite.Build/QueryPlanner.Compose.cs` | the composition root of the stage-composition pipeline: reads a site's chain with the Roslyn front, composes it with the rules of Core and lowers it with the emitter; a chain it does not register, or the rules decline, goes on through the old planner. The report fields `bclChain` (the BCL iterator classes the chain resolves to) and `emission` (`composed` or `text`) say which |
| `src/Roslyn/LambdaInliner.cs` | moves lambda bodies into local functions of the helper when that cannot change what they compute (the `lambdas` field of the report) |
| `GeneratedSupport*.cs` | support types emitted next to the helpers: the lookup and grouping (a port of `System.Linq.Lookup`), sets, tables, array builders |
| `FrameworkLinq.cs`, `Audit.cs` | identification of framework LINQ by symbol (never by name) and the Strict audit |

## Decisions that stay in force

- **The corpus claims behaviour, nothing else.** A site is correct when it prints what System.Linq prints: values, the order of every call of every lambda and source (the rows trace them), exceptions with their parameter names, the state captured variables are left in, and no more allocation than the plain build. There is no pinned status table, marker or committed matrix.
- **Port, do not invent.** The answer of an operator to a terminal is ported from `dotnet/runtime` v10.0.0 `System.Linq` step by step, with the attribution in the source and in `THIRD-PARTY-NOTICES.md`. Where the BCL's behaviour cannot be reproduced the call stays on the BCL with a reason (`docs/limitations.md`).
- **Fallback is always correct, a wrong rewrite never is.** A rewrite that fails the trial compile, or a shape the planner does not prove, keeps the original call and records the reason in the report.
- **Generated code never calls framework LINQ.** A fully lowered Strict project has no reference to it; the helpers size their tables and buffers themselves and return pooled buffers once on every exit, including exceptions and early returns.
- **Evaluation order is the BCL's.** Arguments are checked and evaluated where the BCL call evaluates them (null checks of every operand first, a local that needs a user-defined conversion converted when its call is reached), a sequence is enumerated when the BCL's iterator would first be moved, and a lambda runs only for the elements the BCL's partition or iterator would give it.
- **`checked` and `unchecked` regions** are carried into the inlined lambdas.
- **The corpus is the oracle for the planner.** Every row is kept when the planner is reworked; a rewrite of the planner is accepted when the differential over the whole corpus is unchanged.
- **Section 15.2 deviation accepted** (decision 6ed36013 on LINQ-21, bounds B1 to B4): the concrete type of an escaping deferred query may differ from the BCL's iterator type (`docs/limitations.md`).

## Where the evidence is

- The differential corpus: `tests/CompilerIntegration/Corpus/`, one folder per operator family, run in shards by `eng/scripts/Verify.cs` (layout and sharding in `docs/ci.md`).
- Planted mutants of the host and of the support code, the capture-timing fixture and the audit proofs: the `probe` and `audit` slices of `eng/scripts/Verify.cs`.
- Allocation and instruction counts of the library against plain LINQ: `docs/benchmarks.md`.
- NativeAOT: `docs/aot-publish.md`, `docs/aot-reflection.md`.
