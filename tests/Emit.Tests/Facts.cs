using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.CSharpComposer.Parsing;

// What the properties of 8.5 read from the rendered text: the text is parsed back with Composer's own parser (no Roslyn) and the facts come from the typed tree.
internal sealed record Facts(string Text, CsDocument Document, List<string> Gotos, List<string> Labels, List<string> Declared, List<string> Undeclared)
{
    public static Facts Of(string text)
    {
        var parsed = Cs.Parse(text);
        Harness.Require(!parsed.HasErrors, "the rendered text does not parse: " + string.Join("; ", parsed.Diagnostics.Select(d => d.Message)) + Environment.NewLine + text);
        var document = parsed.Root;
        var gotos = new List<string>();
        var labels = new List<string>();
        var declared = new List<string>();
        var undeclared = new List<string>();
        var scope = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (_, node) in document.Descendants()) Visit(node, gotos, labels, declared, undeclared, scope);
        return new Facts(text, document, gotos, labels, declared, undeclared);
    }

    private static void Visit(CsNode node, List<string> gotos, List<string> labels, List<string> declared, List<string> undeclared, HashSet<string> scope)
    {
        switch (node)
        {
            case CsStatement { Kind: StatementKind.Goto } jump: gotos.Add(jump.Text); break;
            case CsStatement { Kind: StatementKind.Label } label: labels.Add(label.Text); break;
            case CsStatement { Kind: StatementKind.Local } local: Declare(local.Text, declared, scope); break;
            case CsStatement { Kind: StatementKind.LocalFunction } function: Declare(function.Function!.Name, declared, scope); break;
            case CsPattern { Kind: PatternKind.Var or PatternKind.Declaration, Name: { Length: > 0 } designation }: Declare(designation, declared, scope); break;
            case CsParameter parameter: Declare(parameter.Name, declared, scope); break;
            case CsVariableDeclarator variable: Declare(variable.Name, declared, scope); break;
            case CsExpression { Kind: ExpressionKind.Identifier } use when use.Text != "global" && !scope.Contains(use.Text): undeclared.Add(use.Text); break;
        }
    }

    private static void Declare(string name, List<string> declared, HashSet<string> scope)
    {
        declared.Add(name);
        scope.Add(name);
    }

    /// <summary>Count of non-overlapping occurrences of a text.</summary>
    public int Occurrences(string fragment)
    {
        var count = 0;
        for (var at = Text.IndexOf(fragment, StringComparison.Ordinal); at >= 0; at = Text.IndexOf(fragment, at + fragment.Length, StringComparison.Ordinal)) count++;
        return count;
    }
}
