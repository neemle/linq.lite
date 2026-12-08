# Design: compile queries from a typed plan that composes the .NET iterators (LINQ-100)

Status: design for review (ARCH lane of LINQ-100). No product code is written by this document.
Inputs read: `src/Linq.Lite.Build` (the planner, its terminal files, the lambda inliner, the support code),
`docs/`, `THIRD-PARTY-NOTICES.md`, and the System.Linq sources of dotnet/runtime tag `v10.0.0` (the runtime
of the pinned SDK in `global.json`; file names below are relative to
`src/libraries/System.Linq/src/System/Linq/`), and, read-only, the public sibling repositories of the organization
`neemle/cs-composer` (the emit layer), `neemle/json.lite`, `neemle/orm.lite` and `neemle/api.lite` (the first consumers,
whose project files, emitter contract and LINQ use were read; sections 15 to 17). Measurements of the current code
are NOT kept in this file
(a count in a document is a frozen count); the baseline and the commands that produce it are in the LINQ-100
comment.

Standing rules this design obeys: port the logic step by step from the BCL source and invent nothing; a fallback
needs a reason grounded in the BCL source; no pins, snapshots or frozen counts in tests or docs; scripts are C#;
heavy runs only on hosted CI; the differential corpus (Baseline against Soft, generated output equal, generated
allocation not above plain) and the instruction gate stay the correctness and cost oracle; section 301 of the
lawbook (120 columns, 30 lines per method, 500 per type, one bound type per file, cyclomatic 10, 5 parameters).

## 0. Summary

1. The planner is the problem, not a missing stage method. It reads the call chain straight into several hundred
   local flags and writes C# text from flag conditions, with no intermediate form. Every operator pair that
   behaves differently in the BCL got its own file; loop state (levels, labels, phases) is tracked by hand.
