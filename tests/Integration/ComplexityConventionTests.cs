using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ComplexityConventionTests
{
    [Theory]
    [MemberData(nameof(ComplexityCases.Statements), MemberType = typeof(ComplexityCases))]
    public void AStatementCountsTheDecisionsOfTheConvention(string body, string labels)
    {
        Assert.Equal("C.M: " + labels, Read("class C { void M() { " + body + " } }"));
    }

    [Theory]
    [MemberData(nameof(ComplexityCases.Members), MemberType = typeof(ComplexityCases))]
    public void ADecisionBelongsToTheFunctionThatHoldsIt(string source, string functions)
    {
        Assert.Equal(functions, Read(source));
    }

    [Fact]
    public void AFunctionReportsItsOwnLinesAndTheLineOfEachDecision()
    {
        var unit =
            SyntaxSources.Parse("class C\n{\n    void M()\n    {\n        var x = a\n            && b;\n    }\n}",
                "c.cs");

        var function = Assert.Single(FunctionReader.Read(unit));

        Assert.Equal((3, 7), (function.FirstLine, function.LastLine));
        Assert.Equal([new DecisionPoint("&&", 6)], function.Points);
        Assert.Equal(function.Points.Count + 1, function.Complexity);
    }

    [Theory]
    [InlineData("class C {", "does not parse")]
    [InlineData("#if PROBE\nclass C { }\n#endif", "conditional-compilation")]
    public void ASourceThatASyntaxCountCannotReadIsRefusedByName(string source, string reason)
    {
        var failure = Assert.Throws<ToolFailure>(() => SyntaxSources.Parse(source, "src/A.cs"));

        Assert.StartsWith("src/A.cs: ", failure.Message, StringComparison.Ordinal);
        Assert.Contains(reason, failure.Message, StringComparison.Ordinal);
    }

    private static string Read(string source)
    {
        var functions = FunctionReader.Read(SyntaxSources.Parse(source, "case.cs"));
        return string.Join('\n', functions.Select(f => f.Name + ": "
            + string.Join(' ', f.Points.Select(p => p.Label))));
    }
}
