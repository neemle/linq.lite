using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record Shape(
    RootKind Root,
    IReadOnlyList<OperatorKind> Operators,
    TerminalKind Terminal,
    IReadOnlyList<Domain>? Path = null,
    Shape? Inner = null,
    Outside? Outside = null)
{
    public IReadOnlyList<string> Links => Names(TerminalForms.Method(Terminal));

    public string Text => string.Join('.', Names(Terminal.ToString()));

    public string ReportText => string.Join('.', Links);

    public string Label => Text + Variant + (Inner is null ? string.Empty : " around " + Inner.Text);

    public string Key => Root + ":" + Label;

    public string IdText => PathText("-", ".") + Text + (Inner is null ? string.Empty : ".around." + Inner.Text);

    public Domain At(int position) => Path?[position] ?? Domain.Int;

    public string LinkName(int index) =>
        index < Operators.Count ? Operators[index].ToString() : TerminalForms.Method(Terminal);

    public IEnumerable<Site> Sites => Inner is null ? Own : [.. Own, .. Inner.Sites];

    public FoldResult Fold => UnitTable.Fold(Root, Operators, Terminal);

    public bool Accepted => Outside is null && Fold.Accepted;

    private string Variant => Path is null ? string.Empty : " of " + PathText(">", string.Empty);

    private IEnumerable<Site> Own => Outside switch
    {
        null => [Plain()],
        { Link: OutsideLink.ToArray } => [Refused(Text, nameof(OutsideLink.ToArray))],
        _ =>
        [
            Refused(string.Join('.', Links.Take(Outside.At + 1)), nameof(OutsideLink.Distinct)),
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
        Fold.Refusal,
        Fold.Accepted ? string.Empty : LinkName(Fold.FailingLink));

    private Site Refused(string text, string link) =>
        new(Root, text, Operators.Count, RefusalReason.LinkOutsideUnitTable, link);

    private IReadOnlyList<string> Names(string terminal) => Outside switch
    {
        null => [.. Operators.Select(op => op.ToString()), terminal],
        { Link: OutsideLink.ToArray } => [.. Operators.Select(op => op.ToString()), nameof(OutsideLink.ToArray)],
        _ =>
        [
            .. Operators.Take(Outside.At).Select(op => op.ToString()),
            nameof(OutsideLink.Distinct),
            .. Operators.Skip(Outside.At).Select(op => op.ToString()),
            terminal,
        ],
    };

    private string PathText(string separator, string suffix) =>
        Path is null ? string.Empty : string.Join(separator, Path.Select(domain => domain.Name)) + suffix;
}
