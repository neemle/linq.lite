using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WorkflowCheckoutTests
{
    private const string Setting = "persist-credentials: false";
    private const string Checkout = "actions/checkout@";

    [Fact]
    public void NoCheckoutOfTheRepositoryLeavesTheTokenInTheWorkFolder()
    {
        var root = Path.Combine(RepoRoot.Find(), ".github");
        var files = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".yml", StringComparison.Ordinal)
                || path.EndsWith(".yaml", StringComparison.Ordinal))
            .Select(path => (Path.GetRelativePath(root, path), File.ReadAllLines(path)));

        Assert.Empty(Problems(files));
    }

    [Theory]
    [InlineData("steps:\n  - uses: actions/checkout@abc", 2)]
    [InlineData("steps:\n  - uses: actions/checkout@abc\n    with:\n      persist-credentials: true", 2)]
    [InlineData("steps:\n  - uses: actions/checkout@abc\n    env:\n      persist-credentials: false", 2)]
    [InlineData("steps:\n  - name: get\n    uses: actions/checkout@abc\n    with:\n      fetch-depth: 0", 3)]
    [InlineData("steps:\n  - uses: actions/checkout@abc\n  - uses: a/b@c\n    with:\n      " + Setting, 2)]
    [InlineData("steps:\n  - { uses: actions/checkout@abc }", 2)]
    [InlineData("steps:\n  - uses: Actions/Checkout@abc", 2)]
    public void ACheckoutWithoutTheSettingIsNamedByFileAndLine(string workflow, int line)
    {
        var problems = Problems([("w.yml", workflow.Split('\n'))]);

        Assert.Equal([$"w.yml:{line} checks out without {Setting}"], problems);
    }

    [Theory]
    [InlineData("steps:\n  - uses: actions/checkout@abc\n    with:\n      " + Setting)]
    [InlineData("steps:\n  - uses: actions/checkout@abc\n    with:\n      fetch-depth: 0\n\n      " + Setting)]
    [InlineData("steps:\n  - name: get\n    with:\n      " + Setting + " # why\n    uses: actions/checkout@abc")]
    [InlineData("steps:\n  - with:\n      " + Setting + "\n    uses: actions/checkout@abc")]
    [InlineData("steps:\n  - uses: actions/checkout@abc\n    with:\n      " + Setting + "\n  - run: ls")]
    public void ACheckoutWithTheSettingIsAccepted(string workflow)
    {
        var problems = Problems([("w.yml", workflow.Split('\n'))]);

        Assert.Empty(problems);
    }

    [Fact]
    public void FilesWithoutAnyCheckoutAreAProblemSoAnEmptyScanCannotPass()
    {
        var commented = "steps:\n  # - uses: actions/checkout@abc\n  - run: ls";

        var problems = Problems([("w.yml", commented.Split('\n'))]);

        Assert.Equal(["no checkout step found"], problems);
    }

    private static List<string> Problems(IEnumerable<(string Name, string[] Lines)> files)
    {
        var checkouts = files
            .SelectMany(file => Enumerable.Range(0, file.Lines.Length)
                .Where(at => IsCheckout(file.Lines[at]))
                .Select(at => (file.Name, file.Lines, At: at)))
            .ToList();
        if (checkouts.Count == 0)
        {
            return ["no checkout step found"];
        }

        return checkouts
            .Where(found => !DropsCredentials(found.Lines, found.At))
            .Select(found => $"{found.Name}:{found.At + 1} checks out without {Setting}")
            .ToList();
    }

    private static bool IsCheckout(string line) =>
        !line.TrimStart().StartsWith('#') && line.Contains(Checkout, StringComparison.OrdinalIgnoreCase);

    private static bool DropsCredentials(string[] lines, int at)
    {
        var step = Step(lines, at);
        var keys = step.Count == 0 ? 0 : Indent(step[0]);
        var with = step.FindIndex(line => Indent(line) == keys && line.Trim() == "with:");

        return with >= 0 && step
            .Skip(with + 1)
            .TakeWhile(line => Indent(line) > keys)
            .Any(line => line.Split(" #")[0].Trim() == Setting);
    }

    private static List<string> Step(string[] lines, int at)
    {
        var dash = Indent(lines[at]) - (IsItem(lines[at]) ? 0 : 2);
        var start = Array.FindLastIndex(lines, at, line => IsItem(line) && Indent(line) == dash);
        if (start < 0)
        {
            return [];
        }

        var first = new string(' ', dash + 2) + lines[start].TrimStart()[2..];
        var rest = lines
            .Skip(start + 1)
            .Where(line => line.Trim().Length > 0 && !line.TrimStart().StartsWith('#'))
            .TakeWhile(line => Indent(line) > dash);

        return [first, .. rest];
    }

    private static bool IsItem(string line) => line.TrimStart().StartsWith("- ", StringComparison.Ordinal);

    private static int Indent(string line) => line.Length - line.TrimStart().Length;
}
