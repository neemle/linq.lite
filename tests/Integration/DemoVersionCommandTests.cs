using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DemoVersionCommandTests
{
    [Fact]
    public void TheVersionOfTheOnePackageIsPrintedFromItsFileName()
    {
        var (code, output, error) = Run("Neemle.LinqLite.0.2.0-preview.1.nupkg", "Other.1.0.0.nupkg", "a.sha256");

        Assert.Equal((0, "0.2.0-preview.1" + Environment.NewLine, ""), (code, output, error));
    }

    [Theory]
    [InlineData()]
    [InlineData("Other.1.0.0.nupkg")]
    [InlineData("Neemle.LinqLite.1.0.0.nupkg", "Neemle.LinqLite.1.0.1.nupkg")]
    public void NoPackageOrTwoExitTwo(params string[] files)
    {
        var (code, output, error) = Run(files);

        Assert.Equal((2, ""), (code, output));
        Assert.Contains("expected one Neemle.LinqLite nupkg in artifacts", error, StringComparison.Ordinal);
    }

    private static (int Code, string Output, string Error) Run(params string[] files)
    {
        var root = Directory.CreateTempSubdirectory("demo-version").FullName;
        Directory.CreateDirectory(Path.Join(root, "artifacts"));
        foreach (var file in files)
        {
            File.WriteAllText(Path.Join(root, "artifacts", file), "");
        }

        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = new DemoVersionCommand(output, error).Execute(root);
        return (code, output.ToString(), error.ToString());
    }
}
