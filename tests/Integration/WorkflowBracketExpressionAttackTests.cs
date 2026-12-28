// Rule 803 FULL pass of LINQ-277, round 2.
using System;
using System.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WorkflowBracketExpressionAttackTests
{
    [Fact]
    public void BracketIndexedEventDataInARunCommandIsRejected()
    {
        string[] lines =
        [
            "      - run: dotnet test \"${{ github['event']['issue']['title'] }}\"",
        ];

        var problems = ShellRules.Steps(".github/workflows/example.yml", lines).ToArray();

        Assert.Contains(problems, problem => problem.Contains("through env", StringComparison.Ordinal));
    }
}
