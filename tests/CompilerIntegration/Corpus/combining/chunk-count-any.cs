#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B second pass (LINQ-99): Count and Any of the chunks of an array are the number of chunks, with Chunk's own argument checks first.
internal static partial class Program
{
    [CorpusEntry] static void BatchB15()
    {
        var a0 = new int[0]; var a1 = new[] { 1 }; var a9 = Enumerable.Range(0, 9).ToArray(); var a10 = Enumerable.Range(0, 10).ToArray(); var a11 = Enumerable.Range(0, 11).ToArray(); var a100 = Enumerable.Range(0, 100).ToArray();
        var words = new[] { "a", "b", "c", "d", "e" };
        var pairs = new (int, string)[] { (1, "x"), (2, "y"), (3, "z") };
        int[]? nullArray = null;
        var size = 4; var zero = 0; var negative = -3; var huge = int.MaxValue;
        var list = new List<int>(a11);
        Outcome("b15-count-0", () => Show(a0.Chunk(3).Count()));
        Outcome("b15-count-1", () => Show(a1.Chunk(3).Count()));
        Outcome("b15-count-9", () => Show(a9.Chunk(3).Count()));
        Outcome("b15-count-10", () => Show(a10.Chunk(10).Count()));
        Outcome("b15-count-11", () => Show(a11.Chunk(10).Count()));
        Outcome("b15-count-100", () => Show(a100.Chunk(7).Count()));
        Outcome("b15-count-size-one", () => Show(a100.Chunk(1).Count()));
        Outcome("b15-count-size-local", () => Show(a100.Chunk(size).Count()));
        Outcome("b15-count-size-huge", () => Show(a100.Chunk(huge).Count()));
        Outcome("b15-count-size-bigger-than-array", () => Show(a9.Chunk(1000).Count()));
        Outcome("b15-count-strings", () => Show(words.Chunk(2).Count()));
        Outcome("b15-count-tuples", () => Show(pairs.Chunk(2).Count()));
        Outcome("b15-count-size-zero", () => Show(a9.Chunk(zero).Count()));
        Outcome("b15-count-size-negative", () => Show(a9.Chunk(negative).Count()));
        Outcome("b15-count-empty-size-zero", () => Show(a0.Chunk(0).Count()));
        Outcome("b15-count-null-source", () => Show(nullArray!.Chunk(3).Count()));
        Outcome("b15-count-null-source-bad-size", () => Show(nullArray!.Chunk(0).Count()));
        Outcome("b15-count-list-source", () => Show(list.Chunk(3).Count()));
        Outcome("b15-any-0", () => Show(a0.Chunk(3).Any()));
        Outcome("b15-any-1", () => Show(a1.Chunk(3).Any()));
        Outcome("b15-any-100", () => Show(a100.Chunk(7).Any()));
        Outcome("b15-any-size-zero", () => Show(a9.Chunk(zero).Any()));
        Outcome("b15-any-null-source", () => Show(nullArray!.Chunk(3).Any()));
        Outcome("b15-toarray-still-there", () => Show(a11.Chunk(4).ToArray().Length));
        Outcome("b15-first-still-there", () => Show(a11.Chunk(4).First().Length));
    }
}
