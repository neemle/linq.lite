using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Min, Max, MinBy and MaxBy by a comparer: nulls are passed over, the first of equals stays.
internal sealed class OrderedSink(TerminalKind kind) : IRaisingSink
{
    private const string Found = "found";

    private const string Extreme = "extreme";

    private const string Chosen = "chosen";

    private const string Candidate = "candidate";

    private const string CandidateKey = "candidateKey";

    private const string Order = "order";

    private const string Comparer = "comparer";

    private static readonly HashSet<string> Operated =
    [
        "byte", "sbyte", "short", "ushort", "char", "int", "uint", "long", "ulong", "nint", "nuint",
    ];

    public TerminalKind Kind => kind;

    private bool Keyed => TerminalForms.Argument(kind) is TerminalArgumentForm.Key or TerminalArgumentForm.KeyOrdered;

    private bool Least => TerminalForms.Method(kind).StartsWith("Min", System.StringComparison.Ordinal);

    public CsStatement Empty(SinkNode node, CsType element) => Empty(node, element, EmptyArray.Of(element));

    public CsStatement Empty(SinkNode node, CsType element, CsExpression nothing) => SinkSyntax.Refusing(
        node,
        Answer(Held(node, element), null, SinkSyntax.Asked(node, nothing, Written(node, element))));

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) =>
        [.. SinkValues.Helpers(), .. SinkSyntax.Words(kind)];

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver)
    {
        var read = SinkValues.Read(node, driver);
        var held = Held(node, driver.Element);
        var found = Cs.Id(Found);
        var kept = Cs.Id(Keyed ? Chosen : Extreme);
        var walk = driver.Walk(body => Visit(node, body, read));
        CsStatement[] key = Keyed ? [Cs.Local(read, Extreme, SinkSyntax.Default())] : [];
        return
        [
            .. SinkSyntax.Refusals(node),
            .. Ordered(node, read),
            Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)),
            Cs.Local(held, Keyed ? Chosen : Extreme, SinkSyntax.Default()),
            .. key,
            walk,
            SinkSyntax.When(SinkSyntax.Not(found), Answer(held, kept, SinkSyntax.Raise(SinkSyntax.NoElements))),
            Cs.Return(kept),
        ];
    }

    private static IEnumerable<CsStatement> Ordered(SinkNode node, CsType read)
    {
        if (SinkSyntax.Given(node, Comparer) is { } given)
        {
            var standard = SinkSyntax.Comparer("Comparer", read);
            var comparer = Cs.Generic("global::System.Collections.Generic.IComparer", read);
            yield return Cs.Local(comparer, Order, Cs.Binary(CsOperator.Coalesce, given, standard));
        }
    }

    private static CsStatement Answer(CsType held, CsExpression? kept, CsStatement refusal)
    {
        if (SinkValues.NeverNull(held))
        {
            return refusal;
        }

        var answer = Cs.Return(kept ?? SinkSyntax.Default());
        var absent = SinkValues.IsNull(held, kept ?? Cs.DefaultExpression(held));
        return Cs.If(absent, Cs.Body(answer), Cs.Block([refusal]));
    }

    private CsType[] Written(SinkNode node, CsType element) =>
        TerminalForms.Argument(kind) is TerminalArgumentForm.Projection or TerminalArgumentForm.Key
            or TerminalArgumentForm.KeyOrdered
            ? [element, TypeText.Parse(node.Arguments[0].TypeText).Arguments[1]]
            : [element];

    private CsType Held(SinkNode node, CsType element) =>
        TerminalForms.Argument(kind) == TerminalArgumentForm.Projection
            ? TypeText.Parse(node.Arguments[0].TypeText).Arguments[1]
            : element;

    private void Visit(SinkNode node, LoopBody body, CsType read)
    {
        var element = body.Current;
        var value = element;
        if (node.Arguments.Length > 0 && TerminalForms.Argument(kind) != TerminalArgumentForm.Comparer)
        {
            var name = Keyed ? CandidateKey : Candidate;
            body.Add(Cs.Local(read, name, SinkSyntax.Argument(node, 0).Call(element)));
            value = Cs.Id(name);
        }

        Take(node, body, read, (element, value));
    }

    private void Take(SinkNode node, LoopBody body, CsType read, (CsExpression Element, CsExpression Value) taken)
    {
        var (element, value) = taken;
        var found = Cs.Id(Found);
        var held = Cs.Id(Extreme);
        var beats = Cs.Binary(CsOperator.OrElse, SinkSyntax.Not(found), Beats(node, read, value, held));
        CsStatement[] take =
        [
            SinkSyntax.Set(held, value),
            .. Keyed ? [SinkSyntax.Set(Cs.Id(Chosen), element)] : System.Array.Empty<CsStatement>(),
            SinkSyntax.Set(found, Cs.Literal(true)),
        ];
        if (SinkValues.NeverNull(read))
        {
            body.Add(SinkSyntax.When(beats, take));
        }
        else if (Keyed)
        {
            body.Add(KeyedByNulls(read, Beats(node, read, value, held), take));
        }
        else
        {
            body.Test(SinkSyntax.Not(SinkValues.IsNull(read, value)));
            body.Add(SinkSyntax.When(beats, take));
        }
    }

    private static CsStatement KeyedByNulls(CsType read, CsExpression beats, CsStatement[] take)
    {
        var present = SinkSyntax.Not(SinkValues.IsNull(read, Cs.Id(CandidateKey)));
        var keyless = SinkValues.IsNull(read, Cs.Id(Extreme));
        var later = SinkSyntax.When(Cs.Binary(CsOperator.AndAlso, present, beats), take);
        var over = Cs.If(keyless, Cs.Body(SinkSyntax.When(present, take)), Cs.Block([later]));
        return Cs.If(SinkSyntax.Not(Cs.Id(Found)), Cs.Body(take), Cs.Block([over]));
    }

    private CsExpression Beats(SinkNode node, CsType read, CsExpression value, CsExpression held)
    {
        var wins = Least ? CsOperator.LessThan : CsOperator.GreaterThan;
        var given = SinkSyntax.Given(node, Comparer) is not null;
        if (!given && !Keyed && read.Form == TypeForm.Named && Operated.Contains(read.Name))
        {
            return Cs.Binary(wins, value, held);
        }

        var order = given ? Cs.Id(Order) : SinkSyntax.Comparer("Comparer", read);
        return Cs.Binary(wins, order.Member("Compare").Call(value, held), Cs.Literal(0));
    }
}
