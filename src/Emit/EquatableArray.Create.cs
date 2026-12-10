using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace LinqLite.Emit;

public static class EquatableArray
{
    public static EquatableArray<T> Create<T>(ReadOnlySpan<T> items) => new(ImmutableArray.Create(items));

    public static EquatableArray<T> From<T>(IEnumerable<T> items) => new(ImmutableArray.CreateRange(items));
}
