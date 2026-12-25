using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Tools;

internal static class LedgerChecker
{
    private static readonly string[] Enums = ["src/Emit/OperatorKind.cs", "src/Emit/TerminalKind.cs"];

    // The operators and terminals the generator names.
    public static IReadOnlyList<string> Operators(string root)
    {
        return Enums.SelectMany(path => CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Join(root, path)))
                .GetRoot().DescendantNodes().OfType<EnumMemberDeclarationSyntax>()
                .Select(member => member.Identifier.Text))
            .ToList();
    }

    public static IReadOnlyList<string> Problems(
        Ledger ledger, IReadOnlyList<string> operators, IReadOnlyList<string> program)
    {
        // The rules below read cells, which need families and dimensions that hold together.
        var frame = Frame(ledger).ToList();
        if (frame.Count > 0)
        {
            return frame;
        }

        return
        [
            .. Listed(ledger, operators),
            .. LedgerShapeRules.Problems(ledger, program),
            .. LedgerRefusalRules.Problems(ledger),
            .. Done(ledger),
        ];
    }

    private static IEnumerable<string> Frame(Ledger ledger)
    {
        var missing = ledger.Cells.Values.SelectMany(names => names)
            .Where(name => !ledger.Dimensions.ContainsKey(name))
            .Select(name => $"the cells name the unknown dimension '{name}'");
        var repeated = ledger.Families.GroupBy(family => family.Name).Where(group => group.Count() > 1)
            .Select(group => $"family {group.Key} is listed twice");
        return missing.Concat(repeated).Concat(ledger.Families.SelectMany(family => Family(ledger, family)));
    }

    private static IEnumerable<string> Family(Ledger ledger, LedgerFamily family)
    {
        if (!ledger.Cells.ContainsKey(family.Kind))
        {
            yield return $"family {family.Name}: unknown kind '{family.Kind}'";
        }
        else if (family.Kind == LedgerFamily.Stage && !Known(ledger, "before", family.Class))
        {
            yield return $"family {family.Name}: '{family.Class}' is no neighbour class";
        }
        else if (family.Kind == LedgerFamily.Sink && !Known(ledger, "sink", family.Name))
        {
            yield return $"family {family.Name}: it is no value of the sink dimension";
        }
    }

    private static bool Known(Ledger ledger, string dimension, string? value)
    {
        return value is not null && ledger.Dimensions.TryGetValue(dimension, out var values) && values.Contains(value);
    }

    private static IEnumerable<string> Listed(Ledger ledger, IReadOnlyList<string> operators)
    {
        var listed = ledger.Families.SelectMany(family => family.Operators).ToList();
        return operators.Concat(ledger.NotInCode).Except(listed).Select(name => $"{name} belongs to no family")
            .Concat(listed.GroupBy(name => name).Where(group => group.Count() > 1)
                .Select(group => $"{group.Key} is listed twice in the families"))
            .Concat(listed.Except(operators).Except(ledger.NotInCode)
                .Select(name => $"{name} is no operator of the generator and is not listed as not in code"))
            .Concat(ledger.NotInCode.Intersect(operators)
                .Select(name => $"{name} is listed as not in code and the generator names it"));
    }

    private static IEnumerable<string> Done(Ledger ledger)
    {
        return LedgerCounts.Of(ledger)
            .Where(count => count.Done && count.NotBuilt > 0)
            .Select(count => $"family {count.Family} is marked done with {count.NotBuilt} cells not built");
    }
}
