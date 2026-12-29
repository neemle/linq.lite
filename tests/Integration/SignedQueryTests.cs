// A fully strong-name signed assembly gets no query rewrite: the package never reads a private key (LINQ-522).
using System.Security.Cryptography;
using LinqLite.Build;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SignedQueryTests
{
    private const string KeyFile = "[assembly: System.Reflection.AssemblyKeyFile(\"key.snk\")]\n";

    private const string NoKeyFile = "[assembly: System.Reflection.AssemblyKeyFile(\"\")]\n";

    private const string Held = "[assembly: System.Reflection.AssemblyKeyName(\"held\")]\n";

    private const string Delayed = "[assembly: System.Reflection.AssemblyDelaySign(true)]\n";

    private const string Query = "(from x in a where x > 1 select x).Count()";

    private const string Method = "a.Where(x => x > 1).Count()";

    [Theory]
    [InlineData("", false)]
    [InlineData(KeyFile, true)]
    [InlineData(Held, true)]
    [InlineData(NoKeyFile, false)]
    [InlineData(KeyFile + Delayed, false)]
    public void AFullySignedAssemblyTakesNoQueryAndIsToldSoOnce(string signing, bool left)
    {
        var run = Harness.Report(Program(signing, Query + " + " + Query), Properties());

        var warnings = Warnings(run);
        Assert.Equal(left ? 1 : 0, warnings.Count);
        Assert.All(warnings, warning => Assert.Equal(DiagnosticSeverity.Warning, warning.DefaultSeverity));
        Assert.Equal(!left, run.Result.GeneratedSources
            .Any(text => text.Contains("QuerySite", StringComparison.Ordinal)));
    }

    [Fact]
    public void UnderTheStrictModeTheQueryLeftInASignedAssemblyIsAnError()
    {
        var properties = Properties();
        properties["LinqLiteQueryRewriteStrict"] = "true";

        var warning = Assert.Single(Warnings(Harness.Report(Program(KeyFile, Query), properties)));

        Assert.Equal(DiagnosticSeverity.Error, warning.DefaultSeverity);
    }

    [Theory]
    [InlineData(Method, "true")]
    [InlineData(Query, "false")]
    public void ASignedAssemblyWithoutAQueryForTheStepIsNotWarned(string expression, string rewrite)
    {
        var properties = Properties();
        properties["LinqLiteQueryRewrite"] = rewrite;

        Assert.Empty(Warnings(Harness.Report(Program(KeyFile, expression), properties)));
    }

    [Theory]
    [InlineData("key.snk", null, false, null, "", true)]
    [InlineData(null, "held", false, null, "", true)]
    [InlineData(null, null, false, null, "", false)]
    [InlineData("key.snk", null, true, null, "", false)]
    [InlineData("key.snk", null, false, true, "", false)]
    [InlineData("key.snk", null, false, false, Delayed, true)]
    public void TheCompilerOptionsAndAttributesSayWhetherTheSigningIsFull(
        string? file, string? container, bool publicSign, bool? delaySign, string attributes, bool full)
    {
        var compiled = (CSharpCompilation)Harness
            .Compiled([attributes + "class Program { static void Main() { } }"]).Output;
        var options = compiled.Options.WithCryptoKeyFile(file).WithCryptoKeyContainer(container)
            .WithPublicSign(publicSign).WithDelaySign(delaySign);

        Assert.Equal(full, FullSigning.Of(compiled.WithOptions(options)));
    }

    [Fact]
    public void ThePatchLeavesASignedImageAndNamesTheSigningForEveryChain()
    {
        var (image, symbols) = Emitted(signed: true);

        var result = CallPatcher.Patch(image, symbols);

        Assert.False(result.Changed);
        Assert.Equal(image, result.Image);
        Assert.Equal(CallPatcher.SignedReason, Assert.Single(result.Chains).Reason);
    }

    [Theory]
    [InlineData(true, "false", 0, "warning LQL0103")]
    [InlineData(true, "true", 1, "error LQL0101")]
    [InlineData(false, "false", 0, "Build succeeded")]
    public void TheTaskWritesNoSignedImageAndSaysSo(bool signed, string strict, int exit, string said)
    {
        var (image, symbols) = Emitted(signed);
        var folder = Directory.CreateTempSubdirectory("linqlite-task-").FullName;
        try
        {
            var assembly = Path.Join(folder, "App.dll");
            File.WriteAllBytes(assembly, image);
            File.WriteAllBytes(Path.Join(folder, "App.pdb"), symbols!);
            File.WriteAllText(Path.Join(folder, "step.proj"), Project(strict));
            var start = ChildProcess.Dotnet(folder,
                ["msbuild", "step.proj", "-nodeReuse:false", "-tl:off", "-clp:Summary"]);
            start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";

            var result = ChildProcess.Run(start, TimeSpan.FromMinutes(5));

            Assert.True(result.ExitCode == exit, result.Text);
            Assert.Contains(said, result.Text, StringComparison.Ordinal);
            Assert.Equal(signed, image.SequenceEqual(File.ReadAllBytes(assembly)));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string Project(string strict) => $"""
        <Project DefaultTargets="Step">
          <UsingTask TaskName="LinqLite.Build.QueryRewriteTask"
                     AssemblyFile="{typeof(CallPatcher).Assembly.Location}" />
          <Target Name="Step">
            <LinqLite.Build.QueryRewriteTask Assembly="$(MSBuildProjectDirectory)/App.dll"
                Symbols="$(MSBuildProjectDirectory)/App.pdb" Strict="{strict}" />
          </Target>
        </Project>
        """;

    private static (byte[] Image, byte[]? Symbols) Emitted(bool signed)
    {
        const string program = """
            using System.Linq;
            public static class Program
            {
                public static int Run(int[] a) => (from x in a where x > 1 select x).Sum();
            }
            """;
        if (!signed)
        {
            return QuerySites.Emit(program);
        }

        using var key = new RSACryptoServiceProvider(2048);
        var folder = Directory.CreateTempSubdirectory("linqlite-key-").FullName;
        try
        {
            var file = Path.Join(folder, "key.snk");
            File.WriteAllBytes(file, key.ExportCspBlob(true));
            var emitted = QuerySites.Emit(program, keyFile: file);
            Assert.True(StrongName.IsSigned(emitted.Image));
            return emitted;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static List<Diagnostic> Warnings(ReportRun run) =>
        [.. run.Report.Where(diagnostic => diagnostic.Id == ReportDescriptors.SignedQueryId)];

    private static Dictionary<string, string> Properties() => new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["LinqLiteQueryRewrite"] = "true",
    };

    private static string Program(string signing, string expression) => "using System.Linq;\n" + signing + $$"""
        public static class Program
        {
            public static void Main()
            {
                int[] a = { 1, 2, 3 };
                System.Console.WriteLine({{expression}});
            }
        }
        """;
}
