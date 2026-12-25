using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using LinqLite.Emit;
using Terminal = LinqLite.Emit.Terminal;

namespace LinqLite.Generator;

// An anonymous or private result of the last link: the chain is planned with a placeholder where the link's lambda
// returns it. A chain that reads that type anywhere else, or whose terminal names another type, stays (LINQ-382).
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

    public static string? Of(PlanRoot root, IReadOnlyList<Stage> stages, Terminal terminal, PlanTypes types) =>
        types.Unwritten() is { } name && Walks(root, stages) && Ends(terminal)
        && !Names(types.Text(types.Root), name) && stages.Take(stages.Count - 1).All(stage => !Reads(stage, name))
        && Makes(stages[stages.Count - 1], name)
            ? name
            : null;

    // Without a later operator the generic sites already carry the type through the chain.
    private static bool Walks(PlanRoot root, IReadOnlyList<Stage> stages) =>
        root.Kind is RootKind.Array or RootKind.List && stages.Any(stage => OperatorTraits.Later(stage.Operator));

    private static bool Ends(Terminal terminal) =>
        Answered.Contains(terminal.Kind) && terminal.Arguments.Length == 0 && !terminal.Viewed;

    private static bool Names(string? text, string name) => text is not null && text.Contains(name);

    private static IEnumerable<string> Parameters(Stage stage) =>
        stage.Rest.Select(argument => argument.Type).Prepend(stage.ArgumentType);

    private static bool Reads(Stage stage, string name) =>
        Names(stage.ResultElementType, name) || Names(stage.Consumed, name)
        || Parameters(stage).Any(type => Names(type, name));

    // Exactly one lambda of the link names the type, and only as what it returns.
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
