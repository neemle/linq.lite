# Neemle.LinqLite

A build-time source generator that rewrites System.Linq chains into direct loops, which need none of System.Linq's iterator objects. You write ordinary LINQ; no code changes are needed. There is no runtime library.

## Requirements

- Build with .NET SDK 10 or later. The generator loads only in compiler hosts of .NET 10 or later. Older SDKs, and compilers hosted on .NET Framework, cannot load it.
- Target net10.0 or later. A project with another target (for example net9.0 or netstandard2.0) is not rewritten.
- Use C# 7.3 or later. Below C# 11, fewer chains are rewritten: only basic operators over arrays and `List<T>`.

## Install

Reference the `Neemle.LinqLite` package in each project whose chains should be rewritten.

How the reference reaches other projects:

- `dotnet add package` writes `PrivateAssets=all`, because this is a development dependency. Projects that reference your project get neither the generator nor its settings.
- A hand-written `<PackageReference>` without `PrivateAssets` passes both on, so the chains of those projects are rewritten too.

## Switch off

```xml
<PropertyGroup>
  <LinqLiteEnabled>false</LinqLiteEnabled>
</PropertyGroup>
```

No code is generated then. The setting of `UseSizeOptimizedLinq` described below still applies while the package is referenced.

`LinqLiteEmbedded=true` also makes the package stand down. It is meant for a host that embeds the emitter itself.

## What is rewritten

A chain is rewritten when its source and every operator are supported, in the order you use them, and it ends in a supported call that produces a result. Anything else stays on System.Linq and runs as before. That is not an error. Chains in generic methods and types are covered too, with more exceptions than elsewhere.

**Sources**

- arrays and `List<T>`;
- `Enumerable.Range` and `Enumerable.Repeat`;
- other collections typed as their own class or struct, for example `string`, `HashSet<T>`, `Dictionary<TKey, TValue>`, `ImmutableArray<T>`, or your own `IEnumerable<T>` class;
- variables typed `IList<T>`, `ICollection<T>`, `IReadOnlyList<T>` or `IReadOnlyCollection<T>`, in a few shapes, mainly chains that start with `Select`, `Append`, `Prepend` or `Concat`;
- `Cast<T>()` or `OfType<T>()` written first over a multi-dimensional array, and `OfType<T>()` over an array of a reference type.

**Operators**

`Where`, `Select` (also with an index), `Skip`, `Take` (also with a range), `SkipLast`, `TakeLast`, `SkipWhile`, `TakeWhile`, `Append`, `Prepend`, `Concat`, `Index`, `DefaultIfEmpty`, `Reverse`, `Distinct`, `DistinctBy`, `Union`, `UnionBy`, `Except`, `ExceptBy`, `Intersect`, `IntersectBy`, `Order`, `OrderDescending`, `OrderBy`, `OrderByDescending`, `ThenBy`, `ThenByDescending`, `GroupBy`, `Join`, `LeftJoin`, `RightJoin`, `GroupJoin`, `SelectMany`, `Zip`, `Chunk`.

`Cast` to another element type, and `OfType` from a reference type to a non-nullable reference type, are also rewritten behind `Where`, `Select`, `Skip` or `Take`, in a chain whose other links are `Where`, `Select`, `Skip`, `Take`, `TakeWhile`, `SkipWhile` or `Index` and that does not end in `SequenceEqual`. `Cast` directly after `Skip` or `Take` of an array or a `List<T>` stays on System.Linq.

**Calls that end a chain**

`Count`, `LongCount`, `Any`, `All`, `First`, `Last`, `Single`, `ElementAt` (and their `OrDefault` forms), `Contains`, `Sum`, `Average`, `Min`, `Max`, `MinBy`, `MaxBy`, `Aggregate`, `ToArray`, `ToList`, `ToHashSet`, `ToDictionary`, `SequenceEqual`.

## What stays on System.Linq

