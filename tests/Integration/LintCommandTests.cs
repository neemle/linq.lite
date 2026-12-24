using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class LintCommandTests
{
    private const string Quote = "\"";

    [Theory]
    [InlineData("src/A.cs", "var a = 1;")]
    [InlineData("tests/Integration/A.cs", Quote + "a.Where(x).Count(" + Quote)]
    [InlineData("tests/Allocation/A.cs", Quote + "a.Where(x).Count(" + Quote)]
    [InlineData("samples/Demo/A.cs", Quote + "a.Where(x).Count(" + Quote)]
    [InlineData("docs/a.txt", Quote + "a.Where(x).Count(" + Quote)]
    [InlineData("a.md", Quote + "a.Where(x).Count(" + Quote)]
    public void ACleanTreePasses(string path, string content)
    {
        var (code, output, error) = Lint(path, content);

        Assert.Equal((0, "", ""), (code, output, error));
    }

    [Theory]
    [InlineData("src/A.cs", Quote + "a.Where(x).Count(" + Quote, "chain literals outside")]
    [InlineData("tools/A.cs", Quote + "a.Select(x).Sum(" + Quote, "chain literals outside")]
    [InlineData("src/A.cs", Quote + "a.Append(1).ToList(" + Quote, "chain literals outside")]
    [InlineData("src/A.cs", "<<<<<<< ours", "committed merge conflict markers")]
    [InlineData("src/A.cs", "=======", "committed merge conflict markers")]
    [InlineData("a.md", ">>>>>>> theirs", "committed merge conflict markers")]
    public void AViolationIsPrintedWithItsLineAndExitsOne(string path, string content, string problem)
    {
        var (code, output, error) = Lint(path, content);

        Assert.Equal(1, code);
        Assert.Contains(path + ":1:" + content, output, StringComparison.Ordinal);
        Assert.Contains(problem, error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("bash")]
    [InlineData("shellcheck")]
    public void AHookThatAShellCheckRejectsExitsOne(string tool)
    {
        var root = Repository(".githooks/pre-commit", "true");
        var asked = new List<string>();
        var command = new LintCommand(call =>
        {
            asked.Add(call.File);
            return new ProcessResult(call.File == tool ? 1 : 0, "", "");
        });

        Assert.Equal(1, command.Execute(root));
        Assert.Equal(tool, asked[^1]);
    }

    [Fact]
    public void ABrokenWorkflowRuleExitsOne()
    {
        var root = Repository("src/A.cs", "var a = 1;");
        File.WriteAllText(Path.Join(root, ".github", "workflows", "ci.yml"), "jobs:\n");
        using var error = new StringWriter();

        Assert.Equal(1, new LintCommand(output: TextWriter.Null, error: error).Execute(root));
        Assert.Contains("job units-table is missing", error.ToString(), StringComparison.Ordinal);
    }

    private static (int Code, string Output, string Error) Lint(string path, string content)
    {
        var root = Repository(path, content);
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = new LintCommand(output: output, error: error).Execute(root);
        return (code, output.ToString(), error.ToString());
    }

    private static string Repository(string path, string content)
    {
        var root = Directory.CreateTempSubdirectory("lint").FullName;
        Assert.Equal(0, ProcessRunner.Capture("git", ["-C", root, "init", "-q"]).ExitCode);
        var workflow = Path.Join(root, ".github", "workflows", "ci.yml");
        Directory.CreateDirectory(Path.GetDirectoryName(workflow)!);
        File.Copy(Path.Join(RepoRoot.Find(), ".github", "workflows", "ci.yml"), workflow);
        var file = Path.Join(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content + "\n");
        Assert.Equal(0, ProcessRunner.Capture("git", ["-C", root, "add", "-A"]).ExitCode);
        return root;
    }
}
