// A strong-name signed consumer whose patched image is signed again with its key (LINQ-522).
using System.Reflection.PortableExecutable;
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
        <Target Name="KeepUnpatched" AfterTargets="CoreCompile" BeforeTargets="LinqLiteRewriteQueries">
          <Copy SourceFiles="@(IntermediateAssembly)" DestinationFiles="$(MSBuildProjectDirectory)/unpatched.bin" />
        </Target>
        """;

    [Fact]
    public void ASignedConsumerIsPatchedAndItsSignatureVerifiesAsTheUnpatchedOneDoes()
    {
        using var key = new RSACryptoServiceProvider(2048);
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict + Signed);
        File.WriteAllBytes(Path.Join(consumer.Root, "app", "key.snk"), key.ExportCspBlob(true));
        var project = Path.Join(consumer.Root, Consumer.App);
        File.WriteAllText(project, File.ReadAllText(project).Replace("</Project>", Keep + "\n</Project>"));

        consumer.Build(Consumer.App);
        var patched = File.ReadAllBytes(Directory
            .EnumerateFiles(consumer.Folder(Consumer.App, "bin"), "App.dll", SearchOption.AllDirectories).Single());
        var unpatched = File.ReadAllBytes(Path.Join(consumer.Root, "app", "unpatched.bin"));

        Assert.Equal("zero True True", QueryProgram.Zero(consumer.Run(Consumer.App)));
        Assert.True(Verifies(unpatched, key), "the control: the signature of the compiler");
        Assert.True(Verifies(patched, key), "the signature of the patched image");
        Assert.NotEqual(unpatched, patched);
    }

    [Fact]
    public void AConsumerSignedByASourceAttributeIsPatchedAndSignedAgain()
    {
        using var key = new RSACryptoServiceProvider(2048);
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, QueryProgram.Strict + "<NoWarn>$(NoWarn);CS1699</NoWarn>");
        File.WriteAllBytes(Path.Join(consumer.Root, "app", "key.snk"), key.ExportCspBlob(true));
        consumer.Write("app/Signing.cs", "[assembly: System.Reflection.AssemblyKeyFile(\"key.snk\")]");

        consumer.Build(Consumer.App);
        var patched = File.ReadAllBytes(Directory
            .EnumerateFiles(consumer.Folder(Consumer.App, "bin"), "App.dll", SearchOption.AllDirectories).Single());

        Assert.Equal("zero True True", QueryProgram.Zero(consumer.Run(Consumer.App)));
        Assert.True(Verifies(patched, key), "the signature of the patched image");
    }

    // The compiler of the SDK reads no .pfx, so the switch is read from the evaluation and nothing is built.
    [Theory]
    [InlineData("key.snk", "true")]
    [InlineData("key.pfx", "false")]
    [InlineData("key.P12", "false")]
    public void TheSwitchIsOnOnlyForAKeyFileTheStepCanRead(string file, string expected)
    {
        using var consumer = new Consumer(candidate);
        QueryProgram.Write(consumer, "<SignAssembly>true</SignAssembly>"
            + "<AssemblyOriginatorKeyFile>" + file + "</AssemblyOriginatorKeyFile>");
        consumer.Write("app/" + file, "not read by an evaluation");
        consumer.Dotnet("restore", Consumer.App);

        var value = consumer.Dotnet("msbuild", Consumer.App, "-getProperty:LinqLiteQueryRewrite", "-nodeReuse:false");

        Assert.Equal(expected, value.Trim());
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

    private static bool Verifies(byte[] image, RSACryptoServiceProvider key)
    {
        var headers = new PEHeaders(new MemoryStream(image));
        Assert.True(headers.TryGetDirectoryOffset(headers.CorHeader!.StrongNameSignatureDirectory, out var start));
        var signature = image.Skip(start).Take(headers.CorHeader.StrongNameSignatureDirectory.Size).Reverse()
            .ToArray();
        return key.VerifyHash(StrongName.Hash(image), signature, HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1);
    }
}
