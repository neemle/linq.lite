// A strong-name signed consumer keeps the image of the compiler and is warned; public and delay signing do not.
using System.Security.Cryptography;
using LinqLite.Build;
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class QuerySignedConsumerTests(Candidate candidate)
{
    private const string Signed = "<SignAssembly>true</SignAssembly>"
        + "<AssemblyOriginatorKeyFile>key.snk</AssemblyOriginatorKeyFile>";

    private const string Keep = """
        <Target Name="KeepCompiled" AfterTargets="CoreCompile" BeforeTargets="LinqLiteRewriteQueries">
          <Copy SourceFiles="@(IntermediateAssembly)" DestinationFiles="$(MSBuildProjectDirectory)/compiled.bin" />
        </Target>
        """;

    private const string Warned = "<WarningsNotAsErrors>$(WarningsNotAsErrors);LQL0103</WarningsNotAsErrors>";

    [Theory]
    [InlineData(Signed, "")]
    [InlineData("<NoWarn>$(NoWarn);CS1699</NoWarn>", "[assembly: System.Reflection.AssemblyKeyFile(\"key.snk\")]")]
    public void ASignedConsumerIsWarnedAndKeepsTheImageOfTheCompiler(string signing, string attribute)
    {
        using var key = new RSACryptoServiceProvider(2048);
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, signing + Warned);
        File.WriteAllBytes(Path.Join(consumer.Root, "app", "key.snk"), key.ExportCspBlob(true));
        consumer.Write("app/Signing.cs", attribute);
        var project = Path.Join(consumer.Root, Consumer.App);
        File.WriteAllText(project, File.ReadAllText(project).Replace("</Project>", Keep + "\n</Project>"));

        var log = consumer.Dotnet("build", Consumer.App, "-nodeReuse:false", "-tl:off",
            "-p:UseSharedCompilation=false");

        Assert.Contains("warning LQL0103", log, StringComparison.Ordinal);
        var built = File.ReadAllBytes(Directory
            .EnumerateFiles(consumer.Folder(Consumer.App, "bin"), "App.dll", SearchOption.AllDirectories).Single());
        Assert.True(StrongName.IsSigned(built));
        Assert.Equal(File.ReadAllBytes(Path.Join(consumer.Root, "app", "compiled.bin")), built);
        Assert.Equal("zero False False", QueryProgram.Zero(consumer.Run(Consumer.App)));
    }

    [Fact]
    public void UnderTheStrictModeASignedConsumerWithAQueryFailsTheBuild()
    {
        using var key = new RSACryptoServiceProvider(2048);
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict + Signed);
        File.WriteAllBytes(Path.Join(consumer.Root, "app", "key.snk"), key.ExportCspBlob(true));
        var start = ChildProcess.Dotnet(consumer.Root, ["build", Consumer.App, "-nodeReuse:false",
            "-p:UseSharedCompilation=false"]);
        start.Environment["NUGET_PACKAGES"] = candidate.Packages;
        start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";

        var result = ChildProcess.Run(start, TimeSpan.FromMinutes(10));

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("error LQL0103", result.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("<PublicSign>true</PublicSign>")]
    [InlineData("<DelaySign>true</DelaySign>")]
    public void APublicOrDelaySignedConsumerIsPatchedAndItsSignatureAreaStaysEmpty(string signing)
    {
        using var key = new RSACryptoServiceProvider(2048);
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict + Signed + signing);
        File.WriteAllBytes(Path.Join(consumer.Root, "app", "key.snk"), key.ExportCspBlob(false));

        consumer.Build(Consumer.App);
        var image = File.ReadAllBytes(Directory
            .EnumerateFiles(consumer.Folder(Consumer.App, "bin"), "App.dll", SearchOption.AllDirectories).Single());

        Assert.False(StrongName.IsSigned(image));
        Assert.Equal("zero True True", QueryProgram.Zero(consumer.Run(Consumer.App)));
    }
}
