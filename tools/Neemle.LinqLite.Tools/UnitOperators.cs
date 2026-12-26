using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class UnitOperators
{
    private const string Indexed = "Indexed";

    private static readonly string[] Passing =
        ["Where", "Select", "Skip", "Take", "Append", "Prepend", "Concat", "Range", "Repeat"];

    // The later operators stand in no row of the table: a link of one passes, as a Where does.
    private static readonly string[] Later =
    [
        "TakeWhile", "SkipWhile", "SkipLast", "TakeLast", "Index", "DefaultIfEmpty", "Reverse", "Distinct",
        "DistinctBy", "Chunk", "Zip", "SelectMany", "Order", "OrderDescending", "OrderBy", "OrderByDescending",
        "ThenBy", "ThenByDescending", "Union", "Except", "Intersect", "UnionBy", "ExceptBy", "IntersectBy",
        "GroupBy", "Join", "GroupJoin", "LeftJoin", "RightJoin", "Cast",
    ];

    private static readonly string[] Unrowed =
        ["Skip", "Take", "Append", "Prepend", "Concat", "Range", "Repeat", "LongCount"];

    private readonly IReadOnlyList<string> names;

    private UnitOperators(IReadOnlyList<string> names)
    {
        this.names = names;
    }

    public static UnitOperators Read(string rows)
    {
        var listed = Regex.Matches(rows, @"(OperatorKind|TerminalKind)\.([A-Za-z]+)")
            .Select(match => match.Groups[2].Value);
        return new UnitOperators(listed.Concat(Unrowed).Distinct().Order(StringComparer.Ordinal).ToList());
    }

    public static bool Passes(string call)
    {
        return Passing.Contains(call) || Later.Contains(call);
    }

    public bool Knows(string call)
    {
        return call == "Shuffle" || Later.Contains(call) || names.Contains(call)
            || names.Contains(call + "Predicate");
    }

    public IEnumerable<string> Uncovered(string scenarios)
    {
        return names.Where(name => !Regex.IsMatch(scenarios, Pattern(name)));
    }

    private string Pattern(string name)
    {
        if (name.EndsWith(Indexed, StringComparison.Ordinal))
        {
            return $@"\.{name[..^Indexed.Length]}\(\([a-z]+, [a-z]+\)";
        }

        foreach (var suffix in new[] { "Seed", "Selector", "Elements" })
        {
            if (name.EndsWith(suffix, StringComparison.Ordinal))
            {
                return $@"\.{name[..^suffix.Length]}\(";
            }
        }

        if (names.Contains(name + "Predicate"))
        {
            return $@"\.{name}\(\)";
        }

        return name.EndsWith("Predicate", StringComparison.Ordinal)
            ? $@"\.{name[..^"Predicate".Length]}\([^)]"
            : $@"\.{name}\(";
    }
}
