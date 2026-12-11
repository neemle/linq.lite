using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record Shape(RootKind Root, IReadOnlyList<OperatorKind> Operators, TerminalKind Terminal)
{
    public string Text => string.Join('.', Operators.Select(op => op.ToString()).Append(Terminal.ToString()));

    public string Key => Root + ":" + Text;

    public string LinkName(int index) => index < Operators.Count ? Operators[index].ToString() : Terminal.ToString();
}
