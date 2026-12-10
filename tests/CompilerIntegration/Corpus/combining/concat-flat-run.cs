#nullable enable
using System;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatFlatRun()
    {
        int[] a = [1, 2];
        int[] b = [3];
        int[] c = [];
        Outcome("flat-run-array",
            () => Show(a
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .ToArray()));
        Outcome("flat-run-count",
            () => Show(a
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Count()));
        Outcome("flat-run-last",
            () => Show(a
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Concat(c).Concat(b).Concat(b).Concat(c).Concat(b).Concat(b)
                .Last()));
    }
}
