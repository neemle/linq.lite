# The emitter contract

This is the contract of `Neemle.LinqLite.Emit` that docs/design-stage-composition.md names in section 16.1: what another program that embeds the emitter may rely on. Anything not named here may change in any version. A change to anything named here bumps `LinqLiteEmitter.ContractVersion`, and the change is stated in this file and in the notices.

Version 2 adds the stage methods of a site whose operands are evaluated in place (below). Version 1 is the contract of
the first PR that lowers a program (LINQ-100, PR 1b). It is deliberately small: the program language, the helper form,
the options and the output type. The plan types (`QueryPlan`, `PlanBuilder`) and the inline form arrive with the PRs
that need them and are added as new members, which is an additive change inside the major line of the contract (section
16.3 of the design).

## Version

```csharp
public static class LinqLiteEmitter
{
    public const int ContractVersion = 2;            // inlined at compile time into the embedding generator
    public static int LoadedContractVersion { get; } // read at run time; the generator compares the two and refuses a mismatch
}
```

An embedding generator compiles against the constant and compares it with `LoadedContractVersion` when it starts. A mismatch is reported by the generator as a diagnostic and not as a missing-member crash.

## The program

`Neemle.LinqLite.Core.Code.Program` is the value the emitter lowers: the parameters of the helper in the order the call site passes them, the lambda slots, the construction-time checks in chain order, the body, the type it returns, the support kinds it needs and the type parameters it repeats from the enclosing method (a name and constraints as the front spells them: `class`, `struct`, `unmanaged`, `notnull`, `new()` or a type). The statements and expressions are public records of the same namespace. They carry no Composer type, so the semantic layer stays pure; the emitter is the only project that names Composer.

The vector nodes (`VecLoad`, `VecBroadcast`, `VecConstant`, `VecInfo`, `VecUnary`, `VecBinary`, `VecShift`, `VecSelect`, `VecEqualsAll`, `VecSum`) are System.Numerics `Vector<int>` operations and are used by the vector elision only: a vector is read from an `int[]` through its data reference without a bounds check (the program's loop condition is the check), a mask is a vector whose lanes are all bits set or zero, and the per-lane arithmetic is unchecked. A program that uses them needs no support kind (the types are the BCL's own). `BinaryOp` also has the bit operators and the shifts by a count (`BitAnd`, `BitOr`, `BitXor`, `ShiftLeft`, `ShiftRight`) and `UnaryOp` has `Complement`.

`ConvertTo` (a numeric conversion, `(double)value`), `IsNaN` (of a float or a double) and `BinaryOp.Divide` and `HasValue` and `ValueOrDefault` (of a nullable value) are the nodes of the numeric terminals (Sum, Average, Min, Max) and Single: the values of a program may be int, long, float, double and decimal, and an operation marked `Checked` is a `checked` operation of its type.

`ComparerOr` (`comparer ?? Comparer<T>.Default`, or `Comparer<T>.Default` when the call has no comparer), `CompareBy` (`comparer.Compare(left, right)`) and `IsNull` (`value is null` and `value is not null`, the pattern test no user-defined operator can answer differently) are the nodes of `Min` and `Max` of a generic type, `MinBy` and `MaxBy`. A `SlotDecl` may have two parameters (the lambda of `Aggregate` takes the accumulator and the item), and its delegate type is then `Func<TAccumulate, TSource, TAccumulate>`; the lambda is a local function with two parameters under the inline policy.

`NewHashSet` and `SetAdd`, `NewDictionary` and `DictionaryAdd` are the construction and the adds of `ToHashSet` and `ToDictionary` (a null key or a key that is present throws what `Dictionary.Add` throws). `AsType` (`value as T`), `EqualsBy` (`comparer.Equals(left, right)`), `ComparerOr` with its `Equality` flag (`comparer ?? EqualityComparer<T>.Default`), `GetEnumeratorOf`, `MoveNextOf`, `CurrentOf` and `DisposeEnumerator` are the nodes of `SequenceEqual`, which tests the run-time types of its two sequences through interfaces (never `GetType`) and otherwise walks two enumerators it takes by hand and disposes in reverse order inside `try`/`finally`.

