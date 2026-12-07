# Third-party notices

Parts of the code that Linq.Lite generates are ported from the .NET runtime (`dotnet/runtime`, tag `v10.0.0`, `src/libraries/System.Linq/src/System/Linq/`), which is licensed under the MIT license below. The port keeps the
structure, the order of calls and the exceptions of the original, so that a rewritten query does what the framework's own operator does:

- `Lookup.cs`, `Grouping` (the lookup behind `GroupBy`, `Join`, `GroupJoin`, `LeftJoin`, `RightJoin`): `GeneratedSupport.cs` (`LinqLiteLookup`, `LinqLiteGrouping`, `LinqLiteGroup`).
- `CountBy.cs` and `AggregateBy.cs` (the iterators and the dictionary fill): `KeyedProducerPlanner.cs` (the generated `Query<id>`, `Query<id>Iterate` and `Query<id>Fill` methods).
- `Shuffle.cs` and `Shuffle.SpeedOpt.cs` (`ToArray` and `ToList` of the shuffle iterator: take the array or list of the source, shuffle it with `Random.Shared`): `QueryPlanner.cs` (the generated `Shuffled<id>` methods).
- `ToCollection.cs` (`ToHashSet` with a comparer) and `Distinct.SpeedOpt.cs` (`DistinctIterator` `ToArray`, `ToList`, `GetCount`): both are the `HashSet<T>(IEnumerable<T>, IEqualityComparer<T>)` constructor over the source; `QueryPlanner.cs` (the generated `Query<id>` methods of `ToHashSet(comparer)` and `Distinct(comparer)` over a source that is not an array).
- `Min.cs` and `Max.cs` (generic `Min`, `Max`, `MinBy`, `MaxBy` with a comparer: null keys skipped, the comparer or `Comparer<T>.Default`), `OrderedEnumerable.cs` (`CompareAnyKeys`: the call and sign convention for a given comparer), `SelectMany.cs`, `SkipWhile.cs`, `TakeWhile.cs` (index overloads) and `ToCollection.cs` (`ToDictionary` over pairs: the `Dictionary` constructor): `QueryPlanner.cs`.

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
