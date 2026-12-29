using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// A consumer that takes a name the generated code writes builds with the generator as it does without it.
public sealed class FrameworkShadowTests
{
    private const string Chains = """
        using System.Linq;

        int[] values = { 1, 2, 3 };
        global::System.Console.WriteLine(values.Where(x => x > 0).ToList().Count);
        global::System.Console.WriteLine(values.Append(4).ToList().Count);
        global::System.Console.WriteLine(values.Prepend(0).ToList().Count);
        global::System.Console.WriteLine(
            new global::System.Collections.Generic.HashSet<int>(values).Append(4).ToDictionary(x => x).Count);
        global::System.Console.WriteLine(values.Select(x => x + 1).Skip(1).Take(1).ToList().Count);
        global::System.Console.WriteLine(values.Where(x => x > 1).First());
        global::System.Console.WriteLine(values.Select(x => x + 1).Contains(2));
        global::System.Console.WriteLine(values.Select(x => x + 1).ElementAt(1));
        global::System.Console.WriteLine(
            global::System.Linq.Enumerable.Range(0, 3).Where(x => x > 0).ToList().Count);

        #pragma warning disable CS8981

        """;

    // The location attribute and the short form it is written as: a consumer's own attribute of either name.
    private static readonly string[] LocationNames =
    [
        "System.InterceptsLocation", "System.Runtime.CompilerServices.InterceptsLocation",
        "System.Runtime.CompilerServices.InterceptsLocationAttribute",
    ];

    public static TheoryData<string> Names() =>
    [
        .. FrameworkNames.All,
        .. FrameworkNames.Rivals,
        .. FrameworkNames.All.SelectMany(Spaces).Distinct(),
        .. LocationNames,
    ];

    [Theory]
    [MemberData(nameof(Names))]
    public void NoConsumerHolderOfANameBreaksTheBuildOfTheChains(string name)
    {
        var (space, type, arity) = Split(name);
        var attribute = FrameworkNames.Rivals.Contains(name) || LocationNames.Contains(name)
            ? " : global::System.Attribute"
            : string.Empty;
        var declared = Declared(space, type + arity + attribute);
        var spaced = arity.Length == 0 ? Declared(name, "Marker") : null;

        List<string> broken = [];
        Check("a source type", Chains + declared);
        Check("a referenced type", Chains, Harness.Library(declared));
        if (spaced is not null)
        {
            Check("a source namespace", Chains + spaced);
            Check("a referenced namespace", Chains, Harness.Library(spaced));
        }

        Assert.True(broken.Count == 0, string.Join("\n", broken));

        void Check(string holder, string source, params MetadataReference[] libraries)
        {
            var errors = Harness.Build(source, generatorsOn: true, libraries);
            if (errors.Length > 0 && Harness.Build(source, generatorsOn: false, libraries).Length == 0)
            {
                broken.Add(holder + ": " + errors[0]);
            }
        }
    }

    [Theory]
    [InlineData("namespace System.Runtime.InteropServices { public static class CollectionsMarshal { } }", true)]
    [InlineData("namespace System { public class ArgumentNullException { } }", true)]
    [InlineData("namespace System.Runtime { public class InteropServices { } }", true)]
    [InlineData("namespace System.Math { public class Marker { } }", true)]
    [InlineData("namespace System.Math { class Marker { } }", false)]
    [InlineData("namespace System { class Runtime { } }", false)]
    [InlineData("namespace System.Collections { class InvalidOperationException { } }", false)]
    [InlineData("namespace System.Runtime.CompilerServices { class InlineArrayAttributeAttribute { } }", false)]
    public void ATakenNameIsReportedAndTheChainStaysOnSystemLinq(string declaration, bool referenced)
    {
        var reported = referenced
            ? Harness.Reported(Chains, Harness.Library(declaration))
            : Harness.Reported(Chains + declaration);

        var sites = reported.Where(d => d.Id != ReportDescriptors.SummaryId).ToList();
        Assert.NotEmpty(sites);
        Assert.All(sites, d => Assert.Equal("ReservedNameTaken", d.Properties[ReportDescriptors.ReasonProperty]));
    }

    [Theory]
    [InlineData("namespace System.Runtime.InteropServices { class CollectionsMarshal { } }")]
    [InlineData("namespace System.Runtime.InteropServices { public class Elsewhere { } }")]
    [InlineData("namespace System.Collections { public class InvalidOperationException<T> { } }")]
    public void AReferencedTypeThatTheGeneratedCodeCannotMeetLeavesTheChainsIntercepted(string library)
    {
        AssertIntercepted(Chains, Harness.Library(library));
    }

    [Fact]
    public void AnAliasedReferenceLeavesTheChainsIntercepted()
    {
        var library = Harness.Library(
            "namespace System.Runtime.InteropServices { public static class CollectionsMarshal { } }");

        AssertIntercepted(Chains, library.WithAliases(["other"]));
    }

    [Theory]
    [InlineData("namespace System { file class Math { } }")]
    [InlineData("namespace System.Func { class Marker { } }")]
    [InlineData("class CollectionsMarshal { }\nclass Runtime { }\nclass InvalidOperationException { }")]
    public void ASourceNameThatTheGeneratedCodeCannotMeetLeavesTheChainsIntercepted(string declaration)
    {
        AssertIntercepted(Chains + declaration);
    }

    private static void AssertIntercepted(string source, params MetadataReference[] libraries)
    {
        var sites = Harness.Reported(source, libraries).Where(d => d.Id != ReportDescriptors.SummaryId).ToList();

        Assert.NotEmpty(sites);
        Assert.All(sites, d => Assert.Equal(ReportDescriptors.InterceptedId, d.Id));
        Assert.Empty(Harness.Build(source, generatorsOn: true, libraries));
    }

    private static string Declared(string space, string type) =>
        "namespace " + space + " { public class " + type + " { } }";

    private static IEnumerable<string> Spaces(string name)
    {
        var parts = name.Split('.');
        return Enumerable.Range(2, Math.Max(0, parts.Length - 2))
            .Select(length => string.Join('.', parts.Take(length)));
    }

    private static (string Space, string Type, string Arity) Split(string name)
    {
        var dot = name.LastIndexOf('.');
        var parts = name[(dot + 1)..].Split('`');
        var arity = parts.Length == 1
            ? string.Empty
            : "<" + string.Join(", ", Enumerable.Range(1, int.Parse(parts[1])).Select(index => "D" + index)) + ">";
        return (name[..dot], parts[0], arity);
    }
}
