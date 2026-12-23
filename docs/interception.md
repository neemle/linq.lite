# Interception report

The generator reports every chain of a compilation once: as intercepted, or as refused with a reason. A chain is the walk the front end makes: it starts at a `System.Linq.Enumerable` call that is not the receiver of a `Where` or `Select` call of the same fluent expression, and goes back through the `Where` and `Select` calls to a root; a query-syntax expression is a chain of its own. The report uses that same walk (`ChainWalk`) and the same plan attempt (`PlanBuilder.Attempt`) as the generator, so the two cannot disagree. Any other `System.Linq` call (`Distinct`, `OrderBy` and so on) ends the chain upstream of it and its result is the root of the next one: `a.Where(f).Distinct().Select(g).Count()` is two chains, `Where.Distinct` (refused at `Distinct`) and `Select.Count` over an enumerable root (refused with `RootTypeNotSupported`). `ToArray` is a terminal of the table: `a.Where(f).ToArray().Select(g).Count()` is two chains, `Where.ToArray` and `Select.Count` over an array root, both intercepted, while `ToArray` called directly on an array root is a chain with no unit, refused at `ToArray`, and `List<T>.ToArray` is no LINQ call at all. A chain that is not intercepted stays on System.Linq, so an equality check over it passes trivially; the report is what lets the demo and the oracle assert that a chain was really intercepted.

## Form

The report is made of compiler diagnostics reported by `ChainReportGenerator`, a second generator in the same assembly as `LinqGenerator`. It adds no source and nothing to the consumer's compiled assembly: the generated files are the same with and without a reader of the report.

All three diagnostics have severity Info and are disabled by default, so a plain build shows nothing, and `TreatWarningsAsErrors` or `-warnaserror` never changes the build result. No refusal is a warning or an error: a chain that stays classic is never a problem (the owner rule). A later item may add warnings for sites the generator could have handled and did not; they take ids from `LQL0100` upward.

| Id | Meaning | Message |
| --- | --- | --- |
| `LQL0001` | a chain was intercepted | `Intercepted Where.Select.Sum` |
| `LQL0002` | a chain was refused | `Refused [LinkOutsideUnitTable] Where.Distinct.Count at link Distinct` |
| `LQL0003` | one summary per compilation that has a chain | `Interception report: 8 chains, 4 intercepted, 4 refused (NoTerminal 1, ...)` |

The ids `LQL0001` to `LQL0099` are the report range. A chain is named by the method names of its links joined with dots; a query-syntax root is named `query`. The location of a diagnostic is the whole chain expression.

Every diagnostic carries properties for a reader that works on the compilation: `Outcome` (`Intercepted` or `Refused`) and `Chain`; a refusal also carries `Reason` (a name of the list below) and `Link` (the method name of the failing link, empty when no single link fails). The summary carries `Chains`, `Intercepted`, `Refused` and one `Reason.<Name>` count for each reason that occurred.

The generator reports nothing when it stands down (`LinqLiteEnabled` is not true, or `LinqLiteEmbedded` is true).

## Call shapes

The front end reads the types of the links and never the form of an argument: the interceptor receives the delegate the caller built and the fused loop calls it once per element, in the order System.Linq does, whatever produced it. `CallShapeTests` proves, over `T[]` and `List<T>` with Count, Sum, and Count, Any and All with a predicate (the predicate is the argument of the terminal, in the same forms), that each of these argument forms is intercepted (listed once by the report, one interceptor per link) and prints what System.Linq prints: a lambda, a `static` method group, a delegate held in a local, in a field and in a parameter (also one made from a method group), a lambda that captures a local or `this`, an instance method group, a local function and a static local function as method group. `CallShapeRiskTests` adds a root passed by `ref` or `in`, a method that holds a ref struct local, a generic method group and a contravariant delegate variable, and a delegate returned by a call. The null checks and the order of argument evaluation are the cells of `ArgumentCheckTests` (the operator lists, the terminals, a null at the root, at each link and at the terminal predicate, and two nulls at once, over both roots and four argument shapes), run for a lambda, a delegate variable, a static method group and a capturing lambda, and the ToList identity proofs run for every shape that needs no class.

`CallShapeAllocationTests` pins the bytes per call with `GC.GetAllocatedBytesForCurrentThread` after a warm-up. With the generator on, a call allocates 0 bytes for a non-capturing lambda, a static method group, a delegate variable (the compiler builds these delegates once and caches them), a field and a static local function; with it off System.Linq allocates its iterators. A call that builds a delegate every time (a lambda that captures a local or `this`, an instance method group, a non-static local function) allocates that delegate in both builds, so the test asserts only that the bytes with the generator on are at most the bytes with it off; the generator never adds an allocation and removes the iterators.

