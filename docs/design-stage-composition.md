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
| `src/Roslyn` | `Neemle.LinqLite.Roslyn` | `PlanReader` (syntax + semantic model -> `QueryPlan`), `SourceClassifier`, `OperandPolicy` (today's `PureOperand`/`LazyOperand`), `LambdaSlots` + `LambdaInliner`, pre-passes for nested terminals and runtime dispatch | `net10.0` | Core, the Roslyn of the pinned SDK by `HintPath`, as `Linq.Lite.Build.csproj` does today (16.3) |
| `src/Emit` | `Neemle.LinqLite.Emit` | `LinqLiteEmitter` (the versioned contract, section 16), `ComposerLowering` (`Program` -> Composer nodes), `NameAllocator`, `LabelAllocator`, `RuntimeCatalog` (support kind -> Runtime type reference) | `net10.0` | Core, Neemle.CSharpComposer 0.7.1 |
| `src/Runtime` | `Neemle.LinqLite` | the support types the emitted code uses (section 17.3) | `net10.0`, AOT analyzers on | nothing |
| `src/Tool` | `Neemle.LinqLite.Tool` | the rewrite host (today's `Linq.Lite.Build` exe): `Program`, `RewriteEngine`, `RewriteCommand`, report writers, `Audit`, the deferred planner (unchanged) | `net10.0` | all of the above |
| `src/Package` | | the NuGet package `Neemle.LinqLite` (layout in section 16.2) | `net10.0` | Emit, Roslyn, Runtime (as project references that are packed, not referenced) |
| `tests/Core.Tests` | | unit tests of the plan, the rules and the interpreter (no Roslyn, no compilation) | `net10.0` | Core |
| `tests/Runtime.Tests` | `Neemle.LinqLite.Runtime.Tests` | unit tests of every public Runtime type as a library, with no plan, no Roslyn and no Composer (below) | `net10.0` | Runtime |
| `tests/Roslyn.Tests` | `Neemle.LinqLite.Roslyn.Tests` | tests of the front on small compilations (`PredicateFacts`, `SourceClassifier`, `OperandPolicy`, `PlanReader`); created in PR 1c, the first PR with a front to test | `net10.0` | Core, Roslyn |
| `tests/Emit.Tests` | | lowering property tests: render and re-parse with Composer, no Roslyn | `net10.0` | Core, Emit |

**Where the Runtime tests live.** In `tests/Runtime.Tests`, one test class per public Runtime type, referencing only the Runtime
assembly. **PR 1a creates the project** with the others, with one real test from the start (so that the `unit` verdict, which refuses
a project that runs no test, has something to count): the Runtime assembly holds no banned reflection reference and no `System.Linq`
reference, checked with the same scan as the ReflectionGate. Each Runtime type then arrives with its tests in the PR that adds it:
`ArrayBuilder<T>` (B1) is a public struct `Neemle.LinqLite.ArrayBuilder<T>`, the port of today's `LinqLiteArrayBuilder`; it is used
as a local and never copied after the first `Add`, it does not implement `IDisposable` (so no emitted `using`), and `Dispose()` returns
the pooled buffer, which the emitted code calls after `ToArray()` as the BCL does (`Select.SpeedOpt.cs` `ToArrayNoPresizing` calls
`builder.Dispose()` after `ToArray()`, not in a `finally`). Its tests compare the result with `List<T>.ToArray()` over lengths around
every growth boundary and the empty case, and check that `Dispose` returns the buffer. The lookup, grouping, int table and set types
(B2 to B5) are tested the same way against the BCL's `Lookup`, `Grouping` and `HashSet<T>` behaviour (through public API only).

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

### 2.6 Nested sites (a terminal inside another query)

`TryRewrite` today rewrites a terminal nested inside another chain (`x.ToDictionary(...).OrderBy(...)`, a `ToArray()` as the source
of a join) as its own query: the inner site is planned with `id + 100000`, its replacement text is stored in `Overrides` for the
outer chain's source, the outer chain is planned over it, and the two helpers are concatenated. The same structure is kept, in the
front, with no global state:

- `PlanReader.Read(site)` returns a `PlanSet`: an ordered list of `PlanUnit`s, inner first. Each unit has a `SiteId` (the outer is the
  site; an inner is `SiteId.Nested(parent, ordinal)`, which replaces the `+ 100000` arithmetic and cannot collide).
- The outer unit's source is `ExpressionSource(CodeFragment call, ElementType, SourceClass)`, where the call is the inner unit's call
  expression (known only after the inner unit is compiled) and the class comes from the inner terminal's static result type: a
  `ToArray()` is an `ArraySource`, a `ToList()` a `ListSource`, a `ToDictionary` an opaque dictionary source. This is better than
  today, where the inner result is an opaque text.
- `SiteCompiler.CompileAll(PlanSet)` compiles the units in order, hands each unit the call text of the previous, and returns the helpers in
  order; the evidence records one entry per unit. A decline of an inner unit declines the set (the outer keeps the BCL call over the
  BCL inner), as today.
- `Overrides` (source text of a base already rewritten) disappears: it was this mechanism. The splits that `TrySplitBeforeOrdering`
  and `SplitOver` do by inserting `.ToArray()` into the syntax are `Buffer` parts of one plan and are not nested sites at all.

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

`SourceClass` facts live on the source record: `IsICollection`, `IsIList`, `ExactTypeDecides` (the `TryGetSpan`
rung of `Enumerable.cs` branches on the exact run-time type; see 3.4 for what the generated code does instead, because it may
not call `GetType`),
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

**How forms rejoin, and when code is duplicated per form.** A node's form is a function of the form of its source (the table
`Construct: Form(source) -> Form(self)` is computed at plan time from the BCL branches; only the discriminator values are run-time
facts). `EmptyArray` is absorbing for `Where`, `Select`, `Skip`, `Take`, `Reverse` and the ordering and set operators (their
`IsEmptyArray` or array branch returns `[]` again); it is not for `Concat` (returns the other operand), `Append`/`Prepend`,
`DefaultIfEmpty`, `Union`, `Zip` and `Chunk`, which build a new node over `[]`. Two cases follow.
- **Answers** (`GetCount`, `TryGetLast`, ...) are local functions that switch on the node's own discriminator and call the source's
  ladder, which switches on the source's: the number of arms is the sum over the nodes of their forms (each at most a handful, from
  named BCL lines), never the product, because a node's form is fixed by its source's form. This is what makes `Where`, `Concat`
  and `Select` with three run-time facts three small switches and not a tree of eight terminals. `WindowConcatTerminals` forks the
  whole terminal on `__pempty` because it has no per-node functions; the model does not.
