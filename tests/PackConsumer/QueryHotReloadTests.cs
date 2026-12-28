// A hot-reload session of dotnet watch over a patched image, with the run without the step as its control (LINQ-524).
using System.Collections.Concurrent;
using System.Diagnostics;
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class QueryHotReloadTests(Candidate candidate)
{
    private const string Program = """
        while (true)
        {
            System.Console.WriteLine("seen " + Queries.Count(new[] { 1, 2, 3, 4, 5 }) + " " + Other.Value());
            System.Threading.Thread.Sleep(200);
        }
        """;

    private const string Queries = """
        using System.Linq;

        public static class Queries
        {
            public static int Count(int[] a) => (from x in a where x > 2 select x).Count();
        }
        """;

    // Only the first copy: a later, up-to-date build runs the target again over the image already patched.
    private const string KeepFirst = """
        <Target Name="KeepUnpatched" AfterTargets="CoreCompile" BeforeTargets="LinqLiteRewriteQueries"
                Condition="!Exists('$(MSBuildProjectDirectory)/unpatched.bin')">
          <Copy SourceFiles="@(IntermediateAssembly)" DestinationFiles="$(MSBuildProjectDirectory)/unpatched.bin" />
        </Target>
        """;

    private const string Other = """
        public static class Other
        {
            public static int Value() => 7;
        }
        """;

    // The program prints before the session has read the sources; an edit made in between is no change to the session.
    private const string Ready = "Waiting for changes";

    // A build that also writes the generated files names file-local types by another path than the session does, and
    // the compiler then ends the session with an exception, over [GeneratedRegex] and without this package too.
    private const string NoFiles = "<EmitCompilerGeneratedFiles>false</EmitCompilerGeneratedFiles>";

    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(3);

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    public void AnEditIsAppliedToTheRunningProgramInsideAndOutsideTheQueryMethod(string rewrite)
    {
        using var consumer = new Consumer(candidate);
        consumer.WriteApp(Program, "<LinqLiteQueryRewrite>" + rewrite + "</LinqLiteQueryRewrite>" + NoFiles);
        consumer.Write("app/Queries.cs", Queries);
        consumer.Write("app/Other.cs", Other);
        var project = Path.Join(consumer.Root, Consumer.App);
        File.WriteAllText(project, File.ReadAllText(project).Replace("</Project>", KeepFirst + "\n</Project>"));
        consumer.Dotnet("restore", Consumer.App);
        var log = new ConcurrentQueue<string>();
        using var watch = Watch(consumer, log);
        try
        {
            Await(log, "seen 3 7");
            Await(log, Ready);
            if (rewrite == "true")
            {
                AssertRunsAPatchedImage(consumer);
            }

            consumer.Write("app/Other.cs", Other.Replace("=> 7", "=> 8"));
            Await(log, "seen 3 8");
            consumer.Write("app/Queries.cs", Queries.Replace("x > 2", "x > 1"));
            Await(log, "seen 4 8");
            Assert.DoesNotContain(log, line => line.Contains("Restarting", StringComparison.OrdinalIgnoreCase)
                || line.Contains("rude edit", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            watch.Kill(entireProcessTree: true);
        }
    }

    // The session is a session over a patched image only if the step changed the image the compiler wrote.
    private static void AssertRunsAPatchedImage(Consumer consumer)
    {
        var running = Directory
            .EnumerateFiles(consumer.Folder(Consumer.App, "bin"), "App.dll", SearchOption.AllDirectories).Single();
        var compiled = Path.Join(consumer.Root, "app", "unpatched.bin");
        Assert.NotEqual(File.ReadAllBytes(compiled), File.ReadAllBytes(running));
    }

    private Process Watch(Consumer consumer, ConcurrentQueue<string> log)
    {
        var start = ChildProcess.Dotnet(consumer.Root,
            ["watch", "--non-interactive", "--project", Consumer.App, "run"]);
        start.Environment["NUGET_PACKAGES"] = candidate.Packages;
        start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, data) => log.Enqueue(data.Data ?? string.Empty);
        process.ErrorDataReceived += (_, data) => log.Enqueue(data.Data ?? string.Empty);
        Assert.True(process.Start());
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private static void Await(ConcurrentQueue<string> log, string expected)
    {
        var clock = Stopwatch.StartNew();
        while (!log.Any(line => line.EndsWith(expected, StringComparison.Ordinal)))
        {
            Assert.True(clock.Elapsed < Patience, "no line '" + expected + "' in\n" + string.Join('\n', log));
            Thread.Sleep(200);
        }
    }
}
