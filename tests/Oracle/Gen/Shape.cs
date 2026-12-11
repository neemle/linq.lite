using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record Shape(
    RootKind Root,
    IReadOnlyList<OperatorKind> Operators,
    TerminalKind Terminal,
    IReadOnlyList<Domain>? Path = null,
    Shape? Inner = null)
{
    public string Text => string.Join('.', Operators.Select(op => op.ToString()).Append(Terminal.ToString()));

    public string Label => Text + Variant + (Inner is null ? string.Empty : " around " + Inner.Text);

    public string Key => Root + ":" + Label;

    public string IdText => PathText("-", ".") + Text + (Inner is null ? string.Empty : ".around." + Inner.Text);

    public Domain At(int position) => Path?[position] ?? Domain.Int;

    public string LinkName(int index) => index < Operators.Count ? Operators[index].ToString() : Terminal.ToString();

    public IEnumerable<Shape> Sites => Inner is null ? [this] : [this, Inner];

    public FoldResult Fold => UnitTable.Fold(Root, Operators, Terminal);

    private string Variant => Path is null ? string.Empty : " of " + PathText(">", string.Empty);

    private string PathText(string separator, string suffix) =>
        Path is null ? string.Empty : string.Join(separator, Path.Select(domain => domain.Name)) + suffix;
}
