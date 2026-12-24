using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// The class each prefix of a chain is at run time, in a process with the size-optimised System.Linq, against the table.
public sealed class SizeOptClassTests
{
    private const int Depth = 4;

    // W is a Where, v a Select to int, s a Select to string, X an index Where, K a Skip, T a Take.
    private const string Letters = "WvsXKT";

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var root in new[] { "array", "list", "range", "repeat", "set" })
            foreach (var chain in @CHAINS@.Split(' '))
            {
                object built = root switch
                {
                    "array" => new[] { 1, 2, 3 },
                    "list" => new List<int> { 1, 2, 3 },
                    "range" => Enumerable.Range(1, 3),
                    "repeat" => Enumerable.Repeat(1, 3),
                    _ => new HashSet<int> { 1, 2, 3 },
                };
                var names = new List<string>();
                foreach (var letter in chain)
                {
                    built = built is IEnumerable<int> numbers
                        ? Linked(numbers, letter)
                        : Linked((IEnumerable<string>)built, letter);
                    names.Add(built.GetType().Name.Split('`')[0]);
                }

                Console.WriteLine(root + " " + chain + " " + string.Join(" ", names));
            }

        static object Linked<T>(IEnumerable<T> source, char letter) => letter switch
        {
            'W' => Enumerable.Where(source, x => true),
            'X' => Enumerable.Where(source, (x, i) => true),
            'v' => Enumerable.Select(source, x => 1),
            's' => Enumerable.Select(source, x => "a"),
            'K' => Enumerable.Skip(source, 1),
            _ => Enumerable.Take(source, 2),
        };
        """;

    [Fact]
    public void EveryPrefixOfEveryChainIsTheClassTheCompactTableNames()
    {
        var chains = Enumerable.Range(1, Depth - 1).Aggregate(
            Letters.Select(letter => letter.ToString()).ToList(),
            (shorter, _) => [.. shorter.SelectMany(chain => Letters.Select(letter => chain + letter))]);
        var text = Program.Replace("@CHAINS@", "\"" + string.Join(" ", chains) + "\"");

        var result = ConsumerBuild.Run(text, "-p:UseSizeOptimizedLinq=true", "-p:LinqLiteEnabled=false");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(5 * chains.Count, lines.Length);
        Assert.All(lines, AssertNamed);
    }

    private static void AssertNamed(string line)
    {
        var words = line.Trim().Split(' ');
        var built = SizeOptObject.RootOf(words[0] switch
        {
            "range" => RootKind.Range,
            "repeat" => RootKind.Repeat,
            "set" => RootKind.Collection,
            _ => RootKind.Array,
        });
        for (var link = 0; link < words[1].Length; link++)
        {
            var name = words[link + 2];
            if (name.EndsWith("[]", StringComparison.Ordinal))
            {
                return;
            }

            built = built.Next(Operator(words[1][link]), words[1][link] == 'v');
            Assert.True(
                built.Kind == SizeOptKind.CompilerIterator ? name.StartsWith('<') : built.ReferenceClass == name,
                line.Trim() + ": link " + link + " is " + built.Kind + " in the table");
        }
    }

    private static OperatorKind Operator(char letter) => letter switch
    {
        'W' => OperatorKind.Where,
        'X' => OperatorKind.WhereIndexed,
        'K' => OperatorKind.Skip,
        'T' => OperatorKind.Take,
        _ => OperatorKind.Select,
    };
}
