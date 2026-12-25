using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using LinqLite.Emit;
using Terminal = LinqLite.Emit.Terminal;

namespace LinqLite.Generator;

// An anonymous or private result of a link is planned with a placeholder where its lambda returns it (LINQ-382).
internal static class UnnamedResult
{
    private static readonly HashSet<OperatorKind> Making =
    [
        OperatorKind.Select, OperatorKind.Join, OperatorKind.LeftJoin, OperatorKind.GroupJoin,
        OperatorKind.RightJoin, OperatorKind.GroupByResult, OperatorKind.GroupByElementResult,
    ];

    private static readonly HashSet<TerminalKind> Answered =
    [
        TerminalKind.Count, TerminalKind.Any, TerminalKind.ToList, TerminalKind.ToArray, TerminalKind.First,
        TerminalKind.FirstOrDefault, TerminalKind.Last, TerminalKind.LastOrDefault,
    ];

    // Each takes a predicate and, like the ones above, the element type alone as its type argument.
    private static readonly HashSet<TerminalKind> Tested =
    [
        TerminalKind.CountPredicate, TerminalKind.AnyPredicate, TerminalKind.AllPredicate,
        TerminalKind.FirstPredicate, TerminalKind.FirstOrDefaultPredicate, TerminalKind.LastPredicate,
        TerminalKind.LastOrDefaultPredicate,
    ];

    public static string? Of(PlanRoot root, IReadOnlyList<Stage> stages, Terminal terminal, PlanTypes types) =>
        types.Unwritten() is { } name && Walks(root, stages) && Ends(terminal)
        && !Names(types.Text(types.Root), name) && Carries(stages, name)
            ? name
            : null;

    private static bool Walks(PlanRoot root, IReadOnlyList<Stage> stages) =>
        root.Kind is RootKind.Array or RootKind.List && stages.Any(stage => OperatorTraits.Later(stage.Operator));

    private static bool Ends(Terminal terminal) =>
        !terminal.Viewed && (terminal.Arguments.Length == 0 ? Answered : Tested).Contains(terminal.Kind)
        && terminal.Arguments.Length <= 1;

    private static bool Names(string? text, string name) => text is not null && text.Contains(name);

    private static IEnumerable<string> Parameters(Stage stage) =>
        stage.Rest.Select(argument => argument.Type).Prepend(stage.ArgumentType);

    private static bool Reads(Stage stage, string name) =>
        Names(stage.ResultElementType, name) || Names(stage.Consumed, name)
        || Parameters(stage).Any(type => Names(type, name));

    // The first link that reads the type makes it; behind it stand Where links, and behind a GroupBy also the
    // links that order what it made and take from that order.
    private static bool Carries(IReadOnlyList<Stage> stages, string name)
    {
        var made = stages.TakeWhile(stage => !Reads(stage, name)).Count();
        var grouped = stages.Any(stage => OperatorTraits.Groups(stage.Operator));
        return made < stages.Count && Makes(stages[made], name)
            && stages.Skip(made + 1).All(stage => Filters(stage, name) || (grouped && Arranges(stage, name)));
    }

    private static bool Arranges(Stage stage, string name) =>
        stage is { Viewed: false, Consumed: null } && stage.ResultElementType.TrimEnd('?') == name
        && (OperatorTraits.Windows(stage.Operator)
            || (OperatorTraits.OrdersByKey(stage.Operator) && !Names(stage.TypeArguments[1], name)));

    private static bool Filters(Stage stage, string name) =>
        stage is { Operator: OperatorKind.Where, Viewed: false, Consumed: null }
        && stage.ResultElementType.TrimEnd('?') == name;

    private static bool Makes(Stage stage, string name)
    {
        var naming = Parameters(stage).Where(type => Names(type, name)).ToImmutableArray();
        return Making.Contains(stage.Operator) && !stage.Viewed && stage.Consumed is null
            && stage.ResultElementType.TrimEnd('?') == name
            && naming.Length == 1 && Returns(naming[0].TrimEnd('?'), name);
    }

    private static bool Returns(string lambda, string name)
    {
        var first = lambda.IndexOf(name, System.StringComparison.Ordinal);
        var tail = lambda.Substring(first + name.Length);
        return lambda.StartsWith("global::System.Func<", System.StringComparison.Ordinal) && tail is ">" or "?>";
    }
}
