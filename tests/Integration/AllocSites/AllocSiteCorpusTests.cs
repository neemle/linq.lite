using System.Runtime.InteropServices;
using LinqLite.Emit;
using LinqLite.Oracle;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AllocSiteCorpusTests
{
    private const string ReportVariable = "LINQLITE_ALLOC_SITES_OUT";

    private const string ResultList = "System.Collections.Generic.List`1";

    [Fact]
    public async Task The_allocation_sites_of_generated_code_are_reported_for_every_shape()
    {
        var corpus = AllocCorpusWriter.Write();
        var scans = await Task.WhenAll(Task.Run(() => Scan(corpus)), Task.Run(() => Scan(corpus)));
        var (model, valueTypes) = scans[0];
        var report = Render(model);
        if (Environment.GetEnvironmentVariable(ReportVariable) is { Length: > 0 } path)
        {
            await File.WriteAllTextAsync(path, report, TestContext.Current.CancellationToken);
        }

        Assert.Multiple(
            () => Assert.Equal(report, Render(scans[1].Model)),
            () => Assert.All(model.Groups, Creates_its_chain_behind_a_null_test),
            () => Assert.All(
                model.Groups.Where(group => group.Group.Terminal == TerminalKind.ToList),
                Creates_the_result_list),
            () => Assert.Empty(Structs(model, valueTypes)),
            () => Assert.Empty(Unnamed(model)));
    }

    private static void Creates_its_chain_behind_a_null_test(ScanGroup group) =>
        Assert.True(
            group.Sites.Any(site => site.Site.Kind == SiteKind.Creation
                && site.Site.Category == TypeCategory.Generated
                && site.Flags.Guard.Kind == GuardKind.NullTest),
            "no chain object behind a null test: " + group.Group);

    private static void Creates_the_result_list(ScanGroup group) =>
        Assert.True(
            group.Sites.Any(site => site.Site.Kind == SiteKind.Creation && site.Site.Subject == ResultList),
            "no result list: " + group.Group);

    private static IEnumerable<string> Structs(ScanModel model, IReadOnlySet<string> valueTypes) =>
        model.Groups.SelectMany(group => group.Sites)
            .Where(site => site.Site.Kind == SiteKind.Creation && valueTypes.Contains(site.Site.Subject))
            .Select(site => site.Site.Subject);

    private static IEnumerable<string> Unnamed(ScanModel model)
    {
        var scanned = model.Groups
            .Select(group => Named(group.Group.Terminal, group.Group.Root, group.Group.Layout, group.Group.Chain))
            .ToHashSet();
        var missed = model.NotCovered.Select(line => line.Subject).ToHashSet();
        var wanted =
            from shape in ChainWalk.TableShapes()
            from layout in Enum.GetValues<CorpusLayout>()
            select Named(shape.Terminal, shape.Root, layout, shape.Text);
        var combinations =
            from terminal in Enum.GetValues<TerminalKind>()
            from root in Enum.GetValues<RootKind>()
            from layout in Enum.GetValues<CorpusLayout>()
            let subject = AllocCorpusWriter.Subject(terminal, root, layout)
            where !missed.Contains(subject)
                && !scanned.Any(name => name.StartsWith(subject + " ", StringComparison.Ordinal))
            select subject;
        return wanted.Where(name => !scanned.Contains(name) && !missed.Contains(name)).Concat(combinations);
    }

    private static string Named(TerminalKind terminal, RootKind root, CorpusLayout layout, string chain) =>
        AllocCorpusWriter.Subject(terminal, root, layout) + " " + chain;

    private static (ScanModel Model, IReadOnlySet<string> ValueTypes) Scan(AllocCorpus corpus)
    {
        var result = Harness.Image([corpus.Source]);
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        var facts = new CompilationTypeFacts(result.Output);
        var model = AllocationScanner.Scan(result.Bytes, facts, Emitter.GeneratedNamespace, corpus);
        using var image = new IlImage(result.Bytes);
        var analysis = new ImageAnalysis(image, facts, Emitter.GeneratedNamespace);
        var values = image.Types.Values
            .Where(type => type.Base == "System.ValueType")
            .Select(type => analysis.Readable(type.Name))
            .Concat(["System.Int32", "System.Span`1", "System.ReadOnlySpan`1", "System.Nullable`1"])
            .ToHashSet();
        return (model, values);
    }

    private static string Render(ScanModel model) => ReportRenderer.Render(
        model,
        new ReportHeader(
            RuntimeInformation.FrameworkDescription,
            "Microsoft.CodeAnalysis.CSharp " + typeof(CSharpCompilation).Assembly.GetName().Version
            + " (the package this test references, not the compiler of the SDK)"));
}
