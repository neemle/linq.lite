// Runs aot-smoke with docker replaced: what it publishes, what it compares and what fails it. The publishes and the
// binaries themselves are proven by CI only.
using System.IO.Compression;
using System.Security.Cryptography;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AotSmokeCommandTests : IDisposable
{
    private const string Fast = "IsSizeOptimized=False\n";

    private const string Compact = "IsSizeOptimized=True\n";

    private const string Default = Fast + "chosen|rowA|1|2||\nliteral|rowB|Invalid|1||no elements\n";

    private const string Keys = Fast + "chosen|rowA|1|2||\nliteral|rowB|Invalid|1||NoElements\n";

    private const string Sized = Compact + "chosen|rowA|1|5||\nliteral|rowB|Invalid|1||no elements\n";

    private readonly string root = Directory.CreateTempSubdirectory("linqlite-aotsmoke-").FullName;

    private readonly List<ProcessCall> builds = [];

    private readonly List<string[]> runs = [];

    private readonly StringWriter output = new();

    private readonly StringWriter errors = new();

    private readonly Dictionary<string, string> printed = new()
    {
        ["aot-smoke-default-off"] = Default,
        ["aot-smoke-default-on"] = Default,
        ["aot-smoke-resource-keys-off"] = Keys,
        ["aot-smoke-resource-keys-on"] = Keys,
        ["aot-smoke-compact-off"] = Sized,
        ["aot-smoke-compact-on"] = Sized,
    };

    public AotSmokeCommandTests() => Directory.CreateDirectory(Artifacts);

    private string Artifacts => Path.Join(root, "artifacts");

    public void Dispose()
    {
        output.Dispose();
        errors.Dispose();
        Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void EveryVariantIsPublishedOffAndOnFromTheOneCandidateAndEveryImageIsRunWithoutANetwork()
    {
        Pack();

        var (exit, error) = Smoke();

        Assert.True(exit == 0, error);
        var targets = builds.Where(build => build.Arguments.Contains("app")).Select(build => build.Arguments).ToList();
        Assert.Equal(printed.Keys, targets.Select(build => build[^2]));
        Assert.Equal(
            ["false", "true", "false", "true", "false", "true"],
            targets.Select(build => Argument(build, "LINQLITE_ENABLED")));
        Assert.Equal(
            ["", "", "-p:UseSystemResourceKeys=true", "-p:UseSystemResourceKeys=true",
                "-p:UseSizeOptimizedLinq=true", "-p:UseSizeOptimizedLinq=true"],
            targets.Select(build => Argument(build, "MSBUILD_EXTRA")));
        Assert.All(targets, build =>
        {
            Assert.Equal("", Argument(build, "OPTIMIZATION"));
            Assert.Equal("1.2.3-preview", Argument(build, "LINQLITE_VERSION"));
            Assert.Equal("11.0", Argument(build, "CHANNEL"));
            Assert.Equal("tests/AotSmoke", Argument(build, "PROJECT"));
        });
        Assert.All(builds, build => Assert.Equal(root, build.Folder));
        Assert.Equal(printed.Keys.Select(image => "run --rm --network none " + image),
            runs.Select(run => string.Join(' ', run)));
        Assert.Contains("candidate: id Neemle.LinqLite, version 1.2.3-preview, SHA-256 ", output.ToString());
    }

    [Theory]
    [InlineData("aot-smoke-default-on", Fast + "chosen|rowA|1|2||\nliteral|rowB|Invalid|1||another text\n")]
    [InlineData("aot-smoke-resource-keys-on", Fast + "chosen|rowA|1|2||\nliteral|rowB|Invalid|1||no elements\n")]
    public void AnotherMessageOfALiteralRowIsAccepted(string image, string text)
    {
        Pack();
        printed[image] = text;

        var (exit, error) = Smoke();

        Assert.True(exit == 0, error);
    }

    [Theory]
    [InlineData(Compact + "chosen|rowA|1|2||\nliteral|rowB|Invalid|1||NoElements\n", "line 1 differs")]
    [InlineData(Fast + "chosen|rowA|1|2||extra\nliteral|rowB|Invalid|1||NoElements\n", "line 2 differs")]
    [InlineData(Fast + "chosen|rowA|1|3||\nliteral|rowB|Invalid|1||NoElements\n", "line 2 differs")]
    [InlineData(Fast + "chosen|rowA|1|2||\nliteral|rowB|Argument|1||NoElements\n", "line 3 differs")]
    [InlineData(Fast + "chosen|rowA|1|2||\nliteral|rowB|Invalid|1|index|NoElements\n", "line 3 differs")]
    [InlineData(Fast + "chosen|rowA|1|2||\n", "line 3 differs")]
    [InlineData(Keys + "chosen|rowC|1|0||\n", "line 4 differs")]
    public void AnotherLineWithTheGeneratorOnFailsAndIsNamed(string text, string cause)
    {
        Pack();
        printed["aot-smoke-resource-keys-on"] = text;

        var (exit, error) = Smoke();

        Assert.Equal(1, exit);
        GateAssert.Names(error, "resource-keys");
        GateAssert.Names(error, cause);
    }

    [Fact]
    public void ABinaryThatPrintsNothingFails()
    {
        Pack();
        printed["aot-smoke-default-off"] = "";
        printed["aot-smoke-default-on"] = "";

        var (exit, error) = Smoke();

        Assert.Equal(1, exit);
        GateAssert.Names(error, "printed nothing");
    }

    [Theory]
    [InlineData("default", Sized, "expected the first line IsSizeOptimized=False")]
    [InlineData("compact", Default, "expected the first line IsSizeOptimized=True")]
    public void AVariantThatRunsTheOtherSystemLinqFails(string variant, string text, string cause)
    {
        Pack();
        printed[$"aot-smoke-{variant}-off"] = text;
        printed[$"aot-smoke-{variant}-on"] = text;

        var (exit, error) = Smoke();

        Assert.Equal(1, exit);
        GateAssert.Names(error, cause);
    }

    [Theory]
    [InlineData("resource-keys", Default, "UseSystemResourceKeys=true did not reach the publish")]
    [InlineData(
        "compact",
        Compact + "chosen|rowA|1|2||\nliteral|rowB|Invalid|1||no elements\n",
        "UseSizeOptimizedLinq=true did not reach the publish")]
    public void APropertyThatChangesNoRowFails(string variant, string text, string cause)
    {
        Pack();
        printed[$"aot-smoke-{variant}-off"] = text;
        printed[$"aot-smoke-{variant}-on"] = text;

        var (exit, error) = Smoke();

        Assert.Equal(1, exit);
        GateAssert.Names(error, cause);
    }

    [Fact]
    public void APublishThatFailsFailsTheCommandAndRunsNothing()
    {
        Pack();

        var (exit, error) = Smoke(build: arguments => arguments.Contains("app") ? 7 : 0);

        Assert.Equal(1, exit);
        GateAssert.Names(error, "publish of aot-smoke-default-off failed with exit code 7");
        Assert.Empty(runs);
    }

    [Fact]
    public void ABinaryThatFailsFailsTheCommand()
    {
        Pack();

        var (exit, error) = Smoke(run: new ProcessResult(134, "", "crashed"));

        Assert.Equal(1, exit);
        GateAssert.Names(error, "aot-smoke-default-off failed with exit code 134");
    }

    [Theory]
    [InlineData("0000000000000000000000000000000000000000000000000000000000000000  candidate.nupkg\n")]
    [InlineData(null)]
    public void ACandidateWithoutItsRecordedHashIsNotPublished(string? record)
    {
        var nupkg = Pack();
        File.Delete(nupkg + ".sha256");
        if (record is not null)
        {
            File.WriteAllText(nupkg + ".sha256", record);
        }

        var (exit, error) = Smoke();

        Assert.Equal(1, exit);
        GateAssert.Names(error, "does not record the SHA-256");
        Assert.Empty(builds);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void AnythingButOneNupkgFails(int count)
    {
        for (var at = 0; at < count; at++)
        {
            var nupkg = Pack("first.nupkg");
            File.Copy(nupkg, Path.Join(Artifacts, at + ".nupkg"), overwrite: true);
            if (count > 1)
            {
                File.Delete(nupkg);
            }
        }

        var (exit, error) = Smoke();

        Assert.Equal(1, exit);
        GateAssert.Names(error, "expected one nupkg");
        Assert.Empty(builds);
    }

    [Fact]
    public void NoChannelIsAUsageError()
    {
        Assert.Throws<ToolUsage>(() => new AotSmokeCommand().Execute([], root));
    }

    private static string Argument(IReadOnlyList<string> build, string name) =>
        build.Single(argument => argument.StartsWith(name + "=", StringComparison.Ordinal))[(name.Length + 1)..];

    private string Pack(string file = "candidate.nupkg")
    {
        var nupkg = Path.Join(Artifacts, file);
        File.Delete(nupkg);
        using (var archive = ZipFile.Open(nupkg, ZipArchiveMode.Create))
        {
            using var nuspec = new StreamWriter(archive.CreateEntry("Neemle.LinqLite.nuspec").Open());
            nuspec.Write("<package><metadata><id>Neemle.LinqLite</id><version>1.2.3-preview</version>"
                + "<license type=\"expression\">MIT</license></metadata></package>");
        }

        var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(nupkg)));
        File.WriteAllText(nupkg + ".sha256", hash + "  " + file + "\n");
        return nupkg;
    }

    private (int Exit, string Error) Smoke(Func<IReadOnlyList<string>, int>? build = null, ProcessResult? run = null)
    {
        var command = new AotSmokeCommand(
            call =>
            {
                if (call.Arguments[0] == "build")
                {
                    builds.Add(call);
                    return new ProcessResult(build?.Invoke(call.Arguments) ?? 0, "", "");
                }

                runs.Add([.. call.Arguments]);
                return run ?? new ProcessResult(0, printed[call.Arguments[^1]], "");
            },
            new ToolContext(output, _ => null),
            errors);
        try
        {
            return (command.Execute(["11.0.x"], root), "");
        }
        catch (ToolFailure failure)
        {
            return (1, failure.Message);
        }
    }
}