`Phases` is a producer whose parts share one consumer: the prepended values, the items of a flat inner producer and the appended values. Its fold is one `WhileLoop` over a phase counter with the consumer once, after the point where the item is known; the enumerator of the inner producer is taken by hand (`GetEnumeratorOf`, `MoveNextOf`, `CurrentOf`) when the first of its items is asked for, disposed (`DisposeEnumerator`) when it is exhausted and, on an early exit, in a `finally`. When the inner producer holds another `Phases` (an Append over a select or a where over an Append), the parts of both follow the same counter in the order the iterators read them, each part with the steps that lie between it and the outer one. The values of an Append or a Prepend are parameters of the helper after the source, in call order. `CopyToArray`, `ListAddRange`, `ListSetCount` and `ListWriteAt` are the calls of the `ToArray` and `ToList` of the AppendPrepend iterators (`ICollection<T>.CopyTo`, `List<T>.AddRange`, and the span writes after `CollectionsMarshal.SetCount`), and the consumers `ConsumeFill` and `ConsumeAddTo` write the items of a stream into an array of the exact size, a List whose count was set, or a List by `Add`.

`OrDefault` is a producer for DefaultIfEmpty: the items of its inner producer, or the one default item when the inner has none; its enumerator is taken by hand when the first item is asked for, and is kept open after the default item until the next ask (an empty source is disposed then, as `DefaultIfEmptyIterator` does). `MarkSeen` is a step that sets a flag when an item passes it; `Phases` and `OrDefault` fold as segments (values, source, default item), each with its own steps, over one phase counter. `ConsumeContains` takes an optional `WhenEmpty` value that is tested with `EqDefault` (the value first) after a loop that saw no item. `NewListOf` is `new List<T>((IEnumerable<T>)source)`, `DefaultItem` is `default(T)` as an item of the sequence (a terminal that finds nothing is `DefaultOf`), and `OneForNone` is `count switch { 0 => 1, var counted => counted }`, a count read once (the count of DefaultIfEmpty is one for a sequence with none). `ConsumeCount` takes a `Long` flag: a checked `long` counter and a `long` result.

`SinkFunction` is the consumer of a producer with several yield points as a local function `bool Sink(T item)` of the helper (`AggressiveInlining`, over the locals declared before it); `SinkReturn(true)` takes the next item and `SinkReturn(false)` ends the enumeration, and `CallSink` calls it (false: the enumeration is over). `ProducerFold` folds a `Phases` of flat parts (through `SinkFold`) as one loop per part, each calling the sink, the loops inside one loop of a level whose `Stop` edge leaves them all; an array of a static array type is a loop by index whose increment is a statement of its own (not `source[index++]`, see 3.3), any other source an enumerator taken when the part starts. When the part is exhausted, the enumerator is disposed after its loop and then set to null; the finally block disposes what is still held. A part that is left early (the `Stop` edge, an exception) is therefore disposed once, and a second call is made only on exhaustion of the part, when the disposal at its end threw. The direct `ToArray` (no Where or Select over or under the Append or Prepend) has no second call: only its finally block disposes, once. `Any()` over an Append of a Where over the source makes the second call although System.Linq does not (LINQ-109). The one disposal of an early stop is tested by the corpus row `app-stuck-first-log-4_3` of `AppendPrependStreamsDisposalThrows` (`tests/CompilerIntegration/Corpus/terminals/append-prepend-streams.cs`).

A front builds a program with `ProgramBuilder` (handles for parameters, locals, loop levels and edges; a second declaration of a local or a slot is refused with `InvalidOperationException`) and folds a producer with a consumer into statements with `ProducerFold.Fold`.

Rules the emitter holds a program to:

- A local is declared once. The emitter refuses a second declaration of the same handle (`InvalidOperationException`), as the builder does.
- An edge of the language is typed. `Next` goes to the end of the body of its level, `Stop` to the statement after the loop of its level, `Done` to the statement after the last top-level statement that holds a `Done` edge. An edge outside every loop, or naming a level that is not open, is refused.
- A loop guard is checked before the source is asked for an element, and the enumerator of a `List` or a sequence is not taken when the guard is false at the start.
- Arithmetic is checked or unchecked as the program says, whatever context the host compiles in (`EmitOptions.Checked`).

## The helper form

```csharp
public static EmittedQuery BuildHelper(Program program, string methodName, EmitOptions options);
public static string RenderHelpers(IEnumerable<EmittedQuery> queries, EmitOptions options, RenderOptions? rendering = null);
```

`BuildHelper` returns one `internal static` method of that name. Its parameters are the parameters of the program in order, then one delegate parameter for each slot that is not inlined, in slot order, named `__arg<slotId>`. Without a diagnostic the method is complete; with one nothing is written (below).