## What is per shape and what is per call site

Every link of an intercepted chain is intercepted at its own call site: each has one `InterceptsLocation` attribute, on a thin interception method of that site. The generated types (the carrier, and with it the link and terminal bodies) are per chain shape and shared by all sites of the shape in the compilation. The interception method, the free slot (a static field and its gate) and an empty tag type stay per site. A JIT gets a distinct tag per site, so the terminal is instantiated per site; NativeAOT and a JIT run of a `PublishAot` project take the shared path, which removes the site dimension (native code is still compiled per value-type element type, and a tiered JIT can compile it again). A generic chain with a Select is the exception: its types and its slot stay per site. `units.md`, Shapes and call sites, says what makes two sites one shape.

## Generic call sites

A chain inside a generic method, a generic local function or a method of a generic type is reported like any other chain: intercepted, or refused with a reason. The rule that replaced the old limit (only `Where` links ending in `Count`) is the one of the emitter, written in `units.md` under Generic call sites: every chain the unit table accepts is intercepted at a generic site too, over `T[]` and `List<T>`, with the terminals `Count`, `Sum`, `Min` and `Max` over `int`, `ToList`, `ToArray`, `Any`, `First`, `FirstOrDefault`, `Last`, `LastOrDefault`, `Single` and `SingleOrDefault`, `Count`, `Any` and `All` with a predicate, and `First`, `FirstOrDefault`, `Last`, `LastOrDefault`, `Single` and `SingleOrDefault` with a predicate, and `ElementAt(int)`, `ElementAtOrDefault(int)` and `Contains(value)`, for value and reference element types and for any number of type parameters. A type parameter that allows a ref struct, and a type that cannot be written in generated code, are refused as `TypeNotNameable`, as at a non-generic site. The front end and the report make the same decision because they share `ChainWalk` and `PlanBuilder.Attempt`; `GenericReportAgreementTests` runs a corpus of generic call sites through both.

`GenericShapeTests` prove, for the shapes of the generic table over both roots, the element kinds (a value type, a reference type, a reference type reached through array covariance, a nullable value type, a user struct) and lengths 0, 1 and 5, that the output and the number of lambda calls equal System.Linq and that the report lists the chain once as intercepted. `GenericAllocationTests` pin the bytes per call after warm-up: 0 with the generator on for `Count`, `Sum` and the three predicate terminals, and for `ToList` and `ToArray` the bytes of the same chain over the closed element type, with a `ToArray` over an empty array answering the empty array of the last type parameter itself. The argument checks (the generic cells of `ArgumentCheckTests`, the same cells as at a closed site minus the `Sum` cells of chains that end in a `Where`, which cannot be written over a type parameter) and the `ToList` identity and call-site proofs run over generic sites too, `GenericInstantiationTests` call one site with alternating instantiations (`int`, `string`, `object`) and from its own lambda, `GenericThrowTests` throw from the selector at a chosen element (and overflow a `Sum`) and call the site again, `GenericReleaseTests` read the free slots after a null selector at a later link and after a finished chain, `GenericTerminalReleaseTests` do the same for a null and a throwing terminal predicate (first and later element) in every layout over both roots and measure 0 bytes for the call that follows, and `GenericContainerTests` cover a method of a generic type, a generic method of a generic type, a nested generic type and generic local functions.

## Names and binding

A link is matched by the value of its identifier, so an escaped spelling (`@Where`, `@Count`, `@Contains`) is the same call as the plain one: it is intercepted and reported like it (`EscapedNameTests`). A call is an `Enumerable` call by the method the compiler binds, not by its name: `a.Contains(v)` on a `T[]` binds `System.MemoryExtensions.Contains` where `System` is imported, and on a `List<T>` it binds `List<T>.Contains`. Neither is an `Enumerable` call, so neither is intercepted or reported. Where only `System.Linq` is imported, the same call on an array binds `Enumerable.Contains`: a terminal called directly on the root, refused as `LinkOutsideUnitTable` at `Contains` like every bare terminal, and a null array still raises `ArgumentNullException` for `source` from System.Linq (`BareContainsTests`).

## Reading it in a build

Enable the three ids, for example in a `.globalconfig` that the project lists in `GlobalAnalyzerConfigFiles`, or in an `.editorconfig`:

```
is_global = true
dotnet_diagnostic.LQL0001.severity = suggestion
dotnet_diagnostic.LQL0002.severity = suggestion
dotnet_diagnostic.LQL0003.severity = suggestion
```

