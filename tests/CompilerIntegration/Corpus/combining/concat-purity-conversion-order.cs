#nullable enable
using System;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatPurityConversionOrder()
    {
        string[]? missingStrings = null;
        string[] strings = ["x"];
        object incompatible = new object();

        Outcome("concat-terminal-cast",
            () => Show(missingStrings!.Concat(strings).Contains((string)incompatible)));

        int[]? missingInts = null;
        int[] ints = [1];
        var probe = new ConcatConversionProbe();

        Outcome("concat-terminal-conversion",
            () => Show(missingInts!.Concat(ints).ElementAt(probe)));
        Value("concat-terminal-conversion-log", TakeLog());

        Outcome("concat-later-initializer-conversion",
            () => Show(missingInts!.Concat(ints).Concat(new int[] { probe }).Count()));
        Value("concat-later-initializer-conversion-log", TakeLog());
    }
}