`RenderHelpers` renders the helpers of any number of queries into one class named `LinqLiteGenerated` in one document, as the rewrite tool writes them. Composer validates, formats and checks; the emitter writes no layout.

```csharp
public sealed record EmittedQuery(
    CsBody Body,                                   // helper form: empty
    CsExpression Result,                           // helper form: the callee, global::LinqLiteGenerated.<methodName>
    ImmutableArray<CsMethod> Helpers,              // helper form: the stage methods, then the helper
    ImmutableArray<string> Requires,               // the full names of the Runtime support types the code uses
    ImmutableArray<LinqLiteDiagnostic> Diagnostics)
{
    public ImmutableArray<EmittedStage> Stages { get; init; }  // version 2: the stages in call order, none for a site
                                                               // that has no stage
    public string StagedCall(string callee, IReadOnlyList<string> passed, int parameters);
}

public sealed record EmittedStage(string Callee, int Parameters, int Delegates);
```

A program with `Stages` (version 2) lowers to one `internal static` method for each stage and the method of the helper.
Stage `n` is named `<methodName>Stage<n>`, takes the state of the stage before it (a tuple of the operands taken so far)
and the operands up to `Parameters`, runs the checks of the calls up to that point in call order, and returns the state;
it carries `AggressiveInlining`. A stage takes the state, the operands up to `Parameters` and the delegates up to
`Delegates` (the ones whose null check it runs); no stage takes more than five parameters, the state and the
delegates included, and the emitter adds a stage where the delegates would not fit. The variables that the inlined
lambdas capture are parameters of the helper after the operands, as before, and are not counted in that limit. The
helper takes the state of
the last stage and the operands that remain. A front calls them
nested, `<methodName>(Stage2(Stage1(a, b), c), d)`, which `EmittedQuery.StagedCall(callee, passed, parameters)` writes
from the texts of the operands followed by the texts of the delegates, so that every operand expression runs after the
checks of the calls
in front of it, as the calls of System.Linq do; operands are never evaluated in another order than they are written.
`Helpers` holds the stage methods and then the helper.

`Requires` lists each support kind once, in the order the program asked for it. `Diagnostics` is empty when the emitter wrote code. A `LinqLiteDiagnostic` is `Declined` or `OutOfScope` with a message; in version 1 the emitter reports `OutOfScope` when a name it must use as it is (a slot, a label) is reserved by the host.

The inline form (`BuildInline`: statements and a result expression to splice into a host method) is not part of version 1.

## Options

```csharp
public sealed record EmitOptions(
    CsLanguageVersion LanguageVersion,      // the consumer's C# version (a Composer type)
    ImmutableArray<string> ReservedNames,   // identifiers in scope in the host
    string NamePrefix,                      // "__ll" by default
    NullableMode Nullable,                  // the nullable context of the rendered document (a Composer type)
    bool Checked,                           // the host compiles in a checked context
    InlinePolicy Lambdas);                  // Inline | DelegatesOnly
```

`EmitOptions.Default` is C# 14, no reserved names, the default prefix, no nullable context, an unchecked host and inlined lambdas. `InlinePolicy.Inline` places a slot that carries a fragment as a local function; a slot without one, and every slot under `DelegatesOnly` (the retry of the rewrite tool), is a delegate parameter.

## Names

Every identifier the emitter makes starts with `__`. Locals and parameters are `<NamePrefix><hint><n>` with one counter for the whole query, so two queries rendered with different prefixes cannot clash and a name in `ReservedNames` is never handed out. Labels are `<NamePrefix>next<level>`, `<NamePrefix>stop<level>` and `<NamePrefix>done`, and a label exists only where a `goto` to it exists; an edge to the innermost loop is a `continue` or a `break`. Slots are `__arg<slotId>`: the front has written that name into the text of the lambda, so the emitter claims it as it is and reports a clash as `OutOfScope`. A parameter the front marks `Exact` (the captured variable of an inlined lambda, `__c<n>`) is claimed the same way. The type parameters of the helper keep their names, which the text of the lambdas and the types use.

## What is not promised

The text of the output (layout, the numbers in the names, the order of declarations) is not part of the contract and no test compares it with a stored copy. What is promised is checked by properties (design section 8.5): the output renders without a Composer validation error, parses back with Composer's parser, declares every name once and before use, has a label for every `goto` and a `goto` for every label, contains each fragment exactly once, refers to no `System.Linq`, and renders to the same bytes for the same program.
