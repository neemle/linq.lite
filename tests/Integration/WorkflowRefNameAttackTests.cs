// Rule 803 FULL pass of LINQ-277, round 1.
using System.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WorkflowRefNameAttackTests
{
    [Fact]
    public void ARefNameExpandedIntoARunCommandIsRejected()
    {
        string[] lines =
        [
            "      - run: dotnet test \"${{ github.ref_name }}\"",
        ];

        var problems = ShellRules.Steps(".github/workflows/example.yml", lines).ToArray();

        Assert.Contains(problems, problem => problem.Contains("through env", StringComparison.Ordinal));
    }
}