- A chain with no ending call, for example one used by `foreach` or returned from a method.
- A source typed `IEnumerable<T>`, unless a cast, `as` or `AsEnumerable()` written there shows that it is an array or a `List<T>`.
- `FullJoin`, `CountBy`, `AggregateBy`, `Shuffle`, `ToLookup`, `TryGetNonEnumeratedCount`, and `Cast` or `OfType` other than as above.
- `Join`, `LeftJoin`, `RightJoin` and `GroupJoin` whose key is of an anonymous type, when a comparer is given.
- `Skip` after `Join`, `LeftJoin`, `SelectMany` or `Chunk`; `Take` after `Chunk`; `ElementAt` after a `Take` behind a join or `SelectMany`.
- Around `RightJoin`: before it, anything but `Where`, `Select`, `Skip` and `Take`; after it, anything but `Where`, `Select`, `TakeWhile`, `SkipWhile` and `Index`.
- Joins, grouping, ordering, set operators, `SelectMany`, `Zip`, `Chunk`, `TakeWhile`, `SkipWhile`, `Index`, `Reverse` and `DefaultIfEmpty` over a collection other than an array or a `List<T>` (such as a `HashSet<T>` or a `string`), or over a type parameter or an anonymous type.
- An anonymous or private result type made by a join or by `GroupBy` (a result selector, or a `Select` after it), unless that call is followed directly by `Count`, `Any`, `First`, `Last`, `FirstOrDefault`, `LastOrDefault`, `ToList` or `ToArray` without an argument, or, behind `GroupBy`, by ordering as below. An anonymous join key is fine.
- Ordering after a join, and `Order` or `OrderDescending` after `GroupBy`. `OrderBy` and `ThenBy` (also descending) after `GroupBy` are rewritten in a chain that ends in `ToList` or `ToArray`, has only `Where` and `Select` between its source and the ordering besides `GroupBy`, and only `ThenBy`, then `Skip` and `Take`, then `Select` after it.
- Most calls made directly on an array or a `List<T>`, such as `array.Sum()` or `array.First()`. The exceptions are `LongCount`, `MinBy`, `MaxBy`, `ToHashSet`, `ToDictionary`, `SequenceEqual`, `ElementAt` counted from the end, and `Sum`, `Average`, `Min` and `Max` with a selector.
- `Reverse` followed by another operator, and `DefaultIfEmpty` followed by an operator other than `Where` or `Select`.
- `DefaultIfEmpty` directly on a `T[]` with only the ending call after it (System.Linq returns a non-empty array itself), and `ToDictionary` after `DefaultIfEmpty` over a source whose count is known.
- `Order`, `OrderDescending`, `OrderBy` or `OrderByDescending` behind any operator other than `Where`, `Select`, `Cast` and `OfType`, and `GroupBy` as above. A `Where` or `Select` with an index counts as another operator.
- Some other combinations, mostly around `Zip`, `Chunk`, `GroupBy`, joins, the set operators, `Take` with a range, and `Append`, `Prepend` or `Concat`. Over sources other than arrays and `List<T>` there are more of them.
- Chains inside expression trees, and some chains behind `?.`.
- Very long chains in generic code (warning LQL0100).
- A chain over a type the generated code cannot write, for example an array of pointers in a project that does not allow unsafe code.
- Chains of a project where a type takes a name the generated code relies on: for example a type called `Neemle`, `var` or `nint` outside every namespace, or a second copy, yours or a reference's, of a framework type such as `System.Runtime.InteropServices.CollectionsMarshal`.
- A chain whose call the compiler cannot redirect, for example in a source file that is compiled twice with the same text.

The report described under "See what was rewritten" names each chain that was not rewritten.

## Same behaviour as System.Linq

A rewritten chain is meant to give the same results, the same exception types and `ParamName`, to throw at the same moment, and to call your lambdas in the same order and the same number of times. A difference is a bug: please report it.

Not part of that promise:

- exception message texts;
- stack traces;
- the `Capacity` of a returned list.

## Allocations

For `Where` and `Select` chains (without an index) over arrays and `List<T>` with non-capturing lambdas:

- no iterator objects, no boxed enumerators and no new delegate per call;
- after the first call of a call site, chains ending in a call such as `Count`, `Sum`, `Any`, `All` or `First` allocate 0 bytes.

To get there, each call site keeps an object and reuses it for as long as the process runs. When the same call site is entered again before it finished, or is used by several threads at once, more objects may be allocated.

Other chains:

