using System.Security.Cryptography;
using LinqLite.Build;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// The patched image of a signed assembly is signed only with the key the compiler signed it with.
public sealed class StrongNameKeyTests
{
    [Fact]
    public void TheKeyThatSignedTheAssemblySignsItsPatchedImage()
    {
        using var key = new RSACryptoServiceProvider(2048);
        var compiled = Signed(key);
        var patched = (byte[])compiled.Clone();

        Assert.True(StrongName.IsSigned(compiled));
        Assert.True(StrongName.Sign(compiled, patched, Parameters(key)));
        Assert.Equal(compiled, patched);
    }

    [Fact]
    public void AnotherKeyOfTheSameLengthSignsNothing()
    {
        using var key = new RSACryptoServiceProvider(2048);
        using var other = new RSACryptoServiceProvider(2048);
        var compiled = Signed(key);
        var patched = (byte[])compiled.Clone();

        Assert.False(StrongName.Sign(compiled, patched, Parameters(other)));
        Assert.Equal(compiled, patched);
    }

    private static RSAParameters Parameters(RSACryptoServiceProvider key) =>
        SnkKey.Read(key.ExportCspBlob(true))!.Value;

    private static byte[] Signed(RSACryptoServiceProvider key)
    {
        var directory = Directory.CreateTempSubdirectory("linqlite-key-").FullName;
        try
        {
            var file = Path.Join(directory, "key.snk");
            File.WriteAllBytes(file, key.ExportCspBlob(true));
            var program = Harness.Compiled(["class Program { static void Main() { } }"]).Output;
            using var image = new MemoryStream();
            var emitted = program
                .WithOptions(program.Options.WithCryptoKeyFile(file)
                    .WithStrongNameProvider(new DesktopStrongNameProvider()))
                .Emit(image);
            Assert.True(emitted.Success, string.Join("\n", emitted.Diagnostics));
            return image.ToArray();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