2. The replacement is a pipeline of three typed forms and one small lowering to Composer nodes, arranged as a hexagon:
   `Plan` (what the source says) -> `Resolved` (the BCL iterator objects that `Enumerable.X` would build, with the
   capabilities of each) -> `Program` (typed statements, built from the ported iterator methods) -> C# text.
   Only the first step touches Roslyn and only the last touches C#, and the last one does not write text by hand: it
   builds `Neemle.CSharpComposer` nodes (an immutable C# DOM, MIT, pinned 0.7.1) which render, format and check the
   output (section 8).
3. The BCL rule for each operator exists exactly once, as data and small builders, in one file per BCL class.
   Terminals are the BCL ladders (`Count.cs`, `AnyAll.cs`, `First.cs`, ...) written once. A new operator pair
   needs no code: it falls out of the two rule sets.
4. Loop-owning operators (joins, GroupBy, ordering, the append/concat/union/zip phases, TakeLast, Chunk) are
   first-class `Producer` nodes with `Prepare`, `Level`, `Phases`, `Buffer` and `Tail` parts. Labels and jump
   targets are derived from the nesting by the emitter; nobody counts `loopsOpened`.
5. Migration is one operator family per PR through the new pipeline, the old files of that family deleted in the
   same PR, nothing added that a later PR must delete.
6. The library is generic and sits low in the stack: Core and Emit know nothing of json.lite, orm.lite or api.lite.
   Its first consumers are those libraries, on their hot paths, through a versioned Emit contract that a generator
   can call to inline a query into its own generated code, a compiled Runtime package for the support types, and
   the existing build-time rewrite tool for hand-written code (sections 15 to 17).

## 1. What is wrong today (architecture diagnosis)

Evidence is read from the code, by name, not by line number:

- One method (`TryRewriteCore`) decides the shape of the whole helper through a long list of boolean locals
  (`midRun`, `stageDirect`, `zipDirect`, `chunkDirect`, `concatToList`, `unionToList`, `dictionaryDirect`,
  `plainHead`, `orderScanMulti`, `countAfterOrdering`, `pickForward`, ...), then writes C# with string
  interpolation and `StringBuilder`, then Roslyn parses the text back. There is no intermediate form that can be
  inspected, tested or reused.
- Terminals the BCL answers from a count or an index are special-cased per operator pair in
  `QueryPlanner.{Stage,SelectStage,SelectAppend,Append,Default,Concat,ConcatMany,WindowConcat,Union,Reverse,Range}Terminals.cs`,
  `QueryPlanner.ListPartition.cs`, `QueryPlanner.Counts.cs`. The BCL has no such table: each iterator answers for
  itself and asks its source.
- Loop-owning shapes keep their state in hand-maintained variables and labels (`loopsOpened`, `loopCloses`,
  `takeLevels`, `__nextO<n>`, `joinBuild`/`joinOpen`/`joinClose`, `prefixOperations`, `betweenOps`, the phase
  counters of the mid-run code). A Concat behind a join emits the tail twice because the consumer of the items
  has no object of its own.
- The long tail does not compile. `a.Where(p).Concat(b).Select(f).Last()` is declined today because no file
  matches `[Where, Concat, Select]` before `Last` and the generic loop refuses `Last` there. The BCL answers it
  from `Concat2Iterator.TryGetLast` and `IteratorSelectIterator.TryGetLast` (section 7.1).
- Names are made by string concatenation (`__set0`, `__lookup<sf>`), so clashes are found by the compiler, one
  corpus row at a time. Which support types a helper needs is found by regex over the helper text
  (`GeneratedSupport.For`). The support types are compiled into every consumer assembly as text copies.

## 2. Architecture: ports and adapters

```
          driving side                        CORE (pure)                         driven side
  +----------------------+      +-------------------------------------+      +--------------------+
  | Roslyn front adapter |      |  Plan  ->  Resolved  ->  Program     |      | Composer emit      |
  | (syntax + semantic   |----->|  rules ported from the BCL           |----->| adapter (Neemle.   |
  |  model -> Plan)      | IPlanSource    ladders, producers, elisions  | IProgramEmitter<T>  |
  +----------------------+      |                                     |      | CSharpComposer     |
  | Programmatic front   |      |  SiteCompiler (application service) |      | nodes, names,      |
  | (PlanBuilder, for    |----->|                                     |      | labels, splicing)  |
  | embedding generators)|      +------------------+------------------+      +--------------------+
  +----------------------+                         |                         | Runtime types      |
  | LambdaInliner        |                         | IEvidenceSink           | (compiled library: |
  | (slot builder)       |                         v                         |  lookup, grouping, |
  +----------------------+            +--------------------+                 |  int table, ...)   |
                                          +--------------------+
                                          | Report writers     |   (corpus status, build report,
                                          | (evidence adapter) |    benchmark `library status`)
                                          +--------------------+
```

Dependencies point inward only. Core references nothing but the base class library: no Roslyn, no Composer, and
nothing of json.lite, orm.lite or api.lite.

### 2.1 Projects and namespaces

The convention is json.lite's: `src/Core`, `src/Emit`, `src/<front>` (its `Generator`), `src/Runtime`, one library root
(`Neemle.LinqLite`, assembly and namespace `<root>.<folder>`, set once in `Directory.Build.props`), a package project that
carries the assemblies, and `Directory.Build.props` pins `LinqLiteComposerVersion` and `LinqLiteRoslynVersion` in one place.
One deliberate difference: in json.lite the folder `Core` is the packaging project; here `Core` is the semantic layer
(the plan and the BCL rules), and the packaging project is `Package`, so the word means one thing. The library root
is a proposal (open question 5); the repository's present assembly names (`Linq.Lite*`) are not renamed by this work.

| Project | Namespace root | Contents | TFM | References |
|---|---|---|---|---|
| `src/Core` | `Neemle.LinqLite.Core` | `.Plan` (the IR), `.Rules` (BCL operator rules, ladders, elisions), `.Code` (statement IR, `Producer` algebra), `.Ports`, `.Application` (`SiteCompiler`), `PlanBuilder` (the programmatic front) | `net10.0` | nothing |
| `src/Roslyn` | `Neemle.LinqLite.Roslyn` | `PlanReader` (syntax + semantic model -> `QueryPlan`), `SourceClassifier`, `OperandPolicy` (today's `PureOperand`/`LazyOperand`), `LambdaSlots` + `LambdaInliner`, pre-passes for nested terminals and runtime dispatch | `net10.0` | Core, Microsoft.CodeAnalysis.CSharp 4.8.0 (as the siblings) |
| `src/Emit` | `Neemle.LinqLite.Emit` | `LinqLiteEmitter` (the versioned contract, section 16), `ComposerLowering` (`Program` -> Composer nodes), `NameAllocator`, `LabelAllocator`, `RuntimeCatalog` (support kind -> Runtime type reference) | `net10.0` | Core, Neemle.CSharpComposer 0.7.1 |
| `src/Runtime` | `Neemle.LinqLite` | the support types the emitted code uses (section 17.3) | `net10.0`, AOT analyzers on | nothing |
| `src/Tool` | `Neemle.LinqLite.Tool` | the rewrite host (today's `Linq.Lite.Build` exe): `Program`, `RewriteEngine`, `RewriteCommand`, report writers, `Audit`, the deferred planner (unchanged) | `net10.0` | all of the above |
| `src/Package` | | the NuGet package `Neemle.LinqLite` (layout in section 16.2) | `net10.0` | Emit, Roslyn, Runtime (as project references that are packed, not referenced) |
| `tests/Core.Tests` | | unit tests of the plan, the rules and the interpreter (no Roslyn, no compilation) | `net10.0` | Core |
| `tests/Emit.Tests` | | lowering property tests: render and re-parse with Composer, no Roslyn | `net10.0` | Core, Emit |

The dependency direction is enforced by a test in `unit`: it reads the reference list of the built Core assembly and
fails on any reference other than the base class library (so no `Microsoft.CodeAnalysis`, no `Neemle.CSharpComposer`, no
`System.IO` use, no `System.Reflection`, nothing of a sibling library), with a planted-violation control, in the style
of the existing reflection gate. Section 301 shapes the code: one bound type per file, so every plan node is its own
small `record` file and every rule class is its own file; files are named after the BCL file they port.

### 2.2 The core is pure

Core has no Roslyn type, no Composer type, no text emission, no file system, no clock, no environment. Opaque
target-language fragments (a lambda body already rewritten to qualified C#, a type name) cross the boundary as
`CodeFragment` values that Core never parses or compares: a `TextFragment(string)` (defined in Core, what the Roslyn
front produces) or a `NodeFragment` (defined in Emit, carrying a Composer node, what an embedding generator passes);
Emit turns a text fragment into a Composer `Raw` node and places a node fragment as it is (section 8.4). Element types cross as `ElementType` values supplied by the front: a display string for the emitter and
the facts the rules need (value type or reference type, can be null, sealed, equality known to be the default). The
programmatic front and the Roslyn front fill the same record.

### 2.3 Ports owned by the core

| Port (interface in `Core.Ports`) | Direction | Supplies / consumes | Adapter |
|---|---|---|---|
| `IPlanSource` | in | `PlanOutcome Read(SiteId)`: a `QueryPlan`, or `Declined(reason)` when the front itself cannot model the site (expression tree, dynamic, unsupported overload) | Roslyn `PlanReader`; `PlanBuilder` for an embedding generator; tests use an in-memory source |
| `IProgramEmitter<TOut>` | out | `Program` -> `TOut`. The port is generic in its output so that Core never names a Composer type; the Emit adapter instantiates it with its own `EmittedQuery` (Composer nodes, the call-site argument list, the required support kinds, diagnostics) | `ComposerLowering` |
| `IRuntimeCatalog` | out | `SupportKind` (lookup, grouping, int set, int table, array builder, partial-array enumerator, set support) -> the Runtime type it names; a `Program` lists the kinds it uses (`Requires`); no text scanning | `RuntimeCatalog` in Emit |
| `IEvidenceSink` | out | one `SiteEvidence` per site: chain as BCL class names, ladder rungs chosen, elisions applied, lambda strategy, and `Compiled` or `Declined(reason)` | report writers |

Result contract: `SiteCompiler.Compile(plan)` is deterministic and clock-free: the same `QueryPlan` yields the
same `Program`, the same helper text and the same evidence, byte for byte (ids come from the front, names from
the name allocator, no GUID, time or hash-order enumeration). `Declined` carries `Reason(BclRef Source, string
Why)` where `BclRef` is a BCL file and member; a decline without a `BclRef` does not type-check, which turns
"fallback only with a source-grounded reason" into a compile-time property. A decline whose cause is not a BCL
behaviour (an expression tree, a user-defined type of the same name) uses the other case `OutOfScope(string)`,
which the evidence port reports under its own heading.

### 2.4 Where the LambdaInliner lives

On the Roslyn front side. Deciding whether a lambda can move into the helper needs the semantic model (captured
variables, accessibility, constants, pragmas), which is Roslyn work. `LambdaSlots` returns, per lambda argument,
a `LambdaSlot { Id, Arity, ParameterTypes, ReturnType, Mode }` where `Mode` is `Inline(CodeFragment
localFunction, captures)` or `Delegate`. Core and the emitter only place it (section 8.4). An embedding generator has
no Roslyn lambda: its programmatic front supplies a slot built from a Composer lambda or local function it already
holds, carried as a `NodeFragment`, so the same placement code serves both. The report field
`lambdas` (`none`, `inlined`, `delegate`, `partial`, `retried`) is computed from the slots by the evidence
adapter; the retry after a failed trial compilation is the composition root asking `PlanReader` again with
`InlinePolicy.DelegatesOnly` (the plan is re-read, nothing in Core keeps state).

### 2.5 Consequences

- The plan and the rules are unit tested directly, without compilation (section 11.2).
- A second front (for example the deferred planner, later) or a second emitter can be added without touching
  the rules. They are not part of this work.
- Composer, the Runtime types and the lowering can change without touching the BCL ports.

## 3. The intermediate representation

### 3.1 Form 1: `QueryPlan` (typed call chain)

```
QueryPlan  = Context, Source, Operators[], Terminal
Context    = Checked | Unchecked, SizeOptimizedAssumption (false), SiteId
Source     = ArraySource | ListSource(derivedAllowed) | UserSealedIListSource | UserSealedCollectionSource
           | OpaqueSource | RangeSource | RepeatSource | EmptySource | RuntimeDispatch(alternatives)
Operator   = one record per BCL operator overload family: WhereOp, SelectOp, SelectManyOp, SkipOp, TakeOp,
             TakeRangeOp, TakeLastOp, SkipLastOp, TakeWhileOp, SkipWhileOp, AppendOp, PrependOp, ConcatOp,
             DefaultIfEmptyOp, UnionOp, UnionByOp, ZipOp, ChunkOp, ReverseOp, OrderOp(keys[]), DistinctOp,
             DistinctByOp, ExceptOp, IntersectOp, JoinOp(kind), GroupJoinOp, GroupByOp, CastOp, OfTypeOp,
             CountByOp, AggregateByOp, ShuffleOp
Terminal   = CountT, LongCountT, AnyT, AllT, FirstT, LastT, SingleT (each with OrDefault/predicate/default
             value), ElementAtT(int | Index), ContainsT, ToArrayT, ToListT, ToHashSetT, ToDictionaryT, SumT, MinT,
             MaxT, AverageT, AggregateT, MinByT, MaxByT, SequenceEqualT, ToLookupT
Slot       = LambdaSlot | OperandSlot(plan or opaque) | IntSlot(literal | expression) | ComparerSlot | ValueSlot
```

`SourceClass` facts live on the source record: `IsICollection`, `IsIList`, `ExactTypeTestNeeded` (the `TryGetSpan`
test of `Enumerable.cs` is `GetType() == typeof(T[])`; a covariant or derived runtime type changes the path),
`EnumeratorKind` (array, `List<T>.Enumerator`, interface), `MayBeBclIterator` (true for `IEnumerable<T>`,
`IList<T>`, `ICollection<T>` typed sources and type parameters: the run-time object may be a private
`Iterator<T>`; section 12 F1). The classes are the ones `QueryPlanner.ListPartition.cs` already derives
(`IsListType`, `IsUserSealedIList`, `IsIListClass`, `EnumeratesThroughOneSequence`), moved to the front.

The plan is a tree where it has to be: an `OperandSlot` can hold a nested `QueryPlan` (the inner of a join, the
second of a concat) so the prefix of a right join or the operand of a union is a plan, not a string.

### 3.2 Form 2: `Resolved` (the BCL object graph, with capabilities)

Resolution runs the construction half of each operator: the public `Enumerable.X` body followed by the virtual
`Iterator<T>` hooks (`Select`, `Where`, `Skip`, `Take`, `AppendPrependIterator.Append/Prepend`,
`ConcatIterator.Concat`, `UnionIterator.Union`). The result is a chain of `IterNode` values, one per BCL object
that would exist at run time:

```
IterNode = Class (enum BclClass, e.g. ArrayWhereIterator, ListSelectIterator, IListSkipTakeIterator,
                  AppendPrepend1Iterator, Concat2Iterator, IteratorSelectIterator, GroupByIterator,
                  OrderedIterator, JoinCompilerIterator, ...)
         + Source / Sources (IterNode)
         + Slots (lambdas, operands, counts)
         + Forms (section 3.2.1)
         + Caps (below)
```

`Caps` is the explicit capability record, one value per node, produced by that class's rules file:

| Capability | Values | Meaning in the BCL |
|---|---|---|
| `Traits` | `Iterator`, `ICollection`, `IList` flags | `source is Iterator<T>` (Count.cs, First.cs, Last.cs, AnyAll.cs, Contains.cs, ToCollection.cs), `is ICollection<T>`, `is IList<T>` (ElementAt.cs tests `IList<T>` first). `IListSkipTakeIterator`, `RangeIterator`, `RepeatIterator` are IList; compiler iterators (Chunk, Zip, Join, GroupJoin, UnionBy, TakeWhile, ...) are not `Iterator<T>`. |
| `Count` | `Exact(expr)`, `Cheap(expr or -1)`, `ByEnumeration`, `NotOverridden` | `GetCount(onlyIfCheap)`; for example `GroupByIterator.GetCount(true) == -1` and `GetCount(false)` builds the lookup and calls no result selector (Grouping.SpeedOpt.cs); `OrderedIterator.GetCount` asks its source and never a key selector (OrderedEnumerable.SpeedOpt.cs). |
| `First`, `Last`, `ElementAt`, `Contains` | `Direct(program)`, `Scan(program)`, `Delegate(source)`, `Enumerate` | `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`; `Enumerate` is the `Iterator` base default (`TryGetFirstNonIterator(this)`, `ContainsIterate`), which drives the node's own `MoveNext`. |
| `ToArray`, `ToList`, `CopyTo` | `Program` or `NotOverridden` | the SpeedOpt overrides; the base is `ICollectionToArray` or the builder loop over `MoveNext`. |
| `Flow` | `Streaming`, `Materializing`, `OwnsLoop` | whether `MoveNext` is a per-item transformer, needs a buffer or table first, or runs loops of its own (section 3.3). |
| `Prepare` | `None`, `OnFirstMoveNext`, `OnFirstItem` | what `MoveNext` state 1 does before the first item is produced (take the enumerator, call `MoveNext`, build the lookup / sort map / set). |
| `Levels` | `0..n` | nested loops the node opens per item (match loop of a join, inner sequence of `SelectMany`, group read of `GroupBy`). |
| `Hooks` | which of `Select/Where/Skip/Take/Append/Prepend/Concat/Union` the class overrides | the construction-time fusion (`Where.Where` combines predicates, `Select.Select` combines selectors with `CombineSelectors`, window merging in `IListSkipTakeIterator.Skip/Take`). |

An answer in `Caps` is written in terms of the node's sources through the **ladders** (section 3.4), exactly as the
BCL writes `_source.TryGetLast(out found)` and `_source.Count()`: a node never calls a sibling's override
directly, it calls the public terminal ladder on its source, and the ladder decides again by the source's traits.
That recursion is the whole composition mechanism. There is no pair table.

#### 3.2.1 Forms: construction decisions that depend on run-time values

Some `Enumerable.X` bodies branch on values: `IsEmptyArray(source)` returns `[]` (Where, Select, Skip, Take, Concat,
Reverse), `count <= 0`, `IListSkipTakeIterator.Skip/Take` return `null` or `this` by an unsigned comparison, the
`ConcatIterator.Concat` fusion, the exact-type test of `TryGetSpan`. The resolver keeps, per node, a closed set of
`Form` values (for example `Window | EmptyArray`, or `SecondOperand | FirstOperand | Concat2`) and a discriminator
local. A node's answers branch on its own discriminator and call the ladder of its source, which branches on its
own: the cost is linear in the number of nodes, not the product. The set is closed because every branch comes from a
named line of the BCL source; an empty-array form behaves as an `ArraySource` of length 0 for everything
downstream, as `IsEmptyArray` and the array dispatch of `Where.cs`/`Select.cs` do.

### 3.3 Form 3: `Program` and the `Producer` algebra

`Program` is a small typed statement language (about two dozen node kinds: `Local`, `Assign`, `If`, `Switch`,
`For`, `ForEach(source, item)`, `While`, `DoWhile`, `Return`, `Throw(kind, parameter)`, `Call(slot, args)`,
`LocalFunction`, `ReadCount(source)`, `ReadAt(source, index)`, `EqDefault`, `Default`, checked/unchecked
arithmetic, `CopyTo`, `SetCountAndGetSpan`, `NewArray`, `NewList`). The ported BCL methods are builders of this
language, each at most 30 lines, written against the BCL line they port. A `Program` also carries `Requires`
(support kinds), `Parameters` (helper parameters in order) and `Checks` (construction-time argument checks, in
chain order).

Streaming bodies (`MoveNext`) are `Producer` values, a tree that the lowering folds with a `Consumer`
(the sink: return first, count with `checked`, add to a builder, fold a sum, test a predicate, ...):

| Producer part | What it is | Examples |
|---|---|---|
| `Enumerate(leaf)` | the loop over a leaf: array by index (an array enumerator has no observable effect; the BCL itself indexes arrays), `List<T>` through its struct enumerator (version check kept), anything else through `GetEnumerator()` of the interface | every source |
| `Pipe(src, step)` | a per-item step with edges | `Filter(slot)`, `Map(slot)`, `SkipCount(n)`, `TakeCount(n)` (a counter with a `Stop` edge), `DistinctSet`, `TakeWhile`, `SkipWhile` |
| `Prepare(src, block)` | a block that runs once, when the first item exists and before the consumer sees it; the block may decide `Done` (empty lookup) | `JoinIterator`/`GroupJoinIterator` build the lookup after the first outer `MoveNext`; `DefaultIfEmptyIterator`; `GroupByIterator` fill |
| `Level(src, inner)` | for each item, run an inner producer | `SelectMany`, join match loop (`lookup.GetGrouping(outerKey, create: false)` then the elements), the group read of `GroupBy`, `Chunk` |
| `Phases(parts[])` | sequential producers that share one consumer; each part's enumerator is taken when the previous part is exhausted and disposed first | `AppendPrepend` (prepended items, source, appended items), `Concat2/N`, `Union`, `DefaultIfEmpty` |
| `Zip(a, b)` | two enumerators alive at once, second advanced only when the first has an item | `ZipIterator` |
| `Buffer(src, materializer, over)` | fill a buffer or table from `src`, then produce from it | `OrderedIterator` (`_source.ToArray()`, sorted map), `ReverseIterator`, `GroupByIterator` (lookup), `TakeLast`/`SkipLast` queue, `Chunk` buffer |
| `Tail(src, block)` | emitted after the source ends | `TakeLast` drain, last partial `Chunk`, the appended items |

Edges are typed, not labels: `Next` (this item is dropped, take the next one from the nearest enclosing
`Enumerate` or `Level`), `Stop` (a `Take` counter is exhausted: no more items from this part), `Done` (the whole
enumeration is over). `LabelAllocator` derives every jump target from the nesting of `Level`, `Phases` and
`Buffer` nodes: `Next` goes to the end of the nearest enclosing level, `Stop` to the level that owns the counter
followed by the checks of the enclosing levels, `Done` to the end of the helper. That replaces `loopsOpened`,
`loopCloses`, `takeLevels` and the `__nextO<n>` bookkeeping.

Consumer sharing rule: a `Producer` with more than one yield point (any `Phases` whose parts own loops, a
`Level` inside a `Phases`) lowers its consumer to one local function `bool __sink(T item)`
(`[MethodImpl(AggressiveInlining)]`, returns false for `Stop`/`Done`) and each yield point calls it; a producer
with a single yield point inlines the consumer. The tail is therefore never emitted twice, whatever the shape
behind the Concat is.

### 3.4 The ladders: terminals as the BCL writes them

`Core.Rules.Ladders` has one small builder per BCL terminal, each a transcription of the dispatch in its file, in
the BCL order:

| Ladder | BCL source | Order of the rungs |
|---|---|---|
| `Count` | Count.cs `Count` | `ICollection<T>.Count`; `Iterator.GetCount(onlyIfCheap: false)`; non-generic `ICollection.Count`; enumerate with `checked` |
| `TryGetNonEnumeratedCount` | Count.cs | `ICollection<T>`; `Iterator.GetCount(true) >= 0`; `ICollection`; none |
| `Any` | AnyAll.cs `Any` | `ICollection<T>`; `Iterator.GetCount(true)`, if -1 then `TryGetFirst`; `ICollection`; first `MoveNext` |
| `First`/`Last` | First.cs, Last.cs `TryGetFirst`/`TryGetLast` | `Iterator.TryGetX`; else `...NonIterator` (IList by index, else enumerate) |
| `ElementAt` | ElementAt.cs | `IList<T>` indexer first (so `IListSkipTakeIterator` and `RangeIterator` answer by index), then `Iterator.TryGetElementAt`, then `TryGetElementAtNonIterator`; the `Index` overloads read the count first |
| `Contains` | Contains.cs | `ICollection<T>.Contains`; `Iterator.Contains`; `ContainsIterate`; with a comparer: `TryGetSpan` then `ContainsIterate` |
| `ToArray`/`ToList` | ToCollection.cs | `Iterator.ToArray/ToList`; `ICollection<T>` via `ICollectionToArray`; the builder loop; `ToList` of an unknown source is `new List<T>(source)` |
| `ToDictionary`/`ToHashSet` | ToCollection.cs | `TryGetNonEnumeratedCount` for the capacity, then the loop |
| `Sum`, `Min`, `Max`, `Average`, `Aggregate`, `All`, `Single`, `MinBy`, `MaxBy`, `SequenceEqual` | their own files | a `TryGetSpan` rung where the file has one, else the stream with a consumer |

The `TryGetSpan` rung is written with the exact-type tests of `Enumerable.cs` (`GetType() == typeof(T[])`,
`typeof(List<T>)`), which are public API and need no reflection.

### 3.5 Elisions: what the old planner does beyond the BCL

Several current paths are faster than the BCL and are kept: array read by index instead of an enumerator, the
vector predicate over an `int[]` (`QueryPlanner.Vector.cs`), the int table for joins, `GroupBy(key).Count()` through
a key set, the packed `(key << 32) | index` sort of an int key, int-set unions, Chunk counts that skip the chunk
arrays. Each becomes an `Elision` in the rules file of its operator: a rewrite of the `Program` with a precondition
(the front's `Pure`/`Unobservable` facts) and a mandatory justification string naming what is unobservable (an
allocation, an enumerator of an array, a hash table the BCL would also build). Elisions are listed in the evidence
(`elisions: [...]`), and every elision is covered by the interpreter test of section 11.2 that runs the program
with and without it on traced lambdas and requires the same trace. An elision that changes a lambda call, an
enumerator, an exception or a captured-variable state is not allowed; that is the same rule the corpus enforces.

## 4. (1) The stage interface

A BCL iterator class is one `IterRules` implementation in one Core file named after the BCL file (for example
`Rules/Where.cs` holds the rules for `IEnumerableWhereIterator`, `ArrayWhereIterator`, `ListWhereIterator` and the
three `...WhereSelectIterator` classes as small sibling files, because section 301 allows one bound type per
file). The interface is the BCL surface, in the BCL's terms:

```csharp
interface IterRules                         // Core.Rules; one implementation per BCL iterator class
{
    BclClass Class { get; }
    Caps Caps(IterContext c);                                   // traits, flow, prepare, levels, hooks
    Forms Construct(ConstructArgs a);                           // Enumerable.X body + virtual hooks (3.2.1)
    Answer GetCount(bool onlyIfCheap, IterContext c);           // Known(expr) | MinusOne | Prog | NotOverridden
    Answer TryGetFirst(IterContext c);  Answer TryGetLast(IterContext c);
    Answer TryGetElementAt(Expr index, IterContext c);  Answer Contains(Expr value, IterContext c);
    Answer ToArray(IterContext c);  Answer ToList(IterContext c);  Answer CopyTo(Expr array, Expr at, IterContext c);
    Producer MoveNext(IterContext c);                           // the streaming body (3.3)
}
```

How a stage represents the source it wraps: `IterContext.Source` is the resolved `IterNode` of the BCL field
(`_source`, `_first`, `_second`); an answer asks it only through the ladders (`c.Ladder.TryGetLast(c.Source)`),
which return a `Program` fragment with a `found` flag and a value, or the source's `MoveNext` producer when the
BCL says "enumerate". Two classes are never merged by the planner: the choice of class is the result of the
construction rules, as in the BCL. `ArrayWhereIterator` and `IEnumerableWhereIterator` differ in `Caps`
(`Last` scans from the end; the other enumerates), exactly as in `Where.SpeedOpt.cs`.

How lambdas stay inlined: the rules never see a lambda body. A rule calls `c.Call(slot, args)`, which creates a
`Call(slot, args)` node. The emitter prints it as `__arg<slotId>(args)`. For an `Inline` slot the emitter has placed
the local function of that name at the top of the helper (section 8.4); for a `Delegate` slot a helper parameter
of that name exists. The call spelling is the same, so no rule or elision depends on the mode. Combining
selectors or predicates (`Select.Select`, `Where.Where`, `CombineSelectors`, `CombinePredicates`) produces nested
`Call` nodes, which keep the BCL order: inner first.

## 5. (2) Mapping of the supported BCL iterators

BCL files, classes and methods are from tag `v10.0.0`. One Core rules file per row (the file is named after the BCL
file); "Hooks" are the construction overrides; "Answers" are the `Iterator.SpeedOpt` overrides.

| Operator | BCL classes | Construct / Hooks | Answers ported | Flow in the plan |
|---|---|---|---|---|
| Where | Where.cs `IEnumerableWhereIterator`, `ArrayWhereIterator`, `ListWhereIterator`, `*WhereSelectIterator` | `Where` (array: `Length == 0` gives `[]`, else `ArrayWhereIterator`; list; iterator `iterator.Where`), `Select` hook gives WhereSelect | Where.SpeedOpt.cs `GetCount`, `ToArray`, `ToList`, `TryGetFirst`, `TryGetLast` (array: from the end), `TryGetElementAt`, `Contains` | Streaming |
| Select | Select.cs, Select.SpeedOpt.cs `ArraySelectIterator`, `ListSelectIterator`, `IListSelectIterator`, `IEnumerableSelectIterator`, `IteratorSelectIterator`, `RangeSelectIterator`, `IListSkipTakeSelectIterator` | `Select` by source class; `Select.Select` via `CombineSelectors`; `Skip`/`Take` hooks into the skip-take select iterator | `GetCount` (cheap for array/list/IList; runs selectors when not cheap), `ToArray`, `ToList`, `TryGetFirst/Last/ElementAt` (selector once), `Contains` | Streaming |
| Skip, Take, Take(Range) | Skip.cs, Take.cs, Skip.SpeedOpt.cs, Take.SpeedOpt.cs, SkipTake.SpeedOpt.cs `IListSkipTakeIterator`, `IEnumerableSkipTakeIterator` | `Skip`/`Take` `IsEmptyArray` and `count <= 0` forms; window merge with unchecked int arithmetic and unsigned comparison; `TakeIteratorRange`; `TakeRangeFromEndIterator` | `GetCount` (live count), `TryGetFirst/Last/ElementAt`, `ToArray`, `ToList`, `CopyTo`, `Contains` (`IndexOf`) | Streaming (counters with `Stop`) |
| Append, Prepend | AppendPrepend.cs, AppendPrepend.SpeedOpt.cs `AppendPrepend1Iterator`, `AppendPrependN` | `Append`/`Prepend` merge into `AppendPrependN` | `GetCount`, `ToArray`, `LazyToArray`, `ToList`, `TryGetFirst/Last/ElementAt`, `Contains` | `Phases` (prepended items, source, appended items) |
| Concat | Concat.cs, Concat.SpeedOpt.cs `Concat2Iterator`, `ConcatNIterator`, `ConcatIterator.ToList` | `IsEmptyArray(first/second)` returns the other operand; `ConcatIterator.Concat` | `GetCount` (checked sum), `ToArray` (pre-allocating or lazy), `ToList`, `TryGetFirst/Last/ElementAt`, `Contains` | `Phases` |
| DefaultIfEmpty | DefaultIfEmpty.cs, DefaultIfEmpty.SpeedOpt.cs | non-empty array returned as is | `ToArray`, `ToList`, `GetCount`, `TryGetFirst/Last/ElementAt`, `Contains` | `Prepare` + `Phases` |
| Union, UnionBy | Union.cs, Union.SpeedOpt.cs `UnionIterator2/N`, `UnionByIterator` (compiler iterator) | `UnionIterator.Union` fusion | `FillSet` for `ToArray`/`ToList`/`GetCount(false)`; `GetCount(true) == -1`; `TryGetFirst`; `Contains` | `Phases` + `DistinctSet` |
| Zip | Zip.cs `ZipIterator` (compiler iterator) | none | none (every terminal enumerates) | `Zip` |
| Chunk | Chunk.cs `ArrayChunkIterator`, `EnumerableChunkIterator` (compiler iterators) | `size < 1` check at call time; empty array gives `[]` | none | `Buffer` + `Tail` |
| Reverse | Reverse.cs, Reverse.SpeedOpt.cs `ReverseIterator` | `[]` for an empty array | `ToArray`, `ToList`, `GetCount` (`_source.Count()` or cheap via `TryGetNonEnumeratedCount`), `TryGetElementAt`, `TryGetFirst` (source's last), `TryGetLast` (source's first), `Contains` (`_source.Contains`) | `Buffer` |
| OrderBy, ThenBy, Order | OrderBy.cs, OrderedEnumerable.cs, OrderedEnumerable.SpeedOpt.cs `OrderedIterator<,>`, `ImplicitlyStableOrderedIterator`, `SkipTakeOrderedIterator`, `CachingComparer*`, `EnumerableSorter` | `Skip`/`Take` hooks give `SkipTakeOrderedIterator` | `ToArray`/`ToList` (`_source.ToArray()` then sorted map), `GetCount` (the source's, never a key selector), `TryGetFirst/Last` (one scan with the caching comparer chain), `TryGetElementAt` (quick select), `Contains` (`_source.Contains`) | `Buffer`, scan answers |
| Distinct, DistinctBy, Except, Intersect (+By) | Distinct.cs, Distinct.SpeedOpt.cs, Except.cs, Intersect.cs | | `ToArray`, `ToList`, `GetCount(false)`, `TryGetFirst`, `Contains` | `Pipe(DistinctSet)` |
| Join, LeftJoin, RightJoin, GroupJoin | Join.cs `JoinIterator`, LeftJoin.cs, RightJoin.cs, GroupJoin.cs `GroupJoinIterator` (compiler iterators), Lookup.cs `CreateForJoin` | argument checks at call time | none (every terminal enumerates) | `Prepare` + `Level` (RightJoin: drives the inner, `Prepare` builds from the prefix plan) |
| GroupBy | Grouping.cs `GroupByIterator`, `GroupByResultIterator`, Grouping.SpeedOpt.cs, Lookup.cs `Create` | | `ToArray`, `ToList`, `GetCount(false)` builds the lookup and calls no result selector, `GetCount(true) == -1` | `Buffer(lookup)` + `Level` |
| SelectMany | SelectMany.cs, SelectMany.SpeedOpt.cs | | per class | `Level` |
| TakeWhile, SkipWhile, SkipLast, TakeLast | Take.cs, Skip.cs (compiler iterators, `TakeRangeFromEndIterator`) | | none | `Pipe` / `Buffer` + `Tail` |
| Cast, OfType | Cast.cs, Cast.SpeedOpt.cs `CastICollectionIterator`, OfType.cs | source returned itself when already `IEnumerable<T>` | `GetCount`, `ToArray`, `ToList`, picks, `Contains` of the collection iterator | `RuntimeDispatch` source |
| Range, Repeat, Empty | Range.cs, Range.SpeedOpt.cs `RangeIterator`, Repeat.cs, Repeat.SpeedOpt.cs `RepeatIterator`, Enumerable.cs `Empty` | `Select` hook gives `RangeSelectIterator`; `Skip`/`Take` hooks | all answers, IList | leaf |
| CountBy, AggregateBy | CountBy.cs, AggregateBy.cs (compiler iterators over a dictionary) | | none | `Prepare` (first element) + `Buffer(dictionary)` + `Level` |
| Shuffle | Shuffle.cs, Shuffle.SpeedOpt.cs | | per class | `Buffer` |

## 6. How streaming and composed answers share one helper

### 6.1 The two modes are the BCL's two modes

For a terminal T and the outermost node N, the ladder of T tests N's traits and either
**answers** (calls an override: `GetCount`, `TryGetLast`, ..., which in turn asks its source's ladder) or
**streams** (`Enumerate`: N's own `MoveNext` producer, which pulls its source through `GetEnumerator`/`MoveNext`, not
through the source's answers). A stream always goes all the way down to a leaf; an answer may stop at any node.
Both are values of the same `Program` language, so one helper contains whichever mix the BCL would execute: for
example `IteratorSelectIterator.ToArray` asks `_source.GetCount(onlyIfCheap: true)` (an answer) and, when that is
-1, runs `foreach (var input in _source)` (a stream).

### 6.2 Layout of a generated helper

```
Query<id>(source, operands..., ints..., delegate slots..., captured values...)     // captures last
{
    1. construction checks in chain order      // ArgumentNullException of each Enumerable.X, source first
    2. construction state                      // forms, window min/max, empty flags: straight-line, chain order
    3. local functions: lambdas (__arg<slot>), then the demand-driven node functions (__n<k>_<Method>)
       reached from the terminal, memoized, each emitted once, a call per use
    4. the terminal ladder body: calls into 3, may contain loops from Producer lowering
}
```

Node functions are `static`-style local functions with `AggressiveInlining`; they are emitted only when reached, so
an unused override leaves no code and no "unused local function" warning. The call graph follows the chain and has
no cycle.

### 6.3 Order of evaluation of lambdas

1. A lambda never runs at construction (the BCL operators are deferred); the exceptions are the argument checks.
2. Inside an answer or a stream the lambda calls are the calls of the ported BCL method, in its order, because the
   program is a transcription. Combined selectors nest inner first. The planner does not reorder anything.
3. Operand expressions (`b` in `Concat(b)`, a comparer, a `Skip` count) are evaluated once, when the helper is
   called, before any lambda. The BCL evaluates them as the arguments of each stage while the chain is built, which
   can differ when an operand is not pure; `OperandPolicy` (today's `PureOperand` and `LazyOperand`) decides in the
   front: an impure operand makes the plan declined with `OutOfScope`, not guessed.
4. Captured variables are passed by value after all other arguments (unchanged `LambdaInliner` rule), so the
   value read at a lambda call equals the BCL's read at the same call when the variable cannot change during the
   query (the existing rules).

### 6.4 Enumerators: when they are taken and disposed

An enumerator is created only by an `Enumerate` or `Phases` part, exactly where the BCL class calls
`GetEnumerator()`: at its first `MoveNext` (state 1), never at construction and never at helper entry; the part that
precedes it in a `Phases` has been exhausted and disposed first (`foreach`/`using`, innermost last). `Zip` takes
both at its first `MoveNext`, the first before the second. `Prepare` runs after the first `MoveNext` of the outer
enumerator (joins) or after the first item (`DefaultIfEmpty`, `CountBy`). Early exit by a terminal (First, Any,
`Take`) leaves through the `using`/`foreach` exit, so disposal happens as `Dispose()` of the BCL iterator does.
When the static type of a source has a pattern `GetEnumerator` that is not the interface implementation, the
enumerator is taken through the interface cast (the `EnumeratesThroughOneSequence` rule moves to the front and
sets `EnumeratorKind`).

### 6.5 Loop-owning shapes are plan nodes

| Shape | In the IR | What the old code did by hand |
|---|---|---|
| Join, LeftJoin, GroupJoin | `Prepare` at the first outer item (build lookup from the inner with `CreateForJoin`, `Done` when the lookup is empty for an inner join), then `Level` over the match | `joinHeader`, `joinBuild`, `joinOpen`, `joinClose`, `__join_next` |
| RightJoin | the node holds the prefix plan; `Prepare` runs the prefix as a `Buffer` that fills the lookup; the driven side is the inner | `rightPrefix`, `prefixBuild`, `__join_next` |
| A second join behind Take/Skip/SelectMany of a first | the second join's `Level` is a child of the first's; `Stop` of the `Take` counter belongs to the level it sits in | `loopsOpened`, `loopCloses`, `takeLevels`, `__nextO<n>` |
| GroupBy, also after a join and over a GroupBy | `Buffer(lookup)`: the fill is the consumer of the source producer, the read is a `Level` over the groups; a GroupBy over a GroupBy fills from the first one's read `Level` | `prefixOperations`, `betweenOps`, `groupAt` special cases |
| OrderBy/ThenBy/Reverse/Order | `Buffer(array)` + sorted map (`Fill`), plus the scan answers of `TryGetFirst/Last/ElementAt` as `Direct` programs with the caching comparer | `bufferStart`, `bufferCount`, `orderedScan`, `orderScanMulti`, `countAfterOrdering` |
| Append/Prepend/DefaultIfEmpty/Chunk/Concat/Union/Zip in the middle | `Phases` / `Zip` / `Buffer`+`Tail` with the shared consumer rule of section 3.3 | `midRun*`, `MidRunHeader`, the phase counters |
| TakeLast, SkipLast, `Take(n).ElementAt(k)` | `Buffer(queue)` + `Tail`; the `Take` hook of the iterator before `ElementAt` is the BCL's own `TryGetElementAt` bound check | `takeLastTail`, `__queue<i>`, `TryTakeBeyondElementAt` |
| CountBy, AggregateBy | a `Prepare` at the first item and `Buffer(dictionary)` then `Level`; today's `KeyedProducerPlanner` | separate planner |

Per-stage differences that the old code encoded per terminal are `Caps` of the stage: `GroupByIterator.GetCount(true)`
is -1 so `Any` scans with `TryGetFirst`; `OrderedIterator.GetCount` skips the keys so `Count` of an ordering is the
source's count; `IteratorSelectIterator.GetCount(false)` runs every selector. Nothing mentions a terminal in a
stage rule except through the ladders.

## 7. Worked examples

The generated code is shown as a shape (comments name the BCL method each block ports); the real output is made by
the lowering of section 8. `a` and `b` are `int[]`; `p`, `f`, `kg` are lambdas, inlined (`__arg<n>` are local functions).

### 7.1 `a.Where(p).Concat(b).Select(f).Last()`

Plan: `ArraySource(a)`, `WhereOp(p)`, `ConcatOp(b)`, `SelectOp(f)`, `LastT`.

Resolved (the BCL construction): `Where.cs`: `a.Length == 0` gives `[]` else `ArrayWhereIterator(a, p)`. `Concat.cs`:
`IsEmptyArray(first)` gives `b`, `IsEmptyArray(b)` gives the where iterator, else `Concat2Iterator(where, b)`.
`Select.cs`: a `b` array gives `[]` or `ArraySelectIterator(b, f)`; the where iterator gives (`Where.SpeedOpt`/`Where.cs`
`Select` hook) `ArrayWhereSelectIterator(a, p, f)`; `Concat2Iterator` is an `Iterator<T>` without a `Select` override, so
`IteratorSelectIterator(concat, f)`. Four forms of the last node: `EmptyArray`, `ArraySelect(b)`, `WhereSelect`,
`IteratorSelect(Concat2)`.

Ladder `Last` (Last.cs `TryGetLast`): `Iterator.TryGetLast`, else `TryGetLastNonIterator`.

```csharp
static int Query7(int[] __source, int[] __arg1_0 /*b*/ /*, captured values */)
{
    ThrowIfNull(__source, "source");                      // Where.cs
    ThrowIfNull(__arg1_0, "second");                      // Concat.cs, after first
    int __f1 = __source.Length == 0 ? EmptyArray : WhereArray;                      // Where.cs
    int __f2 = __f1 == EmptyArray ? Second : __arg1_0.Length == 0 ? First : Concat2;  // Concat.cs
    int __f3 = __f2 switch {                                                          // Select.cs + hooks
        Second => __arg1_0.Length == 0 ? EmptyArray : ArraySelect,
        First => WhereSelect,
        _ => IteratorSelect };
    bool __found = false; int __r = default;
    switch (__f3)
    {
        case EmptyArray: break;                           // Last.cs TryGetLastNonIterator: IList with count 0
        case ArraySelect:                                 // Select.SpeedOpt.cs ArraySelectIterator.TryGetLast
            __r = __arg2_0(__arg1_0[^1]); __found = true; break;
        case WhereSelect:                                 // Where.SpeedOpt.cs ArrayWhereSelectIterator.TryGetLast
            for (int i = __source.Length - 1; i >= 0; i--)
                if (__arg0_0(__source[i])) { __r = __arg2_0(__source[i]); __found = true; break; }
            break;
        default:                                          // IteratorSelectIterator.TryGetLast -> Concat2Iterator.TryGetLast
            int __in = default; bool __sf = false;
            if (__arg1_0.Length > 0) { __in = __arg1_0[^1]; __sf = true; }          // _second.TryGetLast (array, IList)
            else for (int i = __source.Length - 1; i >= 0; i--)                     // _first.TryGetLast (ArrayWhere, from the end)
                if (__arg0_0(__source[i])) { __in = __source[i]; __sf = true; break; }
            if (__sf) { __r = __arg2_0(__in); __found = true; }
            break;
    }
    if (!__found) throw new InvalidOperationException("Sequence contains no elements");
    return __r;
}
```

Observable behaviour, as the BCL: when `b` is not empty the `Concat2` form answers from `b[^1]` and calls `f` once and
`p` never; the left part is not enumerated. The legacy planner has no row for this shape and falls back; here it
is the composition of four rules. (Forms known to be impossible at a point, for example `__arg1_0.Length > 0` in
the `Concat2` case, let the lowering drop the dead branch; this is an optimisation of the lowering, not required for
the result.)

### 7.2 `a.Skip(k).Take(n).Append(x).ToArray()`

Plan: `ArraySource(a)`, `SkipOp(k)`, `TakeOp(n)`, `AppendOp(x)`, `ToArrayT`.

Resolved: `Skip.cs`: empty array gives `[]`; `count <= 0` is clamped to 0 (a non-iterator is not returned as is);
`SpeedOptimizedSkipIterator` gives `IListSkipTakeIterator(a, max(k, 0), int.MaxValue)`. `Take.cs`: `count <= 0` or an
empty array gives `[]`; the iterator's `Take` hook (SkipTake.SpeedOpt.cs): `maxIndex = min + n - 1` (unchecked),
`(uint)maxIndex >= (uint)max ? this : new IListSkipTakeIterator(src, min, maxIndex)`. `AppendPrepend.cs`: a source that is not
an `AppendPrependIterator` gives `AppendPrepend1Iterator(source, x, appending: true)`. Ladder `ToArray`
(ToCollection.cs): `Iterator.ToArray` -> `AppendPrepend1Iterator.ToArray` (AppendPrepend.SpeedOpt.cs):
`GetCount(true)` asks the source iterator (`IListSkipTakeIterator.GetCount` is its `Count`), or, for an empty array
source, `_source.Count() + 1`; then `new T[count]`, the source is an `ICollection<T>`, so `CopyTo(array, 0)`
(`IListSkipTakeIterator.CopyTo` is `Fill(_source, array.AsSpan(at, Count), min)`, a slice copy for the exact array
type), then `array[^1] = item`; count -1 would take `LazyToArray`.

```csharp
static int[] Query9(int[] __source, int __k, int __n, int __x)
{
    ThrowIfNull(__source, "source");
    bool __e = __source.Length == 0;                               // Skip.cs IsEmptyArray
    int __min = Math.Max(__k, 0), __max = int.MaxValue;            // Skip.cs + SpeedOptimizedSkipIterator
    if (!__e && __n <= 0) __e = true;                              // Take.cs count <= 0
    if (!__e) { int __mx = __min + __n - 1;                        // IListSkipTakeIterator.Take (unchecked)
                if ((uint)__mx < (uint)__max) __max = __mx; }
    int __count = __e ? 1                                          // AppendPrepend1Iterator.GetCount(true), source []
        : GetAdjustedCount(__min, __max, __source.Length) + 1;     // IListSkipTakeIterator.Count + 1
    var __array = new int[__count];                                // ToArray
    if (!__e) Fill(__source, __array.AsSpan(0, __count - 1), __min);   // CopyTo -> Fill (span slice copy)
    __array[^1] = __x;                                             // appending
    return __array;
}
```

(`Fill` and `GetAdjustedCount` are the support program fragments the lowering inlines from the rules. The array's
length cannot change, so the second read of `Count` that `CopyTo` makes equals the first; a `List<T>` source keeps
both reads in the BCL order.) No lambda is called and no enumerator is taken: the composition made the answer
without a loop, which the legacy code reaches only for a bare `Append` run over an array or a list.

### 7.3 A join followed by GroupBy

`outer.Join(inner, ko, ki, rs).GroupBy(kg).ToArray()` with arrays `outer` and `inner`.

Resolved: `Join.cs` (deferred, `JoinIterator` is a compiler iterator, so no `Iterator<T>` answers); `Grouping.cs`
`GroupByIterator<TSource,TKey>` over it; `ToArray` ladder -> `Iterator.ToArray` -> `GroupByIterator.ToArray`
(Grouping.SpeedOpt.cs) = `Lookup.Create(_source, _keySelector, _comparer).ToArray()`.

Producer: `Buffer(lookup)`: materializer = `Lookup.Create` (Lookup.cs): for each item of `_source`,
`GetGrouping(kg(item), create: true).Add(item)`. The source is `Prepare` (first outer item: `CreateForJoin` over the
inner with `ki`, null keys skipped; inner join: `Done` when `lookup.Count == 0`) with a `Level` over the match.

```csharp
static IGrouping<K, R>[] Query11(O[] __source, I[] __arg1_0 /*inner*/ /*, delegate or inline slots */)
{
    ThrowIfNull(__source, "outer"); ThrowIfNull(__arg1_0, "inner");   // Join.cs call-time checks, in order
    /* key selectors and result selector are lambdas: never null */
    var __groups = new LinqLiteLookup<K, R>(null);                    // support kind Lookup; Lookup.Create
    if (__source.Length != 0)                                          // JoinIterator: outer.MoveNext() (array: no enumerator)
    {
        var __jl = new LinqLiteLookup<KJ, I>(null);                    // Prepare: Lookup.CreateForJoin(inner, ki)
        foreach (var __x in __arg1_0) { var __k = __arg3_0(__x); if (__k is not null) __jl.GetGrouping(__k, true)!.Add(__x); }
        if (__jl.Count != 0)                                           // inner join: empty lookup ends the sequence
            for (int __o = 0; __o < __source.Length; __o++)            // Enumerate(outer)
            {
                var __item = __source[__o];
                var __g = __jl.GetGrouping(__arg2_0(__item), false);   // Level: match loop
                if (__g is null) continue;
                for (int __i = 0; __i != __g.count; ++__i)
                {
                    var __r = __arg4_0(__item, __g.elements[__i]);     // JoinIterator yield
                    __groups.GetGrouping(__arg5_0(__r), true)!.Add(__r);   // consumer: Lookup.Create body
                }
            }
    }
    return __groups.ToArrayOfGroupings();                              // Lookup.ToArray() of the groups
}
```

The call order is the BCL's: first outer `MoveNext`, all `ki`, then per outer item `ko`, per match `rs` then `kg`
(the fill consumes each join item as it is yielded). `Count` instead of `ToArray` would stop after the fill and
return `lookup.Count` without calling any result selector (`GroupByIterator.GetCount(false)`); `Any` would ask
`GetCount(true)`, get -1 and run `TryGetFirst`, which enumerates the base `MoveNext` to the first group. These come from
the `Caps` of `GroupByIterator`, not from a new file.

### 7.4 `a.Join(b, ko, ki, rs).Where(w).Concat(c).Last()`

Resolved: `JoinIterator` (compiler iterator) -> `IEnumerableWhereIterator(join, w)` (Where.cs: the source is not an
array, list or iterator) -> `Concat`: `IsEmptyArray(c)` gives the where iterator, else `Concat2Iterator(where, c)`
-> ladder `Last`.

```csharp
static R Query12(O[] __source, I[] __inner, R[] __c)
{
    /* checks in order: outer, inner, (lambdas), second */
    if (__c.Length > 0) return __c[^1];            // Concat2Iterator.TryGetLast -> _second.TryGetLast (IList): no loop, no lambda
    // c is empty: Concat returned the where iterator -> IEnumerableWhereIterator.TryGetLast (Where.SpeedOpt.cs):
    bool __found = false; R __last = default!;
    if (__source.Length != 0)                      // Enumerate(join): outer.MoveNext
    {
        var __jl = ...build(__inner, ki)...;       // Prepare
        if (__jl.Count != 0)
            for (int __o = 0; __o < __source.Length; __o++)       // Level over matches
            {
                var __item = __source[__o]; var __g = __jl.GetGrouping(ko(__item), false);
                if (__g is null) continue;
                for (int __i = 0; __i != __g.count; ++__i)
                {
                    var __r = rs(__item, __g.elements[__i]);
                    if (w(__r)) { __last = __r; __found = true; }   // the BCL keeps scanning after the first match
                }
            }
    }
    if (!__found) throw new InvalidOperationException("Sequence contains no elements");
    return __last;
}
```

For `ToArray` or `Count` in place of `Last`, `Concat2Iterator` has no cheap answer and both parts are produced: the
join with its `Level` and the array `c` are two yield points of one `Phases`, so the consumer becomes the local
function `__sink` and is emitted once.

## 8. The emit adapter: Neemle.CSharpComposer

The emit adapter is `Neemle.LinqLite.Emit`, built on `Neemle.CSharpComposer` (MIT, `github.com/neemle/cs-composer`,
NuGet `Neemle.CSharpComposer`, **pinned 0.7.1**, the version json.lite, orm.lite and api.lite pin today). Composer is an
immutable C# DOM with no Roslyn dependency; every render formats the whole document (four-space indentation, chains
broken at 120 columns), keeps comments with their nodes, targets a chosen C# version (7.3 to 15) and checks that the
rendered text means what the model says (the meaning guard, `EMIT001`; validation errors are `GenValidationException`
with stable codes). It models what this work needs without `Raw`: locals, `if`, `for`, `foreach`, `while`, `do`,
`switch`, `goto` and labels, local functions, `checked`/`unchecked`, `using`, `try`, ranges and indexes, `Span`
expressions, lambdas, generic references. Text enters only through `Raw` (section 8.4). The sibling libraries already
use it as their emit layer (json.lite `src/Emit`, orm.lite `src/Generator` `MapEmitter`/`LoaderEmitter`,
api.lite generators), so a query emitted by us can be placed into their documents without text concatenation.

The emitter is chosen over the alternatives:

| Option | Why not |
|---|---|
| String interpolation (today, about a thousand lines of it, parsed back by Roslyn) | no structure, no name discipline, clashes found by the compiler; this is what is being removed |
| Roslyn `SyntaxFactory` | verbose for every token and ties the emitter to Roslyn, which an embedding generator would then have to load in the same version; the product is text, so a Roslyn tree buys nothing |
| Fixed templates per loop shape | brings the per-pair explosion back as per-shape files |
| Composer nodes (chosen) | one DOM shared with the stack, a formatter, a version-aware validator, a meaning guard and a parser (the tests re-parse the output without Roslyn) |

### 8.1 Lowering: `Program` to Composer nodes

`ComposerLowering` maps each `Program` node kind to one Composer factory (`Cs.Var`, `Cs.If`, `Cs.For`, `Cs.ForEach`,
`Cs.While`, `Cs.DoWhile`, `Cs.Switch`, `Cs.Return`, `Cs.Id(...).Call(...)`, local functions, labels and `goto`), each case a
method of at most 30 lines, in files named after the node. Core keeps its own small `Program` language (it carries the
facts the rules and the interpreter need: slot calls, `Producer` edges, `Requires`) and does not use Composer types, so
Core stays pure and testable; the lowering is a mapping, not a second implementation of printing, because Composer
does the rendering, the formatting and the checking. The output type is `EmittedQuery`:

```csharp
public sealed record EmittedQuery(
    CsBody Body,                          // statements that compute the result (inline form)
    CsExpression Result,                  // the expression holding it
    ImmutableArray<CsMethod> Helpers,     // helper form: the one method, when asked for it
    ImmutableArray<string> Requires,      // Runtime types used, by full name
    ImmutableArray<LinqLiteDiagnostic> Diagnostics);   // Declined(BclRef) or OutOfScope
```

The rewrite tool asks for the helper form (a static method `Query<id>`, as today); an embedding generator asks for the
inline form and splices `Body` and `Result` into the method it is writing (section 16.1).

### 8.2 Names and ids

All generated identifiers start with `__`. `NameAllocator` hands out names from one counter per emitted query
(`__set0`, `__set1`, ...): the node that declares a local owns its handle, and declaring a handle twice is an error in the
builder (unit-tested), so a duplicated local or a clash like the `__set0` ones cannot be produced. For the inline form
the allocator is seeded with the identifiers already in scope that the embedding generator passes in
(`EmitOptions.ReservedNames`), and with a per-site prefix (`EmitOptions.NamePrefix`, default `__ll`), so two
queries inlined into one method cannot clash with each other or with the host's locals. Slot ids are allocated by
the front in plan order (`__arg<slotId>`); helper ids (`Query<id>`) come from the site. The front keeps a lambda
as a `Delegate` slot when its body declares or captures an identifier starting with `__` (the delegate is passed
under the generated name, so no user text sits next to ours). Composer's validator rejects duplicate declarations in
a scope (`GenValidationException`), which is the second line of defence.

### 8.3 Layout, formatting and the language version

Composer formats every render, so no rule contains an indent or a newline and the emitter writes no layout. The
target `CsLanguageVersion` is an `EmitOptions` value taken from the consumer's `LangVersion` by the front (the host
assumes C# 14 today); a construct above that version (collection expressions, `[^1]` on spans) is chosen by the lowering
from the version, or the plan declines with `OutOfScope`. Nullable context is stated by a `#nullable` directive node in the
helper document, as the support code does today.

### 8.4 Labels, and splicing lambdas

`LabelAllocator` assigns `__next<level>`, `__stop<level>`, `__done` from the `Producer` nesting (section 3.3) and emits a
label statement only where a `goto` to it exists. When the consumer is a local function the edges are `return` values
and no label exists.

For an `Inline` slot, `LambdaInliner` (front) has produced the finished C# of a local function named `__arg<slotId>`
with its captured variables as parameters (appended after all other helper parameters, in first-use order, as today).
The lowering wraps the text in a Composer `Raw` member (Composer parses a raw unit that holds valid code into typed
nodes on request, so the validator and formatter see it; invalid text stays raw and the compiler decides). A slot
built by an embedding generator is a `NodeFragment` and is placed as the node it is. The emitter places the fragment
once, before the node functions, and never inspects it. A `Delegate` slot becomes a parameter of the helper (or, in the
inline form, an expression the host passes) with its null check at the position the BCL checks it.

### 8.5 How the emitter is tested against the plan without compiling

1. Lowering a `Program` and rendering it must not throw (`GenValidationException` is the test failure): Composer's
   validation covers identifiers, duplicate declarations, `break`/`continue` placement, `goto` targets, switch
   fallthrough and the meaning guard.
2. The rendered text is parsed back with Composer's own parser (`Cs.Parse`, no Roslyn) and the tests assert properties
   of the tree: every `goto` has its label and every label a `goto`, every declared name unique in its scope, every
   `__arg<n>` used is declared once, the opaque fragments appear exactly once, no `System.Linq` reference appears.
3. The same `Program` renders to the same bytes twice, and in two orders of the registry.
4. Only the corpus compiles the output with Roslyn (end to end); no test compares output with a stored text.

### 8.6 The call site

`EmittedQuery` returns the argument list as fragments in parameter order; the rewrite tool builds
`global::LinqLiteGenerated.Query<id>(args)` and parses that one expression with Roslyn for the replacement node
(outside the emitter, in the composition root). An embedding generator has no call site: it takes the inline form.

## 9. (4) What the new model deletes

Deleted, each in the PR that registers the operators it handled (section 10):

| Old | Replaced by |
|---|---|
| `QueryPlanner.StageTerminals.cs`, `SelectStageTerminals.cs`, `SelectAppendTerminals.cs` | `Where`, `Select` variants, `AppendPrepend`, `DefaultIfEmpty`, `Concat` rules + ladders |
| `QueryPlanner.AppendTerminals.cs`, `DefaultTerminals.cs`, `ConcatTerminals.cs`, `ConcatManyTerminals.cs` | the same rules (`Concat2`, `ConcatN`, `AppendPrepend1/N`, `DefaultIfEmpty`) |
| `QueryPlanner.WindowConcatTerminals.cs`, `QueryPlanner.ListPartition.cs` | `IListSkipTakeIterator`, `IEnumerableSkipTakeIterator`, `IListSkipTakeSelectIterator` rules; its source taxonomy moves to the front (`SourceClassifier`), the mid-run header moves into `Phases` |
| `QueryPlanner.RangeTerminals.cs` | `RangeSource`, `RepeatSource`, `EmptySource` and their hooks |
| `QueryPlanner.ReverseTerminals.cs`, the Reverse blocks of `TryRewriteCore` | `ReverseIterator` rules |
| `QueryPlanner.UnionTerminals.cs`, `QueryPlanner.Counts.cs` | `UnionIterator` rules; the Chunk count is an elision of `ChunkIterator` |
| `QueryPlanner.CastDispatch.cs` | `RuntimeDispatch` source (the plan has two alternatives; Core emits the choice) |
| `KeyedProducerPlanner.cs` | `CountBy`/`AggregateBy` as plan operators |
| `QueryPlanner.Shuffle.cs`, `SequenceEqualTerminal.cs`, `Vector.cs`, `PureOperands.cs` | `Shuffle` rules, the `SequenceEqual` ladder, the vector elision, `OperandPolicy` in the front |
| `QueryPlanner.cs` (`TryRewrite`, `TryRewriteCore`, `TrySplitBeforeOrdering`, `TryTakeBeyondElementAt`, the flags, the string emission) | `PlanReader` + `SiteCompiler` + `ComposerLowering`; the nested-terminal and ordering splits are `Buffer` parts of the plan |
| `GeneratedSupport.For` text scanning and the support type text copies | `Requires` set + `IRuntimeCatalog`; the types become the compiled `Runtime` project (section 17.3) |

Kept: `LambdaInliner` (moves to the front), the support type sources (become the `Runtime` project, section 17.3), `DeferredPlanner`
and `DeferredStages` (escaping and `foreach` queries, a different product; their step could later reuse
`Producer`, out of scope), `RewriteEngine`, `Audit`.

Size of the result (a design target, measured and recorded by each PR, never committed as a count): the source
bytes of Core + Roslyn front + Emit, excluding `LambdaInliner` and the support types, at most half of the bytes of
the old `QueryPlanner*.cs` set; no line over 120 columns; no method over 30 lines; no method with more than five
parameters; at most a handful of locals per method (the old main method has several hundred flags). The line count may
not fall as far as the byte count, because section 301 forces many small files and short lines; the claim is the
removal of the per-pair files and of the flags, and a fixed cost per new operator (one rules file named after its BCL
file) instead of one file per pair. The baseline and the commands (`cat ... | wc -c`, line-length and method-length
scans) are in the LINQ-100 comment.

## 10. (5) Migration: final shape in every PR

Rules for every PR:

- The single writer rule: one DEV lane at a time on `QueryPlanner*.cs` and the new `src/Core`, `src/Roslyn`, `src/Emit`, `src/Runtime`.
  Other streams finish their in-flight PRs (the open stream-A PRs and #65) and pause new planner work until the
  chain lands; a new BCL pair requested during the freeze is a backlog item that the stage model will derive, never
  a new `*Terminals.cs`.
- The new pipeline runs beside the old planner. `TryRewrite` first asks `SiteCompiler`; a site is routed to it only
  when every operator and the terminal of its chain are registered in Core, otherwise the old planner runs
  unchanged. The routing test is a registry lookup over the plan (not a pair table); that dispatch line is the final
  entry point and stays.
- A PR adds only final code: no adapter, shim or compatibility layer that a later PR deletes. The old planner
  changes only by deletion (and by pointing the moved helpers at their new namespace). A support type is added to
  `Runtime` in the PR whose family needs it and is used by the new pipeline only; the old text copy keeps serving the old
  paths until they are deleted.
- The old files of the registered family are deleted in the same PR. The old generic loop in `TryRewriteCore` is one
  function shared by all operators; its arms for an operator are provably unreachable only when every operator that
  can co-occur with it is registered, so those arms are deleted as they become unreachable and the last of them in
  the final PR. That is the single place where old code outlives the PR that makes it redundant; it is old code, not
  scaffolding written for the migration.
- Each PR passes the full hosted CI on its head (`lint`, `unit`, the four integration shards, `fixtures`,
  `strict-set`, `probe`, `measure`, `audit`, `integration-gate`, `production`, `security`, and the `benchmark`
  job). Locally only the fast changed slice runs through `linq-runner`.
- Acceptance per PR: the corpus rows of the family run Baseline against Soft with equal output and allocation not
  above plain; a site that was `Compiled` stays `Compiled` (read from the corpus status of the PR run against the
  previous published report, section 11.4); the fallback count does not rise; the instruction gate holds; the
  notices for the ported BCL files are in the same PR.

| PR | Lands (final) | Deletes in the same PR |
|---|---|---|
| 0 | this document; the freeze decision recorded on LINQ-100 | |
| 1 | The hexagon with its first real slice: `src/Core`, `src/Roslyn`, `src/Emit`, `src/Runtime`, `src/Package`, the two test projects, the ports, the `Plan`/`Resolved`/`Program` vocabulary that the slice uses, `SiteCompiler`, `ComposerLowering` with `NameAllocator`, `LabelAllocator`, `Requires`, the first `LinqLiteEmitter` contract version (section 16) with its document, the Composer dependency (pinned 0.7.1) and its notices entry, the ladders `Count`, `Any`, `First`, `Last`, `ElementAt`, `Contains`, `ToArray`, `ToList`, `TryGetNonEnumeratedCount`, leaves array / `List<T>` / sealed user collections / opaque, `Where`, `Select`, the evidence port feeding today's report fields, the Runtime types the slice calls; `LambdaInliner`, the source taxonomy and `OperandPolicy` moved to the Roslyn adapter; the dependency-direction test | `QueryPlanner.PureOperands.cs` (moved); the moved definitions in `ListPartition.cs` |
| 2 | Stream terminals and their numeric rules: `Sum`, `Min`, `Max`, `Average`, `Aggregate`, `All`, `Single`, `MinBy`, `MaxBy`, `ToHashSet`, `ToDictionary`, `SequenceEqual`, `ToLookup`, with `TryGetSpan` rungs and the vector elision | `QueryPlanner.Vector.cs`, `SequenceEqualTerminal.cs` |
| 3 | `AppendPrepend`, `DefaultIfEmpty`, `Concat2/N`, `Select` over `IList`/enumerable sources, `Phases`, forms for empty arrays | `StageTerminals`, `SelectStageTerminals`, `SelectAppendTerminals`, `AppendTerminals`, `DefaultTerminals`, `ConcatTerminals`, `ConcatManyTerminals` |
| 4 | `Skip`, `Take`, `Take(Range)`, `IListSkipTake`, `IEnumerableSkipTake`, skip-take select, hooks on all registered nodes, `Index` overloads of `ElementAt` | `WindowConcatTerminals`, `ListPartition` |
| 5 | `Range`, `Repeat`, `Empty`, `RangeSelect` | `RangeTerminals` |
| 6 | `Reverse`, `OrderBy` family, `Distinct`, `DistinctBy`, `Except`, `Intersect` (`Buffer`, scan answers, key packing elision) | `ReverseTerminals`, the Reverse and ordering blocks that become unreachable |
| 7 | `Union`, `UnionBy`, `Zip`, `Chunk` | `UnionTerminals`, `Counts`, the mid-run header code |
| 8 | Loop owners: `Join`, `LeftJoin`, `RightJoin`, `GroupJoin`, `GroupBy`, `SelectMany` with `Prepare`, `Level`, `Buffer(lookup)`, the lookup / grouping / int-table types as `Runtime` types (the text copies of those types in `GeneratedSupport*.cs` are deleted when the last old path that emits them goes, PR 10) | `TrySplitBeforeOrdering`, the join and group arms that become unreachable |
| 9 | `TakeWhile`, `SkipWhile`, `SkipLast`, `TakeLast`, `Cast`, `OfType` and `RuntimeDispatch`, `CountBy`, `AggregateBy`, `Shuffle` | `CastDispatch`, `KeyedProducerPlanner`, `Shuffle`, `TryTakeBeyondElementAt` |
| 10 | Deletion only: what is left of `QueryPlanner.cs`; `TryRewrite` calls `SiteCompiler` and nothing else; notices sweep; the documents of the old flow updated | the old planner |

Each PR is sized by family, not by file: if a family exceeds a reviewable size it is split by operator, never by
half of an operator (a rules file with its ladders and its tests lands whole).

## 11. (7) Proof of no regression

### 11.1 End to end: the corpus is the oracle

Unchanged: `tests/CompilerIntegration/Corpus` compiled with Baseline and Soft, equal output (value, call order, exceptions,
captured state) and generated allocation not above plain, over the four shards, plus `strict-set`, `probe`,
`measure`, `audit`. Every PR adds corpus rows for the BCL branches it ports (an empty array, a collapsed window, a
covariant array, a `List<T>` subclass for each ladder that uses `TryGetSpan`, a sealed user collection, a null
operand, a throwing lambda mid-way, a mutated list), each with traced lambdas; the gate prints coverage of the
conformance matrix as today.

### 11.2 Directly, without compiling

`tests/Core.Tests` builds `QueryPlan` values by hand and checks, with no Roslyn:

1. the resolver: the BCL class and forms for a chain (for example `Skip.Take.Append` over an array gives
   `AppendPrepend1Iterator(IListSkipTakeIterator)`);
2. the ladders: the rung taken for every terminal and class (`ElementAt` takes the `IList` indexer before
   `TryGetElementAt`; `Any` over `GroupByIterator` asks `GetCount(true)` then `TryGetFirst`);
3. an interpreter of `Program` (it lives in the test project, so Core stays free of it) runs the lowered program over
   in-memory sequences with traced lambdas and compares the answer and the trace with real `System.Linq` run on the
   same data, over generated chains (every operator pair of the registry, empty and non-empty, throwing selectors,
   lists mutated between calls). That is the differential oracle at unit speed, and the elision check: program with
   and without each elision, same trace;
4. a declined plan carries a `BclRef` (type level), and a registry test requires that every `BclClass` has a rules
   file whose header cites a BCL file that exists in `THIRD-PARTY-NOTICES.md`.

`tests/Emit.Tests` checks the lowering by properties, never by a committed text (section 8.5): rendering raises no Composer
validation error (`GenValidationException`, `EMIT001`), the output re-parses with Composer's parser, every declared identifier
is unique within its scope, every used identifier is declared before use, the opaque fragments appear exactly once, every
`goto` has its label and every label a `goto`, no `System.Linq` reference appears, and the same program renders to the same
bytes twice. No test compares generated text with a stored copy.

### 11.3 Allocation and instruction gates

`measure` (generated bytes per operation not above plain) and the `benchmark` job's instruction gate (a Compiled
workload executes at most 5% more instructions than plain, callgrind `Ir`) are unchanged and run on every PR. The
node functions are local functions with `AggressiveInlining` and closures that are never converted to delegates, so
they do not allocate; a rule that would allocate (a closure converted to a delegate) is a rejected design in review.
Benchmark rows are compared with the previous published report in the same job (the section "change since the previous
report"); a row that gets slower or a Compiled row that becomes a fallback is a finding to resolve before merge.

### 11.4 Compiled-site count without a committed count

The acceptance criterion "compiled-site count does not decrease, fallback count falls" cannot be a committed number.
The gate already prints the status of every site; the check is relative: the PR's run against the previous published
`corpus-status.md` of the `benchmarks` branch, site by site (a site that was `Compiled` and is not, is a failure unless
the PR states the BCL reason). Whether this becomes an automatic step of `integration-gate` (a change to the workflow
grammar that needs the manual review of WV-001) or stays a reviewer step is an open question.

## 12. (6) Risks and the source-grounded fallback list

Each fallback is a `Declined(Reason(BclRef, why))` with the BCL file and member that cannot be reproduced.

| # | Case | Source | Why it cannot be reproduced without reflection |
|---|---|---|---|
| F1 | A source whose static type is an interface, `object` or a type parameter (`IEnumerable<T>`, `IList<T>`, `ICollection<T>`, `IReadOnlyList<T>`, a non-sealed user type): the run-time object can be a private `Iterator<T>` | Iterator.cs (`private abstract partial class Iterator<TSource>`); Where.cs, Select.cs, Skip.cs, Take.cs, Concat.cs, AppendPrepend.cs (`source is Iterator<T> iterator ? iterator.Skip(count)`, `appendable.Append`, `firstConcat.Concat`) | The type is not nameable; `is Iterator<T>` and its virtual hooks and overrides cannot be called or tested. Allowed: `OpaqueSource` with the streaming forms where the BCL's answer is the same loop whatever the object is; every hook or ladder rung that tests the source type declines. |
| F2 | The size-optimized BCL | Enumerable.cs `IsSizeOptimized` (`AppContext` switch `System.Linq.Enumerable.IsSizeOptimized`), Where.cs `SizeOptIListWhereIterator`, Select.cs `SizeOptIListSelectIterator`, the `!IsSizeOptimized && source is Iterator` rung of every ladder | The ported rules are the speed-optimized paths. The current planner does not look at the switch either (no occurrence in the repository). The design makes the assumption explicit in `PlanContext` and the front declines when the project sets the switch (an MSBuild property or `RuntimeHostConfigurationOption`, known at build time); until the front can read it this is an open risk to confirm, not a regression of the design. |
| F3 | A user collection that is not sealed, or whose `GetEnumerator` pattern differs from the interface implementation | Enumerable.cs `TryGetSpan` (`GetType() == typeof(...)`), Count.cs (`is ICollection<T>`) | A subclass can re-implement the interface or hide `GetEnumerator`; the planner must call the interface exactly as the BCL does. Handled for sealed types and by the interface cast (`EnumeratesThroughOneSequence`); other types decline. |
| F4 | Sources whose exact run-time type decides a path: covariant arrays, `List<T>` subclasses | Enumerable.cs `TryGetSpan` | Reproducible with `GetType() == typeof(...)` (public API). The old planner treats a static `List<T>` as one class; each ladder that has a `TryGetSpan` rung needs a corpus row with a subclass and a covariant array. Not a fallback; a risk of a latent difference in today's code that the port will surface. |
| F5 | A different runtime than the pinned one | global.json (`rollForward: disable`), the `probe` framework identity check | The ports are v10.0.0; an app on another runtime can differ in iterator internals. Unchanged assumption of the product. |
| F6 | `ToArray` of a sequence whose `SegmentedArrayBuilder` growth is observable | ToCollection.cs, `SegmentedArrayBuilder` | Not observable; the Runtime `ArrayBuilder` (today's `LinqLiteArrayBuilder`) stays the port. |
| F7 | `Shuffle`/`Random.Shared` operations | Shuffle.cs, Shuffle.SpeedOpt.cs | The random sequence of the BCL cannot be reproduced; only the paths that already use `Random.Shared` through the same calls are compiled (as today). |
| F8 | Operands that are impure or order-sensitive, expression trees, `dynamic` | `Enumerable.X` argument evaluation order | `OutOfScope`, not a BCL reason; reported under its own heading. |
| F9 | A consumer whose `LangVersion` is below what a construct needs (collection expressions, index `[^1]` on a span, `field`) | not a BCL matter | `OutOfScope`: the lowering picks an older construct from `EmitOptions.LanguageVersion` when one exists, otherwise the plan is declined; Composer checks every node against the chosen version. |

Risks of the design itself:

- Size of the code IR and of the forms: bounded by the BCL source (each form is a named branch); watch the generated size
  through the instruction gate and the benchmark code-size section.
- Forms duplicate answers: duplication is of the terminal-specific answer, never of user lambdas (local functions).
- Local functions that capture state use a struct closure; never convert one to a delegate.
- Debug and stack traces show the generated file (accepted, as for inlined lambdas).
- The unit interpreter can drift from the lowering: the lowering property tests and the corpus (which exercises the
  lowering and Composer) are the cross-check; the interpreter and the lowering fold the same `Program`.
- Trial compilation cost: the emitter reports `Requires`, so only the needed support types are compiled.
- Review load: PR 1 and 8 are the largest; each lands with the unit and property tests of its families.
- Composer is pre-1.0 (0.7.0 was a breaking release) and net10-only. It is pinned (0.7.1), isolated behind `ComposerLowering` (the
  only project that names it besides the contract types `EmittedQuery` and `NodeFragment`), and a Composer upgrade is a contract bump
  (16.5). The lowering tests re-render and re-parse with Composer, so a changed formatter or validator shows up there first.
- Composer's validator and meaning guard can refuse a `Program` that the BCL port would have written as valid C# (an unsupported
  combination). That is a defect of the lowering found by the tests, never a runtime fallback in a consumer; an `EMIT001` at build time
  is reported as `OutOfScope` with the site and the rule.
- The consumer's C# version limits the constructs the lowering may choose (F9 below); the host assumes C# 14 today.
- Build time: Composer renders and validates the whole helper document; the trial compilation of the rewrite loop adds the Runtime
  reference instead of compiling support text, which is cheaper. Measured per PR in the `integration` phase timings, not assumed.

## 13. Notices

**Composer.** `Neemle.CSharpComposer` is a declared dependency of the `Neemle.LinqLite` package and of nothing else here:
licence MIT, `Copyright (c) 2026 Neemle`, project https://github.com/neemle/cs-composer, **pinned version 0.7.1**
(`LinqLiteComposerVersion` in `Directory.Build.props`, one place; a pack check compares the packed dependency with it, as
orm.lite's `scripts/PackCheck.cs` does). `THIRD-PARTY-NOTICES.md` gets an entry in PR 1, in the form orm.lite uses for the same
dependency: "declared as a NuGet dependency, resolved by NuGet, not redistributed inside the package", with the full MIT text
Composer ships. If a later packaging step copies `Neemle.CSharpComposer.dll` into `tools/` or next to the analyzers (the
tool needs it at run time), that is redistribution and the entry says so and keeps the licence text with the binary. The
Composer assembly has no strong name, so signed assemblies of ours that reference it silence CS8002, as orm.lite does.

**BCL ports.** Every Core rules file starts with the comment the repository uses today ("Ported from dotnet/runtime v10.0.0
System.Linq ..., MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md") naming the BCL files and
methods. `THIRD-PARTY-NOTICES.md` is updated in the PR that ports each file: one entry per BCL file, naming the Core file
that now holds it, replacing the entries that name the deleted `QueryPlanner*` files. The registry test of 11.2(4)
checks that every `BclClass` has a header and a notices entry.

## 14. Open questions for the user

1. The freeze: the orchestrator proposes that other streams finish the open stream-A PRs and #65 and then pause planner
   work until PR 10 (recorded on LINQ-100, not yet decided by the user).
2. Whether the relative compiled-site check of 11.4 becomes an automatic step (workflow grammar change, WV-001 review).
3. F2: whether the front should read the size-optimization switch and decline, or the product documents the assumption.
4. Whether the deferred planner should later share the `Producer` algebra (its escaping iterators are the same
   `MoveNext` bodies).
5. The library root and package names: this document uses the organization's convention (`Neemle.LinqLite`, assemblies
   `Neemle.LinqLite.<folder>`) for the new projects; the repository's present names (`Linq.Lite`, `Linq.Lite.Build`) are not renamed
   by this work. Confirm the root name, or keep `Linq.Lite` and accept a different convention from the siblings.
6. One package (as the siblings) or `Core`/`Emit` published separately from day one (16.2). Recommended: one package.
7. Where the adapters of 15.4 live: recommended in the consumer's repository (they depend on us, never the reverse).
8. Whether to explore a source-generator adapter based on interceptors, and an analyzer that reports `Declined(BclRef)` (17.1). Not
   part of this design; both would reuse Core, the Roslyn front and Emit unchanged. The status of interceptors was not verified here.
9. The ReadyToRun case of 17.3 (a small Runtime call may not inline across the assembly): accept it, or add a measured exception
   that emits that helper inline.
10. The Composer pin: 0.7.1 (what the three siblings use at the clone) versus the newest 0.7.x at the time of PR 1; the contract
    names whichever is chosen.

## 15. Generic core, first consumers

### 15.1 What is generic and what is first

By construction the library is generic. Core, Emit, the Roslyn front, Runtime and the package reference nothing of
json.lite, orm.lite or api.lite, name none of their types, read none of their attributes and ship no code for them.
The public contract (section 16) stands on its own and is tested by this repository alone. In reality it is built for
those libraries and will first be used in them, on their hottest paths, so two things follow:

- **Performance on the hot path comes first.** Where an unobservable cost exists (an iterator object, an enumerator, a
  delegate, a closure, an interface call), the generated code does not pay it; where the BCL allocates something
  observable (the result array, a lookup, a grouping), the generated code allocates exactly that and no more.
- **Operator coverage and the first integration shape follow what those libraries use** (15.3), not the order of the BCL
  files. Deeper integration comes later as separate adapters, outside Core and Emit (15.4). An adapter lives in the
  consumer's repository and depends on this library, never the reverse.

### 15.2 Hot-path rules (apply to rules files, the lowering and Runtime; each is a review check)

1. No allocation beyond the BCL's observable ones: no iterator object, no enumerator of an array or a `List<T>` (their
   struct enumerators or an index loop), no closure object, no delegate. The `measure` gate (generated bytes not above
   plain) is the floor; a rule that can be zero-allocation where the BCL allocates something unobservable is written that way.
2. No delegate and no interface dispatch in emitted code on the hot path: lambdas are local functions
   (`AggressiveInlining`, never converted to a delegate); a source is read through its concrete type when the plan knows
   it (array, `List<T>`, sealed collection); an interface call is emitted only where the BCL makes the same call
   (a user `IList<T>` indexer, `ICollection<T>.CopyTo`), because that call is observable.
3. No reflection, no `Type.GetType`, no `Activator`, no `dynamic`, nothing that the trimmer or ILC must be told about;
   Runtime builds with `IsAotCompatible` on (the AOT analyzers are errors) and the final audit of the emitted assembly
   keeps its identity rule (no `System.Linq.Enumerable` reference left in a Strict build, Runtime included).
4. Runtime holds data structures, never algorithms that call user code: `Lookup<,>`, `Grouping<,>`, `IntTable<>`,
   `ArrayBuilder<>` (a struct), the set types. They take no `Func`, no comparer interface in a hot method beyond
   what the BCL type takes, and have no virtual members except the interface members the BCL result types promise
   (`IGrouping`, `ILookup`, `IList`), which only user code reaches. Loops that call selectors are emitted.
5. Tiny hot helpers (`Fill`, `GetAdjustedCount`, the window merge) are emitted into the helper, not called in Runtime, so
   they inline in the consumer's own compilation whatever the compilation mode (JIT, ReadyToRun, NativeAOT).
6. Interface-typed sources (`IEnumerable<T>`, `IReadOnlyList<T>`, `IReadOnlyCollection<T>`): the run-time object may be a
   private `Iterator<T>` (fallback F1). They are still compiled where the BCL's answer is the same loop whatever the
   object is. Each ladder carries a source-grounded `OpaqueSafe` property: `ToArray`, `ToList`, `ToHashSet`, `ToDictionary`
   (as far as the capacity), `Sum`, `Aggregate`, `All` over streaming stages behave the same for every runtime type; `Count`,
   `Any`, `First`, `Last`, `ElementAt` after `Select` or `Where` do not (they depend on the iterator class) and decline.
   For the ones that are safe the lowering may test public types only (`is T[]`, `is List<T>`) to take the array or list
   loop; it never tests a private type.
7. Elisions (3.5) are the place for every optimisation beyond the BCL, each with its justification and its trace test.
8. Acceptance on a consumer is the consumer's own benchmark of the changed path plus the gates here; a rewrite that
   is not faster stays on the BCL (the existing "do more work than the BCL stays on the BCL" instruction gate).

### 15.3 What the first consumers use (a pointer, not a measurement)

Read from the default branches of the three repositories (shallow, read-only clones, textual search; `Append`, `Join` and
`ToArray` also match `StringBuilder`, `string.Join` and `List<T>.ToArray`, so a count would be wrong and none is
recorded here). The Roslyn front dry run (15.5) replaces this with a type-aware list.

| Library | Hand-written runtime | Generated code | Reading |
|---|---|---|---|
| json.lite | its `Runtime` is loops over `Utf8JsonReader`/`Writer`; no file of it imports `System.Linq`, and the `ToArray` calls read are instance or span methods | loops; no LINQ emitted | LINQ is in the build-time `Emit` only (cold). No hot-path seam found. |
| orm.lite | `Runtime`, `Sql` and the providers use LINQ heavily; chains by frequency: `Select(...).ToList()`, `Select(...).ToArray()`, `Where(...).ToArray()`/`ToList()`, `Select(...).Count()`, `OrderBy(...).ToArray()`, `Distinct()` with `Count()`/`ToList()`, `Concat(...).ToArray()`/`ToList()`, `Where(...).ToHashSet()`, `Take(...).ToArray()`; terminals `Any`, `All`, `Contains`, `FirstOrDefault`, `SingleOrDefault`, `SequenceEqual`; many sources are `IReadOnlyList<T>`/`IEnumerable<T>` members | Composer trees of loops, ordinals and calls (`MapEmitter`, `LoaderEmitter`, ...); no LINQ emitted | the query read/write path (`Query`, `EntityProjection`, `RowResolver`, statements, `InValues`, grouping) is the hot set; migrations and DDL are cold. Its LINQ-expression filtering is `Expression`/`Queryable` (a family this library does not lower). |
| api.lite | little LINQ in `Runtime` and `Neemle.ApiLite` (small collections) | Composer trees; the emitted checks read in `ValidationEmit` are lengths and `string.Contains`, plus loops | LINQ is in the build-time generators. Hot generated code is per request; no LINQ seam found at this reading. |

This sets the order of value: the plan's first slices (PR 1: `Where`, `Select`, `Count`, `Any`, `First*`, `Contains`,
`ToArray`, `ToList`; PR 2: `All`, `Single*`, `ToHashSet`, `ToDictionary`; PR 3: `Concat`; PR 6: `OrderBy`, `Distinct`) cover the
measured chains of orm.lite. Joins, grouping and the phase operators are rare in those hot paths (a `Join` there is mostly
`string.Join`), so the loop owners can follow later without delaying the first consumer. If the dry run shows
`Distinct` or `OrderBy` before `Concat`, PR 3 and PR 6 swap; the families are independent.

### 15.4 Integration seams per sibling (later adapters; none of this is in Core, Emit, Runtime or the package)

| Sibling | Seam | How it calls this library | Where the code lives | When |
|---|---|---|---|---|
| orm.lite | S-O1: its hand-written query/read/write runtime | the existing rewrite tool through the build props (`LinqLiteMode=Soft` on its `Runtime`, `Sql`, `Postgres`, `Sqlite` projects, hot files first; Strict only after the dry run is clean) | its `Directory.Build.props` | first integration; needs no adapter code |
| orm.lite | S-O2: generated collection materialisation (`MapEmitter`, `EntityReader`, `GraphEmitter`, `EntityWriteEmitter`, `LoaderEmitter`) | `LinqLiteEmitter.BuildInline(plan, options)` returns Composer nodes it inserts into the method body it is writing; its generator passes the source expression, the operand expressions and its lambdas as `NodeFragment`s | an adapter project in orm.lite | after S-O1 shows which materialisations are hot |
| orm.lite | S-O3: filters over `Expression` trees | none: `Queryable` and expression trees are not lowered (`LL1001 family-not-lowered`) | | out of scope |
| api.lite | S-A1: generated request-path code (`ValidationEmit`, `EndpointEmit`, `McpToolEmit`) | `BuildInline` where the generated check is a collection query (`Any`, `All`, `Where`, `Count` over a request collection); today it writes loops and length checks | an adapter in api.lite | only when a generator would otherwise emit LINQ |
| api.lite | S-A2: generated files of the pre-compile mode | api.lite's `ApiLitePreCompile=true` runs its generators before the compiler and adds the files it wrote to the compilation; our rewrite target, ordered after it, then sees them as ordinary sources and rewrites them (and the Strict audit covers them) | target ordering contract in both props files | after PR 10, validated by a sample |
| api.lite | S-A3: its hand-written runtime | the rewrite tool, optional | its props | low priority |
| json.lite | S-J1: its hand-written runtime | none needed now (no LINQ on its hot path) | | none |
| json.lite | S-J2: generated readers and writers for collection-shaped members, user `Adapters` methods | `BuildInline` if json.lite ever emits a conversion that is a LINQ query (for example an array copy of an interface-typed member); user adapter methods are ordinary source for the rewrite tool | an adapter in json.lite | on demand |
| all three | the same Composer version | the three pin 0.7.1 today; an embedding generator must be built against the version the Emit contract names (section 16.5) | their props | at each Composer upgrade |

### 15.5 Dry run before the first integration

Before any consumer is touched, the Roslyn front runs read-only over each sibling's sources (the rewrite tool already
produces a report and writes nothing to the source tree) and lists, per site, `Compiled` or `Declined(BclRef)`. That list,
not the textual pointer of 15.3, decides which operators and which source shapes the first slices must cover, and it
is the evidence for the consumer's decision to turn the rewrite on. It is run on hosted CI of this repository against a
checkout of the sibling, never on a developer machine.

## 16. Packages, target frameworks, the Emit contract and versioning

### 16.1 The Emit contract (follows json.lite's emitter API)

`Neemle.LinqLite.Emit` ships in the package under `analyzers/dotnet/cs/`, so another generator references it as
json.lite's embedding generators reference `Neemle.JsonLite.Emit.dll` (compile against it with a `Reference` and
`GeneratePathProperty`, depend on the `Neemle.LinqLite` package without `exclude="Analyzers"`, so the compiler loads one copy
from the analyzer directory). The contract is `docs/emitter-api.md` of this repository (written with PR 1); anything not named
there may change in any version; a change to anything named bumps `LinqLiteEmitter.ContractVersion`.

```csharp
namespace Neemle.LinqLite.Emit;

public static class LinqLiteEmitter
{
    public const int ContractVersion = 1;             // inlined at compile time into the embedding generator
    public static int LoadedContractVersion { get; }  // read at run time: the embedding generator compares the two

    // Inline form: statements and a result expression to splice into the caller's own method.
    public static EmittedQuery BuildInline(QueryPlan plan, EmitOptions options);
    // Helper form: one static method (what the rewrite tool uses).
    public static EmittedQuery BuildHelper(QueryPlan plan, string methodName, EmitOptions options);
}

public sealed record EmitOptions(
    CsLanguageVersion LanguageVersion,                 // the consumer's C# version (a Composer type)
    ImmutableArray<string> ReservedNames,              // identifiers in scope in the host method
    string NamePrefix,                                 // "__ll" by default
    NullableContext Nullable, bool Checked,
    InlinePolicy Lambdas);                             // Inline | DelegatesOnly (the retry of the rewrite tool)
```

Plan types (`Neemle.LinqLite.Core.Plan`) are public records and part of the contract: `QueryPlan`, the operator, terminal
and source records, `Slot`s, `ElementType`, `PlanBuilder` (a fluent programmatic front: `PlanBuilder.From(source).Where(slot)
.Select(slot).ToArray()`), `Declined`/`Reason`/`BclRef`. A generator that embeds us builds a plan with `PlanBuilder`, calls
`BuildInline`, and gets `Body`, `Result`, `Requires` and `Diagnostics`; a `Declined` result carries the BCL reason and the
generator then emits its own code as before. No Roslyn type appears in the contract; a generator that already has Roslyn
symbols can use the Roslyn front (`PlanReader`), which is in its own assembly of the same package.

### 16.2 Package layout

One NuGet package `Neemle.LinqLite` (the bare library name, as the siblings), assembled by `src/Package` the way json.lite's
`Core` project is:

| Path in the package | Content |
|---|---|
| `analyzers/dotnet/cs/` | `Neemle.LinqLite.Core.dll`, `.Roslyn.dll`, `.Emit.dll` (build-time, loaded by a compiler or by an embedding generator) |
| `lib/net10.0/` | `Neemle.LinqLite.dll` (Runtime) and its XML documentation |
| `buildTransitive/` | `Neemle.LinqLite.props` (`LinqLiteMode`, `LinqLiteEnabled`, compiler-visible properties) and `.targets` (the rewrite target of docs/msbuild-integration.md, and the target that adds the restored Composer assembly to the analyzer list, as json.lite's `JsonLiteComposerAnalyzer` does) |
| `tools/` | the rewrite host (`Neemle.LinqLite.Tool`) |
| dependency | `Neemle.CSharpComposer` 0.7.1 (a declared dependency; its compile asset is kept so an embedding generator compiles against it) |

The split exists so that a lower layer never needs a higher one: Core (nothing), Emit (Core + Composer), Roslyn (Core +
Roslyn), Tool (all). If the contract grows or the consumers want to depend on less, `Core` and `Emit` can be published as
their own packages without changing any project reference; this is deliberately possible and deliberately not done on day
one (one package, one version, as json.lite does).

### 16.3 Target frameworks (read from the siblings' project files)

The siblings target `net10.0` for every project, including their analyzers and generators (`IsRoslynComponent`,
`EnforceExtendedAnalyzerRules`, `Microsoft.CodeAnalysis.CSharp` 4.8.0, no `netstandard2.0`), because Composer targets
`net10.0` only and the compiler that loads them is the .NET 10 SDK's. Consequences here:

- **Emit is `net10.0`** (forced by Composer), and so is anything that embeds it: our Roslyn front and the siblings' generators.
  Core is also `net10.0`: nothing needs less, and one TFM keeps the family uniform. A `netstandard2.0` Core would help only a host
  that loads analyzers in .NET Framework (an older IDE host); the siblings do not support one, so neither do we.
- **Analyzer rules apply to what a generator loads.** With `EnforceExtendedAnalyzerRules`, code that may run inside a
  compiler (Core, Emit, the Roslyn front) must not use the APIs the analyzer rules ban (file system, environment, console). Core is already pure and holds no
  static mutable state (the `[ThreadStatic]` fields of the old planner go with it); the Roslyn front and Emit are written to the same rule, and every
  file, process and environment use stays in `Tool`. A banned-symbols file (as json.lite's `BannedSymbols.txt`) enforces it.
- **The Roslyn front compiles against Microsoft.CodeAnalysis.CSharp 4.8.0** (the siblings' version) and uses only APIs that
  version has, so it can run inside the compiler of an embedding generator as well as in the tool (which today loads the Roslyn of the SDK).
- **Runtime is `net10.0` with the AOT analyzers on** (`IsAotCompatible`), the only part that runs in a consumer's application.
- The rewrite tool's present assumptions (C# 14 parse options, `net10.0` Strict) become `EmitOptions.LanguageVersion` and the
  existing `LL9003` rule; they do not widen the supported set in this work.

### 16.4 Versioning for a long life

- Package version: SemVer. Major changes only with a `ContractVersion` bump; minor adds operators, terminals, elisions and Runtime
  members; patch fixes behaviour (a fix that changes an emitted shape is a patch, because the emitted names are not contract).
- `ContractVersion` (integer, as json.lite's): bumps on any change of a named public type, member or option, of the Composer
  version the contract names, or of the Runtime surface the emitted code calls.
- The contract names, per version, the Composer version it was built against (json.lite does the same: 0.7.1 for contract
  version 4, 0.6.0 for 1 to 3). Composer is pre-1.0 and its 0.7.0 release was breaking, so a Composer upgrade is a contract bump even
  when our own signatures do not change.
- Additive-only inside a version: new operator and terminal records, new optional `EmitOptions` members with defaults, new
  `Requires` kinds. Unknown plan content in a plan built by a newer caller is `Declined(OutOfScope)`, never an exception.
- Runtime ABI: the public Runtime types are what emitted code calls. They are append-only inside a major version (a generator built
  against 1.2 may produce code that runs against a Runtime 1.5 that another package pulled in), marked
  `[EditorBrowsable(Never)]`, sealed, and documented as not for direct use. The emitted code names them by full name; renames and
  removals are a major version.
- Diagnostic ids are stable (`LL1001`, `LL9001` to `LL9003` exist today) and tracked in `AnalyzerReleases.Shipped.md` as the siblings do.

### 16.5 Composer coupling

An embedding generator must be built against the same Composer version as the Emit it calls, because the contract returns
Composer nodes. The package declares the dependency so a consumer restores one copy; the contract document states the version;
`LinqLiteEmitter.LoadedContractVersion` lets the generator refuse a mismatch with a clear diagnostic instead of a
`MissingMethodException`. Composer is MIT and pinned; the upgrade procedure is: bump `LinqLiteComposerVersion` in one place, run the
Emit tests and the corpus, bump `ContractVersion`, state it in `docs/emitter-api.md` and in the notices.

## 17. The rewrite tool, generators, and the Runtime decision

### 17.1 Must the rewrite tool also be a source generator or analyzer?

Not as a replacement, and not in order to reach other libraries' generated code.

- A Roslyn generator can only add files; it cannot change a call in a file the user wrote. The product rewrites the call in
  place (the `*.rewritten.cs` sources, the `#line` mapping, the Strict final audit of the emitted assembly), which a generator does not
  replace. A generator could redirect call sites with interceptors; that is a different adapter with its own constraints (it needs the
  call's location and an opt-in namespace) and its status and fit are not verified here, so it is a later decision, not part of this
  design. If built, it is another driving adapter over the same Core, Roslyn front and Emit.
- Generator output is invisible to other generators in the same compilation, and our rewrite step runs on the compile inputs before
  the compiler, so it does not see an in-compiler generator's output either. Making our step a generator would not change that.
- Therefore the generated code of the other libraries reaches us in two ways: **by embedding** (their generator calls
  `LinqLiteEmitter.BuildInline` and writes the lowered code, so no LINQ is emitted at all; the way for json.lite, orm.lite and api.lite
  in their normal mode), and **by files** (api.lite's pre-compile mode writes the generated files to disk before the compiler; our
  target ordered after it rewrites them like any source; S-A2 in 15.4).
- An analyzer that only reports (`Declined(BclRef)` as an IDE diagnostic on a LINQ call: "kept on the BCL because ...") is a
  natural later adapter over the same Roslyn front; it needs no Core or Emit change and is not designed here.

### 17.2 The tool after the split

`Neemle.LinqLite.Tool` is the composition root of the existing flow: it reads the MSBuild inputs, builds the compilation, asks
`PlanReader` for each site, calls `SiteCompiler` with `ComposerLowering`, writes `*.rewritten.cs`, the helper file and the report,
and runs the trial compilation and the final audit. It is the only project that touches the file system and the environment.

### 17.3 Runtime: compiled library types, not copies in the user's assembly

Today the support types (`LinqLiteLookup`, `LinqLiteGrouping`, `LinqLiteIntTable`, the array builder, the set support) are emitted
as text into every consumer assembly (`GeneratedSupport*.cs`), chosen by scanning the helper text. Decision: they become real types of
a compiled `Runtime` assembly, referenced by the consumer through the package.

| | Compiled `Runtime` (chosen) | Copies emitted into the user's assembly (today) |
|---|---|---|
| Identity | one `Lookup<,>` for the whole process: a grouping that crosses from json.lite's code to orm.lite's is the same type and `is` tests agree | one private copy per assembly; the stack of three libraries and the application would hold three |
| Trimming, NativeAOT | normal library types, statically referenced generics, no reflection; the AOT analyzers run on it as errors; ILC compiles one copy | same, per copy; but each copy is analysed as user code and can be hidden from the library's own AOT gates |
| Reference in the user project | arrives transitively with the `Neemle.LinqLite` package, as `Neemle.JsonLite` and `Neemle.OrmLite` carry their Runtime in `lib/net10.0` (orm.lite's own comment: one referenced library, so every assembly shares one copy) | none needed |
| Tests and coverage | tested once as a library, with its own coverage; the corpus exercises it end to end | tested only through the generated text |
| Clashes | none: full names under `Neemle.LinqLite`; no `UserDeclares` check against a user type of the same name | the planner must detect a user type with the same name and decline |
| Versioning | a public ABI that needs the append-only rule of 16.4 | none, the text travels with the generator version |
| Cross-assembly inlining | a small hot call into Runtime may not inline under ReadyToRun (separate version bubble) | always local | 

The costs are an ABI to maintain and a package reference. The first is handled by 16.4 and by rule 5 of 15.2 (hot helpers are emitted,
Runtime holds data structures); the second is no cost here because every consumer is a package of the same stack that already
depends on this one. The one thing that needs measuring, and is measured in PR 1's benchmark rows, is the ReadyToRun case; NativeAOT
and JIT inline across assemblies. No "embedded copy" mode is offered, so there is one shape to test. The rewrite tool adds the
Runtime assembly to the references of its trial compilation, as it does for the other references.
