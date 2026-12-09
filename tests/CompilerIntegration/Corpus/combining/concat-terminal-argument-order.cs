#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatTerminalArgumentOrder()
    {
        int[]? a = null;
        int[] b = [1];

        int Index()
        {
            FamilyLog.Log.Add("index");
            throw new InvalidOperationException("index");
        }

        Outcome("concat-null-before-index", () => Show(a!.Concat(b).ElementAt(Index())));
        Value("concat-null-before-index-log", TakeLog());
    }
}
