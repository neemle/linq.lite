#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class ExplicitCastBox
{
    public static explicit operator int[](ExplicitCastBox value)
    {
        FamilyLog.Log.Add("convert");
        return [7];
    }
}

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatAfterStageCastOperand()
    {
        int[]? none = null;
        object text = "text";
        var box = new ExplicitCastBox();
        int[] items = [1, 2, 3];

        Outcome("where-count", () => Show(none!.Where(x => x > 0).Concat((int[])text).Count()));
        Value("where-count-log", TakeLog());
        Outcome("select-last", () => Show(none!.Select(x => x + 1).Concat((int[])text).Last()));
        Value("select-last-log", TakeLog());
        Outcome("where-toarray", () => Show(none!.Where(x => x > 0).Concat((int[])text).ToArray()));
        Value("where-toarray-log", TakeLog());
        Outcome("operand-chain-toarray",
            () => Show(none!.Where(x => x > 0).Concat(((int[])text).Select(x => x + 1)).ToArray()));
        Value("operand-chain-toarray-log", TakeLog());
        Outcome("interface-cast-count",
            () => Show(none!.Where(x => x > 0).Concat((IEnumerable<int>)text).Count()));
        Value("interface-cast-count-log", TakeLog());
        Outcome("user-conversion-last", () => Show(none!.Select(x => x + 1).Concat((int[])box).Last()));
        Value("user-conversion-last-log", TakeLog());
        Outcome("null-cast-count", () => Show(items.Where(x => x > 1).Concat((int[])null!).Count()));
        Value("null-cast-count-log", TakeLog());
    }
}
