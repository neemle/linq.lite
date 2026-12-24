using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// How an exception leaves a chain: the lambda that throws or is null (a stage by its position, the terminal's as
// below), the null source, the empty source, or a source of which no element is kept.
internal sealed record DirectSiteOutcome(
    string Name,
    int Throws = DirectSiteOutcome.Nothing,
    int Null = DirectSiteOutcome.Nothing,
    bool Empty = false,
    bool NoneKept = false)
{
    public const int Nothing = -2;

    public const int Source = -1;

    public const int Terminal = 10;

    public const int Selector = 11;

    public static IEnumerable<DirectSiteOutcome> Of(TerminalKind kind)
    {
        var form = TerminalForms.Argument(kind);
        var selected = form == TerminalArgumentForm.SelectedFold;
        var raises = TerminalForms.ReturnsElement(kind)
            && !TerminalForms.Method(kind).EndsWith("OrDefault", StringComparison.Ordinal);
        List<DirectSiteOutcome> outcomes =
        [
            new("null source", Null: Source),
            new("null stage lambda", Null: 0),
            new("stage throws", Throws: 0),
            .. Lambda(form, Terminal),
            .. selected ? Lambda(form, Selector) : [],
        ];
        if (selected)
        {
            outcomes.Add(new("selector throws over empty", Throws: Selector, Empty: true));
        }

        if (raises)
        {
            outcomes.Add(new("raises over empty", Empty: true));
            outcomes.Add(new("raises none kept", NoneKept: true));
        }

        return outcomes;
    }

    private static IEnumerable<DirectSiteOutcome> Lambda(TerminalArgumentForm form, int lambda)
    {
        var name = lambda == Selector ? "selector" : form == TerminalArgumentForm.Predicate ? "predicate" : "func";
        yield return new(name + " throws", Throws: lambda);
        yield return new("null " + name, Null: lambda);
        yield return new("null " + name + " over empty", Null: lambda, Empty: true);
    }
}
