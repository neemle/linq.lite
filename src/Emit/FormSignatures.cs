using System;
using System.Collections.Generic;
using Argument = (string Name, System.Func<string, string, string, string> Type, bool Checked);

namespace LinqLite.Emit;

public static class FormSignatures
{
    public const string Accumulated = "TAccumulate";

    public const string Selected = "TResult";

    private static readonly Argument Seed = ("seed", (_, accumulated, _) => accumulated, false);

    private static readonly Argument Accumulating =
        ("func", (last, accumulated, _) => Func(accumulated, last, accumulated), true);

    private static readonly Argument Keying =
        ("keySelector", (last, accumulated, _) => Func(last, accumulated), true);

    private static readonly Argument Valuing = ("elementSelector", (last, _, selected) => Func(last, selected), true);

    private static readonly Argument Selecting =
        ("selector", (last, selected, _) => Func(last, selected), true);

    private static readonly Argument Ordering =
        ("comparer", (_, key, _) => Generic("IComparer", key) + "?", false);

    private static readonly Dictionary<TerminalArgumentForm, FormSignature> Rows = new()
    {
        { TerminalArgumentForm.None, Plain() },
        { TerminalArgumentForm.Predicate, Plain(("predicate", (last, _, _) => Func(last, "bool"), true)) },
        { TerminalArgumentForm.Index, Plain(("index", (_, _, _) => "int", false)) },
        { TerminalArgumentForm.Value, Plain(("value", (last, _, _) => last, false)) },
        { TerminalArgumentForm.Fold, Plain(("func", (last, _, _) => Func(last, last, last), true)) },
        { TerminalArgumentForm.SeededFold, new FormSignature([Seed, Accumulating], [Accumulated]) },
        {
            TerminalArgumentForm.SelectedFold,
            new FormSignature(
                [
                    Seed,
                    Accumulating,
                    ("resultSelector", (_, accumulated, selected) => Func(accumulated, selected), true),
                ],
                [Accumulated, Selected])
        },
        { TerminalArgumentForm.Selector, Plain(Selecting) },
        {
            TerminalArgumentForm.Comparer,
            Plain(("comparer", (last, _, _) => Generic("IComparer", last) + "?", false))
        },
        { TerminalArgumentForm.Key, new FormSignature([Keying], [Accumulated]) },
        { TerminalArgumentForm.KeyOrdered, new FormSignature([Keying, Ordering], [Accumulated]) },
        { TerminalArgumentForm.Projection, new FormSignature([Selecting], [Accumulated]) },
        {
            TerminalArgumentForm.Equated,
            Plain(
                ("value", (last, _, _) => last, false),
                ("comparer", (last, _, _) => Generic("IEqualityComparer", last) + "?", false))
        },
        { TerminalArgumentForm.KeySelector, new FormSignature([Keying], [Accumulated]) },
        { TerminalArgumentForm.ElementSelectors, new FormSignature([Keying, Valuing], [Accumulated, Selected]) },
        { TerminalArgumentForm.Second, Plain(("second", (last, _, _) => Enumerated(last), true)) },
    };

    public static FormSignature Of(TerminalArgumentForm form) => Rows[form];

    private static string Enumerated(string element) =>
        "global::System.Collections.Generic.IEnumerable<" + element + ">";

    internal static string Func(params string[] types) => "global::System.Func<" + string.Join(", ", types) + ">";

    private static string Generic(string name, string argument) =>
        "global::System.Collections.Generic." + name + "<" + argument + ">";

    internal static string Sequence(RootKind root, string element) => root switch
    {
        RootKind.List => "global::System.Collections.Generic.List<" + element + ">",
        RootKind.Array or RootKind.Listed => TypeSpelling.ArrayText(element),
        _ => "global::System.Collections.Generic.IEnumerable<" + element + ">",
    };

    // The delegate of a link: the index overload passes the int index after the element.
    internal static string Link(OperatorKind op, string input, string output) =>
        OperatorTraits.Indexed(op) ? Func(input, "int", output) : Func(input, output);

    private static FormSignature Plain(params Argument[] arguments) => new(arguments, []);
}