Set the `ErrorLog` build property to a file name and build. The compiler writes one result for each diagnostic to that file, and a script counts them with `grep -c` on that one file:

```
grep -c '"ruleId": "LQL0001"' build.sarif
grep -c '"ruleId": "LQL0002"' build.sarif
grep -c 'Refused \[NoTerminal\]' build.sarif
```

## Reasons

The reasons are the names of the closed `RefusalReason` list, in the order `PlanBuilder.Attempt` decides them: a chain gets the first that applies. A reason marked defensive has no source that produces it through the report; a test asserts that the only reasons without a message test are the ones marked here.

- `QuerySyntax`: the chain starts from a query-syntax expression (alone, or with calls after it).
- `ChainShapeNotSupported`: a chain hung off `?.` without an intervening `!` (`h?.Items.Where(f).Count()`; `h?.Items!.Where(f).Count()` is intercepted). What follows the terminal does not matter: a member access, a call, an operator, an index or parentheses (`Count().ToString()`, `ToList().Count`, `First().Name`, `Count() + 1`, `ToList()[0]`, `(a.Where(f).Count()).ToString()`) leave the chain intercepted, and a further chain on the result is a chain of its own with its own entry. It is also the reason for a chain inside an expression tree: a lambda or a query clause that the compiler converts to `Expression<TDelegate>`, `LambdaExpression` or `Expression`, at any depth, because the tree is data and keeps naming the System.Linq methods. This case is decided after every other check, so a chain inside a tree that is refused for another cause keeps that reason.
- `RootTypeNotSupported`: the root is neither a single-dimension array `T[]` nor a `List<T>` whose static type is exactly that (an `IEnumerable<T>`, a type derived from `List<T>`, a parenthesised intermediate chain such as `(a.Where(f)).Count()` whose root is the parenthesised call, the result of `Distinct`, the static call form; a parenthesised root such as `(a).Where(f).Count()` is intercepted).
- `LinkOutsideUnitTable`: a link is not in the unit table, and the failing link is named. This includes the indexed overloads, a terminal form with no entry (`FirstOrDefault`, `LastOrDefault` or `SingleOrDefault` with a default value, `Sum`, `Min` or `Max` with a selector or over another element type, `Min` or `Max` with a comparer or as the generic form (also over `int`), `Count` on the root, `Contains` with a comparer, `ElementAt` and `ElementAtOrDefault` with a `System.Index`, a bare `ElementAt` or `Contains`), a call the table does not hold (`Distinct`, and `ToArray` called directly on the root), and an operator the table has no unit for after the previous ones (since LINQ-230 every sequence of `Where` and `Select` has a unit, over `T[]` and over `List<T>`, so `Select.Where.Count` is intercepted and the failing link is always one of the other calls).
- `NoTerminal`: the last link is Where or Select and nothing ends the chain.
- `RootElementNotSupported`: the root element cannot be carried (tuple syntax, a multi-dimensional array, a type nested in a generic type such as `Gen<string>.Nest`).
- `TypeTextNotSupported`: the text of a type of the chain is not understood by the emitter (a result type nested in a generic type, such as `Gen<string>.Nest`).
- `TypeNotNameable`: a type of the chain cannot be written in generated code. This includes a chain whose generated code would write an obsolete or experimental type, also a type of a referenced module or assembly marked `[Experimental]`: a call site may name it legally, inside a member so marked or under a `#pragma warning disable`, and neither reaches a generated file (`ObsoleteElementTests`, `ExperimentalElementTests`, `ExperimentalReferenceTests`).
- `LocationNotInterceptable` (defensive): the compiler offers no interceptable location for a link. No source builds it today: every link the front end plans is a call with a member name, for which the compiler always gives a location, so a test cannot construct it; it stays as the answer if a compiler ever declines one.
- `TerminalNotEmitted` (defensive): the terminal has a unit but no emission yet. Only a plan built by hand for `Emitter.Check` reaches it (a Sum over an element type other than `int`, a predicate terminal without its argument or with a result of the wrong type); the front end refuses such a chain earlier as `LinkOutsideUnitTable` at the Sum, so the report never prints it.

The meaning of each reason in the seam is in `units.md`. Four are the reasons the architecture names (`RootTypeNotSupported`, `LinkOutsideUnitTable`, `NoTerminal`, `QuerySyntax`); the rest come from the same plan and check that the front end already runs, so the report and the interception cannot disagree: a chain is reported as intercepted exactly when the front end plans it. A test runs a corpus of sources through both the report and the generator and asserts that each entry is intercepted exactly when an interceptor exists at its location.
