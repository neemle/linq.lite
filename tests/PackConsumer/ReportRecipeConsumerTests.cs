// The package README's recipe for the report messages, run as written against the candidate.
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class ReportRecipeConsumerTests(Candidate candidate)
{
    // One chain that is rewritten and one that stays: Reverse followed by another operator is outside the table.
    private const string Program = """
        var a = new[] { 1, 2, 3 };
        Console.WriteLine(a.Where(x => x > 1).Count());
        Console.WriteLine(a.Where(x => x > 1).Reverse().Where(x => x > 1).Count());
        """;

    private const string Section = """
        root = true

        [*.cs]
        dotnet_diagnostic.LQL0001.severity = {SEVERITY}
        dotnet_diagnostic.LQL0002.severity = {SEVERITY}
        """;

    [Fact]
    public void TheSectionOfTheReadmePrintsBothMessagesAsWarnings()
    {
        using var consumer = Written("warning", "<TreatWarningsAsErrors>false</TreatWarningsAsErrors>");

        var log = consumer.Dotnet(
            "build", Consumer.App, "-nodeReuse:false", "-tl:off", "-p:UseSharedCompilation=false");

        Assert.Contains("warning LQL0001", log, StringComparison.Ordinal);
        Assert.Contains("warning LQL0002", log, StringComparison.Ordinal);
    }

    [Fact]
    public void WithWarningsAsErrorsSuggestionBuildsCleanAndTheErrorLogHoldsBothMessages()
    {
        using var consumer = Written("suggestion", "<ErrorLog>report.sarif</ErrorLog>");

        consumer.Build(Consumer.App);

        var log = File.ReadAllText(Path.Join(consumer.Root, "app", "report.sarif"));
        Assert.Contains("LQL0001", log, StringComparison.Ordinal);
        Assert.Contains("LQL0002", log, StringComparison.Ordinal);
    }

    private Consumer Written(string severity, string properties)
    {
        var consumer = new Consumer(candidate);
        consumer.WriteApp(Program, properties);
        consumer.Write(".editorconfig", Section.Replace("{SEVERITY}", severity, StringComparison.Ordinal));
        return consumer;
    }
}
