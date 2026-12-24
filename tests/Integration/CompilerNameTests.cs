using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// Names generated code does not write and the compiler still looks up: a taken one keeps System.Linq.
public sealed class CompilerNameTests
{
    private const string Program = """
        #nullable disable
        #pragma warning disable
        using System.Linq;

        int[] array = { 1, 2, 3 };
        var list = new System.Collections.Generic.List<int> { 1, 2, 3 };
        var total = 0;
        total += array.Where(x => x > 0).ToList().Count + array.Where(x => x > 0).ToArray().Length;
        total += array.Select(x => x + 1).ToList().Count + array.Select(x => x + 1).ToArray().Length;
        total += array.Where(x => x > 0).Select(x => x + 1).First() + array.Select(x => x + 1).Last();
        total += array.Where(x => x > 0).Single() + array.Select(x => x + 1).ElementAt(1);
        total += array.Where(x => x > 0).Count() + array.Select(x => x + 1).Sum() + array.Select(x => x + 1).Max();
        total += array.Where(x => x > 0).Aggregate(0, (sum, x) => sum + x);
        total += array.Append(4).ToList().Count + array.Prepend(0).ToList().Count;
        total += array.Skip(1).Take(1).ToList().Count + array.Where(x => x > 0).Skip(1).ToArray().Length;
        total += list.Where(x => x > 0).ToList().Count + list.Select(x => x + 1).ToArray().Length;
        total += list.Where(x => x > 0).First() + list.Select(x => x + 1).Skip(1).ToList().Count;
        total += array.Select(x => x + 1).Contains(2) ? array.Select(x => x + 1).Min() : 0;
        total += array.Where(x => x > 0).Any() && array.Select(x => x + 1).All(x => x > 0) ? 1 : 0;
        total += array.Where(x => x > 0).Take(1).ToList().Count;
        total += array.Where(x => x > 0).Where(x => x > 1).Skip(1).ToList().Count;
        total += array.Select(x => (x, x)).ToArray().Length;
        total += array.Select(x => (x, x, x, x, x, x, x, x)).ToList().Count;
        total += Kept(array) + Kept(new[] { "a" });
        System.Console.WriteLine(total);

        static int Kept<T>(T[] items) => items.Where(x => x != null).ToList().Count;

        """;

