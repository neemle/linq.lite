using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ElementNameShadowTests
{
    private const string Encodings = """
        using System.Linq;

        var items = new[] { global::System.Console.OutputEncoding };
        global::System.Console.WriteLine(items.Where(x => x != null).Count());
        global::System.Console.WriteLine(items.Select(x => 1).ToArray().Length);

        """;

    private const string Times = """
        using System.Linq;

        var items = new[] { global::System.IO.File.GetLastWriteTimeUtc("none") };
        global::System.Console.WriteLine(items.Where(x => x.Year > 0).Count());

        """;

    private const string Keywords = """
        using System.Linq;

        global::System.Console.WriteLine(new[] { 1L, 2L }.Where(x => x > 1L).Count());
        global::System.Console.WriteLine(new[] { "a" }.Select(x => (object)x).Count());
        global::System.Console.WriteLine(new nint[] { 1 }.Where(x => x > 0).Count());

        """;

    [Theory]
    [InlineData(Encodings, "namespace System { public class Text { } }")]
    [InlineData(Encodings, "namespace System.Text.Encoding { public class Marker { } }")]
    [InlineData(Times, "namespace System { public struct DateTime { } }")]
    [InlineData(Times, "namespace System.DateTime { public class Marker { } }")]
    public void AnElementTypeWhoseFullNameIsTakenIsCarriedOrStaysOnSystemLinq(string program, string declaration)
    {
        AssertNeverWritten(program + declaration);
        AssertNeverWritten(program, Harness.Library(declaration));
    }

    [Theory]
    [InlineData(Encodings, "class Text { }\nclass Encoding { }")]
    [InlineData(Encodings, "namespace System { file class Text { } }")]
    [InlineData(Encodings, "namespace System { class Text<T> { } }")]
    [InlineData(Times, "namespace Own { struct DateTime { } }")]
    [InlineData(Keywords, "namespace System { struct Int64 { } class String { } class Object { } struct IntPtr { } }")]
    public void ANameThatTheElementTypeIsNotReachedThroughLeavesTheChainIntercepted(string program, string declaration)
    {
        var sites = Sites(program + declaration);

        Assert.NotEmpty(sites);
        Assert.All(sites, d => Assert.Equal(ReportDescriptors.InterceptedId, d.Id));
        Assert.Empty(Harness.Build(program + declaration, generatorsOn: true));
    }

    [Fact]
    public void ALibraryTypeThatOnlyTheLibrarySeesLeavesTheChainIntercepted()
    {
        var library = Harness.Library("namespace System { class Text { } }");

        Assert.All(Sites(Encodings, library), d => Assert.Equal(ReportDescriptors.InterceptedId, d.Id));
        Assert.Empty(Harness.Build(Encodings, generatorsOn: true, library));
    }

    private static void AssertNeverWritten(string source, params MetadataReference[] libraries)
    {
        var sites = Sites(source, libraries);

        Assert.Contains(sites, d => d.Id == ReportDescriptors.InterceptedId);
        Assert.All(
            sites.Where(d => d.Id != ReportDescriptors.InterceptedId),
            d => Assert.Equal("TypeNotNameable", d.Properties[ReportDescriptors.ReasonProperty]));
        Assert.Empty(Harness.Build(source, generatorsOn: false, libraries));
        Assert.Empty(Harness.Build(source, generatorsOn: true, libraries));
    }

    private static List<Diagnostic> Sites(string source, params MetadataReference[] libraries) =>
        [.. Harness.Reported(source, libraries).Where(d => d.Id != ReportDescriptors.SummaryId)];
}
