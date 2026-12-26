using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The node of a link: its arguments as System.Linq checks them, and what its role says of its type and empty source.
internal static class LinkFacts
{
    public static bool Taken(Stage stage)
    {
        ArgumentKind[] kinds = [.. Passed(stage).Select(argument => argument.Kind)];
        return CoreBarriers.Has(stage.Operator) ? CoreBarriers.Of(stage.Operator).Takes(kinds)
            : CoreWindows.Folds(stage.Operator) ? CoreWindows.Takes(kinds)
            : CoreStages.Of(stage.Operator).Takes(kinds);
    }

    public static StageNode Stage(int link, Stage stage, string input)
    {
        var output = stage.ResultElementType;
        var node = new StageNode(link, stage.Operator, input, output, Arguments(stage), stage.Location);
        if (!CoreStages.Has(stage.Operator))
        {
            return node;
        }

        var role = CoreStages.Of(stage.Operator);
        return node with { OnEmptyArray = role.OnEmptyArray, Returns = role.Returns(input, output) };
    }

    public static BarrierNode Barrier(int link, Stage stage, string input)
    {
        var output = stage.ResultElementType;
        var node = new BarrierNode(link, stage.Operator, input, output, stage.Location, Arguments(stage));
        if (!CoreBarriers.Has(stage.Operator))
        {
            return node;
        }

        var role = CoreBarriers.Of(stage.Operator);
        return node with { OnEmptyArray = role.OnEmptyArray, Returns = role.Returns(input, output) };
    }

    private static EquatableArray<LinkArgument> Arguments(Stage stage) => EquatableArray.From(Passed(stage));

    private static IEnumerable<LinkArgument> Passed(Stage stage)
    {
        var rest = stage.Rest.Select(argument => Argument(argument.Kind, argument.Type, argument.ParamName));
        var named = stage.ParamName ?? (OperatorTraits.Filters(stage.Operator) ? "predicate"
            : CoreWindows.Folds(stage.Operator) ? "count"
            : "selector");
        return stage.ArgumentKind == ArgumentKind.None
            ? rest
            : rest.Prepend(Argument(stage.ArgumentKind, stage.ArgumentType, named));
    }

    private static LinkArgument Argument(ArgumentKind kind, string type, string name) => new(
        kind,
        type,
        name,
        kind is ArgumentKind.Delegate or ArgumentKind.Sequence or ArgumentKind.Operand ? LinkCheck.NotNull
        : kind == ArgumentKind.Size ? LinkCheck.AtLeastOne
        : LinkCheck.None);
}
