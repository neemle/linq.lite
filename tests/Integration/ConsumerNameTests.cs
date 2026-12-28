using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ConsumerNameTests
{
    private const string Named = """
        #pragma warning disable CS8981
        class ThreadStatic : global::System.Attribute { }
        class push { }
        """;

    private const string Chain = """
        int[] a = new[] { 1, 2, 3 };
        global::System.Console.WriteLine(a.Where(x => x > 1).Count());
        """;

    private const string Refused = "Refused [ReservedNameTaken]";

    [Fact]
    public void ConsumerTypesNamedLikeTheTypesOfTheGeneratedCodeLeaveEveryChainIntercepted()
    {
        var decoys = DecoyTypes.Declarations(DecoyPrograms.Chains);
        var program = DecoyPrograms.Chains + "\n" + Named + "\n" + decoys
            + "\nnamespace Neemle.LinqLite.Generated\n{\n" + decoys + "\n}\n";

        var result = OffAndOn.Run(program);

        Assert.Contains("class AttributeUsage : global::System.Attribute { }", decoys, StringComparison.Ordinal);
        Assert.Contains("class AttributeTargets { }", decoys, StringComparison.Ordinal);
        Assert.NotEmpty(result.GeneratedFiles);
        Assert.Equal(0, OffAndOn.Lines(result, "\"ruleId\": \"" + ReportDescriptors.RefusedId + "\""));
        Assert.NotEqual(0, OffAndOn.Lines(result, "\"ruleId\": \"" + ReportDescriptors.InterceptedId + "\""));
    }

    [Fact]
    public void ANameEveryGeneratedFileNeedsKeepsTheChainOnSystemLinq()
    {
        var result = OffAndOn.Run(Chain + "\nclass Neemle { }");

        Assert.Empty(result.GeneratedFiles);
        Assert.Equal(1, OffAndOn.Lines(result, Refused));
    }

    [Theory]
    [InlineData("global using Neemle = System.Text;", "")]
    [InlineData("global using nint = System.Int64;", "")]
    [InlineData("global using Lent;", "namespace Lent { class nint { } }")]
    [InlineData("", "class nint { }")]
    [InlineData("", "namespace Neemle { class nint { } }")]
    [InlineData("", "namespace Neemle { class var { } }")]
    [InlineData("", "namespace Neemle { class LinqLite { } }")]
    [InlineData("", "namespace Neemle.LinqLite { class Generated { } }")]
    public void EveryFormOfAReservedNameRefusesTheChain(string header, string footer)
    {
        var run = Harness.Report(Source(header, footer));

        var refused = Assert.Single(run.Report, d => d.Id == ReportDescriptors.RefusedId);
        Assert.Equal("ReservedNameTaken", refused.Properties[ReportDescriptors.ReasonProperty]);
    }

    [Theory]
    [InlineData("", "class var { }")]
    [InlineData("", "namespace Neemle { class var { } }")]
    [InlineData("", "namespace Neemle.LinqLite.Generated { class var { } }")]
    [InlineData("global using var = System.Int32;", "")]
    public void ATypeNamedVarKeepsEveryChainOnSystemLinq(string header, string footer)
    {
        var chains = DecoyPrograms.Chains.Replace(
            "var list = new global", "global::System.Collections.Generic.List<int> list = new global",
            StringComparison.Ordinal);

        var result = OffAndOn.Run("#pragma warning disable CS8981\n" + header + "\n" + chains + "\n" + footer);

        Assert.DoesNotContain("var ", chains, StringComparison.Ordinal);
        Assert.Empty(result.GeneratedFiles);
        Assert.Equal(0, OffAndOn.Lines(result, "\"ruleId\": \"" + ReportDescriptors.InterceptedId + "\""));
        Assert.NotEqual(0, OffAndOn.Lines(result, "\"ruleId\": \"" + ReportDescriptors.RefusedId + "\""));
    }

    [Fact]
    public void ATypeNamedVarInAReferencedLibraryKeepsTheChainOnSystemLinq()
    {
        var library = Harness.Library("public class var { }");
        var source = Source(string.Empty, string.Empty);

        Assert.Empty(Harness.Build(source, generatorsOn: true, library));
        Assert.Single(Harness.Reported(source, library), d => d.Id == ReportDescriptors.RefusedId);
    }

    [Theory]
    [InlineData("namespace Elsewhere { class var { } class Neemle { } class nint { } }")]
    [InlineData("class var<T> { }\nclass Neemle<T> { }\nnamespace Neemle { class Other { } }")]
    public void ANameThatNoGeneratedFileSeesLeavesTheChainIntercepted(string footer)
    {
        var run = Harness.Report(Source(string.Empty, footer));

        Assert.Single(run.Report, d => d.Id == ReportDescriptors.InterceptedId);
    }

    private static string Source(string header, string footer) =>
        header + "\nusing System.Linq;\n" + Chain + "\n#pragma warning disable CS8981\n" + footer;
}
