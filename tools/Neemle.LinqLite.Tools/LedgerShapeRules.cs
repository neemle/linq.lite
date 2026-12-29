using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class LedgerShapeRules
{
    public static IEnumerable<string> Problems(Ledger ledger, IReadOnlyList<ShapeMethod> methods)
    {
        var program = methods.Select(method => method.Name).ToList();
        var listed = ledger.Shapes.Select(shape => shape.Name).ToList();
        return listed.GroupBy(name => name).Where(group => group.Count() > 1)
            .Select(group => $"shape {group.Key} is listed twice")
            .Concat(program.Except(listed).Select(name => $"shape {name} of {StrictShapes.Folder} is not listed"))
            .Concat(listed.Except(program).Select(name => $"shape {name} is not in {StrictShapes.Folder}"))
            .Concat(Sources(ledger, methods))
            .Concat(ledger.Shapes.SelectMany(shape => Shape(ledger, shape)))
            .Concat(Contradictions(ledger));
    }

    private static IEnumerable<string> Sources(Ledger ledger, IReadOnlyList<ShapeMethod> methods)
    {
        return ledger.Shapes
            .Join(methods, shape => shape.Name, method => method.Name, (shape, method) => (shape, method))
            .Where(pair => pair.shape.Source != pair.method.Source)
            .Select(pair => $"shape {pair.shape.Name}: the ledger gives the source '{pair.shape.Source}', "
                + $"its method starts on '{pair.method.Source}'");
    }

    private static IEnumerable<string> Shape(Ledger ledger, LedgerShape shape)
    {
        return Status(ledger, shape)
            .Concat(shape.Stages.SelectMany(stage => Family(ledger, shape, stage, LedgerFamily.Stage)))
            .Concat(Family(ledger, shape, shape.Sink, LedgerFamily.Sink))
            .Concat(Values(ledger, shape));
    }

    private static IEnumerable<string> Status(Ledger ledger, LedgerShape shape)
    {
        if (shape.Status is not (Ledger.Generated or Ledger.Refusal or Ledger.NotBuilt))
        {
            return [$"shape {shape.Name}: unknown status '{shape.Status}'"];
        }

        if (shape.Status == Ledger.Refusal)
        {
            return LedgerReasons.Problems(ledger, $"shape {shape.Name}", shape.Reason, shape.Run);
        }

        return shape.Reason is null ? [] : [$"shape {shape.Name}: a reason belongs to a refused shape only"];
    }

    private static IEnumerable<string> Family(Ledger ledger, LedgerShape shape, string name, string kind)
    {
        if (!ledger.Families.Any(family => family.Name == name && family.Kind == kind))
        {
            yield return $"shape {shape.Name}: '{name}' is no {kind} family";
        }
    }

    private static IEnumerable<string> Values(Ledger ledger, LedgerShape shape)
    {
        return LedgerCells.Of(ledger, shape)
            .SelectMany(cell => cell.Values)
            .Where(value => !ledger.Dimensions[value.Key].Contains(value.Value))
            .Select(value => $"shape {shape.Name}: '{value.Value}' is no value of {value.Key}")
            .Distinct();
    }

    private static IEnumerable<string> Contradictions(Ledger ledger)
    {
        return ledger.Shapes.Where(shape => shape.Claims)
            .SelectMany(shape => LedgerCells.Of(ledger, shape).Select(cell => (cell.Key, shape)))
            .GroupBy(pair => pair.Key, pair => pair.shape)
            .Where(group => group.Select(shape => shape.Status).Distinct().Count() > 1)
            .Select(group => $"cell {group.Key}: shapes "
                + $"{string.Join(", ", group.Select(shape => shape.Name))} give it different statuses");
    }
}