- Operators that need a buffer, such as `Distinct`, `OrderBy`, `GroupBy` or `Join`, may keep small buffers between calls, and may still allocate.
- `ToList` and `ToArray` may rent temporary arrays from `ArrayPool<T>.Shared` and return them.

In every chain:

- a lambda that captures variables still allocates its closure and delegate where you write it;
- a call that returns a collection allocates that collection.

The rule is never to allocate more than System.Linq. Known exceptions:

- in rare cases, the first call of a call site may allocate up to 48 bytes more;
- some calls that end in an exception may allocate more, for example `Aggregate` with a result selector in a build without optimisation.

## Query syntax

A query made of one `from`, `where` clauses and a `select`, ended by one of the calls above, is rewritten like its method form, except in generic code. Other query clauses stay on System.Linq.

The compiler cannot redirect a query clause, so a build step of the package changes the call targets in the compiled assembly.

The step runs when the generator is on, the build writes a portable or embedded PDB, and the build is deterministic. `LinqLiteQueryRewrite=false` switches it off. `LinqLiteQueryRewriteStrict=true` makes a query that the step leaves on System.Linq an error (LQL0101).

### Strong-name signing

Changing a fully signed assembly would break its signature, and the package never reads a private key. So in an assembly signed with a key file or a key container, query expressions stay on System.Linq and the build warns once (LQL0103); with `LinqLiteQueryRewriteStrict=true` that is an error. Method-syntax chains are rewritten as usual. With `TreatWarningsAsErrors`, add `LQL0103` to `WarningsNotAsErrors`, or set `LinqLiteQueryRewrite=false` if System.Linq is what you want there.

Public-signed and delay-signed assemblies hold no signature, so their queries are rewritten.

### Hot Reload and Edit and Continue

The build step runs only in a build. A method you edit while the program runs, under `dotnet watch` or a debugger, is compiled without it, so the query expressions in that method run on System.Linq until the next build. Edit and Continue in a debugger has not been tested.

Leave `EmitCompilerGeneratedFiles` off for a `dotnet watch` session. With it on, a compiler defect can end the session when you edit a method that has generated code, from this package or from another generator such as `[GeneratedRegex]`.

## See what was rewritten

The report messages are off by default. Turn them on in `.editorconfig`:

```ini
[*.cs]
dotnet_diagnostic.LQL0001.severity = warning
dotnet_diagnostic.LQL0002.severity = warning
```

| Id | Meaning |
| --- | --- |
| LQL0001 | a chain was rewritten |
| LQL0002 | a chain stays on System.Linq, with the reason |
| LQL0003 | summary for the project |
| LQL0004 | the target framework is not supported |
| LQL0100 | a chain is too long (warning, on by default) |
| LQL0101 | a query stays on System.Linq (strict mode only) |
| LQL0102 | the generator failed on a chain (warning, on by default) |
| LQL0103 | queries stay on System.Linq in a fully signed assembly (warning, on by default; error in strict mode) |

With `TreatWarningsAsErrors`, use `suggestion` instead of `warning` and read the messages from the file named by the `ErrorLog` property.

## The System.Linq your application runs

The package turns the speed-optimised System.Linq on by default, also under NativeAOT, where .NET uses the size-optimised one by itself. It does so through the MSBuild property `UseSizeOptimizedLinq`, which the package sets to false only when you set no value. The setting is application-wide: all System.Linq use in the application is affected, also with `LinqLiteEnabled=false`, and a NativeAOT or trimmed binary grows.

To keep the size-optimised System.Linq, set `UseSizeOptimizedLinq` to true. The generated code reads the same switch at run time and has a second form for that System.Linq, also under NativeAOT. A chain without a second form runs on System.Linq.

Two limits:

- The default reaches only a project that receives the package's build assets. A library that references the package privately (`PrivateAssets=all`) does not pass it on to the application that hosts the library. That application keeps its own setting, and the library's chains follow it at run time.
- `AppContext.SetSwitch` for `System.Linq.Enumerable.IsSizeOptimized` is supported only before the first use of LINQ.

## Licence

linq.lite is MIT licensed; the licence text is the file LICENSE in this package. The package bundles Neemle.CSharpComposer.dll under the MIT licence; its notice is the file THIRD-PARTY-NOTICES.txt in this package.
