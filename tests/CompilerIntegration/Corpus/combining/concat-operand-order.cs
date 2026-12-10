#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatOperandOrder()
    {
        LoudKey[]? none = null;
        LoudKey[] first = [new LoudKey(false)];
        LoudKey[] second = [new LoudKey(false)];
        int[] numbers = [1, 2, 3];
        int[]? noNumbers = null;
        object text = "text";
        int[] other = [8];
        int[] later = [4];

        int[] Make()
        {
            FamilyLog.Log.Add("make");
            return [9];
        }

        LoudKey Key()
        {
            FamilyLog.Log.Add("key");
            return new LoudKey(false);
        }

        int[] Change()
        {
            FamilyLog.Log.Add("change");
            later = other;
            return [7];
        }

        Outcome("null-first-list-operand",
            () => Show(none!.Concat(second).Concat(new List<LoudKey> { Key() }).Count()));
        Value("null-first-list-operand-log", TakeLog());
        Outcome("null-second-cast-operand", () => Show(numbers.Concat(noNumbers!).Concat((int[])text).Count()));
        Value("null-second-cast-operand-log", TakeLog());
        Outcome("cast-operand", () => Show(numbers.Concat(later).Concat((int[])text).Count()));
        Value("cast-operand-log", TakeLog());
        Outcome("operand-read-before-change", () => Show(numbers.Concat(later).Concat(Change()).ToArray()));
        Value("operand-read-before-change-log", TakeLog());
        Outcome("null-source-append", () => Show(noNumbers!.Append(1).Prepend(Make().Length).Count()));
        Value("null-source-append-log", TakeLog());
        Outcome("null-source-default-if-empty", () => Show(noNumbers!.Append(1).DefaultIfEmpty(Make().Length).Count()));
        Value("null-source-default-if-empty-log", TakeLog());
        Outcome("valid-order", () => Show(numbers.Concat(later).Concat(Make()).Concat(Make()).ToArray()));
        Value("valid-order-log", TakeLog());
    }
}
