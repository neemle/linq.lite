using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record Shape(
    RootKind Root,
    IReadOnlyList<OperatorKind> Operators,
    TerminalKind Terminal,
    IReadOnlyList<Domain>? Path = null,
    Shape? Inner = null,
    Outside? Outside = null,
    IReadOnlyList<RootKind>? Operands = null)
{
    public IReadOnlyList<string>? Calls { get; init; }

    public SpelledKind? Kind { get; init; }

    // The names the report gives: an index overload is written as its method. Text keeps the forms apart.
    public IReadOnlyList<string> Links =>
        Names(TerminalForms.Method(Terminal), (op, _) => OperatorTraits.Method(op));

    public string Text => string.Join('.', Names(Terminal.ToString(), Operand));

    public string ReportText => string.Join('.', Links);

    public string Label => Text + Variant + (Inner is null ? string.Empty : " around " + Inner.Text)
        + (Kind is null ? string.Empty : " by " + Kind.Name);

    public string Key => Root + ":" + Label;

    public string IdText => PathText("-", ".") + Text + (Inner is null ? string.Empty : ".around." + Inner.Text);

    public Domain At(int position) => Path?[position] ?? Domain.Int;

    public RootKind OperandAt(int link) => Operands![Operators.Take(link).Count(op => op == OperatorKind.Concat)];

    public IEnumerable<Shape> OverOperands()
    {
        IEnumerable<RootKind[]> choices = [[]];
        foreach (var _ in Operators.Where(op => op == OperatorKind.Concat))
        {
            choices = choices.SelectMany(chosen => CorpusRoots.All
                .Select<RootKind, RootKind[]>(kind => [.. chosen, kind])).ToList();
        }

        return choices.Select(chosen => chosen.Length == 0 ? this : this with { Operands = chosen });
    }

    public IEnumerable<Shape> Alternating()
    {
        var operands = Operators.Count(op => op == OperatorKind.Concat);
        var kinds = CorpusRoots.All;
        return operands == 0
            ? [this]
            : kinds.Select((_, first) => this with
            {
                Operands = [.. Enumerable.Range(first, operands).Select(at => kinds[at % kinds.Count])],
            });
    }

    public string LinkName(int index) =>
        index < Operators.Count ? OperatorTraits.Method(Operators[index]) : TerminalForms.Method(Terminal);

    public IEnumerable<Site> Sites => Inner is null ? Own : [.. Own, .. Inner.Sites];

    public FoldResult Fold => UnitTable.Fold(Root, Operators, Terminal);

    public bool Accepted => Outside is null && (Fold.Accepted || TakenBare);

    private bool TakenBare => Operators.Count == 0 && Root is RootKind.Array or RootKind.List
        && TerminalForms.Method(Terminal) is "ToHashSet" or "ToDictionary" or "SequenceEqual";

    private string Variant => Path is null ? string.Empty : " of " + PathText(">", string.Empty);

    private IEnumerable<Site> Own => Outside switch
    {
        null => [Plain()],
        _ =>
        [
            Refused(string.Join('.', Links.Take(Outside.At + 1)), nameof(OutsideLink.Cast)),
            new Site(
                Root,
                string.Join('.', Links.Skip(Outside.At + 1)),
                0,
                RefusalReason.RootTypeNotSupported,
                string.Empty),
        ],
    };

    private Site Plain() => new(
        Root,
        ReportText,
        Operators.Count,
        TakenBare ? null : Fold.Refusal,
        TakenBare || Fold.Accepted ? string.Empty : LinkName(Fold.FailingLink))
    {
        Generated = Operands?.Count(RootTraits.Generated) ?? 0,
    };

    private Site Refused(string text, string link) =>
        new(Root, text, Operators.Count, RefusalReason.LinkOutsideUnitTable, link);

    private IReadOnlyList<string> Names(string terminal, Func<OperatorKind, int, string> name)
    {
        var names = Operators.Select(name).ToList();
        if (Outside is not null)
        {
            names.Insert(Outside.At, nameof(OutsideLink.Cast));
        }

        return [.. names, terminal];
    }

    private string Operand(OperatorKind op, int link) =>
        op == OperatorKind.Concat ? op.ToString() + OperandAt(link) : op.ToString();

    private string PathText(string separator, string suffix) =>
        Path is null ? string.Empty : string.Join(separator, Path.Select(domain => domain.Name)) + suffix;
}
