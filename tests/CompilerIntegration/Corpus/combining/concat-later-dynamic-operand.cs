#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatLaterDynamicOperand()
    {
        int[] first = [1, 2, 3];
        int[] second = [4];
        dynamic valid = new int[] { 5, 6 };
        dynamic validList = new List<int> { 7 };
        dynamic text = "text";
        LaterDynamicOrder(second, text);
        LaterDynamicValid(first, second, valid, validList);
        LaterDynamicDeclined(first, second, valid, text);
    }

    static void LaterDynamicOrder(int[] second, dynamic text)
    {
        int[]? none = null;
        Outcome("dynamic-first-null-count", () => Show(none!.Concat(none!).Concat((int[])text).Count()));
        Value("dynamic-first-null-count-log", TakeLog());
        Outcome("dynamic-first-null-list", () => Show(none!.Concat(none!).Concat((List<int>)text).Count()));
        Value("dynamic-first-null-list-log", TakeLog());
        Outcome("dynamic-first-null-last", () => Show(none!.Concat(none!).Concat((int[])text).Last()));
        Value("dynamic-first-null-last-log", TakeLog());
        Outcome("dynamic-first-null-toarray", () => Show(none!.Concat(none!).Concat((int[])text).ToArray()));
        Value("dynamic-first-null-toarray-log", TakeLog());
        Outcome("dynamic-first-null-parenthesised", () => Show(none!.Concat(none!).Concat(((int[])text)).Count()));
        Value("dynamic-first-null-parenthesised-log", TakeLog());
        Outcome("dynamic-first-null-two-casts", () => Show(none!.Concat(none!).Concat((int[])(int[])text).Count()));
        Value("dynamic-first-null-two-casts-log", TakeLog());
        Outcome("dynamic-second-null", () => Show(second.Concat(null!).Concat((int[])text).Count()));
        Value("dynamic-second-null-log", TakeLog());
        Outcome("dynamic-invalid", () => Show(second.Concat(second).Concat((int[])text).Count()));
        Value("dynamic-invalid-log", TakeLog());
        Outcome("dynamic-argument-first-null",
            () => Show(none!.Concat(second).Skip((int)text).Count()));
        Value("dynamic-argument-first-null-log", TakeLog());
    }

    static void LaterDynamicValid(int[] first, int[] second, dynamic valid, dynamic validList)
    {
        Outcome("dynamic-valid-count", () => Show(first.Concat(second).Concat((int[])valid).Count()));
        Value("dynamic-valid-count-log", TakeLog());
        Outcome("dynamic-valid-list", () => Show(first.Concat(second).Concat((List<int>)validList).ToArray()));
        Value("dynamic-valid-list-log", TakeLog());
    }

    static void LaterDynamicDeclined(int[] first, int[] second, dynamic valid, dynamic text)
    {
        int[]? none = null;
        Outcome("dynamic-as-valid", () => Show(first.Concat(second).Concat((valid as int[])!).Count()));
        Value("dynamic-as-valid-log", TakeLog());
        Outcome("dynamic-as-first-null", () => Show(none!.Concat(none!).Concat((text as int[])!).Count()));
        Value("dynamic-as-first-null-log", TakeLog());
    }
}