- **Streams** are different: a form that changes the producer changes the loop. `EmptyArray` is the empty producer (no loop at
  all). `Concat`'s three forms (`Second`, `First`, `Concat2`) are three producers, and a chain with two form-changing nodes can have
  as many reachable producer shapes as the product of their distinct shapes. The loop is emitted once per distinct producer
  shape, and the code that follows it (the consumer, which holds the user's lambdas and is the only large part) is shared by the
  consumer rule of 3.3, so the duplicated code is the small producer, not the consumer. The plan reports `shapes = n` in its
  evidence and the instruction and size gates see a blow-up. If a chain has a number of shapes that makes the helper larger than a
  reasonable fraction of the BCL path, the site declines with `OutOfScope("producer shapes")`: this is the one decline in the design
  that is an engineering limit and not a BCL reason, so it needs the user's acceptance (open question 11) and a number chosen
  from the PR 3a/3b measurements, not from this document.

### 3.3 Form 3: `Program` and the `Producer` algebra

`Program` is a small typed statement language (about two dozen node kinds: `Local`, `Assign`, `If`, `Switch`,
`For`, `ForEach(source, item)`, `While`, `DoWhile`, `Return`, `Throw(kind, parameter)`, `Call(slot, args)`,
`LocalFunction`, `ReadCount(source)`, `ReadAt(source, index)`, `EqDefault`, `Default`, checked/unchecked
arithmetic, `CopyTo`, `SetCountAndGetSpan`, `NewArray`, `NewList`, and the closed vector set `VecLoad`, `VecBroadcast`, `VecConstant` (zero, all bits set), `VecInfo` (hardware accelerated, width), `VecUnary`, `VecBinary` (arithmetic, bit operators and the per-lane comparisons that give a mask), `VecShift`, `VecSelect`, `VecEqualsAll`, `VecSum` used only by the vector elision, 3.6; as built in PR 2). The ported BCL methods are builders of this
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

Consumer sharing rule (a candidate, to be confirmed by a measurement before it becomes the rule). A producer with several yield points
(a `Phases` whose parts own loops, a `Level` inside a `Phases`, the several producer shapes of 3.2.1) needs its consumer at each of
them. There are three shapes, and **the rule is whichever the measured example below favours**; until it exists, the rule is
today's emission:

1. **State machine** (today's `MidRunHeader`): one loop over a phase counter that presents one merged item at one program point; the
   consumer exists once, inline. Possible only when every part is a flat enumeration (no nested `Level` that must keep its loop
   position). This is the default for `Phases` of flat parts.
2. **Inline duplicate**: the consumer text emitted at each yield point. Chosen only for a tiny consumer (one statement, no lambda call:
   `count++`, an add to a builder, a return of the first item).
3. **Local function** `bool __sink(T item)` (`AggressiveInlining`, a struct closure over the captured locals, returns false for
   `Stop`/`Done`) called from each yield point. The candidate for producers with nested `Level`s, where a state machine cannot keep
   the loop positions and a large consumer must not be duplicated.

The instruction gate has already failed once on a closure-shaped change (the chunk count, 66322 instructions against 16030 for the
plain build), so the local function is not assumed to cost nothing. PR 3a, which introduces `Phases`, carries a hosted benchmark
example per shape (a Concat or Append run with a lambda-heavy consumer over a flat producer, and one over a join-like nested
producer when PR 8b arrives: the nested case is measured in 8b before 8b is accepted), compares callgrind `Ir` and allocation
against the old emission and plain LINQ, and records the choice. The fallback shape if the local function loses is shape 2 for tiny
consumers and a `goto`-based join point after the item is computed (the producers jump to one consumer label; legal when the
consumer does not need the loop's scope) for the rest; if neither is acceptable the nested-producer `Phases` stays on the BCL with a
`OutOfScope` reason until a shape is chosen.

**Measured (PR 3a-3, hosted benchmark job, NativeAOT linux-musl-x64, Intel Xeon 6975P-C, run 48196197015; the rows are in `docs/benchmarks.md`).** One query, `data.Prepend(5).Prepend(6).Append(7).Count(x => ...)` over a 1000-element `int[]` with an inlined lambda-heavy predicate; callgrind `Ir` per operation (deterministic) and exact bytes per operation:

| shape | Ir/op | bytes/op | ns/op (indicative) |
|---|---|---|---|
| plain System.Linq (the plain build of the compiled row) | 120380 | 408 | 11539 |
| 1. state machine, the array taken through its enumerator (what the typed pipeline emits today; the compiled row) | 68247 | 32 | 5886 |
| 1. state machine, the array read by index (what the old planner emitted) | 32862 | 0 | 1485 |
| 2. inline duplicate, the array read by index | 21799 | 0 | 1018 |
| 3. local function sink, the array read by index | 21800 | 0 | 1010 |

What the numbers say, and the choice recorded:

- **The local function costs nothing here.** Shape 3 and shape 2 execute the same instructions (21800 against 21799: the sink is inlined and the closure is a struct that lives in registers), 34% fewer than the state machine over the same parts with the same array access (32862). The phase counter, the part dispatch and the re-test of the phase on every item are the cost of shape 1; the consumer exists once in shape 3, so there is no duplicated text to grow with the consumer.
- **Choice: for a producer whose parts are flat enumerations, a fused terminal's consumer is a local function sink (shape 3), called from the loop of each part; the state machine is no longer the default for `Phases`.** Shape 2 (the text at each yield point) is kept for a tiny consumer only, as above: it has no instruction advantage over shape 3. The fallback shapes of this section (a `goto` join point, leaving the nested producer on the BCL) are not needed for flat parts.
- **A second finding, independent of the shape: the array is taken through `IEnumerable<T>.GetEnumerator` (an interface call per `MoveNext` and per `Current`, and a 32-byte enumerator).** That is 68247 Ir/op and 32 bytes against 32862 and 0 for the same state machine reading the array by index: the typed pipeline is 1.76x better than plain LINQ on this query and 2.1x worse than the old emission. For an array source the two are indistinguishable (an array logs nothing, and a `T[]` cannot be subclassed), so the typed pipeline may read an array leaf of `Phases` by index; a `List<T>` stays on its enumerator until its subclasses are told apart (a subclass may reimplement the interface), a sequence of unknown class stays on the enumerator.
- Both are done in PR 3a-4 (`SinkFold`): a `Phases` of flat parts is one loop per part, in the order of `AppendPrepend.MoveNext` (the prepended values, the source, the appended values), with the consumer once as a local function `bool Sink(T item)` (`AggressiveInlining`, over the locals declared before it). An edge of the consumer's steps (a dropped item) is `return true`; a return of the helper from the consumer (Any, First, Contains, ...) keeps its value in a local and ends the enumeration, the helper returning it after the loops. An array of a static array type is read by index, with the index moved by a statement of its own after the read (`source[index++]` makes the JIT keep both indexes, which the instruction gate caught on this PR); a `List<T>`, a sequence, a source of unknown class and an `IEnumerable<T>` that holds an array keep the interface enumerator, taken when the part starts and disposed when it ends. The second disposal exists only on exhaustion of a part: when the source has no more items and the disposal at the end of its loop throws, the finally block calls `Dispose` again, as `AppendPrepend.Dispose` does for an enumerator it has not yet forgotten. A part that is left before its end (the consumer stops, the source or a lambda throws) is disposed once; the committed test of that is the corpus row `app-stuck-first-log-4_3` of `AppendPrependStreamsDisposalThrows` (`tests/CompilerIntegration/Corpus/terminals/append-prepend-streams.cs`): a `First` that stops at the first item of a source whose `Dispose` throws logs one disposal. System.Linq disposes an exhausted source once in two cases: the direct `ToArray` (`LazyToArray` adds the source with a foreach of its own), which the sink writes with one call, and `Any()` over an Append of a Where over the source (also with a further Where or Select; `TryGetFirst` of that iterator has a foreach of its own), where the sink still calls twice, a known difference tracked in LINQ-109. The state machine of `FoldPhases` stays for what a sink does not say: `DefaultIfEmpty` (its enumerator is left open until the next `MoveNext`), a Take bound, the index of `ElementAt`, and steps between a part of values and the consumer; its array is read by index as well. The line between the sink and a duplicated consumer is not drawn in the pipeline: the two execute the same instructions (measured), so the consumer is never duplicated; duplicating it would only be considered for a consumer of one statement with no call if the code size of a call per part ever mattered. The nested-producer case that 8b brings is measured in 8b, as this section says. The benchmark row `append-prepend-count` is declared `// tracks shape-local-function`: the instruction gate holds the library build of the compiled row to the hand-written row of the shape the design chose, with the tolerance it uses against plain LINQ.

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

**The `TryGetSpan` rung without `GetType`.** `Enumerable.TryGetSpan` tests `source.GetType() == typeof(T[])` and
`source.GetType() == typeof(List<T>)` and takes a span path, otherwise the enumerator path. The ReflectionGate of
`eng/scripts/Verify.cs` bans `System.Object::GetType` in an assembly (`Banned`) and the call `GetType(` in rewritten
sources (`ScanSource`); `typeof(...)` alone is not banned. So generated code never calls `GetType()`. (The `Fill` of
`QueryPlanner.ListPartition.cs` on `main` emits `__plist.GetType() == typeof(List<T>)` for `ToArray` and `ToList` over a window
that has no projection; the DEV confirmed 26 helpers of BatchA1 contain `GetType(`. The gate did not see it because it scans only the
`*.rewritten.cs` files, never the helper source that the host compiles in memory (`Program.cs`, and the shard run of `Verify.cs`).
This is tracked as a bug; PR G below heals the gate and the emission.) The rung is compiled per source class:

| Source class | Compiled form | Why it equals the BCL |
|---|---|---|
| `T[]` (rank 1, any `T`) | an index loop; no type test | the span path and the array enumerator path call the same user code in the same order and have no other effect. A covariant array (`string[]` held as `object[]`) is read by index without error; the BCL's exact test exists only because a `Span<T>` over a covariant array throws, and no span is made |
| `List<T>` and the loop runs no user code (a copy, `Fill`, `CopyTo`) | the span copy (`CollectionsMarshal.AsSpan`) only when the front knows the object is exactly a `List<T>` (a local or field assigned once from `new List<T>`, a collection expression or `ToList()` in the same member, or a sealed user type); otherwise the copy through the `IList<T>` indexer | for an exact `List<T>` the two copies are equal (no user code runs); for a subclass that re-implements `IList<T>` only the indexer copy is the BCL's behaviour, and nothing but `GetType` tells the cases apart, so the span is used only where the type is known by construction. The indexer copy costs an interface call per element; the dry run (15.5) shows how often it is taken |
| `List<T>` and user code runs in the loop (a predicate, a comparer, `Equals` of a user type) | the enumerator loop (`foreach` over the `List<T>`, version check kept) only when the front proves the user code cannot change the list (`PureLambda`-style facts); otherwise **declined** | the span path never checks the version and the enumerator path does; they differ exactly when the callback mutates the list, and which one the BCL takes depends on the exact type, which cannot be asked without `GetType` |
| anything else | the `IEnumerable<T>` enumerator loop (F1 applies) | the BCL takes the enumerator path for every type that is not exactly `T[]` or `List<T>` |

The helpers of the new pipeline contain no `GetType` at all, and the corpus keeps rows for `List<T>` subclasses, `T[]` held as a
covariant array and a re-implemented `IList<T>` so that the rung is exercised in PR 2 (the terminals with a span rung), PR 4 (the
window copies of `IListSkipTakeIterator.Fill`, `TakeLast`) and PR 5 (`Range`/`Repeat` `CopyTo`, `ToList`). The third row is the fallback F4 of section 12, with the BCL reason `Enumerable.TryGetSpan` and the repository reason that the
exact-type test is not expressible under the ReflectionGate. The dry run (15.5) measures how many sites in the consumers it costs.

### 3.5 Elisions: what the old planner does beyond the BCL

Several current paths are faster than the BCL and are kept: array read by index instead of an enumerator, the
vector predicate over an `int[]` (`QueryPlanner.Vector.cs`), the int table for joins, `GroupBy(key).Count()` through
a key set, the packed `(key << 32) | index` sort of an int key, int-set unions, Chunk counts that skip the chunk
arrays. Each becomes an `Elision` in the rules file of its operator: a rewrite of the `Program` with a precondition
(the front's `Pure`/`Unobservable` facts) and a mandatory justification string naming what is unobservable (an
allocation, an enumerator of an array, a hash table the BCL would also build). Elisions are listed in the evidence
(`elisions: [...]`), and every elision is covered by the interpreter test of section 11.2 that runs the program
with and without it on traced lambdas and requires the same trace (for a predicate that is a pure expression, the vector elision of 3.6, the
trace is the answer and the coverage of the elements; 3.6 says what is compared). An elision that changes a lambda call, an
enumerator, an exception or a captured-variable state is not allowed; that is the same rule the corpus enforces.

### 3.6 The vector predicate fact and the vector elision

The vector elision of `QueryPlanner.Vector.cs` reads the Roslyn tree of the predicate, which Core cannot do (a lambda crosses into Core as an
opaque `CodeFragment`). So the Roslyn front hands Core a **structured predicate fact**, a small typed expression tree, attached to the
`LambdaSlot` of the predicate, and the elision is a Core rule over that fact.

**Shape (Core, `Neemle.LinqLite.Core.Plan`, public records, part of the contract):**

```csharp
public sealed record IntPredicate(BoolExpr Body, ImmutableArray<SlotId> Captures);   // the fact; Captures are int values read once at the call

public abstract record IntExpr;
public sealed record IntElement : IntExpr;                                  // the lambda parameter, the array element
public sealed record IntConstant(int Value) : IntExpr;                       // a literal or a folded constant expression (int.MaxValue, a const)
public sealed record IntCapture(int Index) : IntExpr;                        // Captures[Index]: a non-const local or parameter of type int, no ref
public sealed record IntUnary(IntUnaryOp Op, IntExpr Operand) : IntExpr;     // Negate, Complement   ( -x  ~x )
public sealed record IntBinary(IntBinaryOp Op, IntExpr Left, IntExpr Right) : IntExpr;  // Add Subtract Multiply And Or Xor   ( + - * & | ^ )
public sealed record IntShift(ShiftOp Op, IntExpr Operand, int Count) : IntExpr;        // ShiftLeft, ShiftRight; Count is a literal 0..31
public sealed record IntSelect(BoolExpr Condition, IntExpr WhenTrue, IntExpr WhenFalse) : IntExpr;   // c ? a : b with int results

public abstract record BoolExpr;
public sealed record BoolNot(BoolExpr Operand) : BoolExpr;                   // !
public sealed record BoolCompare(CompareOp Op, IntExpr Left, IntExpr Right) : BoolExpr;   // < > <= >= == !=
public sealed record BoolBinary(BoolOp Op, BoolExpr Left, BoolExpr Right) : BoolExpr;     // And (&& and &), Or (|| and |)
```

There is no node for a call, a division or remainder, `checked` arithmetic, a conversion, a member read, a user operator, a bool literal
or an `==` of two bools: a lambda that needs one has no fact. The element type of the array is `int` and every node is `int`- or
`bool`-typed, which the record types enforce.

**Who builds it.** `Neemle.LinqLite.Roslyn.PredicateFacts` (PR 1c), the successor of `VectorExpression` and `PredicateLambda`: it takes the
`LambdaExpressionSyntax` and the semantic model and returns an `IntPredicate` or a `NotApplied(reason)`. It accepts only a one-parameter lambda
with an expression body, not async, with an implicitly typed parameter (as today); it requires every sub-expression to have type `int` or
`bool` and every operator to bind to the built-in operator (`MethodKind.BuiltinOperator`, so a user-defined `operator +` is refused); it folds
an `int` constant expression that is not a literal into `IntConstant`; it turns an identifier into `IntElement` when it is the lambda
parameter, into `IntCapture` when it is a non-const local or parameter of type `int` without `ref`, `out` or `in`, and refuses anything else;
shifts need a literal count from 0 to 31; and the body must mention the parameter at least once (a predicate that is a constant is not worth a
vector loop). The captured values are listed once each by name, in first-use order, as the helper already passes them (after every other
argument, the rule of `LambdaInliner`). An embedding generator builds the same record with `PlanBuilder` from its own model.

**How a lambda that does not fit is declined.** Not applying the elision is not a decline of the site: the site is compiled by the ordinary
ladders (an inlined lambda over the array, the BCL's own scalar form), which is what the BCL does anyway for a predicate terminal over an array
(`Count.cs`, `AnyAll.cs`, `First.cs`: a span or enumerator loop calling the predicate per element). `PredicateFacts` returns
`NotApplied(reason)` and the evidence records `elisions: vector not applied (<reason>)`, with the reason in the front's own words (a call,
a division, a non-int node, a ref capture, ...). The BCL reference that makes this safe is the one of the baseline loop, not a fallback: the
elision is optional by construction, so nothing here can make a site a fallback. A *wrong* fact (an impure predicate described as pure) is
the only danger; the front test of "negative control" below covers it.

**Preconditions that carry over unchanged**, now checked in the Core rule `VectorPredicateElision` from the plan, not from syntax:
1. the source is a rank-1 `int[]` (an `ArraySource` whose `ElementType` is `int`);
2. the terminal is `Count`, `Any`, `All`, `First` or `FirstOrDefault` (not `LongCount`; `FirstOrDefault` without a default value);
3. exactly one predicate: either the terminal carries it and the plan has no operators, or the plan is one `WhereOp` followed by a
   parameterless terminal that is not `All` (`Where(p).Count()`, `Where(p).Any()`, `Where(p).First()`, `Where(p).FirstOrDefault()`);
4. the arithmetic is unchecked: `PlanContext.Checked` is false, which the front sets from the project's `CheckForOverflowUnderflow` and
   from any enclosing `checked`/`unchecked` expression or statement of the call site;
5. the machine has hardware vectors and the array is at least one vector long, tested **at run time** in the helper
   (`Vector.IsHardwareAccelerated && n >= Vector<int>.Count`); otherwise the scalar loop runs.

**The five terminal shapes** (what the lowering emits; `W = Vector<int>.Count`, `mask` the lane mask of the predicate, `x` the scalar element):

| Terminal | Vector loop (while `i <= n - W`) | After it |
|---|---|---|
| `Count` | `acc -= mask` (a true lane is -1); then `count = Vector.Sum(acc)` | scalar loop from `i`: `if (p(x)) count++`; return `count` |
| `Any` | `if (!Vector.EqualsAll(mask, Zero)) return true` | scalar loop from `i`: `if (p(x)) return true`; return `false` |
| `All` | `if (!Vector.EqualsAll(mask, AllBitsSet)) break` | scalar loop from `i`: `if (!p(x)) return false`; return `true` |
| `First` | `if (!Vector.EqualsAll(mask, Zero)) break` (finds the block of the first match) | scalar loop from `i` (the start of that block): `if (p(x)) return x`; else throw `InvalidOperationException` ("no matching element" for the terminal form, "no elements" after a `Where`) |
| `FirstOrDefault` | as `First` | as `First`, but `return default` |

The scalar tail loop uses the **same expression** as the vector code (the front's one tree is printed twice, by the `Program` builder:
as scalar nodes and as `Vec*` nodes), so the elements that do not fill a vector, and a machine without vectors, compute the same
function. Captured ints and literal constants are broadcast once before the loop (`VecBroadcast`).

**Why it is unobservable.** The predicate has no call, no division, no checked arithmetic and no write, so it cannot throw, has no effect and
returns the same value for an element however many lanes are computed together; unchecked `+ - *` wrap the same way per lane and per scalar.
`&&` and `||` become non-short-circuit `&` and `|`, which differs from the scalar form only if the right operand has an effect or throws, and
it has neither. The BCL calls the predicate once per element up to the answer; the vector code calls nothing, which no caller can see because
the predicate is pure. `Count` reads all elements in both; `Any`, `All` and `First` may evaluate lanes past the answer inside the last block,
which is pure and unobservable.

**Tests (Core, no Roslyn, no compilation).**
- *Trace and answer test.* A generated set of `IntPredicate` trees (every node kind, `int.MinValue`, `int.MaxValue`, shifts 0 and 31, captures at
  the extremes) is evaluated by the interpreter in two ways: as the scalar `Program` that calls the slot per element with a traced lambda
  (compiled from the same tree in the test as a delegate, with a call counter), and as the vector `Program` with the interpreter's
  `Vector<int>.Count` set to each of 1 (no vector), 4, 8 and 16. The answers must equal `System.Linq`'s over the same arrays, and the
  interpreter records the set of elements each form evaluated: the vector form must cover every element of the prefix the answer needs, exactly once
  by a lane or by the tail, and the scalar form's lambda trace must be the BCL's (one call per element, in order, up to the answer). Lengths
  0, 1, `W - 1`, `W`, `W + 1`, `2W + 3`.
- *Negative control.* The front test (`tests/Roslyn.Tests`, with Roslyn) feeds lambdas that contain a call, an increment, an assignment,
  a division, `checked`, a user-defined operator, a conversion and a `ref` capture and requires `NotApplied`; with a traced impure lambda the
  ordinary path must produce the BCL's call trace, which is the proof that an impure predicate never reaches the elision.
- *Precondition test.* Each of the five preconditions is flipped alone (a `long[]`, `LongCount`, two `Where`s, `Checked`, a lambda with a
  block body) and the rule must not fire.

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
| TakeWhile, SkipWhile, SkipLast | Take.cs, Skip.cs (compiler iterators) | | none | `Pipe` / `Buffer` + `Tail` |
| TakeLast | Take.cs `TakeRangeFromEndIterator` (a compiler iterator; TakeLast.cs does not exist in v10.0.0) | the empty-array form for a count of zero or less | none | `Buffer(queue)` + `Tail`, or the countable-source form; registered with Skip/Take in PR 4 |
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

**Type parameters, constraints and anonymous types.** Today a helper is `Query<id><generic>(...) <constraints>` with the type parameters
of the enclosing method (`where T : notnull | class | struct | new() | a type`) and with each anonymous type of the chain turned into
a synthetic class type parameter `__LinqLiteAnon<n>` (`where ... : class`), gated by `UsableType` (no ref structs, `dynamic`, errors,
private or protected types) and by `PlainType`/`ContainsTypeParameter` for the special forms. In the model:
- the front collects them (today's `AddTypeParameters`, `TypeConstraints`) into `QueryPlan.TypeParameters` (name, constraint
  fragments) and maps every anonymous type to a synthetic parameter; element types in the plan refer to them by `ElementType.Parameter(name)`;
- the helper form builds the `CsMethod` with Composer's `MethodBuilder.Generic(name, constraints)` and the same parameter order; the call
  site passes no type arguments (inference from the arguments, as today);
- `UsableType` and `PlainType` are admission checks of the front (`OutOfScope("type not usable from the helper")`), not rules of Core;
- the inline form has no type parameters: the host method's scope already names the types, and the embedding generator passes them
  as `ElementType`s. A type it cannot name is its own decision to decline.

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

### 8.7 Cost: measured and bounded

Composer renders, formats and validates the whole document, which is more work than concatenating strings, and no comparison exists
yet; this document does not claim one. The product path is lower, render, write text: the re-parse with Composer happens in the tests
only; the one Roslyn parse of the replacement expression (8.6) is the one that exists today. How the cost is found and bounded:
- PR 1b builds the trivial site both ways and prints, on hosted CI, the time and allocation of lowering plus render per helper against
  the old string emission for the same site (a measurement in the PR description, not a gate); the rewrite host prints one aggregate
  `EMIT-COST` line per run (sites, seconds) next to the existing `PHASE` lines, from the composition root so Core stays clock-free.
- The rewrite host (`RewriteEngine`) plans a site that holds no rewritten site on its own node and the semantic model of the tree as it was read, and tries the replacement on a compilation of the rewritten tree (3a-2b, 3a-2c; `HOST-COST` names the parts). The planner and the inliner
  ask the model things about the site and its member (types, symbols, whether a captured variable is written or passed by reference by any nested function); the replacements of other sites do not change those answers, because a replacement has the type of what it replaces
  and a captured variable it takes is passed by value or stays in a lambda that was kept (a lambda that writes a capture is never inlined). A call of a helper does not bind in the model (the helpers are not in that compilation), and an argument that does not bind counts as passed by
  reference: planning on the rewritten tree made an earlier rewritten call a "write" and kept the delegate of every later site that reads the same variable. The corpus row `earlier-read-*` of `CorpusCapture` fails on that.
- Each family PR is accepted against the `PHASE` durations of the shard jobs relative to the previous main run (the timeouts in
  `Workflow.cs` and `ci.yml` stay as they are; a PR that needs a higher timeout is a finding to resolve first).
- Levers, in this order, if the numbers ask for them: render all helpers of one rewrite run into one `CsDocument` (one format pass);
  keep the validator on in corpus and test runs and let the product build treat a validator refusal as `OutOfScope` for that site
  (`RenderOptions.Validate = false` skips only the meaning guard, so it is a weak lever); cache the lowering of identical plans (the
  plan is a value, so identical sites produce identical helpers).
- Line numbers: Composer formats only the helper document `LinqLiteGenerated.rewritten.cs`, which has its own document name and no `#line`
  mapping; the consumer sources keep their text and their `#line 1 "<original>"` header, and only the replaced call expressions change,
  as today. So reformatting moves no line number a user can see in their own file.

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

### 10.1 Rules for every PR

- **Single writer.** One DEV lane makes every edit to `QueryPlanner*.cs` and merges every PR of the chain; the other lanes write
  disjoint files on their own branches (section 10.4) and never touch the old planner. Other streams finish their in-flight
  PRs and pause planner work until the chain lands; a new BCL pair requested during the freeze is a backlog item that the stage
  model will derive, never a new `*Terminals.cs`.
- **Routing.** The new pipeline runs beside the old planner. One dispatch line in `TryRewriteCore` asks `SiteCompiler`; a site is
  routed to it only when every operator and the terminal of its chain are registered in Core (a registry lookup over the plan, not
  a pair table), otherwise the old code runs unchanged. The line sits **after the old elision entry points that have not moved
  yet**: today `TryVectorPredicate` and `TryChunkCount` run before the pair terminals, and a dispatch placed in front of them would
  take `Where(p).Count()` over an `int[]` and lose the vector elision. So the line is placed directly after those calls; the PR that
  moves an elision (2 for the vector rule, 7c for the chunk count) deletes the old call and the line moves up to where it was. The
  The dispatch line also sits **below the two Reverse blocks** at the top of `TryRewriteCore` (the `Reverse().First()` -> `Last()` and
  `Reverse().Select(...).First()` rewrites), which change the local `steps` and `terminal`. The plan reader therefore **reads the
  original syntax and the semantic model of `root` only, never `steps`, `terminal`, `syntheticArguments` or any other local of
  `TryRewriteCore`**: before PR 6a a chain with `Reverse` is not registered, the new pipeline declines it, and the old code continues
  with its rewritten locals; from PR 6a the new pipeline handles `Reverse` from the syntax and the old blocks are deleted in the same PR
  (if they were still present they would run first and do nothing the new pipeline reads). The one old structure the reader does
  consult is the existing `SourceText`/`IsOverridden` pair for a node already rewritten as a nested terminal (2.6), as an
  `ExpressionSource`; it is the old planner's own function and disappears with it in PR 10. The
  pre-passes that run before `TryRewriteCore` (the shuffle and cast dispatch, `TryTakeBeyondElementAt`, `TrySplitBeforeOrdering`,
  the producer and nested-terminal handling) keep running first, so a chain they transform is never seen by the new pipeline in a
  half-rewritten state; each is deleted by the PR that registers what it handles.
- **Final code only.** A PR adds no adapter, shim or compatibility layer that a later PR deletes. The old planner changes only by
  deletion (and by moving a line, or pointing a moved helper at its new namespace). A `Runtime` type is added by the lane that owns
  it in the PR just before, or inside, the first family that uses it, and the old text copy of that type keeps serving the old paths
  until they are deleted.
- **When a `*Terminals` file may be deleted.** Only when every chain it can serve is registered, so that "Compiled stays Compiled"
  holds at every PR. The PR description lists the guard clauses of the file (operator kinds, source classes, terminals, type
  checks) and the registry rows and corpus rows that cover each; a file that serves several families loses arms in the PR of each
  family and is deleted in the last. Examples read from the code: `StageTerminals` accepts exactly `[Where|Select]` then one of
  `Append`/`Prepend` runs, `DefaultIfEmpty` or one `Concat`, then `Last`, `Contains`, `Any`, `ElementAt` or `Count`, over an array or
  `List<T>`, so its Append and Default arms go with PR 3a and the file with 3b-2 (Where and Select in front of a Concat); `WindowConcatTerminals` needs Skip/Take and
  Concat, so it goes with PR 4; `RangeTerminals` needs Skip/Take, so PR 5.
- **`QueryPlanner.ListPartition.cs` does not go in one PR.** It holds: the source taxonomy (`IsListType`, `IsUserSealedIList`,
  `IsIListClass`, ...) and `NonGenericOfType`, which the new front needs and which the Cast gate (`castIterator`, `parameters`)
  still calls: **moved to the Roslyn front in PR 1c** with the old callers rewired; `TryRewriteListPartition` and its terminals, with the `TakeLast` runs it handles (so `TakeLast` is registered in PR 4, not
  PR 9): **PR 4**; `PartitionWindow`, `MidRunHeader`, `MidRunHeaderGuarded`, `IsTripleZip` and the `midRun` block of `TryRewriteCore`,
  which serve the Append/Concat/Union/Zip/Chunk phase loop **and** the windows in front of it: deleted with the **last** of those
  families, **PR 7c**, which is also where the file disappears. `PartitionWindow` also feeds `WindowConcatTerminals` and the
  mid-run code, so PR 4 cannot delete it.
- **Each PR passes the full hosted CI on its head** (`lint`, `unit`, the four integration shards, `fixtures`, `strict-set`,
  `probe`, `measure`, `audit`, `integration-gate`, `production`, `security`, and the `benchmark` job). Locally only the fast changed
  slice runs through `linq-runner`.
- **Acceptance per PR:** the corpus rows of the family run Baseline against Soft with equal output and allocation not above plain;
  a site that was `Compiled` stays `Compiled` (11.4); the fallback count does not rise; the instruction gate holds; the notices for
  the ported BCL files are in the same PR; the ReflectionGate is clean over both the `*.rewritten.cs` files and the generated helper source (no emitted `GetType`, section 3.4).

### 10.2 The chain is strictly serial

The compiled-site comparison of 11.4 reads the published `corpus-status.md` of the previous PR, and that report is written only by
the `benchmark-publish` job of a push to `main` (after the gate, `production`, `security` and the NativeAOT proof). So PR n+1 cannot
be accepted before the main run of PR n has finished. With a hosted run of about 30 minutes (the DEV's observation, not a bound), one PR
costs roughly an hour of elapsed CI (its own run, merge, the main run), more with review. The sub-PRs below are therefore a strict
sequence; they are small so that each hour buys a reviewable, final step, not so that they can run in parallel. The shards use a
fraction of their time limits today (216 to 341 seconds of 25 minutes were reported); the chain must not push a job toward its limit
(section 8.7).

### 10.3 The PRs

Lane letters are the proposed writer of the code of that PR (section 10.4). A: Append/Concat/Union/Zip/Chunk/Skip/Take/Range/Reverse
families; C: SelectMany, joins, GroupBy, ordering; B: the Runtime types and the performance elisions.

| PR | Lands (final) | Deletes in the same PR | Needs | Lane |
|---|---|---|---|---|
| 0 | this document; the freeze decision on LINQ-100 | | | |
| G | gate-heal (10.3a): the ReflectionGate scans the generated helper source too, with a planted-violation control; the `Fill` emission and any other emitted `GetType(` fixed by the rule of 3.4 | | | B or C |
| 1a | `src/Core`, `src/Roslyn`, `src/Emit`, `src/Runtime`, `src/Package` project files, the test projects, the Composer dependency (pinned 0.7.1) with its notices entry, the dependency-direction test with its planted-violation control, `tests/Runtime.Tests` with its first test (2.1) | | LINQ-16 (a restore path and lockfile for packages; the tree is package-free today) | A |
| 1b | the `Program` language and its interpreter test, `ComposerLowering`, `NameAllocator`, `LabelAllocator`, `EmittedQuery`, the contract document `docs/emitter-api.md` and `ContractVersion` 1, the lowering property tests, one trivial site built by `PlanBuilder` in the tests; the measurements of 8.7 | | 1a | A |
| 1c | the Roslyn front: `PlanReader`, `SourceClassifier` (taxonomy and `NonGenericOfType` moved), `OperandPolicy` (`PureOperands.cs` moved), `LambdaSlots` + `LambdaInliner` moved, `PredicateFacts` (the structured predicate fact of 3.6, built from what `VectorExpression` checks today) and the Core fact types, `tests/Roslyn.Tests` with the negative controls of 3.6, nested sites (2.6), type parameters (8.1); a dry-run report field naming the BCL class chain of every site | `QueryPlanner.PureOperands.cs`; the moved taxonomy in `ListPartition.cs` | 1b | A |
| 1d | the ladders `Count`, `Any`, `First*`, `Last*`, `ElementAt*`, `Contains`, `ToArray`, `ToList`, `TryGetNonEnumeratedCount`; leaves array / `List<T>` / sealed user collection / opaque; `Where`, `Select`; the Runtime types they call; the evidence port; **the dispatch line, last** (placed after `TryVectorPredicate` and `TryChunkCount`) | the arms of the old shared loop that become unreachable for these chains, none of the `*Terminals` files | 1c | A (B: Runtime `ArrayBuilder`) |
| 2a | the vector elision (3.6: the Core rule, the vector nodes of the `Program` language and their lowering, the interpreter and trace tests), `All`, `&&` and `\|\|` in the predicate fact (landed, #81) | `QueryPlanner.Vector.cs`, `IntPredicatePrinter.cs`; the old call of `TryVectorPredicate` (the dispatch line moves up) | 1d | B (elision), A |
| 2b | `Sum`, `Average`, `Min`, `Max` over int, long, float, double and decimal (not nullable), plain and with a selector: the enumerator loops of Sum.cs, Average.cs, Min.cs, Max.cs, MaxMin.cs (a bare span stays the BCL call: its vectorized loops are not reproduced) | | 2a | A |
| 2c | the nullable forms of `Sum`, `Average`, `Min`, `Max` (plain and with a selector), `Single`, `SingleOrDefault` (plain, with a predicate, with the default value: Single.cs) | | 2b | A |
| 2d | `MinBy`, `MaxBy`, `Min`/`Max` of a generic type with a comparer, `Aggregate` (the two-parameter lambda slot) | | 2c | A |
| 2e | `ToHashSet` (plain, with a comparer), `ToDictionary` (key selector, key and element selector, each with a comparer; the pair forms are the `Dictionary` constructor and stay with the old planner), `SequenceEqual` on a source itself (after a stage it stays with the old planner); the corpus shard weight by file size | `SequenceEqualTerminal.cs` | 2d | A |
| 3a-1 | `Append`, `Prepend` as plan operators (`AppendPrepend1Iterator`, `AppendPrependN` merged as the BCL merges them), the `Phases` producer (the prepended values, the inner producer through an enumerator taken when it is first asked for and disposed when exhausted, the appended values: the state machine shape of 3.3 for flat parts), the terminals that read the iterator through its enumerator (Count, Any, All, First, Last and Single with a predicate, the numeric terminals, Aggregate, MinBy, MaxBy, Min, Max, ToHashSet); declined with the BCL file: the terminals the iterator answers by its own overrides (`GetCount`, `ToArray`, `ToList`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`: plain Count, Any, First, Last, ElementAt, Contains, ToArray, ToList, ToDictionary), a Select over it and one Append or Prepend over a sequence that holds another | none yet: every arm of `AppendTerminals`, `SelectAppendTerminals` and the Append and Prepend arms of `StageTerminals` and `SelectStageTerminals` still serves the declined chains (3a-2 and 3a-3 do not delete them either until every chain they serve is registered) | 2e | A |
| 3a-1b | the overrides of `AppendPrepend.SpeedOpt.cs` for `Count`, `Any`, `First`, `Last`, `ElementAt`, `Contains` over the iterator (the count of the sequence it wraps plus its values; a prepended value is the first item and an appended one the last without asking the sequence; the values tested before the sequence), keyed by what it wraps: a collection by its static type (interface `Count`, indexer and `Contains` of a List subclass seen), an iterator chain through its own ladders | none: the old arms still serve the chains listed for 3a-1c | 3a-1 | A |
| 3a-1c | the rest of the overrides: `ToArray` and `ToList` of the iterator (`LazyToArray` as the growth buffer over its stream, the exact size with `CopyTo` of a collection, the values around it; `ToList` with the cheap count as capacity, the one-value empty case, `SetCount` and the span writes of `AppendPrependN`), the capacity of `ToDictionary` (`GetCount(true)`), a `Select` over an Append or a Prepend (`IteratorSelectIterator`, which hands `GetCount(true)`, `TryGetFirst`, `TryGetLast` and `TryGetElementAt` to it; the empty array that a Where or a Select over an array makes is a collection with a count of zero), an Append over a select or a where over another Append (one loop over the parts of both, each with the steps between), and a wrapped source whose class the static type does not tell (the tests of public interfaces only: `ToArray`, `ToList` and `Contains` are written for it, the answers that need to know whether it is a private iterator are declined with the BCL file and left to the registry's derived table); then the deletion of what the new rules now serve | in `AppendTerminals`: the First, Last and ElementAt arms and every terminal over an array, a `List<T>` or a sealed `IList<T>` but LongCount; in `SelectAppendTerminals`: the array, `List<T>` and sealed `IList<T>` sources; in `StageTerminals`: the Append and Prepend arm. Still needed: `AppendTerminals` for `LongCount` (the plan reader has no LongCount yet) and for a sealed `ICollection<T>` that is no `IList<T>` (Count, Any, Contains, ToArray, ToList; the registry declines `UserSealedCollectionSource` until its family is derived), `SelectAppendTerminals` for the same sealed collection (every terminal) and for its `SelectView`, which `SelectStageTerminals` uses; `SelectStageTerminals` had no Append arm | 3a-1b | A |
| 3a-2 | `DefaultIfEmpty` with and without a value as a plan operator (`DefaultIfEmptyIterator`, the `OrDefault` producer in the phases: values, source, default item, each with its own steps and one phase counter), the empty-array forms (an array with items is returned as it is, so the operators after the leading calls run over the array, which the program tests at run time; an array with none is wrapped), the overrides of `DefaultIfEmpty.SpeedOpt.cs` (`GetCount`, `ToArray`, `ToList`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`; a Select over the iterator hands its questions to it), and `LongCount` in the plan reader (`Count.cs`: a checked long counter, no shortcut) | the arms of `DefaultTerminals` for an array, a `List<T>` and a sealed `IList<T>`; the DefaultIfEmpty arm of `StageTerminals`; the DefaultIfEmpty arms of `SelectStageTerminals` over a `List<T>` and a sealed `IList<T>`; the `LongCount` arm of `AppendTerminals` for the sources the plan registers. Still needed: `DefaultTerminals` and `SelectStageTerminals` for a sealed `ICollection<T>` that is no `IList<T>` (the registry declines `UserSealedCollectionSource`), the sealed-collection arm of `AppendTerminals` and `SelectAppendTerminals`, and the phase loops of `QueryPlanner.cs` for the chains the plan does not read yet (a DefaultIfEmpty before Skip, Take, Chunk, Concat, Union and the other operators) | 3a-1c | A |
| 3a-3 | the measured consumer-shape example of 3.3: a hosted benchmark example per shape (state machine, inline duplicate, local function) in the benchmark job (the demo family `append/prepend consumer shapes`, `linq-runner bench`), callgrind `Ir` and allocation against the old emission and plain LINQ, and the recorded choice (3.3: the local function sink for flat parts; arrays read by index in `Phases` is the next change) | | 3a-2 | A |
| 3a-4 | the recorded choice of 3.3 in `ProducerFold`: a `Phases` of flat parts (no `DefaultIfEmpty`, no Take bound, no `ElementAt` index) is folded as one loop per part with the consumer once as a local function (`SinkFunction`, `SinkReturn`, `CallSink`), and the array leaf of a `Phases` or a `DefaultIfEmpty` whose static type is `T[]` is read by index; the benchmark row `append-prepend-count` is held to its hand-written twin `shape-local-function` by the instruction gate (`// tracks`) | none: it changes how the existing Phases are lowered | 3a-3 | A |
| 3b | `Concat2`/`ConcatN` over arrays, `List<T>` and sealed `IList<T>` as first sequence and operands, with no other operator in the chain: the `IsEmptyArray` forms (a fold of the operands with locals, an array of the live operands only when two or more remain), the overrides of `Concat.SpeedOpt.cs` (`GetCount`, `ToArray`, `PreallocatingToArray`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`, `ConcatIterator.ToList`) for Count, Any, First, Last, ElementAt, Contains, ToArray and ToList, the terminal over the operand that `Concat` returns as it is, and `LongCount` as the enumerator walk of `ConcatIterator.MoveNext` (the enumerator is held until the next part replaces it: the part's `Dispose` that throws, or a next `GetEnumerator` that throws, leaves the old one to be disposed again; a part left early is disposed once); a derived `List<T>` is read through `IEnumerable<T>` like every part that is not an array; every later argument of the chain (a terminal argument, a later operand), and an operand that is not the first call's, move across the `Concat` call only when it is a lambda or a pure operand (`OperandPolicy`) that cannot throw or convert: no user-defined conversion, a cast only of `null` or an implicit one, and the static `Default` of `EqualityComparer<T>` and `Comparer<T>`; the operand of the first call may be any expression when every later argument qualifies; the old planner declines such a chain by the same test (`QueryPlanner.TryRewriteCore`), so the site stays on `System.Linq`, which also holds for a chain whose later arguments are constants, `nameof`, `typeof`, arithmetic or a `Take(Limit)` style expression after a `Concat`: a known limit of this row, equal to `System.Linq` and left to a follow-up | `ConcatTerminals`, `ConcatManyTerminals` | 3a-4 | A |
| 3b-2 | `Where` and `Select` in front of exactly one `Concat` (section 10.3b): the first operand is an iterator class (`ArrayWhereIterator`, `ListWhereIterator`, the two WhereSelect classes, `ArraySelectIterator`, `ListSelectIterator`, `IListSelectIterator`) that `Concat2Iterator` asks for its cheap count, `TryGetFirst`, `TryGetLast`, `Contains` or its enumerator; the `IsEmptyArray` forms of the lead and of the operand; every terminal row 3b registers; a Concat operand that is a cast of a pure expression is converted in the helper, at the point where the BCL evaluates it (10.3b, carry-in 2); the operand check of the front is one pass over the operand (carry-in 3) | `StageTerminals`; the `List<T>` and sealed `IList<T>` branches of the Concat arm of `SelectStageTerminals` | 3b | A |
| 3b-3 | the family of a sealed collection that is no `IList<T>` (`UserSealedCollectionSource`, `IEnumerableSelectIterator` over it), derived once for every registered operator, with a runtime that logs its members | what `AppendTerminals`, `SelectAppendTerminals`, `DefaultTerminals` and `SelectStageTerminals` still serve | 3b-2 | A |
| 4 | `Skip`, `Take`, `Take(Range)`, **`TakeLast`** (the whole `TakeRangeFromEndIterator` rule: the count of a countable source, the queue otherwise; `TryRewriteListPartition` and `PartitionWindow` handle `TakeLast` runs over arrays and lists, so it must be registered before they go), `IListSkipTake`, `IEnumerableSkipTake`, skip-take select, hooks on every registered node, the `Index` overloads of `ElementAt` | `WindowConcatTerminals`, `TryRewriteListPartition` and its terminals, the range and `ElementAt(Index)` blocks | 3b | A |
| 5 | `Range`, `Repeat`, `Empty`, `RangeSelect` | `RangeTerminals` | 4 | A |
| 6a | `Reverse` | `ReverseTerminals` and the two Reverse blocks of `TryRewriteCore` | 5 | A |
| 6b | `OrderBy`, `ThenBy`, `Order*`, `SkipTakeOrdered`, scan answers, the key-packing elision | the ordering blocks that become unreachable | 6a | C (B: elision) |
| 6c | `Distinct`, `DistinctBy`, `Except`, `Intersect` (+ `By`) with the set Runtime types | the set arms that become unreachable | 6b | A (B: set types) |
| 7a | `Union`, `UnionBy` | `UnionTerminals` | 6c | A |
| 7b | `Zip` | the Zip arms of the phase code | 7a | A |
| 7c | `Chunk` with its array and loop forms and the chunk-count elision (the `TryChunkCount` hook of #52) | `Counts`, `MidRunHeader*`, `IsTripleZip`, `PartitionWindow`, the `midRun` block, **`QueryPlanner.ListPartition.cs`**; the old call of `TryChunkCount` (the dispatch line moves up again) | 7b | A (B: elision) |
| 8a | `SelectMany` (the first `Level`) | the SelectMany arms | 7c | C |
| 8b | `Join`, `LeftJoin`, `RightJoin` (`Prepare`, `Level`, nesting, the int-table elision; Runtime `Lookup`, `IntTable`) and `ToLookup`, which returns the BCL's `Lookup` and so needs the Runtime `Lookup` and `Grouping` (declined by design with that reason until this row) | the join arms, `TryTakeBeyondElementAt` | 8a | C (B: Runtime types, elision) |
| 8c | `GroupJoin` | the GroupJoin arms | 8b | C |
| 8d | `GroupBy` and its forms after a join or a GroupBy; the key-bitmap elision of #65 (Runtime `Grouping`) | `TrySplitBeforeOrdering`, the group arms | 8c | C (B: elision, types) |
| 9 | `TakeWhile`, `SkipWhile`, `SkipLast`, `Cast`, `OfType` with `RuntimeDispatch`, `CountBy`, `AggregateBy`, `Shuffle` (it may split by family when its size asks for it) | `CastDispatch`, `KeyedProducerPlanner`, `Shuffle`, the Cast gate | 8d | A (C: CountBy, AggregateBy) |
| 10 | deletion only: what remains of `QueryPlanner.cs`; `TryRewrite` calls `SiteCompiler` and nothing else; notices sweep; documents of the old flow updated | the old planner | 9 | A |

The old shared loop in `TryRewriteCore` is one function whose arms for an operator are unreachable only when every operator that can
co-occur with it is registered. Its arms are deleted as they become unreachable and the last of them in PR 10; that is the single place
where old code outlives the PR that makes it redundant, and it is old code, not scaffolding written for the migration. Each PR is sized by
family, not by file: a family that is still too large splits by operator, never by half of an operator (a rules file with its ladders and
its tests lands whole).

### 10.3a Before the chain, and ahead of the families

**PR G (gate-heal), independent, before PR 1a; lane B or C writes it, the writer merges it.** It makes the ReflectionGate scan the helper
source that the host generates and compiles in memory (the host writes it as a file under the shard's output so that the existing
`*.rewritten.cs` scan, or an added scan of the helper file, covers it) with a planted-violation control, and it fixes the emission that
the healed gate then finds (the `Fill` of `ListPartition.cs`, and any other `GetType(` in the helpers of BatchA1) by the rule of 3.4. It is
a bug fix of old code, tracked as the new bug; it is the one edit of the old planner outside the writer's chain and is allowed
because it precedes the freeze. It adds nothing that a later PR deletes beyond what PR 4 removes with the old file anyway.

**Lane B branches land ahead of their consumers.** A late lane B branch would stall the serial chain, so each consumer PR starts only when
its B branch is *ready*: reviewed, its unit and trace tests green, run once on hosted CI as a draft PR, rebased on the current main. The
order, one branch per row, each a PR ahead of its consumer:

| B branch | Contents | Ready before |
|---|---|---|
| B1 | Runtime `ArrayBuilder`, the vector elision rules file | PR 1d (the array builder), PR 2 (the vector elision) |
| B2 | the key-packing elision for ordering; Runtime set types | PR 6b, PR 6c |
| B3 | the chunk-count elision; the int-set union elision | PR 7a, PR 7c |
| B4 | Runtime `Lookup`, `IntTable`; the join int-table elision | PR 8b |
| B5 | Runtime `Grouping`; the key-bitmap elision (#65) | PR 8d |

**PR 6b (ordering) has a pre-review step before it starts.** The ordering code is the most tangled part of the old loop (`bufferStart`,
`bufferCount`, `compositeKey`, `orderedScan`, `orderScanMulti`, `directOrderedFirst`, `directOrderedCount`, `tailSelects`,
`whereAfterOrdering`, `countAfterOrdering`, the buffer and prefix operation lists). Before the PR is opened, lane C writes a flag-to-rule
table (every old flag and branch of the ordering path mapped to a rule of `OrderedIterator`, `SkipTakeOrderedIterator`, a ladder rung or
an elision, or marked as a behaviour the BCL does not have and must go), and the TL reviews it against the code. It is recorded on
LINQ-100; the PR then implements the table and nothing outside it.

### 10.3b Row 3b-2: a Where or a Select in front of one Concat

Row 3b registers `Concat` as the first call of its unit. Row 3b-2 registers the chains in which `Where` and `Select`
calls come first: `a.Where(p).Concat(b).Last()`, `a.Select(f).Concat(b).Count()`,
`a.Where(p).Select(f).Concat(b).ToList()`.
The BCL builds `Concat2Iterator` with the iterator of those calls as `_first` (`Concat.cs` 33-35). That iterator is no
`ICollection<T>`, so every answer of the Concat asks it, through `Concat.SpeedOpt.cs`, its own cheap count or its own
`TryGetFirst`, `TryGetLast`, `Contains`, or its enumerator. The rule below ports those calls once, from the ladders the
single-iterator chains already have (`Ladders`, `IndexedAnswers`, `Streams`), and adds nothing per class.

**Scope (final code).**

- Chain: one or more `Where` and `Select` calls over the source (they merge into one BCL class by the Resolver), then
  exactly one `Concat`, then the terminal. The second operand is an array, a `List<T>` (or a class derived from it) or a
  sealed user `IList<T>`, as in row 3b. Terminals: `Count`, `LongCount`, `Any`, `First`, `FirstOrDefault`, `Last`,
  `LastOrDefault`, `ElementAt`, `ElementAtOrDefault`, `Contains` (no predicate, no comparer), `ToArray`, `ToList`.
- First-operand classes (decided by the static type of the source and the calls, no run-time class test):
  `ArrayWhereIterator`, `ListWhereIterator`, `ArrayWhereSelectIterator`, `ListWhereSelectIterator`,
  `ArraySelectIterator`, `ListSelectIterator`, and `IListSelectIterator` over a sealed user `IList<T>` that is no
  `List<T>`. A sealed class that derives from
  `List<T>` is a `ListSource` (`SourceClassifier.IsUserSealedIList` excludes `IsListType`) and gets
  `ListSelectIterator`,
  because `Select.cs` tests `List<T>` before `IList<T>`: its interface members are not called by the Select iterator.
- Declined with the BCL file (the old planner keeps the site, so no site is lost): two or more `Concat` calls behind an
  iterator (`ConcatNIterator` over a head that is no collection: `LazyToArray` asks `SegmentedArrayBuilder.AddRange`,
  which copies by span, by `CopyTo` or by enumeration according to the exact run-time type of each part and the builder
  state, which the static type does not fix); `Where` over a sealed user `IList<T>` (`IEnumerableWhereIterator`
  enumerates a user object; the phase loop of the old planner needs an array or `List<T>` source when a call comes
  before the Concat, so no old arm serves it and nothing is lost; it belongs to 3b-3); a `Where` after a `Select`
  (`IEnumerableWhereIterator` over an iterator); a source or operand that is an interface or a sealed collection that
  is no `IList<T>` (3b-3); `Append`, `Prepend`, `DefaultIfEmpty` beside the Concat; any operator behind the Concat
  (row 4 and later).
- The terminal keeps its place in `ConcatRules.Registered`: no new terminal.

**What the BCL does (v10.0.0 `System.Linq`, read, not recalled).**

1. Construction. `Where` and `Select` over a `T[]` of length 0 return `[]` (`Where.cs` 37, `Select.cs` 54); over a
   `List<T>` or an `IList<T>` they never do, and an array that has items gives an iterator even if the predicate
   rejects all of them. `Concat` checks `first` then `second` (13-21), returns `second` when `first` is an empty array
   and `first` when `second` is one (23-31). So the lead is the empty array exactly when its source is an array of
   length 0, and a run-time test of that length decides between three programs: the lead is dropped (the terminal
   runs on `second` as it is: `ConcatPlain`), `second` is dropped (the terminal runs on the iterator: the ladders of
   the chain without the Concat, as `Ladders.Split` does for `DefaultIfEmpty`), or `Concat2Iterator` answers. A lead
   that is empty wins over an empty `second`. The iterator is never `ConcatIterator<T>`, so `_hasOnlyCollections` is
   false (`Concat.cs` 72-75) and the answer is that of `Concat2Iterator`.
2. Null checks, in call order: the source (`Where`/`Select`: `source`), each lambda of those calls (`predicate`,
   `selector`), then `second`. The first operand of `Concat` is never null there, so the name `first` is used only
   when `Concat` is the first call (`SiteCompiler.FirstCheckName` already tests that).
3. The cheap count of the lead, `Enumerable.TryGetNonEnumeratedCount` (`Count.cs` 103-134) asks `GetCount(true)`:
   the Where classes and the WhereSelect classes answer -1 (`Where.SpeedOpt.cs` 173-181, 402-411); `ArraySelect`
   answers the array length and runs no selector (`Select.SpeedOpt.cs` 172-186); `ListSelect` and `IListSelect` answer
   `_source.Count` (428-444, 546-562), `List<T>.Count` and `ICollection<T>.Count`. A cheap count never runs a lambda.
4. Terminals over `Concat2Iterator` (`Concat.SpeedOpt.cs`):
   - `Count` (`GetCount(false)`, 13-37): `first = lead.TryGetNonEnumeratedCount`, else `lead.Count()` (a walk of the
     array or of a span of the list, never the list enumerator, with the predicates, and for WhereSelect the selector of
     each kept item); then `second.Count`; `checked` sum.
     A Select lead runs no selector at all (`a.Select(f).Count()` runs f for every item, `a.Select(f).Concat(b).Count()`
     does not).
   - `Any` (`AnyAll.cs` 11-32 with `GetCount(true)`): the cheap counts of both, `checked` sum, `!= 0`; with no cheap
     lead count the answer is -1 before `second.Count` is read, then `TryGetFirst`.
   - `First` (130-139): `lead.TryGetFirst`, then `second.TryGetFirst` (an `IList`: `Count > 0` then `[0]`).
   - `Last` (141-150): `second.TryGetLast` first (an `IList`: `Count`, then `[Count - 1]`), then `lead.TryGetLast`
     (Where: from the end of the array or list span; Select: the selector of the last item only).
   - `ElementAt` (93-128): a negative index finds nothing; for the lead, a cheap count `c`: `index < c` gives
     `lead.ElementAt(index)` (one selector call), else `index -= c`; no cheap count: the lead is ENUMERATED
     (`GetEnumerator`, `MoveNext`, disposed on return), which for `ListWhere` is the `List<T>` struct enumerator
     with its version check, not the span of `TryGetElementAt`; then the same for `second` (always cheap).
   - `Contains` (152-154): `lead.Contains(value)` then `second.Contains(value)`.
   - `ToArray` (39-91, the branch `secondCollection is not null`, 73-80): `secondCount = second.Count` is read FIRST,
     then the lead is enumerated into the builder (every lambda once, in order), then
     `result = new T[checked(builder.Count + secondCount)]` (a fresh array even for length 0), the builder is copied
     to the front and `second.CopyTo(result, result.Length - secondCount)` fills the end. The lead's own `ToArray`
     override is not used.
   - `ToList` (`ConcatIterator.ToList`, 370-387): `GetCount(true)` (-1 at once for a Where lead, before `second` is
     asked; the checked sum of the cheap counts for a Select lead, which reads `second.Count`); `new List<T>(count)`
     or `new List<T>()`; `AddRange(lead)` (enumerated, one `Add` per item, so the capacity grows as `Add` grows it
     when there was no count); `AddRange(second)` (an `ICollection<T>`: `Count` again, then `CopyTo`). The lead's own
     `ToList` is not used.
   - `LongCount` (`Count.cs` 136-154): the enumerator of the Concat (`Concat.cs` 231-264). `lead.GetEnumerator()` is
     the iterator itself (`Iterator.cs` 72-77: state 0, same thread), it disposes its own enumerator when it ends
     (`IListSelect`: the user enumerator of a sealed `IList<T>`), then the Concat disposes it again and takes the
     next part. A `Dispose` that throws leaves the enumerator set, and the disposal of the Concat disposes it again.
   How the BCL reads each lead class, per terminal (A = asked for its cheap count, `GetCount(true)`; C =
   `GetCount(false)`; P = its own `TryGetFirst`/`TryGetLast`/`Contains` override; E = enumerated through
   `GetEnumerator` and `MoveNext`; a span is the one `CollectionsMarshal.AsSpan` taken when the call starts: it fixes
   the
   backing array and the length, not the elements, so an item added by a lambda is not seen, a replaced element IS seen,
   and nothing throws; every walk reads the elements as the BCL does (`TryGetLast` tests `source[i]` and reads
   `source[i]` again for the value, so a predicate that replaces the element changes the answer, and a lowering never
   returns the argument the predicate received); the `List<T>` enumerator throws
   `InvalidOperationException` after a change):
   - `ArrayWhere`: A is -1. Count: C, a walk of the array. Any, First: P, a walk of the array. Last: P, backwards.
     Contains: P, a walk of the array. ElementAt, ToArray, ToList, LongCount: E, by index.
   - `ListWhere`: A is -1. Count: C, a walk of a span (probe: a predicate that appends on the first item gives the
     count of the four items it started with, no exception). Any, First: P, a span. Last: P, a span, backwards.
     Contains: P, but it walks the `List<T>` itself (`Where.SpeedOpt.cs` 382-395), so the enumerator and its version
     check. ElementAt, ToArray, ToList, LongCount: E, the `List<T>` enumerator.
   - `ArrayWhereSelect`: as `ArrayWhere`; C and P run the predicate, then the selector of a kept item.
   - `ListWhereSelect`: as `ListWhere`, except that Contains is P over a span (`Where.SpeedOpt.cs` 532-543, no version
     check: probe, no exception).
   - `ArraySelect`: A is the length, no selector. Count, Any: A only. First, Last: P, one selector call. ElementAt: A,
     then `ElementAt(index)` by index (one selector call). Contains: P, a walk of the array. ToArray, ToList,
     LongCount: E, by index.
   - `ListSelect`, `IListSelect`: A is `Count` (`List<T>.Count`, `ICollection<T>.Count`). First, Last, ElementAt: P,
     `Count` and the indexer. Contains: P, `Count` once and the indexer. ToArray, ToList, LongCount: E (`List<T>`
     enumerator with its version check; `IListSelect`: `_source.GetEnumerator()` and its own `Dispose`).
   The rule uses `ListAccess.Span` where the BCL walks a span or an array, `ListAccess.Enumerator` where it enumerates
   or walks the `List<T>` itself, and the ladder body where the BCL asks the iterator; a test per cell (F2) holds
   that.
5. Which answers need no enumeration and which must enumerate: no lambda runs for `Count` and `Any` of a Select lead,
   for `Last` when `second` has an item, for `First` of a Select lead (one selector call), for `ElementAt` past the
   lead of a Select lead (no call), for the capacity of `ToList` of a Select lead. A Where lead enumerates for
   `Count`, for `Any` until the first match, for `ElementAt` inside the lead, for `ToArray`, `ToList`, `LongCount`.
   A selector can have side effects, so the rule never computes a count that the BCL does not ask the iterator
   for, and never runs a selector that the BCL does not run.
6. Evaluation order of what moves across a call: the operand of the Concat is evaluated by the BCL after the calls
   of `Where` and `Select` have checked their arguments, the helper evaluates it before them. So the operand of a
   Concat that is not the first call must be a lambda or a pure operand (`ConcatOperands.Admitted`, the non-first
   operand rule of row 3b); every later argument of the chain already must. The old arms did not apply the rule
   (they pass the operand as a helper argument): see the guard below.

**Design.** No new plan operator. `ConcatRules.Check` accepts `Where` and `Select` before exactly one `Concat` and
declines the other shapes with the BCL reference above. The lead is the `IterNode` the Resolver builds from the
leading operators (`Resolver.Resolve` over the plan without the Concat). `ConcatFold` gets a lead (`ConcatLead`: the
node and the run-time emptiness test, `ReadCount(source) == 0` for an array leaf, false otherwise) in front of the
existing collection operands, and its element type becomes the output type of the lead. `ConcatCompiler` hands a plan
with a lead to `ConcatLeadCompiler`, which writes the three programs of item 1; the answers are written once:

- `First`, `Last`, `Contains`, the cheap count: the body of the ladder of the lead, with its `Throw` of the empty case
  rewritten to fall through to the next part and its `Return` kept (the `Rewrite` and `Found` helpers of
  `AppendPrependAnswers` are the precedent).
- `Count`, `Any`, `ElementAt`, `ToArray`, `ToList`, `LongCount`: written in `ConcatLeadAnswers`, `ConcatLeadCopies`
  and `ConcatLeadStream`; the lead is read through `Streams.Of(..., ListAccess.Enumerator)` wherever the BCL
  enumerates it, and through the ladder wherever the BCL asks the iterator.
- `ArrayBuilder.ToArray(extra)` needs no change: its unchecked sum of two non-negative ints is negative when it
  overflows and `new T[negative]` throws the same `OverflowException` with the same message as the `checked` sum of
  `Concat.SpeedOpt.cs` 77 (probe). The other sums (Count, Any, the capacity of ToList) are checked in the rule.
- The Roslyn side reads these chains already. Row 3b-2a (PR #98, merged as c37001d) landed the guard and the hardening that
  this section describes; the changes of this row on that side are the carry-ins below.

**The guard of the old planner and the hardening (landed in row 3b-2a, PR #98, merge c37001d).** `TryRewriteCore` called
`ConcatLaterArgumentsMove`, which checked the arguments after the first Concat and not the operand of that Concat when a call
came before it. The old arms that remain after this row (the `SelectStageTerminals` arm of a sealed collection that is no
`IList<T>`, `WindowConcatTerminals`) pass that operand as a helper argument, so `a.Select(f).Concat(Make()).ToArray()` ran
`Make()` before a null `a` threw. The guard is now one function over the steps (`ConcatOperands.StepsMove`) and also checks the
operand of a Concat that has a call before it: a lambda, a pure operand, or a deferred chain over one that is harmless (no cast
that can throw, no user-defined conversion). The same PR landed the framework test of the default comparer (the type the
compilation resolves from its own references, never a name or a key token), `ConcatLimit` with the early refusal of a run of
`ConcatLimit.Most` or more Concat calls inside the walk of `PlanReader`, and the rename of `Terms.Take` to `Terms.CheckedMinus`.
After it, an operand that is a cast of a pure expression (`(int[])o`) behind a call is declined, which loses the sites that the
old arms compiled; carry-in 2 gives them back in order.

**Carry-ins of row 3b-2b from the review of row 3b-2a, and the slicing that follows from their review.** Row 3b-2b is
sliced into pull requests that are reviewed one at a time, each with its own rows, its own named mutants and its own
pre-change failing assertion (10.3c). The carry-ins are the content of the first two slices.

1. The limits in `ConcatRunTests` (`RunLimit`, `RunLimitStatic`) say 30 and 31; they become `ConcatLimit.Most - 1` and
   `ConcatLimit.Most`. Slice S1 touches `ConcatRunTests` first and carries this change as its first commit group.
   Recorded decision (review of the note, round 2, finding 1). `ConcatLimit.Most` is a tunable of the project, the number
   of Concat calls in a run that the project compiles; 31 is its choice, not a value of the BCL, and no test restates it.
   The contract that the rows pin is the relation: a run of `Most - 1` calls is read and compiled, a run of `Most` calls
   is refused by the walk and by the rule, and the walk visits exactly `Most` Concat calls and stops. The mutant that
   changes `Most` by one moves the production constant and the rows together and is declared a deliberate equivalent; the
   mutants that move one boundary against the other (`>=` to `>` in the walk, in the rule) are red. An independent
   literal would be a pinned count, which the standing rule of the project forbids; the reviewer's finding asks for one,
   so it is a decision of the user, who is asked to waive it.
2. **An operand that is a cast, evaluated where the BCL evaluates it (slice S1).**
   - What the BCL does. For `a.Concat(b).Concat((int[])o)` and for `a.Where(p).Concat((int[])o)` the cast is evaluated
     after the calls in front have checked their arguments (the source, each lambda, the second operand of an earlier
     Concat) and before the Concat that takes it checks its own, and a cast that fails throws `InvalidCastException` there.
     When the Concat is the first call, the cast is the argument of that call, the receiver is evaluated before it, and
     nothing is checked in between: that case needs no change and stays as it is (`ConcatChain.IsFirst`).
   - What the helper must do. It cannot receive the cast as an argument, because the argument is evaluated before the
     helper checks anything; it receives the expression inside the cast and converts it itself, once, in the order of the
     checks: the source, each lambda, the conversion, then the check of that operand on the converted value.
   - What may be moved. The expression inside the cast must be a read of a local or of a parameter, the only expression
     whose early evaluation is unobservable and cannot throw; nothing else is "pure enough" for this rule. In particular
     `(int[])new int[] { e }` is not admitted although `OperandPolicy.PureOperand` admits the array: its element `e` may
     have an implicit conversion that logs or throws, and the array is allocated, before the checks that the BCL makes
     first (review of the note, L1). Such an expression is declined; it is not deferred as a whole.
   - Which casts. The conversion of the cast, read from Roslyn (`ClassifyConversion`, not assumed from the static types),
     is an explicit reference conversion and nothing else: not user-defined (it runs code), not unboxing and not
     nullable (they are no reference conversions), not numeric, not boxing, not identity or implicit (those already
     move and pass as they are). The conversion to a type parameter is classified the same way (a conversion to `T` with
     `T : class` is a reference conversion, to an unconstrained `T` it is an unboxing one and is declined). The helper
     keeps the run-time cast, `(T[])x`, so that array covariance behaves as the BCL's cast does; no static assumption
     replaces it. The target is one of the operand classes of row 3b (an array, a `List<T>` or a sealed `IList<T>`
     whose element type is the element type of the chain); any other target is declined as today.
   - `as` and `is`. `x as T` returns null and does not throw, so for a read of a local or a parameter it moves as it
     is, like a pure operand, with no deferral (its own admission rule in `ConcatOperands`, a reference or identity
     conversion to an operand class, and its own rows). `is` yields a `bool`, which is no sequence, and is declined by
     the type.
   - The null literal. `(int[])null!` has no type of its own, so there is nothing to type a parameter with; it stays
     on the path it has today (`ConcatOperands.Moves` admits a cast of null; the argument is passed as the text of the
     whole expression, typed as the cast, and `ConcatOp.Argument` is null). Only a cast of a read of a local or a
     parameter is deferred, and then `ConcatOp.Argument` is the type of that read, so `null` and "deferred" are never
     confused.
   - The representation. `ConcatOp(Second, Class, Argument)`; the front passes the text of the read as the argument and
     the helper parameter has the type `Argument`. `SiteCompiler.Declare` writes, in the place of the check of that
     operand, the declaration of a local that is the conversion (`ConvertTo` to the type of the class, lowered as the C#
     cast) and the null check of `second` on the local; `AnswerContext.OperatorValue` gives the local. A null converts
     to null and reaches the check of `second`, as in the BCL. The old planner keeps its guard, which keeps refusing these casts for every old arm, and the one call of that
     guard in `TryRewriteCore` moves below `TryCompose`: the guard stood in front of the front, so it declined a site whose operand the
     front can convert before the front saw it (found when the corpus rows passed on the skeleton), and a site that the front does
     not take reaches the guard as before. The move is one line of the old planner, which is otherwise changed by deletion only.
   - Where it shows end to end. Until slice S3 registers the lead, no chain with a call in front of the Concat compiles
     in Core, so the compiled form of this carry-in is the later Concat of a run: `a.Concat(b).Concat((int[])o).Count()`
     is a plan of row 3b whose second Concat is not the first call. The corpus rows of S1 are of that shape; the chains
     with a lead take their cast rows into the corpus matrix of S3a, S3b, S3c and S3d.
3. **LINQ-143 and the lazy operand (slice S2).** The operand of a Concat behind a call that is a deferred chain,
   `b.Where(q).Skip(1)`, is built by the BCL after the calls in front of it have checked their arguments; the old planner
   builds it when the helper is called. Two defects of the guard that 3b-2a landed, one of cost and one of order.
   - Cost. `Moves(a) || LazyOperand(a) && Harmless(a)` takes about 5 s for a chain of 400 `Where` calls and 25 s for
     1000 (a probe on the head of 3b-2a: `LazyOperand` 80 ms for 400, `Moves` nothing, the rest is `Harmless`). The
     cost is the conversion query that `Harmless` makes for every node of the chain, about the depth of the chain per
     node (1.2 s, 2.1 s, 5.4 s and 25 s for 100, 200, 400 and 1000 calls); the nodes inside the lambdas cost nothing more
     once those are bound.
   - Order (review of the note, L2). Building a lazy chain is not free of failure: `b.Where(q)` throws
     `ArgumentNullException` for a null `q` with the parameter name `predicate`, and for a null `b` with `source`. For
     `a.Where(p).Concat(b.Where(q)).ToArray()` with `a` null, `b` not null and `q` a null delegate, the BCL throws
     `source` (from the call on `a`) and the helper that receives `b.Where(q)` as an argument throws `predicate`. The
     same difference exists for a null root `b` when a call in front has a lambda argument that is a delegate variable
     and is null (`predicate` against `source`), and for a chain whose `Concat` takes a null local (`second`). The old
     policy (`LazyOperand`: any framework LINQ call over a pure operand) admits all of them. It is a defect of the
     landed guard and of the old arms that it protects; a hosted differential on main shows it first (10.3c, S2).
   - The rule. A deferred chain behind calls moves only when its construction can fail with one name only, `source`,
     and nothing in front can fail with another. Precisely: (a) every call of the chain is a framework LINQ call
     (symbol, not name) of `Where`, `Select`, `Skip`, `Take`, `SkipWhile`, `TakeWhile`, `OfType`, `Append` or
     `Prepend`, and the result of each is the `IEnumerable<T>` that the next call takes (a `Concat` inside a chain is
     declined: its argument is a check of its own with the name `second`); (b) every argument other than the receiver
     is a lambda expression, never a delegate variable, a method group or a null (a lambda is never null and its body
     runs when the BCL runs it), or for `Skip` and `Take` and for the value of `Append` and `Prepend` an expression
     that `Moves` admits; (c) the root, the receiver of the innermost call, is an expression that `Moves` admits and
     whose null is the one failure; (d) every call in front of the Concat in the chain takes only lambda expressions
     (no delegate variable, no second operand): then the only failure that can precede the construction is a null
     source of the first call, which has the name `source` too, so the two cannot be told apart. Anything else is
     declined, with the BCL file; a site that this takes from the old arms is a site the old arms compiled
     unsoundly (the per-site list names each, and none is a loss by narrowing: a lambda literal with a pure root stays
     admitted).
   - One pass. The check is iterative over the receivers, never recursive over the nodes, and asks the semantic model
     for the framework symbol of each call once (a cheap query) and for conversions only where a conversion matters:
     on the root and inside every argument that is not a lambda (each by `Moves`). The interior nodes, the calls and
     the member accesses between the root and the outermost call, are not queried, and the boundary is exactly this:
     they are the results of calls whose symbol was checked to be a framework method of the list returning
     `IEnumerable<T>`, so no conversion of theirs is user-defined, and every expression that is not such a result (the
     root and the arguments) is checked on its own. A lambda is not entered.
   - Evidence of linear cost. The guard reaches the semantic model only through a small internal class (`ModelQueries`,
     built from the model and an optional counter that is null in production): every symbol, type, conversion and
     operation query that the guard makes is one of its methods, and the functions of the guard take it instead of the
     model, so a query that bypasses it does not compile. The counter keeps the number of queries of each kind. Two rows
     use it, and each claims only what it proves. `ConcatLazyShape` asserts that the number of conversion queries is
     equal for a chain of some length and for one of ten times that length: that is the property that no interior node is
     queried, nothing more. `ConcatLazyScaling` asserts that the total of all queries grows linearly: for chains of
     lengths n, 2n, 4n and 8n, `total(4n) <= 4 * total(n) + c` and `total(8n) <= 4 * total(2n) + c`, where `c` is the number of
     queries of a chain that has no call (the root alone), measured by the row itself, so that no absolute count is pinned. A
     query whose own cost grows with the depth is a single query among a number that grows linearly only if the count of
     the deep ones is constant, so the row also asserts that the number of queries on nodes inside the chain does not
     grow, and the hosted job log of the same rows records the measured time of the guard for the four lengths as
     supporting evidence, which no row asserts: a time limit depends on the load of the runner.

**Old arms, read against the code and the hosted per-site report of the main run before this row.**

- `StageTerminals.cs`. Serves `Where` or `Select`, one `Concat` of an array or `List<T>`, over an array or `List<T>`,
  before `Last`, `LastOrDefault`, `Contains`, and for a Select also `Any`, `ElementAt*`, `Count`. This row: the whole
  file is deleted in the slice that completes its coverage (S3c), when every chain it served is registered; the chains
  with an impure operand it served unsoundly are not.
- `SelectStageTerminals.cs`, the Concat arm. Serves a `Select` stack over a sealed collection or `List<T>`, one
  `Concat` of an array or `List<T>`, before `ToArray`, `ToList`, `Count`. This row: its `List<T>` and sealed
  `IList<T>` branches are deleted in the slice that registers the class (S3c for the list, S3d for the sealed `IList<T>`); the branch of a sealed collection that is no `IList<T>` stays for 3b-3.
- `WindowConcatTerminals.cs` with `PlainCollectionTerminal`. Serves a `Skip`/`Take` window then a Concat. This row:
  stays until row 4; only the widened guard reaches it.
- The mid-run loop of `QueryPlanner.cs` (`stageDirect`, `arrayOfStage`, `concatToList`, the phase loop). Serves
  `Where`/`Select`, a Concat, then more calls, deferred operands and consuming terminals. This row: stays; a chain
  this row registers is taken before it; it goes in row 7c.
- The guard of `TryRewriteCore` (`QueryPlanner.Declines.cs`). Serves the later arguments of a Concat. This row:
  corrected in slice S2 (the lazy operand), after being widened in 3b-2a.

The PR text lists the guard clauses of the two files and the corpus rows that cover each (`10.1`).

**Tests, red before green.** The row landed as two parts. 3b-2a (PR #98, merge c37001d) carried the guard, the hardening and
the rows that hold them (characterization rows green on main and shown red under named mutants, rows red by construction,
the fixes, and the rows that the review added). 3b-2b is sliced (10.3c). Each slice goes through the same steps and is not
started before the one it follows has merged: (0) the note of the slice goes through LIGHT before any test; (1) a first
commit group of characterization rows that are green on main, each with the mutant that turns it red in a local filtered
run; (2) one or two further commit groups, each pushed alone (2a: rows that need only the API of main; 2b: rows that need a skeleton), of the rows that must fail on hosted CI, each row naming the assertion
that fails and the text it fails with (where the rows need a type that main lacks, the group carries the smallest skeleton
that compiles and does the wrong thing, which is what the rows fail on, and nothing else); the failing text is read from
the hosted job log, per row, and a row that passes on main is not a failing test and is said so with the evidence; (3) the
fix, with green hosted CI on the exact head; (4) the per-site diff of the hosted gate log against the last green main run,
which must show no Compiled-to-Fallback site except the sites that the slice names as unsound by the BCL, each listed with
its reason (a site lost by narrowing is a defect of the slice). No row pins a count, a size or a snapshot.

**Notices.** `THIRD-PARTY-NOTICES.md` names the new Core files and drops the deleted file in the same PR.

**Rule 301 and 302.5.** New code is in new files of one bound type each (`ConcatLead`, `ConcatLeadCompiler`,
`ConcatLeadAnswers`, `ConcatLeadCopies`, `ConcatLeadStream`, `ConcatLimit`), every function within 30 lines, 10 decision
points, 5 parameters. `ConcatCompiler.Many` is at ten decision points: it gets no arm, the lead has its own switch.
`AnswerContext` constructor, `Core.Tests` `Tests.Main` and the demo `Workloads` do not grow: the lead needs no
constructor line, the new checks join the table `ConcatChecks.All` that `Main` already spreads, the benchmark rows join
`ConcatWorkloads`. `PlanReader.UnitReader.Read` is over the limits and gets its one new call only together with a
behaviour-identical extraction of at least as many lines. `QueryPlanner*.cs` change by deletion only. No comment is
added to code.

**Acceptance of row 3b-2b is strict.** No benchmark row of the run is above plain `System.Linq` on bytes or on `Ir`: the ratio of
the library to plain is at most 1.00 on both, read by QA from the run (a row at 1.04 times plain fails although the gate passes).
A cell is a pair of a lead class and a terminal family (`Count`, `LongCount`, `Any`, `First` with `FirstOrDefault`, `Last` with
`LastOrDefault`, `ElementAt` with `ElementAtOrDefault`, `Contains`, `ToArray`, `ToList`). A cell is registered only with a
benchmark row of its own, on an input that represents it (non-empty lead and operand, a predicate or selector that does real
work, sizes that the other rows use), and only when that row meets the ratio. A cell without such a row, or whose row does not
meet it, is declined with the BCL file and the old arm keeps its sites; a registered cell with no measurement does not exist.
The programs that drop a part are measured on one class per terminal family: the program that drops the lead is the code
of `ConcatPlain` over the operand, which does not depend on the class, and the program that drops the second is the ladder of
the lead alone, which the benchmark rows of the single-iterator chains measure; each such row is part of the group that
registers the terminal family. The cost of this rule is the time of the benchmark job: if the rows of a group do not fit
in it, the group registers the cells that have rows and declines the rest, and an old arm is deleted only when every cell
it serves is registered and measured. The gate itself, with its 5 percent tolerance, is not touched by this row; tightening
it is LINQ-142.

**Benchmarks and what they prove.** What is enforced: per row of the benchmark job, exact allocation of the library not
above plain, and the instruction count of the library within 5 percent of plain (`Bench.cs`, the gate is never relaxed); per
corpus site, equal output and allocation not above plain, over the rows of the corpus matrix. The instruction gate sees only
the benchmark rows, and the acceptance above is what makes the rows cover every registered cell: the corpus checks the
allocation and the answer of a cell, the benchmark row its instructions.

Rows (one query, one line of at most 120 characters, in methods of the demo that `ConcatWorkloads` spreads, one method per lead
class and each within 30 lines, so that `Workloads` does not grow). One row per registered cell, named
`concat-<class>-<terminal>` (for example `concat-where-count`, `concat-select-elementat`, `concat-list-where-contains`,
`concat-ilist-select-toarray`), and one row per terminal family for each of the two programs that drop a part
(`concat-empty-lead-<terminal>`, `concat-empty-second-<terminal>`). The rows that the first design named (ArrayWhere Count and
Last with `second` winning, ElementAt inside the lead, ToArray, LongCount; ArraySelect Count, ElementAt past the lead, ToList
with the presized list; and so on) are the inputs of those cells: a cell with two distinct programs (Last with the second
winning and with the lead answering, ElementAt inside the lead and past it) has a row for each. The cell of `IListSelect` over
a sealed `IList<T>` needs a small nested sealed `IList<T>` in the demo; if the demo cannot hold it within its limits, the
cell is declined, not recorded as not measured. A text that quotes the ratio of a `ToArray` row carries the note that the
hosted plain figure of those rows is far above a local JIT figure and is no claim of speed over `System.Linq` in general
(Q7); this row quotes none.

### 10.3c Slices of row 3b-2b

The review of the note (LIGHT, round 1) found that the cast of an operand, the check of a lazy operand and the lead rule are
three changes with three different failure modes, and that a single mutation claim over seven lead classes, twelve terminals
and three programs cannot be checked. Row 3b-2b is therefore sliced. Each slice is a pull request of its own, goes through
the steps of 10.3b (note, characterization, rows that fail, fix, per-site diff), names for each row the assertion that fails
before the change and the text it fails with, and names the mutant that kills each row. A row that passes before the change
is labelled so and is held by a mutant instead. The texts below are the ones the current code gives (read from the sources
at `c37001d`); the PR records the texts of the hosted log. The slices are independent except where said.

**S1. The cast of a later operand, evaluated in order (3b-2b-1).** Carry-ins 1 and 2, and the move of the guard call in `QueryPlanner.cs` (commit group 2b, in front of the skeleton). The skeleton of group 2b is `ConcatOp.Argument`, the
admission in the front and a `Declare` that converts at the top of the checks, before the null check of the source: it compiles
and has the wrong order, which is what the rows of 2b fail on. Files: `ConcatOperands` (the
deferral and the `as` rule), `PlanReader.ReadConcat`, `ConcatOp` (`Argument`), `SiteCompiler.Declare`, `AnswerContext`;
the interpreter of `Core.Tests` learns the reference conversion of `ConvertTo`. No deletion, no notice.

| Commit group | Row | Before the change | Mutant that kills it |
|---|---|---|---|
| 1, green on main | `ConcatRunTests` limits read `ConcatLimit.Most - 1` and `ConcatLimit.Most` | passes | `>=` to `>` in the walk or in the rule: the limit rows red; `Most` changed by one: a deliberate equivalent (carry-in 1) |
| 1, green on main | `ConcatCastRefused` (Roslyn.Tests), one check per shape: `(int[])cv` with a user-defined conversion, `(int[])Make()`, `(int[])new int[] { e }` and `(int[])(object)new int[] { e }` with an element conversion (L1; the second is the one whose inner expression is deferred by a rule that admits any pure expression, the first is held by `Harmless`), `(int[])w.Items`, a cast to a type parameter bounded by a class, a cast of a field | passes: read as `PlanOutOfScope` with "the operand of Concat cannot be evaluated before the calls in front of it" | `Harmless` dropped from `Moves` on main: the user-defined, the array and the type parameter shapes are read as plans; `PureOperand` dropped from `Moves`: the call, the member access and the field shapes |
| 1, green on main | `(int[])null!` behind a call is read as a plan whose call argument is the text `(int[])null!` (no deferral) | passes | the null cast is deferred: the argument text changes to `null!`, red |
| 2a, fails (pushed alone, existing API only) | `ConcatCastOperand` (Roslyn.Tests): `a.Concat(b).Concat((int[])o).Count()`, the same with `(List<int>)o` and with a sealed list, is read as a plan whose call argument is the text `o` (the read inside the cast) | on main: "not read as a plan: the operand of Concat cannot be evaluated before the calls in front of it" | the front passes the whole cast as the argument: the text is `(int[])o`: red |
| 2a, fails | `ConcatCastAs`: `a.Concat(b).Concat(o as int[]).Count()` is read as a plan whose call argument is the text `o as int[]`; `Make() as int[]` is declined | on main: the same text as above | `as` admitted for a call: the declined shape is read |
| 2b, fails, skeleton (pushed alone, after 2a) | `ConcatCastOrder` (Core.Tests, the interpreter against `System.Linq`): `a.Concat(b).Concat((int[])o)` with `Count` and `ToArray` over `a` null or not, `b` null or not, `o` null, an `int[]` or a string; answer or exception type and `ParamName` equal | the skeleton converts first: "a null, o a string: linq ArgumentNullException:first, program InvalidCastException" and "b null, o a string: linq ArgumentNullException:second, program InvalidCastException" | conversion first (the skeleton): both rows; conversion first (the skeleton): both rows; conversion dropped from the helper: not expressible in the emitted C# (the declared type of the local would not match, a compile error of the hosted build) and invisible to the interpreter, which casts at the first use, so a deliberate equivalent for the row; null check on the parameter instead of the local: equivalent (a null converts to null and a non-null parameter reaches the same conversion), said so in the PR |
| 2b, fails, skeleton | corpus `concat-later-cast-operand.cs`: valid casts of an `object` local holding an array, a `List<int>` and a sealed list, then `Count`, `ToArray`, `Last`; a null local; a string (invalid); with `a` null and with `b` null; `(int[])new int[] { e }` with a logging element conversion; `(int[])cv` with a logging user-defined conversion | hosted differential on the skeleton: the rows with a wrong type and a null `a` or `b` differ (`Exception` against `ArgumentNullException(first)` and `(second)`); the rows with `e` and `cv` pass (declined, Fallback) and are labelled green | `e` admitted as the inner expression: the log row "convert" against empty; `cv` admitted: the same |
| 3, the fix | the conversion in `Declare` at the place of the check | all rows green; the per-site list classifies each site of the new case from the baseline gate log of main (the valid casts are new sites, Compiled; the declined ones new sites, Fallback), every site that was Compiled stays Compiled, nothing is Compiled to Fallback | |

**S2. The lazy operand: order and one pass (3b-2b-2).** Carry-in 3, LINQ-143, L2. The skeleton of group 2b is `ModelQueries` with its
counter, through which the code of main makes its queries (its `Harmless` queries every node): it compiles and counts the
quadratic form, which is what `ConcatLazyShape` and `ConcatLazyScaling` fail on. Files: `ConcatOperands` (the rule and the
counter), the new `ConcatLazy` (the rule), `ConcatChain.Arguments` (made internal), the guard call of
`QueryPlanner.Declines` (unchanged). `OperandPolicy.LazyOperand` stays: the old planner has no copy of it, it reads it
through the global `using static` of `OperandPolicy` in the arms of `Concat`, `Union`, `Intersect`, `Except` and
`Zip`, so a deletion would be a change of `QueryPlanner.cs` that is no deletion; `ConcatOperands` no longer calls it
and its row `OperandTests.LazyOperands` stays. No other deletion, no notice.

| Commit group | Row | Before the change | Mutant that kills it |
|---|---|---|---|
| 1, green on main | `ConcatLazyAdmitted`: `a.Where(x => x > 1).Concat(b.Where(y => y > 1)).ToArray()`, `Concat(b.Select(y => y + 1).Skip(1))`, `Append`, `Take(n)` with a local `n` are admitted | passes | rule (a) refuses everything lazy: red |
| 2a, fails | `ConcatLazyRefused`, one check per shape: `Concat(b.Where(q))` with `q` a delegate parameter; `a.Where(p).Concat(b.Where(y => y > 1))` with `p` a delegate parameter; `Concat(b.Concat(c))`; `Concat(b.Where(y => y > 1).Skip((int)o))` | on main `StepsMove` is true: "... was misjudged" for each | rule (b), (d), (a) and the argument check, one mutant each: the shape that rule holds is admitted |
| 2b, fails, skeleton | `ConcatLazyShape`: the number of conversion queries for a chain of some length and for one of ten times that length are equal | on main: "the chain of 10n calls made K conversion queries against J" with K about ten times J | the interior nodes are queried again: red |
| 2b, fails, skeleton | `ConcatLazyScaling`: the total of all queries of the guard at the lengths n, 2n, 4n, 8n satisfies the linear bound of carry-in 3, and the queries inside the chain do not grow | on main the total grows with the conversion queries of every node: "the guard made K queries for 4n calls against J for n" | a symbol query for every node of the arguments, or any query repeated per call over the whole chain: red |
| 2b, hosted | corpus `concat-lazy-operand-order.cs`: `a` null, `b` not null, `q` a null delegate (`predicate` against `source`); `a.Where(p)` with a null delegate `p` and `b` null; a null `c` in `b.Concat(c)`; and as controls the same chains with lambda literals and a null `a` | predicted red on main if the old loop compiles them (the differential: `ParamName` `predicate` against `source`); if it does not, the rows pass on main, are labelled green and the Roslyn rows carry the evidence | |
| 3, the fix | rules (a) to (d), one iterative pass | green; the per-site list names every site that leaves Compiled and why it is unsound by the BCL | |

As built. The count of the queries of main is linear (one conversion query per node, and the nodes of the lambdas are
a constant per call), so the linear bound of `ConcatLazyScaling` holds on main and the row fails on its second
assertion, the queries of the kinds that cost the depth (conversion, type, classification) on the nodes inside the
chain, which grow with the length on main (two per call) and are none after the change; the cost of the quadratic form
shows only in the time that the row prints, which no row asserts. The argument check of rule (b) does not test the
name colon or the ref kind of an argument: a lambda is never null whatever its position, and an argument of `Skip`,
`Take`, `Append` or `Prepend` is checked by `Moves`. Carry-in 2 of the review of S1 (the operand type that the helper
cannot name, `TypeAdmission.Usable`) has its row in `ConcatLazyTests`. The review of S2 found three more places where
an early construction runs user code, all of the pure-operand policy and all present on main: a collection initializer
of a collection whose `Add` can run user code (only `List<T>` is admitted, with elements that convert to its element
type without a user conversion, so that the instance `Add` always binds and an extension `Add` of the user cannot), an
element or conversion of the type `dynamic`, and a type of the namespace of the collections that is declared in
source. The guard files are scanned by a test for any name of the model API outside `ModelQueries` (a text scan, a
tripwire, not a proof).

**S4. A run of any length as one flat concatenation (LINQ-149)** is rule R7 of S3 below, in pull request 103. The
user's decision: the purpose of the library is speed through less work and fewer allocations, a run of N `Concat`
calls is one concatenation of N operands (System.Linq flattens it into one `ConcatNIterator` itself), so
`ConcatLimit.Most` is a guard of the build and not a semantic limit; a site beyond the safety bound falls back with a
warning that names the site and the reason. A run with a lead of two or more `Concat` calls stays declined
(`ConcatNIterator` over a head that is no collection: `LazyToArray` asks `SegmentedArrayBuilder.AddRange`, which
copies by the run-time type of each part).

**S3. The evaluation in place, the flat run, the lead rule and the sealed collection: two pull requests (3b-2b rest and
3b-3).** The slices S3a to S3d of the first plan are merged, and S4 (LINQ-149) joins them. The coordinator split the
work by what is self-contained. Pull request 103 carries R1 (the evaluation in place, with the deletion of the front
admission of S1 and S2), R7 (the flat run to the bound, with the warning LL1011), contract version 2 of the emitter, the
consolidation of the rows of S1 and S2, and the benchmark rows of the flat run; it fixes LINQ-112 (the argument rows of
Append, Prepend and DefaultIfEmpty in the R1 test of the emission; the Skip and Take rows go with row 4, whose
operators are not in the plan yet) and dissolves LINQ-133. The next pull request, on a new branch after 103 merges,
carries R2 to R5 (the lead rule), R8 (the sealed collection that is no `IList<T>`, row 3b-3), the carry-ins of S2 (the
Converts row and the trim of `ConcatLazy.Method`) and the old arms that those rules replace. The plan of the rest of
the item is then: that pull request; 4 with 5; 6a to 6c; 7a to 7c; 8a to 8d; 9; 10.

**The cause of the rounds of S1 and S2.** Every finding of S1 and S2 (the cast, `as`, the dynamic value, a set
initializer that runs `GetHashCode`, an extension `Add`, an element that needs a conversion, a lazy chain, the cost of
the queries) is one more shape that the admission guard (`ConcatOperands.Moves`, `Purity`, `ConcatLazy`, `Harmless`,
`ModelQueries` with its scan and its rows) had to learn to refuse. The cause is one decision, taken once at the start
of 3b: the helper receives the operands of the later calls as arguments, so they are evaluated when the helper is
called, before the checks of the calls in front of them, and the compiler has to prove each operand safe to evaluate
early. That proof is open-ended, because C# has no closed set of expressions that can neither throw, convert nor run
user code, and so the guard is a whitelist that every new shape defeats. Fixing the guard again cannot end; the cause
is the evaluation order of the site.

**Decision: the operands are evaluated in place, and the guard goes.** (a) Yes. `System.Linq` evaluates the chain in
this order: the receiver, the arguments of the first call, the checks of that call, the arguments of the next call,
its checks, and so on, the terminal last. The site is emitted in that order, as nested calls, so that C# itself
evaluates in the order of the original: `Q(Stage2(Stage1(a), b), i)`. Each stage is a small static method that takes
the state that the earlier stage returned and the operand expressions of its own call, exactly as written and typed as
the parameters of the BCL method (so a conversion happens where the BCL converts it), performs the checks of its own
calls in call order (the source, then each lambda, then `second`), and returns what the later stages need (the
receiver and the delegates that were passed as variables, as a `ValueTuple`: a struct, no allocation, no delegate, no
thunk). The last method is the terminal program as it is today. Operands are evaluated in the order of the source,
always, and never reordered among themselves; what moves relative to an operand is only a check, which runs no user
code and writes no variable, so the order of the operands is not observable through it. A stage is added only where an
operand expression follows a call that has a check; an operand that has no effect and no conversion (a literal, or a
local or parameter of the exact type) is an argument of the next stage in its place in the argument list, after every
operand that precedes it in the source and before every operand that follows it, so that
`a.Concat(b).Concat(ChangeB())` reads `b` before `ChangeB` runs. The arguments of a call are passed in the order of
the source: a call that names its arguments out of the order of its parameters (`Enumerable.Concat(second: x, first:
y)`) is declined by the front, which is the one rule for named arguments (the bound conversions follow the parameters,
the evaluation follows the source). A stage has at most five parameters (rule 301 holds for generated code): the state
of the earlier stage is one parameter and the operands of the call are the others, up to four; a call or a run with
more operands is emitted as further stages, one per group of four, in source order; the terminal method takes the
state and the terminal arguments. The generated code carries no comment (302.5): the rationale is in the tests and in
the record of this item. Nothing is moved, so there is no purity, conversion, dynamic, initializer or lazy-chain
analysis for the compiler to get wrong: a cast that throws, a set that hashes, an extension `Add`, a lazy chain, a
dynamic value, are evaluated by C# where C# evaluates them. The obstacle that one might expect, a method that must
return two values or an operand that cannot be passed, does not exist for sources that are `IEnumerable<T>`; a ref
struct is not an operand of LINQ. The measured risk is the instruction count of the extra calls: the stage methods
carry `AggressiveInlining`, and the benchmark acceptance below (ratio at most 1.00 on bytes and `Ir`) is what decides,
per cell.

(b) What this pull request deletes, and what stays. Deleted: for the sites that the front reads, the whole admission
of operands that move: `ConcatOperands.Admitted`, `Deferred`, `DeferredRead`, `IsReadWithAs`, `MovesEarly`,
`ConcatChain.Later` and `IsFirst`'s use for the guard, the `Argument` of `ConcatOp`, `AnswerContext.Convert`,
`SiteCompiler.Conversion` and `OperandChecks`, and with them the rows of S1 that pinned them (`ConcatCastTests`,
`ConcatCastDifferential`, the corpus files
`concat-later-cast-operand.cs`, `concat-later-as-operand.cs`, `concat-later-dynamic-operand.cs`) and the rows of S2
for the front (`ConcatLazyTests` rows that read a plan, the `SetOperands` rows). They are replaced by one rule test
and one differential row (below). Stays, until the old arms that call it are deleted: `ConcatOperands.StepsMove` and
what it needs (`Moves`, `Purity`, `ConcatLazy`, `Harmless`, `ModelQueries`, `ConcatBoundaryTests`,
`ConcatScalingTests`), because `QueryPlanner.TryRewriteCore` still rewrites the chains that no Core rule takes (the
mid-run loop, the windows) with a helper that receives its operands as arguments; the guard is the rule of those old
arms, it is not extended, and its rows are reduced to one row per clause (carry-in below). It goes with
`QueryPlanner.Declines` when the last old arm that calls it goes (row 4 for the windows, row 7c for the mid-run loop,
row 10 at the latest). No new guard clause is written.

Rules of this pull request, each with its rule test (a unit test at the level where the rule lives, in Core.Tests),
one differential row against `System.Linq` (value, call order, exception and `ParamName`, captured state) and the
mutant of the cause that turns them red. The oracle is the BCL test where one encodes the contract, ported as inputs
(`System.Linq.Tests` v10.0.0, `ConcatTests`, 15 methods): a row that only characterizes `System.Linq`, Roslyn or the
runtime is not written.

- R1, the order of evaluation and checks. The chain is evaluated and checked in the order of `System.Linq`: the
  receiver, the checks of each call (the source, the lambdas, then `second` of `Concat`), the operand of the next
  call, and the terminal arguments last, with the operands in the order of the source and the conversions where the
  BCL converts. Lives in `SiteCompiler.Declare` and the emission of the stages (`EmittedQuery` gets the stage methods,
  `docs/emitter-api.md` contract 2). This is also the cause of P1 of the review of S2 (`ToList` of a lead plus a null
  operand: the old arm built the list before the checks). Rule test, at the boundary of the emission: Emit.Tests
  lowers a plan to the stage methods, compiles the emitted site with Roslyn, runs it, and compares the trace of the
  operands and the checks, the exception and its `ParamName` with `System.Linq` on the same operands. The inputs of
  the one test are the causes of the order: a null source and a null `second` each behind an operand with a logging
  expression (a lambda passed as a variable declines the site in a staged plan, so there is no null lambda to test); an
  operand whose conversion throws (`(int[])o`); a set whose `GetHashCode` logs;
  a local that a later operand changes (`a.Concat(b).Concat(ChangeB())`, which must read the old `b`); and the named
  arguments in another order than the parameters, which the front declines, so the site is the BCL call. Differential
  row (`concat-operand-order.cs`): a null `a` with a set operand whose key logs in `GetHashCode`, a throwing cast, the
  old `b` read before `ChangeB` runs, and a null source in front of an `Append` and a `DefaultIfEmpty` value that
  logs; the reviewer's site with a `Where` lead goes with the lead rule. Mutants of the emitter: an operand evaluated
  before the checks of the
  calls in front of it; a local read after a later operand; the stages in the order of the parameters. The rows of S1
  and S2 that pin the old admission stay until the mutants of the emitter are red, and go in the commit that shows
  that. BCL tests: `ConcatTests.FirstNull`, `SecondNull`.
- R2, the construction of `Concat`. (Next pull request.) `Concat.cs` returns `second` when `first` is an empty array and
  `first` when
  `second` is one (`IsEmptyArray`); `Where` and `Select` over an empty array return the empty array; no other source
  does. A run-time test of the length of an array decides between three programs: the lead dropped (the terminal runs
  on `second` as it is), `second` dropped (the ladders of the lead alone, `Ladders.Split`), or `Concat2Iterator`; an
  empty lead wins over an empty `second`. Lives in `ConcatLead` (the plan check and the choice) and
  `ConcatLeadCompiler`. This is the cause of P2 (an empty array lead) of the review of S2 and of the selector in P3:
  with `second` an empty array, `Concat` is the lead itself and `Count` runs its selector. Rule test: Core.Tests, the
  program chosen for an empty and a non-empty lead and `second` and the trace of the selector. Differential row:
  `a.Select(f).Concat(emptyArray).Count()`. Mutant: the test of the empty `second` dropped. BCL tests:
  `ConcatTests.PossiblyEmptyInputs`, `ConcatWithEmptyEnumerableData`, `SkipTests.SkipOnEmpty` (for the lead).
- R3, `Concat2Iterator` answers from its parts. (Next pull request.) For `Count`, `Any`, `First`, `Last`, `ElementAt`,
  `Contains` the parts
  are asked in the order of `Concat.SpeedOpt.cs` (`GetCount`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt`,
  `Contains`), each by its own answer: the cheap count of the lead (`TryGetNonEnumeratedCount`: -1 for the Where
  classes, the length for the Select classes, never a lambda), its own `TryGetFirst`/`TryGetLast`/`Contains`, or its
  enumerator; the sum is `checked`. The answers of the lead classes are the ladders of the single-iterator chains (row
  1d to 3a) and are not tested again here. Lives in `ConcatAnswers` over `IterNode`. Rule test: Core.Tests, the
  sequence of asks to a traced lead and a traced `second` for the six terminals against the same trace of
  `System.Linq`. Differential row: `a.Where(p).Concat(b).Last()` with a predicate that logs (the part asked first is
  `second`). Mutant: the parts asked in the other order. BCL tests: `ConcatTests.First_Last_ElementAt`,
  `VerifyEquals`, `ForcedToEnumeratorDoesntEnumerate`, `CountOfConcatIteratorShouldThrowExceptionOnIntegerOverflow`
  (the `checked` sum).

- R4, the copy, per terminal and per branch of `Concat.SpeedOpt.cs`. (Next pull request.) `ToArray` of `Concat2Iterator`
  has four branches
  by what the parts are. Both are collections: `firstCollection.Count`, a new array of the checked sum, two `CopyTo`.
  Only the first is: its count first, the second added to a builder, the array allocated from the sum, copied. Only
  the second is (the lead of `Where` and `Select` over an array or a list): `second.Count` is read first, then the
  lead is enumerated into the builder, then the array of `checked(builder.Count + secondCount)` is allocated, the
  builder copied to the front and `second.CopyTo` to the end; a fresh array even for length 0. Neither is: the builder
  over both. `ToList` (`ConcatIterator.ToList`) reads `GetCount(true)` first: -1 at once for a Where lead (the list is
  then `new List<T>()`, the lead is added item by item, then `second` as a collection: `Count`, then `CopyTo`), the
  checked sum of the cheap counts for a Select lead (the list is created with that capacity, which reads
  `second.Count` before the lead is walked, and the second count is read again when `second` is added). Lives in
  `ConcatCopies` and `ConcatStream`. Rule test: Core.Tests, per branch, the order of the reads against a traced lead
  and a traced `second`, and `List.Capacity` of the result. Differential rows, one per terminal and each on the branch
  that its mutant inverts: `ToArray` over a Where lead whose predicate appends to `second` (the second count read
  before the lead is walked: the array is shorter than the list that `second` has become); `ToList` over a Select lead
  whose selector appends to `second` (the capacity is the sum of the counts read before the lead is walked). Mutants:
  for `ToArray`, `second.Count` read after the lead; for `ToList`, the capacity taken from counts read after the lead.
  BCL tests: `ConcatTests.CollectionInterleavedWithLazyEnumerables_ToArray` with `GetToArrayDataSources`,
  `VerifyEquals`.
- R5, the enumerator walk. (Next pull request.) `LongCount` and any terminal that falls back to enumeration walk
  `Concat.MoveNext`: the
  lead is the enumerator itself (it disposes what it holds when it ends), the next part replaces it, a part left early
  is disposed once, and a `Dispose` that throws leaves the old enumerator held, so the disposal of the Concat disposes
  it again. Lives in `ConcatStream`. Rule test: Core.Tests, the trace of `GetEnumerator`, `MoveNext` and `Dispose` for
  a sealed `IList<T>` lead whose enumerator throws on its first `Dispose` and logs the later ones, against the same
  trace of `System.Linq` and the same exception. Differential row: `LongCount` over that lead concatenated with an
  array, with the exception and the whole trace compared. Mutant: the second disposal dropped (only the throwing input
  reaches it). BCL tests: none pins it; it is read from `Concat.cs` 231 to 264 and `Iterator.cs`.
- R6, the window clamp of `CopyTo` (cause C3). Not in this pull request: it belongs to the window leads of row 4,
  which replaces `WindowConcatTerminals`.

- R7, the flat run (S4, LINQ-149). A run of N `Concat` calls is one `ConcatNIterator` over N operands
  (`ConcatIterator.Concat` flattens), so `ConcatLimit.Most` is not a semantic limit: the fold of the operands is
  linear in N and loops over an array of live views. The run is emitted with the fewest stages that the order needs:
  an operand that has no effect and no conversion joins the stage in its place, so a run of plain operands is
  one helper and only an operand with an effect or a conversion starts a stage of its own (a staged run is cut into
  stages of at most five parameters); the depth of the nesting is the number of stages and not the number of calls. The
  safety bound is the
  largest run that the generated form compiles with the real compiler, found by compiling the generated site of the
  bound and of the bound plus one (nesting depth, tuple state, the stack of the compiler), not by counting parameters;
  beyond it the site falls back with a warning that names the site and the reason (suppressible, not an error; a new
  reporting path in the host next to the fallback reasons). Rule test: Core.Tests, a run of N operands with N beyond
  the old limit equals the `System.Linq` answer and trace; Emit.Tests, the site of the bound compiles and runs and the
  site of the bound plus one is declined with the reason. Differential row: a run of the length of the BCL
  stack-overflow tests. Mutant: an operand dropped or reordered at the seam of two stages. Benchmark rows: runs of
  four, thirty and the bound at most 1.00 on bytes and `Ir`. BCL tests: `ConcatTests.ManyConcats`,
  `ManyConcatsRunOnce`, `CountOfConcatCollectionChainShouldBeResilientToStackOverflow`,
  `CountOfConcatEnumerableChainShouldBeResilientToStackOverflow`,
  `GettingFirstEnumerableShouldBeResilientToStackOverflow`,
  `GetEnumerableOfConcatCollectionChainFollowedByEnumerableNodeShouldBeResilientToStackOverflow`.
- R8, the sealed collection that is no `IList<T>` (3b-3). (Next pull request.) `UserSealedCollectionSource` is asked as
  `ICollection<T>`:
  its `Count` and `CopyTo`, its enumerator, and no indexer; `Select` over it is `IEnumerableSelectIterator`, whose
  cheap count is -1. Lives in `Resolver` and the ladders as one more leaf class, derived once for every registered
  operator, with a runtime type that logs its members. Rule test: Core.Tests, the members that the answers call, per
  terminal kind, against the log of `System.Linq` on the same type. Differential row: `ToArray` over the sealed
  collection concatenated with an array. Mutant: `Count` replaced by an enumeration. BCL tests:
  `ConcatTests.VerifyEquals` and `First_Last_ElementAt` with `NonCollectionSourcesData`.

Carry-ins of S2 (next pull request). The cause row of the review of S2 (O1): in `Purity`, an element that needs an
explicit conversion (a
`long` local in a `List<int>` initializer with a user extension `Add(this List<int>, long)`) is refused, so that the
instance `Add` binds; it kills the survivor that tests `Exists` for `IsImplicit`. The rows of S1 and S2 that this row
added and that the audit marks as duplicates are reduced to one row per clause of the guard that stays, and the list
of the rows that go is in the commit message; no older row is touched. `ConcatLazy.Method` loses the checks that no
row proves (the name and the return type), unless a row shows a case.

As built in pull request 103. The front sets `QueryPlan.Staged` when a call behind the first has an operand that is
no lambda and that can run code or throw; only then do the marks of `SiteCompiler` (the parameter of each operand and
the checks that stand before it) cut stages. An operand that cannot is plain (`ValueSlot.Plain`, decided by
`PlanReader.InPlaceFree`): a literal, a constant, or a read of a local or a parameter through an identity, implicit
reference or boxing conversion that is not user-defined, with no dynamic value in it. A plain operand has no mark: it
joins the stage in its place, since nothing can observe when it is read. The operand of the first call has no check in
front of it, an operand of a later call has the checks of the calls before it, and the value of the terminal the checks
of the whole chain. A plan that is not staged is one helper that takes the operands as parameters, as before.

The cost of a staged run is linear in its length only if the plain operands are plain: a state that is copied from stage
to stage grows with the stages before it, so an operand that is made a stage for no reason makes the run quadratic. The
front once tested a read of a local for the exact type of the parameter, and `int[]` passed as `IEnumerable<int>` is an
implicit reference conversion, so every operand of a run was a stage. The rule is the one above, and the rows that pin
it are rows of the front (the plan of a chain of locals is not staged, a call is, a user-defined conversion is) and the
bound of the stages in the run at the limit.

The stages are cut by the parameters they take, delegates included, so that no generated method takes more than five
parameters. `StageChunks` cuts the operands of a staged program (the first stage takes five, each later one the state
and four), and the emitter cuts again where the delegates a stage checks do not fit with its operands
(`ComposerLowering.Cuts`): a stage takes the delegates whose null check it runs (`EmittedStage.Delegates`), the other
delegates go to the last method. A delegate argument that is neither a lambda nor a local or parameter is declined by
the front, because the helper would evaluate it after the operands that follow it in the source.
`EmittedQuery.StagedCall`
nests the stages as the front writes them, and the tests call that function.

A plain run takes no stage, and a helper of one parameter for each operand would take two hundred at the bound. A
plain run that would take more than five parameters (`PackedRun.Applies`) is therefore one argument: the front writes
`new IList<T>[] { first, second, ... }` at the call site, where each operand is a read that runs no code, and the helper
takes it as `parts` and reads operand `i` as `parts[i]`. The checks, their order and their parameter names are those of
the helper with a parameter for each operand; the helper no longer builds that array itself. No generated method takes
more than five parameters at any length, and the Emit row checks every method it generates, the stages and the helper.

A staged run is not linear. Each stage deconstructs the state of the stages before it and returns it with its own
operands, so the generated source and the work of the nested calls grow with the square of the number of operands that
run code (`ConcatLimit.StagedOperands`). The cause is the tuple state, and the plain run shows the way out (the parts in
one array); until a site needs that, `ConcatLimit.MostStaged` bounds the operands that run code, a chain beyond it is
refused by the plan reader and by the rule with `ConcatLimit.StagedReason`, and the host reports the same `warning
LL1011`. The Emit row compiles and runs the most demanding form at that bound, and the Roslyn and Core rows pin the
boundary.

Named arguments: a call that names its arguments is read in the order of the parameters only when none of its arguments
is evaluated, because a read that runs no code cannot observe the order; a call that names an argument and has an
evaluated one (a call, or the chain itself) is declined, whatever the order.

The bound of a run comes from the build host and not from the generated form: its trial compilation of a site takes the
diagnostics of the whole member, and a member that holds a chain of several hundred calls reports CS8078 ("an expression
is too long or complex") on the chain itself, so that every other site of the member falls back. `ConcatLimit.Most` is
the bound: a run of one call fewer is composed, and a run of that many calls is refused by the plan reader and by the
rule with the reason, and the build host reports `warning LL1011` with the place of the site. The Emit row compiles with
the real compiler, and runs, the most demanding generated form at the bound (an effectful operand at every position,
staged) and the plain form, with a failing operand in the middle and at the end. The benchmark rows of the
run are `concat-four-toarray` (four operands), `concat-run-30-toarray` and `concat-run-bound-toarray` of the demo; the
gate reads a workload as one line, so a long chain is built from smaller statements of the row.

Acceptance is the one of 10.3b: a cell, a pair of a lead class and a terminal family, is registered only with a
benchmark row of its own at a ratio of at most 1.00 against plain `System.Linq` on bytes and on `Ir`, a cell without a
row is declined with the BCL file and the old arm keeps its sites, and an old arm is deleted only when every cell it
serves is registered. In the next pull request `StageTerminals` and the Concat arms of `SelectStageTerminals` go when
their cells are registered; the gate and its 5 percent tolerance are not touched. The per-site diff against the last
green main names every site that leaves Compiled and why it is unsound by the BCL. Tests: red on hosted CI first (the
corpus rows on a diagnostic branch, the unit rules on the branch), then the fix; no row is added after review that is
not the test of a cause.

### 10.3d The lead rule (R2 and R3), row 3b-2b rest, second half

A Where or Select lead over an array or a List, then one Concat with an array or List second, is answered as
`Concat2Iterator` does: each part answers by its own ladder, and the Concat composes what the ladders wrote. One program
shape, reusing `Ladders` and `AnswerContext.Over` once: the lead is compiled as its own plan, and `Rewriting` maps its
statements: `Count` and `Any` map the returns (`count + second`, `any || second`); `First`, `Last` and `ElementAt` replace
the exception the lead's answer ends with by the next part (`Last` asks the second first; the index the lead leaves, counted
down in `ConsumeElementAt.Counter`, goes on to the second); `Contains` replaces the final `false`. A Select alone counts
cheap (its source's length, no selector), a Where does not; `ElementAt` through a Select reads one element, through a Where
it walks the enumerator, which runs every selector. R2: an empty second array leaves the lead alone (`Concat.cs` returns
it); an empty lead array is the composed answer of zero items, so it has no branch. Differential: `ConcatLeadDifferential`.
Not here: `ToArray` and `ToList` (R4), the enumerator walk and disposal (R5), a sealed second (R8).

### 10.4 Lanes and who writes what

The writer lane of the chain makes every `QueryPlanner*.cs` edit and every merge, in the order of the table. Lane B writes the files that
do not touch the old planner (Runtime types with their unit tests, and the elision rules files with their trace tests) on branches that
the PR owner takes into the family PR, so that the elision that replaces an old fast path lands in the same PR and the benchmark and
instruction gates do not move (10.3a gives the order). Lane C reviews and co-authors the loop-owner families (6b, 8a to 8d) in the same way. Whether the
branches are co-authored commits or a hand-over of files is a process choice for the orchestrator; the rule is that no lane other than
the writer edits the old planner.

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
grammar that needs the manual review of WV-001) or stays a reviewer step is an open question. Either way the comparison needs the
published report of the previous PR's main run, which is why the chain is strictly serial (10.2).

## 12. (6) Risks and the source-grounded fallback list

Each fallback is a `Declined(Reason(BclRef, why))` with the BCL file and member that cannot be reproduced.

| # | Case | Source | Why it cannot be reproduced without reflection |
|---|---|---|---|
| F1 | A source whose static type is an interface, `object` or a type parameter (`IEnumerable<T>`, `IList<T>`, `ICollection<T>`, `IReadOnlyList<T>`, a non-sealed user type): the run-time object can be a private `Iterator<T>` | Iterator.cs (`private abstract partial class Iterator<TSource>`); Where.cs, Select.cs, Skip.cs, Take.cs, Concat.cs, AppendPrepend.cs (`source is Iterator<T> iterator ? iterator.Skip(count)`, `appendable.Append`, `firstConcat.Concat`) | The type is not nameable; `is Iterator<T>` and its virtual hooks and overrides cannot be called or tested. Allowed: `OpaqueSource` with the streaming forms where the BCL's answer is the same loop whatever the object is; every hook or ladder rung that tests the source type declines. |
| F2 | The size-optimized BCL | Enumerable.cs `IsSizeOptimized` (`AppContext` switch `System.Linq.Enumerable.IsSizeOptimized`), Where.cs `SizeOptIListWhereIterator`, Select.cs `SizeOptIListSelectIterator`, the `!IsSizeOptimized && source is Iterator` rung of every ladder | The ported rules are the speed-optimized paths. The current planner does not look at the switch either (no occurrence in the repository). The design makes the assumption explicit in `PlanContext` and the front declines when the project sets the switch (an MSBuild property or `RuntimeHostConfigurationOption`, known at build time); until the front can read it this is an open risk to confirm, not a regression of the design. |
| F3 | A user collection that is not sealed, or whose `GetEnumerator` pattern differs from the interface implementation | Enumerable.cs `TryGetSpan`, Count.cs (`is ICollection<T>`) | A subclass can re-implement the interface or hide `GetEnumerator`; the planner must call the interface exactly as the BCL does. Handled for sealed types and by the interface cast (`EnumeratesThroughOneSequence`); other types decline. |
| F4 | `Enumerable.TryGetSpan` over a `List<T>`-typed source when a user callback runs in the loop and the front cannot prove it leaves the list alone | Enumerable.cs `TryGetSpan` (`GetType() == typeof(List<T>)` chooses span or enumerator) | The two paths differ exactly when the callback mutates the list (the enumerator checks the version, the span does not), and the choice needs the exact run-time type. Generated code may not call `GetType()` (ReflectionGate: `System.Object::GetType` in assemblies, `GetType(` in rewritten sources), so the site declines with this reason (3.4). Arrays are not affected (index loop), nor copies that run no user code. |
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
- Review load: PR 1d, 4 and 8b are the largest; each lands with the unit and property tests of its families.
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
orm.lite's `scripts/PackCheck.cs` does). `THIRD-PARTY-NOTICES.md` gets an entry in PR 1a, in the form orm.lite uses for the same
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
10. The Composer pin: 0.7.1 (what the three siblings use at the clone) versus the newest 0.7.x at the time of PR 1a; the contract
    names whichever is chosen.
11. The one non-BCL decline (3.2.1, "producer shapes"): accept an engineering limit chosen from the PR 3a/3b measurements, or keep
    every shape and let the gates judge.
12. LINQ-16 (a restore path and lockfile for NuGet packages) is a prerequisite of PR 1a (Composer) and of any 4.8.0 Roslyn baseline:
    deliver it first, or vendor the Composer package as a checked-in, hash-recorded feed under LINQ-16's rules.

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
3. No reflection, no `GetType()` (the ReflectionGate bans `System.Object::GetType`), no `Type.GetType`, no `Activator`, no `dynamic`, nothing that the trimmer or ILC must be told about;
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

This sets the order of value: the plan's first slices (PR 1d: `Where`, `Select`, `Count`, `Any`, `First*`, `Contains`,
`ToArray`, `ToList`; PR 2: `All`, `Single*`, `ToHashSet`, `ToDictionary`; PR 3b: `Concat`; PR 6b and 6c: `OrderBy`, `Distinct`) cover the
measured chains of orm.lite. Joins, grouping and the phase operators are rare in those hot paths (a `Join` there is mostly
`string.Join`), so the loop owners can follow later without delaying the first consumer. If the dry run shows
`Distinct` or `OrderBy` before `Concat`, PR 3b and PR 6b/6c swap; the families are independent, but a swap must keep the
rule of 10.1 that a `*Terminals` file goes only when every chain it served is registered.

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
from the analyzer directory). The contract is `docs/emitter-api.md` of this repository (written with PR 1b); anything not named
there may change in any version; a change to anything named bumps `LinqLiteEmitter.ContractVersion`.

```csharp
namespace Neemle.LinqLite.Emit;

public static class LinqLiteEmitter
{
    public const int ContractVersion = 2;             // inlined at compile time into the embedding generator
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

**Prerequisite: LINQ-16.** The repository is package-free and `docker/test/README.md` says that before a package is added LINQ-16 must
deliver a separate restore path and a lockfile, and that stage containers never get the network. Composer is the first package, so PR 1a
depends on LINQ-16 (a restore step with the network outside the stage containers, a lockfile checked by `security`, an offline
feed for the stages), or on an equivalent decision recorded there (for example a checked-in `.nupkg` in a local feed with its hash
in the lockfile). The design does not weaken the no-network rule.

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
- **Which Roslyn the front uses.** `Linq.Lite.Build.csproj` takes Roslyn from the SDK (`HintPath` to `Roslyn/bincore`, no package, because
  the tree is package-free and the stage containers have no network), and the tool parses with `LanguageVersion.CSharp14`
  (`Program.cs`, `RewriteCommand.cs`), a member that Roslyn 4.8.0 does not have. The siblings' 4.8.0 package reference is therefore not
  copied. The front references the **Roslyn of the pinned SDK (10.0.100) by the same `HintPath`** and is compiled against it. It runs
  in two places: in the tool, against that same Roslyn; and inside the compiler of an embedding generator, which must be an SDK
  10.0.100 or later (the siblings already require .NET 10, whose SDK ships a Roslyn at or above the one the front was built against;
  an assembly built against a Roslyn binds to the same or a newer one at run time, never an older). An older compiler is not supported
  by the front, and the contract states the minimum SDK. If the family later wants the 4.8.0 baseline, the front must be rebuilt
  against the 4.8.0 package (which needs the LINQ-16 restore path, 16.2) and must not name `LanguageVersion.CSharp14`; the front
  does not name that member.
- **Language-version story.** The front never names a `LanguageVersion` member; it reads the integer value of the parse options of the
  trees it is given (`CSharpParseOptions.LanguageVersion`) and maps it by a table to Composer's `CsLanguageVersion`, clamping a value
  newer than the table to the newest Composer supports (15) and declining `OutOfScope` below the oldest the lowering can emit. The
  tool keeps parsing with C# 14 as it does now (the documented assumption of `docs/msbuild-integration.md`); an embedding generator
  passes the version of its own compilation. The lowering chooses constructs by `EmitOptions.LanguageVersion` (8.3).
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
depends on this one. The one thing that needs measuring, and is measured in the PR 1d benchmark rows, is the ReadyToRun case; NativeAOT
and JIT inline across assemblies. No "embedded copy" mode is offered, so there is one shape to test. The rewrite tool adds the
Runtime assembly to the references of its trial compilation, as it does for the other references.