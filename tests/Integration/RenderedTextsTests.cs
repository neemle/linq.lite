using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RenderedTextsTests
{
    private const string Chains = "using System;\nusing System.Linq;\n\nint[] a = { 1, 2, 3 };\n"
        + "Console.WriteLine(a.Where(x => x > 1).Sum());\n"
        + "Console.WriteLine(a.Where(x => x > 2).Sum());\n"
        + "Console.WriteLine(a.Select(x => x * 2).Count());\n";

    [Fact]
    public void TheGeneratorGivesAfterTheReportTheSourcesItGivesAlone()
    {
        var alone = Harness.Generate([Chains]);

        var both = Harness.ReportFirst([Chains]);

        Assert.Equal(2, alone.Sources.Length);
        Assert.Equal(alone.Names, both[1].GeneratedSources.Select(source => source.HintName));
        Assert.Equal(alone.Sources, both[1].GeneratedSources.Select(source => source.SourceText.ToString()));
    }

    [Fact]
    public void ATextAcceptedByAnotherCheckIsNotShared()
    {
        var document = new PlanDocument("RenderedTextsTests.g.cs", default);

        RenderedTexts.Leave(document, "text", _ => null);

        Assert.Null(RenderedTexts.Taken(document, ModelCheck.Fault));
    }
}
