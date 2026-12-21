using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class TestExecutableTests : IDisposable
{
    private readonly string project = Path.Combine(
        Path.GetTempPath(),
        "executables-" + Guid.NewGuid().ToString("N"),
        "Suite");

    [Fact]
    public void TheOneBuiltExecutableOfTheProjectIsFoundWhateverTheConfigurationAndFramework()
    {
        var built = Touch("Debug", "net10.0", "Suite");
        Touch("Debug", "net10.0", "Suite.dll");
        Touch("Debug", "net10.0", "Other");

        Assert.Equal(built, TestExecutable.Find(project));
    }

    [Fact]
    public void NoBuildOutputIsRefused()
    {
        Assert.Throws<ToolFailure>(() => TestExecutable.Find(project));
    }

    [Fact]
    public void ABuildOutputWithoutTheExecutableIsRefused()
    {
        Touch("Debug", "net10.0", "Suite.dll");

        Assert.Throws<ToolFailure>(() => TestExecutable.Find(project));
    }

    [Fact]
    public void TwoBuiltExecutablesAreRefusedInsteadOfPickingOne()
    {
        Touch("Debug", "net10.0", "Suite");
        Touch("Release", "net10.0", "Suite");

        Assert.Throws<ToolFailure>(() => TestExecutable.Find(project));
    }

    public void Dispose()
    {
        var root = Path.GetDirectoryName(project);
        if (root is not null && Directory.Exists(root))
        {
            Directory.Delete(root, true);
        }
    }

    private string Touch(string configuration, string framework, string file)
    {
        var directory = Path.Combine(project, "bin", configuration, framework);
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, file);
        File.WriteAllText(path, string.Empty);
        return path;
    }
}
