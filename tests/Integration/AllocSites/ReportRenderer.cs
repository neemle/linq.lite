using System.Globalization;
using System.Text;

namespace LinqLite.Integration;

public static class ReportRenderer
{
    private static readonly string[] Limits =
    [
        "Report only: nothing here passes or fails a build. An entry name labels a line; it approves nothing.",
        "A static scan shows where the optimized IL can allocate. It does not prove bytes, a comparison with "
        + "System.Linq, that a slot is refilled,",
        "or allocations with no IL site (type loading, pool misses and growth, a box behind a constrained call, "
        + "NativeAOT code generation).",
        "Guard reading is wider than Architecture Decision D6: the tested value is traced through dup, isinst and "
        + "locals (the definitions",
        "that reach the test, null ones apart, must agree), and Interlocked.Exchange of a slot with null counts as a "
        + "load from that slot.",
        "A guard says on which outcome of its null test the site runs.",
    ];

    public static string Render(ScanModel model, ReportHeader header)
    {
        var text = new StringBuilder("Allocation-site report\n");
        Line(text, "runtime: " + header.Runtime);
        Line(text, "compiler: " + header.Compiler);
        foreach (var limit in Limits)
        {
            Line(text, limit);
        }

        Kinds(text, model);
        Groups(text, model);
        Section(text, "Unknown callees", model.Unknown);
        var missed = model.NotCovered.Select(missed => missed.Subject + ": " + missed.Reason);
        Section(text, "Not covered", missed.Order(StringComparer.Ordinal));
        return text.ToString();
    }

    public static string Summary(FoundSite site)
    {
        var subject = site.Site.Category == TypeCategory.Generated ? string.Empty : " " + site.Site.Subject;
        return Kind(site.Site) + subject + " | " + site.Flags.Guard.Text + " | " + Flags(site.Flags) + " | "
            + site.Entry;
    }

    private static void Kinds(StringBuilder text, ScanModel model)
    {
        var kinds = model.Groups
            .SelectMany(group => group.Sites.Select(site => (group.Group.Method, Key: Summary(site))))
            .GroupBy(pair => pair.Key, pair => pair.Method)
            .OrderBy(kind => kind.Key, StringComparer.Ordinal);
        Line(text, string.Empty);
        Line(text, "== Kinds: site | guard | flags | entry | groups that show it | sites");
        foreach (var kind in kinds)
        {
            Line(text, kind.Key + " | " + Number(kind.Distinct().Count()) + " | " + Number(kind.Count()));
        }
    }

    private static void Groups(StringBuilder text, ScanModel model)
    {
        var groups = model.Groups.Select(group => (Title: Title(group.Group), group.Sites))
            .OrderBy(group => group.Title, StringComparer.Ordinal);
        Line(text, string.Empty);
        Line(text, "== Groups: site | containing method | guard | flags | call path | entry");
        foreach (var (title, sites) in groups)
        {
            Line(text, "-- " + title);
            foreach (var site in sites)
            {
                var subject = Kind(site.Site) + " " + site.Site.Subject;
                Line(text, "  " + string.Join(
                    " | ", subject, site.Method, site.Flags.Guard.Text, Flags(site.Flags), site.Path, site.Entry));
            }
        }
    }

    private static string Title(CorpusGroup group) =>
        AllocCorpusWriter.Subject(group.Terminal, group.Root, group.Layout) + ": " + group.Chain;

    private static string Kind(LocalSite site) => site.Category == TypeCategory.None
        ? site.Kind.ToString()
        : site.Kind + " (" + site.Category + ")";

    private static string Flags(BlockFlags flags) =>
        (flags.InLoop ? "in loop" : "not in loop") + ", " + (flags.ThrowOnly ? "throw only" : "may return");

    private static void Section(StringBuilder text, string title, IEnumerable<string> lines)
    {
        Line(text, string.Empty);
        Line(text, "== " + title);
        foreach (var line in lines)
        {
            Line(text, line);
        }
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static void Line(StringBuilder text, string line) => text.Append(line).Append('\n');
}
