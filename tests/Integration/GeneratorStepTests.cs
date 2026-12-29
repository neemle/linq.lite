using System.Collections.Immutable;
using System.Reflection;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// Roslyn guards the call of a step, so a sequence enumerated after it would end the compiler on an exception.
public sealed class GeneratorStepTests
{
    [Theory]
    [InlineData("ReportFinder", "FindAll")]
    [InlineData("ChainLimitWarning", "FindAll")]
    [InlineData("DocumentRenderer", "Render")]
    public void AStepOfTheGeneratorsHandsRoslynAMaterialisedSequence(string type, string method)
    {
        var step = typeof(LinqGenerator).Assembly.GetType("LinqLite.Generator." + type, throwOnError: true)!
            .GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                | BindingFlags.Static)!;

        Assert.Equal(typeof(ImmutableArray<>), step.ReturnType.GetGenericTypeDefinition());
    }
}
