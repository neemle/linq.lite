#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class LoudElement
{
    public static implicit operator int(LoudElement value)
    {
        FamilyLog.Log.Add("element");
        return 1;
    }
}

internal sealed class LoudBox
{
    public static explicit operator int[](LoudBox value)
    {
        FamilyLog.Log.Add("convert");
        return [7];
    }
}

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatLaterCastOperand()
    {
        int[]? none = null;
        int[]? noSecond = null;
        int[] first = [1, 2, 3];
        int[] second = [4];
        object valid = new int[] { 5, 6 };
        object validList = new List<int> { 5, 6 };
        object text = "text";
        object? missing = null;
        var loud = new LoudElement();
        var box = new LoudBox();

        Outcome("valid-count", () => Show(first.Concat(second).Concat((int[])valid).Count()));
        Value("valid-count-log", TakeLog());
        Outcome("valid-toarray", () => Show(first.Concat(second).Concat((int[])valid).ToArray()));
        Value("valid-toarray-log", TakeLog());
        Outcome("valid-last", () => Show(first.Concat(second).Concat((int[])valid).Last()));
        Value("valid-last-log", TakeLog());
        Outcome("valid-list-count", () => Show(first.Concat(second).Concat((List<int>)validList).Count()));
        Value("valid-list-count-log", TakeLog());
        Outcome("missing-operand", () => Show(first.Concat(second).Concat((int[])missing!).Count()));
        Value("missing-operand-log", TakeLog());
        Outcome("invalid-first-null", () => Show(none!.Concat(second).Concat((int[])text).Count()));
        Value("invalid-first-null-log", TakeLog());
        Outcome("invalid-second-null", () => Show(first.Concat(noSecond!).Concat((int[])text).Count()));
        Value("invalid-second-null-log", TakeLog());
        Outcome("invalid-cast", () => Show(first.Concat(second).Concat((int[])text).Count()));
        Value("invalid-cast-log", TakeLog());
        Outcome("as-valid", () => Show(first.Concat(second).Concat(valid as int[]).Count()));
        Value("as-valid-log", TakeLog());
        Outcome("as-invalid", () => Show(first.Concat(second).Concat(text as int[]).Count()));
        Value("as-invalid-log", TakeLog());
        Outcome("element-conversion", () => Show(none!.Concat(second).Concat((int[])new int[] { loud }).Count()));
        Value("element-conversion-log", TakeLog());
        Outcome("object-element-conversion",
            () => Show(none!.Concat(second).Concat((int[])(object)new int[] { loud }).Count()));
        Value("object-element-conversion-log", TakeLog());
        Outcome("user-conversion", () => Show(none!.Concat(second).Concat((int[])box).Count()));
        Value("user-conversion-log", TakeLog());
    }
}
