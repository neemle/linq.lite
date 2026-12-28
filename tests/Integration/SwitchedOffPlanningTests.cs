using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SwitchedOffPlanningTests
{
    private const string Chains =
        "using System;\nusing System.Linq;\n\nConsole.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Select(x => x * "
            + "2).Sum());\n";

    private const string Query =
        "using System;\nusing System.Linq;\n\nConsole.WriteLine((from x in new[] { 1, 2, 3 } where x > 1 select x)"
            + ".Sum());\n";

    public static TheoryData<string, string> Off => new()
    {
        { "LinqLiteEnabled", "false" },
        { "LinqLiteEmbedded", "true" },
        { "TargetFrameworkVersion", "v9.0" },
    };

    [Theory]
    [MemberData(nameof(Off))]
    public void AStoodDownGeneratorNeitherBindsNorPlans(string property, string value)
    {
        var run = Harness.Switched(Chains, Failing, Changed(property, value))[0];

        Assert.Null(run.Exception);
        Assert.Empty(run.Diagnostics);
        Assert.Empty(run.GeneratedSources);
        Assert.Empty(Values(run, TrackingNames.Plans));
    }

    [Fact]
    public void AnActiveGeneratorAsksThePlannerSoTheAssertionAboveCanFail()
    {
        var run = Harness.Switched(Chains, Failing, On())[0];

        // The planner's exception is contained and reported since LINQ-575.
        Assert.Null(run.Exception);
        var failure = Assert.Single(run.Diagnostics);
        Assert.Equal(ReportDescriptors.ChainFailedId, failure.Id);
        Assert.Contains("InvalidOperationException: Planned while standing down.",
            failure.GetMessage(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Off))]
    public void SwitchingBackOnInterceptsAgainWithTheSameText(string property, string value)
    {
        var runs = Harness.Switched(Chains, ChainFinder.Find, On(), Changed(property, value), On());

        Assert.NotEmpty(runs[0].GeneratedSources);
        Assert.Empty(runs[1].GeneratedSources);
        Assert.Empty(Values(runs[1], TrackingNames.Plans));
        Assert.Equal(Text(runs[0]), Text(runs[2]));
    }

    // The query walk has a switch of its own, which does not outlast the three that stand the generator down.
    [Theory]
    [MemberData(nameof(Off))]
    public void AStoodDownGeneratorPlansNoQueryThoughTheRewriteIsAsked(string property, string value)
    {
        var runs = Harness.Switched(Query, ChainFinder.Find, Rewriting(On()), Rewriting(Changed(property, value)));

        Assert.NotEmpty(Queries(runs[0]));
        Assert.Empty(Queries(runs[1]));
    }

    private static IEnumerable<ChainPlan> Queries(GeneratorRunResult run) =>
        Values(run, TrackingNames.Queries).Cast<EquatableArray<ChainPlan>>().SelectMany(plans => plans);

    private static Dictionary<string, string> Rewriting(Dictionary<string, string> properties)
    {
        properties["LinqLiteQueryRewrite"] = "true";
        return properties;
    }

    private static ChainPlan? Failing(SemanticModel model, InvocationExpressionSyntax end,
        CancellationToken cancellationToken) => throw new InvalidOperationException("Planned while standing down.");

    private static IEnumerable<object?> Values(GeneratorRunResult run, string step) =>
        run.TrackedSteps.TryGetValue(step, out var steps)
            ? steps.SelectMany(one => one.Outputs)
                .Where(output => output.Reason != IncrementalStepRunReason.Removed)
                .Select(output => output.Value)
            : [];

    private static IEnumerable<string> Text(GeneratorRunResult run) =>
        run.GeneratedSources.Select(source => source.HintName + "\n" + source.SourceText);

    private static Dictionary<string, string> On() => new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["TargetFrameworkIdentifier"] = ".NETCoreApp",
        ["TargetFrameworkVersion"] = "v10.0",
    };

    private static Dictionary<string, string> Changed(string property, string value)
    {
        var properties = On();
        properties[property] = value;
        return properties;
    }
}
