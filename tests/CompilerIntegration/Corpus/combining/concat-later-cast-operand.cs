#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatLaterCastOperand()
    {
        int[] first = [1, 2, 3];
        int[] second = [4];
        object valid = new int[] { 5, 6 };
        object text = "text";
        LaterCastValid(first, second, valid, new List<int> { 5, 6 }, null);
        LaterCastOrder(first, second, text);
        LaterCastAs(first, second, valid, text);
        LaterCastDeclined(second, new LoudElement(), new LoudBox());
        LaterCastTargets();
    }

    static void LaterCastTargets()
    {
        object[] head = ["a"];
        object[] tail = ["b"];
        object objects = new object[] { "c" };
        object strings = new string[] { "d" };
        Outcome("target-string-array-of-objects", () => Show(head.Concat(tail).Concat((string[])objects).Count()));
        Value("target-string-array-of-objects-log", TakeLog());
        Outcome("target-string-array-of-strings", () => Show(head.Concat(tail).Concat((string[])strings).Count()));
        Value("target-string-array-of-strings-log", TakeLog());
        Outcome("target-object-array-of-strings", () => Show(head.Concat(tail).Concat((object[])strings).Count()));
        Value("target-object-array-of-strings-log", TakeLog());
        Outcome("target-object-array-of-objects", () => Show(head.Concat(tail).Concat((object[])objects).Count()));
        Value("target-object-array-of-objects-log", TakeLog());
    }

    static void LaterCastValid(int[] first, int[] second, object valid, object validList, object? missing)
    {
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
    }

    static void LaterCastOrder(int[] first, int[] second, object text)
    {
        int[]? none = null;
        int[]? noSecond = null;
        Outcome("invalid-first-null", () => Show(none!.Concat(second).Concat((int[])text).Count()));
        Value("invalid-first-null-log", TakeLog());
        Outcome("invalid-second-null", () => Show(first.Concat(noSecond!).Concat((int[])text).Count()));
        Value("invalid-second-null-log", TakeLog());
        Outcome("invalid-cast", () => Show(first.Concat(second).Concat((int[])text).Count()));
        Value("invalid-cast-log", TakeLog());
    }

    static void LaterCastAs(int[] first, int[] second, object valid, object text)
    {
        Outcome("as-valid", () => Show(first.Concat(second).Concat(valid as int[]).Count()));
        Value("as-valid-log", TakeLog());
        Outcome("as-invalid", () => Show(first.Concat(second).Concat(text as int[]).Count()));
        Value("as-invalid-log", TakeLog());
    }

    static void LaterCastDeclined(int[] second, LoudElement loud, LoudBox box)
    {
        int[]? none = null;
        Outcome("element-conversion", () => Show(none!.Concat(second).Concat((int[])new int[] { loud }).Count()));
        Value("element-conversion-log", TakeLog());
        Outcome("object-element-conversion",
            () => Show(none!.Concat(second).Concat((int[])(object)new int[] { loud }).Count()));
        Value("object-element-conversion-log", TakeLog());
        Outcome("user-conversion", () => Show(none!.Concat(second).Concat((int[])box).Count()));
        Value("user-conversion-log", TakeLog());
    }
}
