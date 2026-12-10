# Differential corpus

Every row is a query the rewriter compiles (or keeps) and prints what System.Linq computes; `eng/scripts/Verify.cs` builds the corpus twice (Baseline: unchanged, Soft: rewritten) and requires equal output, equal logs of the traced lambdas and sources, and no more allocation. The rows are the oracle for the planner: the corpus holds one row per rule; add rows for new rules, and remove a row only when the cause-level test of its rule covers it, never to make a change pass. Sharding, the generated entry file and the gate rules are in `docs/ci.md`.

## Layout

One folder per operator family: `sources/`, `where-select/`, `partitions/` (Skip, Take, Index, Range), `combining/` (Append, Prepend, DefaultIfEmpty, Concat, Zip, Chunk), `sets/`, `reverse-shuffle/`, `type-filters/`, `terminals/`, `ordering/`, `comparers/`, `dictionaries/`, `keyed-producers/`, `lambdas/` (inlining, captures, nested queries), `numeric/`, `selectmany-loops/`, `grouping-joins/`, `core/`. Files named `terminal-matrix-*.cs` cover every terminal after one first stage. Files directly under this folder are support (`Program.cs`: output helpers and the entry attribute, `SharedHelpers.cs`: tracing types and `T`, `Outcome`, `TakeLog`, `ProbeSupport.cs`, `ConcatBag.cs`: a traced sealed list, `ConcatConversionProbe.cs`: a type whose conversion to int throws) and `strict-set/` is the Strict-set host; none of them declares an entry method.

## Adding rows

Add to the file of the family. A new file needs a `[CorpusEntry] static void Name()` method (a unique name in the `Program` class) and nothing else: no registry, no call to add. A file is self-contained: it declares what it uses beyond the support files. Keep one entry method below about a hundred rows, or split it: the trial compilation of a rewrite binds the whole member that holds the site, so one member with hundreds of rows makes its shard slow.

A row: `Outcome("name", () => Show(query)); Value("name-log", TakeLog());`, with `T("tag", x)` inside lambdas to log their calls.