    public static TheoryData<string, bool> Names()
    {
        TheoryData<string, bool> names = new();
        foreach (var name in FrameworkNames.Compiled)
        {
            names.Add(name, true);
        }

        names.Add("System.Exception", false);
        names.Add("System.Type", false);
        names.Add("System.Runtime.CompilerServices.ExtensionAttribute", false);
        return names;
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void AConsumerTypeOfACompilerNameBuildsWithTheGenerator(string name, bool librarysIsHarmless)
    {
        var own = Program + Declared(name, "internal class");
        var library = Harness.Library(Declared(name, "public class"));

        var refused = Harness.Reported(own).Where(d => d.Id != ReportDescriptors.SummaryId).ToList();
        var beside = Harness.Reported(Program, library).Where(d => d.Id != ReportDescriptors.SummaryId).ToList();

        Assert.NotEmpty(refused);
        Assert.All(refused, d => Assert.True(Reserved(d), d.ToString()));
        Assert.Empty(Harness.Build(own, generatorsOn: true));
        Assert.NotEmpty(beside);
        Assert.All(beside, d => Assert.Equal(!librarysIsHarmless, Reserved(d)));
        Assert.Empty(Harness.Build(Program, generatorsOn: true, library));
    }

    public static TheoryData<string> Doubled() => new(FrameworkNames.Warned);

    [Theory]
    [MemberData(nameof(Doubled))]
    public void ALibraryThatDeclaresACompilerTypeTooGivesTheConsumerNoWarningOfTheGenerator(string name)
    {
        var library = Harness.Library(Declared(name, "public class"));

        var reported = Harness.Reported(Program, library).Where(d => d.Id != ReportDescriptors.SummaryId).ToList();

        Assert.NotEmpty(reported);
        Assert.All(reported, d => Assert.True(Reserved(d), d.ToString()));
        Assert.Equal(
            Messages(Harness.Build(Program, generatorsOn: false, library)),
            Messages(Harness.Build(Program, generatorsOn: true, library)));
    }

    [Fact]
    public void NoOtherTypeTheCompilerLooksUpByNameIsNeededForTheGeneratedCode()
    {
        var known = WellKnown();
        Assert.Contains("System.Runtime.InteropServices.MemoryMarshal", known);
        Assert.Contains("System.Exception", known);
        var generated = string.Concat(Harness.Generate([Program]).Sources);
        Assert.Contains("InlineArray", generated, StringComparison.Ordinal);
        Assert.Contains("finally", generated, StringComparison.Ordinal);

        var names = known.Except(FrameworkNames.All).Except(FrameworkNames.Compiled).ToList();
        ImmutableArray<Diagnostic> own;
        while ((own = Harness.Build(Hostile(names), generatorsOn: false)).Length > 0)
        {
            var messages = Messages(own);
            var kept = names.Where(name => !Mentions(messages, name)).ToList();
            Assert.True(kept.Count < names.Count, messages);
            names = kept;
        }

        var broken = Harness.Build(Hostile(names), generatorsOn: true);

        Assert.True(broken.Length == 0, Messages(broken));
        Assert.Contains(Harness.Reported(Hostile(names)), d => d.Id == ReportDescriptors.InterceptedId);
    }

    [Fact]
    public void AConsumerMemoryMarshalThatTheCompilerCouldCallIsNeverCalledForAChain()
    {
        const string callable = """
            namespace System.Runtime.InteropServices
            {
                internal static class MemoryMarshal
                {
                    public static Span<T> CreateSpan<T>(scoped ref T reference, int length) =>
                        throw new InvalidOperationException();

                    public static ReadOnlySpan<T> CreateReadOnlySpan<T>(scoped ref readonly T reference, int length) =>
                        throw new InvalidOperationException();
                }
            }
            """;

        var classic = Harness.Classic(Program + callable);
        var generated = Harness.Run(Program + callable);

        Assert.Null(classic.Failure);
        Assert.NotEmpty(classic.Output);
        Assert.Null(generated.Failure);
        Assert.Equal(classic.Output, generated.Output);
        Assert.Empty(generated.GeneratedSources);
    }

    private static bool Reserved(Diagnostic diagnostic) =>
        diagnostic.Properties.TryGetValue(ReportDescriptors.ReasonProperty, out var reason)
        && reason == "ReservedNameTaken";

    private static List<string> WellKnown()
    {
        var table = typeof(Compilation).Assembly.GetType("Microsoft.CodeAnalysis.WellKnownTypes", throwOnError: true)!
            .GetField("s_metadataNames", BindingFlags.NonPublic | BindingFlags.Static)!;
        return ((string[])table.GetValue(null)!)
            .Where(name => name.Contains('.') && !name.Contains('+') && !name.Contains('<'))
            .Distinct()
            .ToList();
    }

    private static string Hostile(IEnumerable<string> names) =>
        Program + string.Concat(names.Select(name => Declared(name, "public static class")));

    private static string Declared(string name, string kind)
    {
        var dot = name.LastIndexOf('.');
        var parts = name[(dot + 1)..].Split('`');
        var arity = parts.Length == 1
            ? string.Empty
            : "<" + string.Join(", ", Enumerable.Range(1, int.Parse(parts[1], CultureInfo.InvariantCulture))
                .Select(index => "D" + index)) + ">";
        return "namespace " + name[..dot] + " { " + kind + " " + parts[0] + arity + " { } }\n";
    }

    private static string Messages(ImmutableArray<Diagnostic> errors) =>
        string.Join("\n", errors.Select(error => error.Id + " " + error.GetMessage(CultureInfo.InvariantCulture))
            .Distinct());

    private static bool Mentions(string messages, string name)
    {
        var simple = name.Split('`')[0].Split('.')[^1];
        return Regex.IsMatch(messages, @"(?<=['.])" + simple + @"(?!\w)");
    }
}
