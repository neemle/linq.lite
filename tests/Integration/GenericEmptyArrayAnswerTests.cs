using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// An element answer over an empty array at a generic site is null or a throw as System.Linq has it (LINQ-448).
public sealed class GenericEmptyArrayAnswerTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var log = "";
        Run(new int[0], 7);
        Run(new[] { 3, 8 }, 7);
        Run(new string[0], "g");
        Run(new[] { "c", "h" }, "g");
        Run(new int?[0], 7);
        Run(new int?[] { 3, null }, 7);
        Run(new (int, long)[0], (7, 7L));
        Run(new[] { (3, 1L), (8, 2L) }, (7, 7L));

        void Run<T>(T[] items, T given)
        {
            Func<T, T> map = x => { log += "m" + x + ";"; return x; };
            Func<T, bool> test = x => { log += "p" + x + ";"; return true; };
            Func<T, string> key = x => { log += "k" + x + ";"; return x + ""; };
            var order = Comparer<T>.Default;
            var keys = Comparer<string>.Default;
            for (var round = 0; round < 2; round++)
            {
        CALLS
            }
        }

        void Show<R>(string name, Func<R> go)
        {
            log = "";
            try
            {
                var answer = go();
                Console.WriteLine(name + " " + (answer is null ? "null" : answer.ToString()) + " " + log);
            }
            catch (ArgumentNullException thrown) { Console.WriteLine(name + " null " + thrown.ParamName + " " + log); }
            catch (Exception thrown) { Console.WriteLine(name + " " + thrown.GetType().Name + " " + log); }
        }

        METHODS
        """;

    // Each terminal that answers an element or nothing: the name, the parameters after the source, the chain's end.
    private static readonly (string Name, string Taken, string End, string Passed)[] Calls =
    [
        ("FirstOrDefault", "", ".FirstOrDefault()", ""),
        ("FirstOrDefaultGiven", ", T other", ".FirstOrDefault(other)", ", given"),
        ("FirstOrDefaultIf", ", Func<T, bool> p", ".FirstOrDefault(p)", ", test"),
        ("FirstOrDefaultNoIf", ", Func<T, bool> p", ".FirstOrDefault(p)", ", null!"),
        ("FirstOrDefaultIfGiven", ", Func<T, bool> p, T other", ".FirstOrDefault(p, other)", ", test, given"),
        ("LastOrDefault", "", ".LastOrDefault()", ""),
        ("LastOrDefaultGiven", ", T other", ".LastOrDefault(other)", ", given"),
        ("LastOrDefaultIf", ", Func<T, bool> p", ".LastOrDefault(p)", ", test"),
        ("LastOrDefaultIfGiven", ", Func<T, bool> p, T other", ".LastOrDefault(p, other)", ", test, given"),
        ("SingleOrDefault", "", ".SingleOrDefault()", ""),
        ("SingleOrDefaultGiven", ", T other", ".SingleOrDefault(other)", ", given"),
        ("SingleOrDefaultIf", ", Func<T, bool> p", ".SingleOrDefault(p)", ", test"),
        ("SingleOrDefaultIfGiven", ", Func<T, bool> p, T other", ".SingleOrDefault(p, other)", ", test, given"),
        ("ElementAtOrDefault", "", ".ElementAtOrDefault(1)", ""),
        ("ElementAtOrDefaultFromEnd", "", ".ElementAtOrDefault(^1)", ""),
        ("Min", "", ".Min()", ""),
        ("Max", "", ".Max()", ""),
        ("MinCompared", ", IComparer<T> c", ".Min(c)", ", order"),
        ("MaxCompared", ", IComparer<T> c", ".Max(c)", ", order"),
        ("MinBy", ", Func<T, string> k", ".MinBy(k)", ", key"),
        ("MaxBy", ", Func<T, string> k", ".MaxBy(k)", ", key"),
        ("MinByNoKey", ", Func<T, string> k", ".MinBy(k)", ", null!"),
        ("MinByCompared", ", Func<T, string> k, IComparer<string> c", ".MinBy(k, c)", ", key, keys"),
        ("MaxByCompared", ", Func<T, string> k, IComparer<string> c", ".MaxBy(k, c)", ", key, keys"),
        ("MinByClosedKey", "", ".MinBy(x => (x + \"\").Length)", ""),
        ("MaxByClosedKey", "", ".MaxBy(x => (x + \"\").Length)", ""),
    ];

    // Optimised: a build without optimisation answers Min, Max, MinBy and MaxBy of such a site by another path.
    [Fact]
    public void EveryElementOrNothingTerminalAnswersAsSystemLinqDoes()
    {
        var calls = Calls.Select(call => $"        Show(\"{call.Name}\", () => {call.Name}(items, map{call.Passed}));");
        var methods = Calls.Select(call =>
            $"static object? {call.Name}<T>(T[] s, Func<T, T> f{call.Taken}) => s.Select(f){call.End};");
        var program = Program.Replace("CALLS", string.Join("\n", calls), StringComparison.Ordinal)
            .Replace("METHODS", string.Join("\n", methods), StringComparison.Ordinal);

        var generated = Parity.AssertIntercepted(
            Harness.Classic(program), Harness.Run(program, OptimizationLevel.Release));

        Assert.Equal(Calls.Length * 2, Parity.InterceptorCount(generated));
        Assert.All(
            new[] { "FirstOrDefault", "LastOrDefault", "SingleOrDefault", "ElementAtOrDefault" },
            kind => Assert.Contains(
                generated.GeneratedSources, text => text.Contains("class Absent" + kind, StringComparison.Ordinal)));
    }
}
