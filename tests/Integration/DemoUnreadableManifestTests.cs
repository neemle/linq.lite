using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DemoUnreadableManifestTests
{
    [Fact]
    public void AManifestThatTheProcessCannotReadIsNamedAsNotReadableAndNotAnUnhandledException()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using var demo = new DemoArtifactFixture();
        var manifest = demo.FileOf("demo-aot", "off", "manifest.json");
        var before = File.GetUnixFileMode(manifest);
        File.SetUnixFileMode(manifest, UnixFileMode.None);
        try
        {
            if (CanRead(manifest))
            {
                return;
            }

            var failure = demo.Attempt();

            GateAssert.Names(failure, "is not readable");
            GateAssert.Names(failure, "the manifest in");
        }
        finally
        {
            File.SetUnixFileMode(manifest, before);
        }
    }

    private static bool CanRead(string path)
    {
        try
        {
            File.ReadAllBytes(path);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
