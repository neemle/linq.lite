#nullable enable
using System;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatLaterAsOperand()
    {
        int[] first = [1, 2, 3];
        int[] second = [4];
        object valid = new int[] { 5, 6 };
        object text = "text";
        LaterAsOrder(first, second, valid, text);
        LaterAsAssigned(first, second, valid);
        LaterAsParameters(first, second, valid);
        LaterAsForwardGuard(first, valid);
    }

    static int[] AssignLater(ref object? target, object value, int[] result)
    {
        target = value;
        return result;
    }

    static void LaterAsOrder(int[] first, int[] second, object valid, object text)
    {
        int[]? none = null;
        object? missing = null;
        Outcome("as-first-null-valid", () => Show(none!.Concat(second).Concat(valid as int[]).Count()));
        Value("as-first-null-valid-log", TakeLog());
        Outcome("as-first-null-text", () => Show(none!.Concat(second).Concat(text as int[]).Count()));
        Value("as-first-null-text-log", TakeLog());
        Outcome("as-second-null-text", () => Show(first.Concat(null!).Concat(text as int[]).Count()));
        Value("as-second-null-text-log", TakeLog());
        Outcome("as-missing", () => Show(first.Concat(second).Concat(missing as int[]).Count()));
        Value("as-missing-log", TakeLog());
    }

    static void LaterAsAssigned(int[] first, int[] second, object valid)
    {
        object? late = null;
        object? inOperand = null;
        object? byLambda = null;
        Action assign = () => byLambda = valid;
        assign();
        Outcome("as-assigned-by-receiver",
            () => Show(AssignLater(ref late, valid, first).Concat(second).Concat(late as int[]).Count()));
        Value("as-assigned-by-receiver-log", TakeLog());
        Outcome("as-assigned-by-operand",
            () => Show(first.Concat(AssignLater(ref inOperand, valid, second)).Concat(inOperand as int[]).Count()));
        Value("as-assigned-by-operand-log", TakeLog());
        Outcome("as-assigned-by-closure", () => Show(first.Concat(second).Concat(byLambda as int[]).Count()));
        Value("as-assigned-by-closure-log", TakeLog());
    }

    static void LaterAsParameters(int[] first, int[] second, object valid)
    {
        object? maybe = valid;
        Outcome("as-parameter", () => Show(AsParameter(first, second, valid)));
        Value("as-parameter-log", TakeLog());
        Outcome("as-ref-parameter", () => Show(AsRefParameter(first, second, ref valid)));
        Value("as-ref-parameter-log", TakeLog());
        Outcome("as-in-parameter", () => Show(AsInParameter(first, second, in valid)));
        Value("as-in-parameter-log", TakeLog());
        Outcome("as-nullable-local", () => Show(first.Concat(second).Concat((maybe as int[])!).Count()));
        Value("as-nullable-local-log", TakeLog());
    }

    static int AsParameter(int[] first, int[] second, object o) => first.Concat(second).Concat(o as int[]).Count();

    static int AsRefParameter(int[] first, int[] second, ref object o) =>
        first.Concat(second).Concat(o as int[]).Count();

    static int AsInParameter(int[] first, int[] second, in object o) => first.Concat(second).Concat(o as int[]).Count();

    static void LaterAsForwardGuard(int[] first, object valid)
    {
        object? late = null;
        Outcome("as-after-lambda-in-front",
            () => Show(first.Where(x => { late = valid; return true; }).Concat(late as int[]).Count()));
        Value("as-after-lambda-in-front-log", TakeLog());
    }
}
