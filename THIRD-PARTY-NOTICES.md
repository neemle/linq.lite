# Third-party notices

Parts of the code that Linq.Lite generates are ported from the .NET runtime (`dotnet/runtime`, tag `v10.0.0`, `src/libraries/System.Linq/src/System/Linq/`), which is licensed under the MIT license below. The port keeps the
structure, the order of calls and the exceptions of the original, so that a rewritten query does what the framework's own operator does:

- `Lookup.cs`, `Grouping.cs`, `PartialArrayEnumerator.cs` (the lookup behind `GroupBy`, `ToLookup`, `Join`, `GroupJoin`, `LeftJoin`, `RightJoin`, the group object with its `IList<T>` members and enumerator, the shared empty lookup, `ApplyResultSelector`): `GeneratedSupport.cs` (`LinqLiteLookup`, `LinqLiteGrouping`, `LinqLitePartialArrayEnumerator`, `LinqLiteEmptyLookup`, `LinqLiteGroup`).
- `Grouping.SpeedOpt.cs` (`GetCount` of the group iterators: the lookup is built and counted, a result selector is never called): `QueryPlanner.cs`.
- `CountBy.cs` and `AggregateBy.cs` (the iterators and the dictionary fill): `KeyedProducerPlanner.cs` (the generated `Query<id>`, `Query<id>Iterate` and `Query<id>Fill` methods).
- `Select.SpeedOpt.cs`, `Where.SpeedOpt.cs` (`GetCount`, `TryGetFirst`, `TryGetLast` and `TryGetElementAt` of the Select and Where iterators over an array, a List and a group or join head: the element is picked first and the selectors run on it only, Last of a Where over an array or List scans from the end, Any of Select stages is the count, Count calls every selector) and `SequenceEqual.cs` (the two enumerators walked together after a stage): `QueryPlanner.cs`.
- `Grouping.cs` (`GroupByIterator`, `GroupByResultIterator` behind Where and Select stages: the stages run in the loop that fills the lookup), `Join.cs` and `GroupJoin.cs` (`JoinIterator`, `GroupJoinIterator` behind Where and Select stages: the lookup is built once the first outer element exists) and `SkipTake.SpeedOpt.cs` (`IEnumerableSkipTakeIterator`: a Take behind a group or join head reads no element past the last one taken): `QueryPlanner.cs`.
- `Shuffle.cs` and `Shuffle.SpeedOpt.cs` (`ToArray` and `ToList` of the shuffle iterator: take the array or list of the source, shuffle it with `Random.Shared`): `QueryPlanner.cs` (the generated `Shuffled<id>` methods).
- `Shuffle.SpeedOpt.cs` (`ShuffleIterator` and `ShuffleTakeIterator`: `GetCount`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Take`, and `SampleToList` reservoir sampling with `Random.Shared`): `QueryPlanner.Shuffle.cs` (the generated `Reservoir<id>`, `Sampled<id>` and `Picked<id>` methods).
- `Skip.cs`, `Take.cs`, `Skip.SpeedOpt.cs`, `Take.SpeedOpt.cs`, `SkipTake.SpeedOpt.cs` (`IListSkipTakeIterator`), `Select.SpeedOpt.cs` (`IListSkipTakeSelectIterator`) and the `First`, `Last`, `ElementAt`, `Single`, `Count`, `Any`, `ToArray`, `ToList` answers of those iterators (window arithmetic, the MoveNext condition, `Fill`): `QueryPlanner.ListPartition.cs` and the partition loop of `QueryPlanner.cs`.
- `AppendPrepend.cs` (`AppendPrependIterator`, `AppendPrepend1Iterator`, `AppendPrependN`: the prepended items, the source enumerator created when they are used up and disposed when it ends, the appended items): the three-phase loop of `QueryPlanner.cs` (`MidRunHeader` in `QueryPlanner.ListPartition.cs`).
- `DefaultIfEmpty.cs` (`DefaultIfEmptyIterator`: the enumerator created by the first MoveNext, the default value of an empty source, the enumerator kept until the next MoveNext) and `Chunk.cs` (`EnumerableChunkIterator` and `ArrayChunkIterator`: the initial `min(size, 4)` buffer, doubling up to the size, a full chunk yielded at once, the trimmed last chunk): the phase loops of `QueryPlanner.cs` (`MidRunHeader` in `QueryPlanner.ListPartition.cs`).
- `Concat.cs` (`Concat2Iterator`, `ConcatNIterator`, `ConcatIterator.MoveNext`: the first sequence, then each operand in turn, each enumerator created when the one before it is done and disposed first): the concat phase loop of `QueryPlanner.cs` (`MidRunHeader` in `QueryPlanner.ListPartition.cs`).
- `Union.cs` (`UnionIterator`, `UnionByIterator`: one set over the first sequence and the operand, the operand's enumerator created when the first is done) and `Zip.cs` (`ZipIterator`: both enumerators taken at the first MoveNext, the second advanced only when the first has an item): the union and zip phase loops of `QueryPlanner.cs` (`MidRunHeader` in `QueryPlanner.ListPartition.cs`).
- `ToCollection.cs` (`ToHashSet` with a comparer) and `Distinct.SpeedOpt.cs` (`DistinctIterator` `ToArray`, `ToList`, `GetCount`): both are the `HashSet<T>(IEnumerable<T>, IEqualityComparer<T>)` constructor over the source; `QueryPlanner.cs` (the generated `Query<id>` methods of `ToHashSet(comparer)` and `Distinct(comparer)` over a source that is not an array).
- `Min.cs` and `Max.cs` (generic `Min`, `Max`, `MinBy`, `MaxBy` with a comparer: null keys skipped, the comparer or `Comparer<T>.Default`), `OrderedEnumerable.cs` (`CompareAnyKeys`: the call and sign convention for a given comparer), `SelectMany.cs`, `SkipWhile.cs`, `TakeWhile.cs` (index overloads) and `ToCollection.cs` (`ToDictionary` over pairs: the `Dictionary` constructor): `QueryPlanner.cs`.
- `OrderedEnumerable.cs` (`CachingComparer` and `CachingComparerWithChild`, `TryGetLast(predicate)`: the comparer chain of ThenBy, with a Where or Select stage in front) and `OrderedEnumerable.SpeedOpt.cs` (`TryGetFirst`, `TryGetLast` scans)
- `OrderedEnumerable.SpeedOpt.cs` (`TryGetElementAt`, `TryGetFirst`, `TryGetLast`, `Contains` of the ordered iterator), `ElementAt.cs` (`TryGetElementFromEnd`, the `Index` overloads), `Take.cs` and `Take.SpeedOpt.cs` (`Take(Range)`: the range partition, `TakeIteratorRange`, `TakeRangeFromEndIterator` with a countable source), `Single.cs`, `First.cs` and `Count.cs` (what is enumerated for an ordering): `QueryPlanner.cs`.
- `OfType.cs` and `Cast.cs` (`OfTypeIterator` to a reference type over a non-generic source: the non-generic enumerator, the type test, disposal when IDisposable): `src/Roslyn/SourceClassifier.cs` (`NonGenericOfType`) and `QueryPlanner.cs`.
- `Take.cs` (`TakeLast`, `TakeRangeFromEndIterator`: an iterator that is no list and has no cheap count, so `Count`, `Any`, `First`, `Last` and `ElementAt` of `Count.cs`, `Any.cs`, `First.cs`, `Last.cs` and `ElementAt.cs` enumerate it after the whole source went into its queue): `QueryPlanner.cs`.
- `ElementAt.cs` (the `Index` overloads: an index from the end is the count of the source, `TryGetNonEnumeratedCount`, minus its value, then the `int` overload) and `Select.SpeedOpt.cs` (`TryGetElementAt` of the array and list Select iterators: one selector call): `QueryPlanner.cs`.
- `OrderedEnumerable.cs` (`CachingComparer`, `CachingComparerWithChild`, `OrderedIterator.TryGetLast(predicate)`), `OrderedEnumerable.SpeedOpt.cs` (`TryGetFirst` and `TryGetLast` of one key without a parent), `Where.SpeedOpt.cs` (`IEnumerableWhereIterator` over an ordering), `Last.cs` (`TryGetLast(predicate)`), `ToCollection.cs` (`ToDictionary` over a partition: count first, empty dictionary for 0) and `Take.cs` (`Take(Range)` from a `Range` variable: the bounds as indexes with the count): `QueryPlanner.cs`, `QueryPlanner.ListPartition.cs`.
- `Iterator.SpeedOpt.cs` and `SkipTake.SpeedOpt.cs` (`IEnumerableSkipTakeIterator`: `Skip` and `Take` after `Concat`, `Union`, `UnionBy` and `Zip`): `QueryPlanner.cs` (the counters of the phase loop).
- `DefaultIfEmpty.cs` and `Last.cs` (`TryGetLast` with a predicate over the array that `DefaultIfEmpty` returns itself: scanned from the end): `QueryPlanner.cs` (the prelude of the DefaultIfEmpty phase loop).
- `AppendPrepend.SpeedOpt.cs` (`AppendPrepend1Iterator` and `AppendPrependN`: `GetCount`, `ToArray`, `ToList`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`) with the defaults of `Iterator.SpeedOpt.cs`: `QueryPlanner.AppendTerminals.cs`.
- `Select.SpeedOpt.cs` and `Where.SpeedOpt.cs` (`GetCount(onlyIfCheap: false)` of the Select, Where and merged Where-Select iterators: the selectors and predicates run over every element the source yields), `Count.cs`: `QueryPlanner.cs`.
- `Take.cs` (`TakeLast`: `TakeRangeFromEndIterator` with a countable source starts the window at the count minus n; an opaque iterator for `Last`/`ElementAt`/`Count`, kept as BCL fallback after a `Select`), `Select.SpeedOpt.cs` (`IListSelectIterator` partition: `Skip`/`Take` before the selector) and `Skip.cs`/`Take.SpeedOpt.cs` (`IListSkipTakeSelectIterator`): `QueryPlanner.cs`, `QueryPlanner.ListPartition.cs`.
- `Union.cs`, `Intersect.cs`, `Except.cs` (the sets behind `UnionIterator`, `IntersectIterator`, `ExceptIterator`: `Add` and `Remove` of a `HashSet<T>`; the result order is the order of the first sequence, so a bitmap over int keys answers the same): `GeneratedSupportSets.cs`, `QueryPlanner.cs`.
- `OrderedEnumerable.cs` (`EnumerableSorter`: the stable order by key, ties by position; the counting placement is the same permutation) and `OrderedEnumerable.SpeedOpt.cs` (`ToArray` of an ordering: the buffer is the source's array, the result has the size of the buffer): `QueryPlanner.cs`.
- `Chunk.cs` (the argument checks of `Chunk`, the empty-array shortcut and `ChunkIterator`: the number of chunks of an array is its length over the size, rounded up), `Count.cs` and `AnyAll.cs`: `QueryPlanner.Counts.cs`.
- `Union.cs`, `Union.SpeedOpt.cs` (`UnionIterator`: one set over the first sequence and the operand, `Add` per element, the elements yielded in the order of the sequences): the same phase loop with the bitmap set of `GeneratedSupportSets.cs` for int arrays: `QueryPlanner.ListPartition.cs`, `QueryPlanner.cs`.
- `Join.cs` and `Lookup.cs` (`JoinIterator`: the lookup of the inner sequence is built first, each outer element then reads the group of its key; a group lists its elements in the order they were added, which the grouped layout of `LinqLiteIntTable` keeps): `GeneratedSupportTables.cs`, `QueryPlanner.cs`.
- `GroupBy.cs`, `Grouping.cs` and `Lookup.cs` (`GroupedEnumerable`, `Lookup.Create`: the groups come out in the order of the first element of each key, and the key selector runs once per element in source order; `Select(g => g.Key)` reads nothing else of a group): `QueryPlanner.cs`.
- `DefaultIfEmpty.SpeedOpt.cs` (`DefaultIfEmptyIterator`: `GetCount`, `ToArray`, `ToList`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`): `QueryPlanner.DefaultTerminals.cs`.
- `Concat.cs` and `Concat.SpeedOpt.cs` (`Concat2Iterator`: `GetCount`, `ToArray`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`, `ConcatIterator.ToList`; the empty-array shortcuts of `Concat`): `QueryPlanner.ConcatTerminals.cs`.
- `Chunk.cs` (`ArrayChunkIterator`, `EnumerableChunkIterator`: no `Iterator<T>` overrides, so `Count`, `Any`, `First`, `Last`, `ElementAt` and `Contains` enumerate it): `QueryPlanner.cs` (the Chunk phase loop).
- `ToCollection.cs` (`ToDictionary`: `TryGetNonEnumeratedCount` sizes the table, a count of 0 is the empty dictionary) after `Append`, `Prepend`, `DefaultIfEmpty` and `Concat` iterators (`GetCount(onlyIfCheap: true)` of `AppendPrepend.SpeedOpt.cs`, `DefaultIfEmpty.SpeedOpt.cs`, `Concat.SpeedOpt.cs`): `QueryPlanner.cs` (the table size of the phase loop).
- `Concat.cs` and `Concat.SpeedOpt.cs` (`ConcatNIterator`: `GetCount`, `PreallocatingToArray`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`; the fold of several `Concat` calls): `QueryPlanner.ConcatManyTerminals.cs`.
- `Concat.SpeedOpt.cs` (`ConcatIterator.ToList`: a list sized by the cheap counts of both operands, `AddRange` of the second) and `Union.SpeedOpt.cs` (`UnionIterator.ToList`: the set's elements are the list) after iterators: `QueryPlanner.cs` (the list creation of the phase loop).
- `Take.cs` and `Take.SpeedOpt.cs` (`Take(Range)`: `SpeedOptimizedTakeRangeIterator`, `TakeIteratorRange` of a Select iterator, `TakeRangeFromEndIterator` with a countable source) and `ElementAt.cs` (`ElementAt(Index)` over the count of a partition): `QueryPlanner.cs`.
- `Skip.cs`, `Take.cs` and `SkipTake.SpeedOpt.cs` (`IListSkipTakeIterator`): a class that implements `IList<T>` but is no `List<T>` takes the same partition path, every read through the interface: `src/Roslyn/SourceClassifier.cs` (`IsIListClass`) and `QueryPlanner.ListPartition.cs`.
- `Count.cs`, `AnyAll.cs`, `First.cs` (`Count`, `Any`, `All`, `First`, `FirstOrDefault` with a predicate: the answer is the same for every element of a pure predicate, so a vector at a time computes it): `src/Core/Rules/VectorPredicateElision.cs` (the rule), with the fact of the predicate read by `src/Roslyn/PredicateFacts.cs` and the vector nodes lowered by `src/Emit/ComposerLowering.Vector.cs`.
- `Union.cs`, `Intersect.cs`, `Except.cs` (the sets behind `UnionIterator`, `IntersectIterator`, `ExceptIterator`: `Add` and `Remove` of a `HashSet<T>`; the result order is the order of the first sequence, so a bitmap over int keys answers the same): `GeneratedSupportSets.cs`, `QueryPlanner.cs`.
- `OrderedEnumerable.cs` (`EnumerableSorter`: the stable order by key, ties by position; the counting placement is the same permutation) and `OrderedEnumerable.SpeedOpt.cs` (`ToArray` of an ordering: the buffer is the source's array, the result has the size of the buffer): `QueryPlanner.cs`.
- `Range.cs`, `Range.SpeedOpt.cs`, `Repeat.cs`, `Repeat.SpeedOpt.cs` and `Empty.cs` (`RangeIterator`, `RepeatIterator`: `GetCount`, `ToArray`, `ToList`, `Skip`, `Take`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`, the `IList<T>` members): `QueryPlanner.RangeTerminals.cs`.
- `Cast.cs`, `Cast.SpeedOpt.cs` and `OfType.cs` (`Cast` and `OfType` to a value type over a non-generic source: the source itself when it already is an `IEnumerable<T>`, `CastIterator`, `CastICollectionIterator`, `OfTypeIterator` otherwise): `QueryPlanner.CastDispatch.cs`.
- `Where.SpeedOpt.cs`, `Select.SpeedOpt.cs`, `AppendPrepend.SpeedOpt.cs`, `DefaultIfEmpty.SpeedOpt.cs`, `Concat.SpeedOpt.cs` (`GetCount(false)`, `TryGetFirst`, `TryGetElementAt` of the iterators in front of and behind `Append`, `Prepend`, `DefaultIfEmpty`, `Concat` and `Chunk`): `QueryPlanner.cs` (the phase loop).
- `Where.SpeedOpt.cs` (`ArrayWhereIterator`, `ListWhereIterator`: `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`) and `Select.SpeedOpt.cs` (`ArraySelectIterator`, `ListSelectIterator`) with the overrides of `AppendPrepend.SpeedOpt.cs`, `DefaultIfEmpty.SpeedOpt.cs` and `Concat.SpeedOpt.cs`: `QueryPlanner.StageTerminals.cs`.
- `Skip.cs`, `Take.cs`, `SkipTake.SpeedOpt.cs` (`IListSkipTakeIterator` over a sealed class of the project that implements `IList<T>`): `src/Roslyn/SourceClassifier.cs` (`IsUserSealedIList`).
- `SkipTake.SpeedOpt.cs` (`IListSkipTakeIterator` over an array in front of `Concat`, `Union`, `Append`, `Prepend`, `DefaultIfEmpty` and `Chunk`: the window is the elements the stage sees, and `CopyTo` takes `Slice(start, 0)` of the array for a window that starts past its end), with `Concat.SpeedOpt.cs` (`Concat2Iterator.ToArray`) and `AppendPrepend.SpeedOpt.cs` (`ToArray`): `QueryPlanner.cs` (the phase loop and the guard before ToArray).
- `SkipTake.SpeedOpt.cs` (`IListSkipTakeIterator` over a `List<T>`: read by index against the live count, `Count`, `TryGetLast`, `TryGetElementAt`, `IndexOf`) with `Concat.SpeedOpt.cs` (`Concat2Iterator.TryGetLast`, `TryGetElementAt`, `Contains`, `GetCount`, `ConcatIterator.ToList`), `AppendPrepend.SpeedOpt.cs`, `DefaultIfEmpty.SpeedOpt.cs` and `ToCollection.cs` (the `ToDictionary` table size): a window of a list or an array in front of `Concat`, `Append`, `Prepend` and `DefaultIfEmpty`: `QueryPlanner.WindowConcatTerminals.cs`, `QueryPlanner.cs` (the phase loop, the list creation and the table size).
- `Select.cs` and `Select.SpeedOpt.cs` (`IEnumerableSelectIterator`, `IListSelectIterator`: `GetCount`, `TryGetLast`, `TryGetElementAt`) with `AppendPrepend.SpeedOpt.cs` (`AppendPrepend1Iterator`, `AppendPrependN`: `GetCount`, `ToArray`, `LazyToArray`, `ToList`) and `ToCollection.cs`: `Select` over a collection of the project or a `List<T>` in front of `Append` and `Prepend` (`QueryPlanner.SelectAppendTerminals.cs`), and `Last`, `ElementAt` and `ToDictionary` over `Select` after `Chunk` or `Zip` (`QueryPlanner.cs`, the pick of the selector and the table size).
- `Select.SpeedOpt.cs` (`IListSelectIterator`, `IEnumerableSelectIterator`, `IListSkipTakeSelectIterator`: `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`, `ToArray`, `ToList`, `GetCount`), `DefaultIfEmpty.SpeedOpt.cs`, `Concat.SpeedOpt.cs` and `AppendPrepend.SpeedOpt.cs`: `First`, `Last`, `ElementAt`, `Any`, `Contains` after `Append` and `Prepend`, and `DefaultIfEmpty` and `Concat` after `Select` over a collection (`QueryPlanner.SelectAppendTerminals.cs`, `QueryPlanner.SelectStageTerminals.cs`), a window of an array or a `List<T>` followed by `Select` before `Concat`, `Append` and `Prepend` (`QueryPlanner.WindowConcatTerminals.cs`, `QueryPlanner.cs`: the loop, the list capacity).
- `Select.SpeedOpt.cs` (`IteratorSelectIterator.TryGetFirst`, `TryGetLast`) over `Reverse.SpeedOpt.cs` (`ReverseIterator.TryGetFirst`, `TryGetLast`): Reverse, Select calls and First or Last over an array or a List<T> (the Select calls over the source with the opposite terminal): `QueryPlanner.cs`.
- `Chunk.cs` (`ArrayChunkIterator`: the chunks of an array are slices copied with `ReadOnlySpan.ToArray`; a compiler iterator, so every terminal enumerates it), with `Select.SpeedOpt.cs` (`IEnumerableSelectIterator.TryGetFirst` for Any over a Select after Chunk or Zip): `QueryPlanner.cs` and `QueryPlanner.ListPartition.cs` (`MidRunHeader`).
- `Cast.cs` and `OfType.cs` (`CastIterator`, `OfTypeIterator` over a non-generic source, the source itself when it already is an `IEnumerable<T>`) before a chain the planner does not compile over an `IEnumerable<T>` (the typed branch is the query itself over the returned object), and `Skip.cs`/`Take.cs` (`IEnumerableSkipTakeIterator`) directly after an OfType or Cast iterator: `QueryPlanner.CastDispatch.cs`, `QueryPlanner.cs`.
- `AppendPrepend.SpeedOpt.cs`, `DefaultIfEmpty.SpeedOpt.cs` (`ToArray`, `ToList`, `GetCount`, `Contains` through `ICollection<T>`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt` through `IList<T>`) over a sealed collection of the project: `QueryPlanner.AppendTerminals.cs`, `QueryPlanner.DefaultTerminals.cs`.
- `Zip.cs` (the tuple form of `Zip`) and `Union.cs` (`UnionIterator` behind a `Where` or `Select`): `QueryPlanner.cs` (the phase loop).
- `Union.SpeedOpt.cs` (`UnionIterator`: `FillSet`, `GetCount`, `TryGetFirst`, `Contains`) and `Iterator.SpeedOpt.cs` (`TryGetElementAt`, `TryGetLast` of the base iterator), with `UnionBy` (`UnionByIterator`) enumerated for every terminal: `QueryPlanner.UnionTerminals.cs` and `QueryPlanner.cs` (the phase loop).
- `Intersect.cs` and `Except.cs` (`IntersectIterator`, `ExceptIterator`, and the `By` forms: the second sequence is read on the first MoveNext), with `Take.cs` and `TakeLast.cs` (a count of zero or less answers an empty array) and `ElementAt.cs` (a negative index enumerates nothing): the guards in front of the sets in `QueryPlanner.cs`.
- `SequenceEqual.cs` (`SequenceEqual` on a source itself, decided by the run-time types of the two sequences): `QueryPlanner.SequenceEqualTerminal.cs`.
- `Reverse.SpeedOpt.cs` (`ReverseIterator.TryGetFirst`, `TryGetLast`, `GetCount`, `Contains`: each answered by the source of the Reverse, with the opposite end for First and Last): the step rewrite in `QueryPlanner.cs`.
- `Reverse.SpeedOpt.cs` (`ReverseIterator.TryGetElementAt`, `GetCount(true)`: ElementAt and Any after the Reverse of an array or a List<T>) and `Cast.cs`, `OfType.cs` over a source that is a sequence of another element type (the non-generic enumerator, or the source itself when its run-time object is an `IEnumerable<T>`): `QueryPlanner.ReverseTerminals.cs`, `QueryPlanner.CastDispatch.cs`.
- `Concat.cs`, `Intersect.cs`, `Except.cs`, `Zip.cs` with a deferred LINQ chain as the second operand (built where the call builds it, enumerated by the same iterators): `src/Roslyn/OperandPolicy.cs` (`LazyOperand`), `QueryPlanner.cs`.
- `Zip.cs` (the tuple form of `Zip`, the three-sequence form and every terminal over `ZipIterator`) and `Union.cs` (`UnionIterator` behind a `Where` or `Select`): `QueryPlanner.cs` (the phase loop).
- `SelectMany.cs` and `SelectMany.SpeedOpt.cs` (`SelectManySingleSelectorIterator`, the plain iterators of the indexed and result-selector overloads: no `TryGetLast` or `TryGetElementAt`, so `Last` and `ElementAt` enumerate; `Take` and `Select` behind it): `QueryPlanner.cs` (the nested loops of the SelectMany stages).
- `Where.SpeedOpt.cs`, `Select.SpeedOpt.cs`, `Count.cs`, `AnyAll.cs` (also the `All` ladder), `First.cs`, `Last.cs`, `ElementAt.cs`, `Contains.cs` and `ToCollection.cs` (the construction of the Where and Select iterators and what each terminal asks of them: `GetCount`, `TryGetFirst`, `TryGetLast`, `TryGetElementAt`, `Contains`, `ToArray`, `ToList`; the growth buffer of `ToCollection.cs`): `src/Core/Rules` (the rules that compose a site from a typed plan) and `src/Runtime/ArrayBuilder.cs`.

## Packages used by the build

- `Neemle.CSharpComposer` 0.7.1 (https://github.com/neemle/cs-composer, MIT, Copyright (c) 2026 Neemle): referenced by `tests/ComposerRestore/ComposerRestore.csproj` (the positive control of the restore path, LINQ-16) and the C# composition layer of LINQ-100. It is a declared NuGet dependency, restored by NuGet from the committed `packages.lock.json` (locked mode, content hash checked), and is not copied into this repository or redistributed inside any artifact of it. Its licence text, as it ships in the package:

```text
MIT License

Copyright (c) 2026 Neemle

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## .NET runtime license

The MIT License (MIT)

Copyright (c) .NET Foundation and Contributors

All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
- `Take.cs`/`SkipTake.SpeedOpt.cs` and `OrderedEnumerable.SpeedOpt.cs` (`TryGetElementAt` of the partition iterators: an index outside the limit answers without reading the source; stream C, `Take(n).ElementAt(k)` with k >= n).
- `Grouping.cs`/`Lookup.cs` (`Lookup.Create` reads the whole group iterator before the second key selector runs: GroupBy over GroupBy), `Select.SpeedOpt.cs` (`IteratorSelectIterator.Take` hands the Take to the iterator under the Select, `TryGetLast` selects only the last element), `Join.cs` (a second join behind Take, Skip or SelectMany builds its lookup when the first element of the stages in front exists); stream C, joins and GroupBy behind other loop stages.
- `RightJoin.cs` (`RightJoinIterator`: the first inner element is read, then `Lookup.CreateForJoin` enumerates the outer sequence, so Where, Select, Skip, Take and Distinct stages in front of a RightJoin run in the loop that builds the lookup; stream C, RightJoin behind stages).
- `Select.SpeedOpt.cs` (`IteratorSelectIterator`: `TryGetFirst`/`TryGetLast` ask the ordered iterator for its one element and run the selectors on it; `GetCount(onlyIfCheap: false)` runs the selector over every element), `Contains.cs`/`Iterator.SpeedOpt.cs` (`Contains` enumerates the select iterator), `Any.cs` and `Grouping.SpeedOpt.cs` (`GetCount(onlyIfCheap: true)` of a group iterator is -1: `Any` scans the ordering with `TryGetFirst`); stream C, terminals behind an ordering with Select stages and `Any` over a GroupBy then ordering.
- `Distinct.SpeedOpt.cs` and `ToDictionary` (`DistinctIterator.GetCount(onlyIfCheap: true)` is -1, so ToDictionary after a join and a Distinct stage does not size the table; stream C).
