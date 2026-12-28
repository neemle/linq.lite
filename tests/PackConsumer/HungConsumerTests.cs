using System.Diagnostics;
using System.Globalization;
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class HungConsumerTests(Candidate candidate)
{
    private const string NeverEnds = """
        using System.Diagnostics;

        if (args.Length == 0)
        {
            var child = Process.Start(Environment.ProcessPath!, [Environment.GetCommandLineArgs()[0], "child"]);
            Console.WriteLine("child=" + child.Id);
        }

        Thread.Sleep(Timeout.Infinite);
        """;

    [Fact]
    public void AProgramThatNeverEndsIsKilledWithItsChildAndFailsTheCase()
    {
        using var consumer = new Consumer(candidate);
        consumer.WriteApp(NeverEnds);
        consumer.Build(Consumer.App);
        var dll = Directory.EnumerateFiles(consumer.Folder(Consumer.App, "bin"), "App.dll",
            SearchOption.AllDirectories).Single();

        // Not a speed check: the program never ends, the limit only has to outlast two runtime starts.
        var failure = Assert.Throws<TimeoutException>(() =>
            ChildProcess.Run(ChildProcess.Dotnet(consumer.Root, [dll]), TimeSpan.FromSeconds(30)));

        var line = failure.Message.Split('\n').Single(text => text.StartsWith("child=", StringComparison.Ordinal));
        AssertEnds(int.Parse(line["child=".Length..].Trim(), CultureInfo.InvariantCulture));
    }

    private static void AssertEnds(int id)
    {
        try
        {
            using var child = Process.GetProcessById(id);
            Assert.True(child.WaitForExit(TimeSpan.FromSeconds(30)), "the child process is still running");
        }
        catch (ArgumentException)
        {
            // No process with this id: it is gone already.
        }
    }
}
