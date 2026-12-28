using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Min and Max of numbers as System.Linq takes them: integers from the far end, floats from NaN.
internal sealed class ExtremeSink(TerminalKind kind) : IRaisingSink
{
    private const string Found = "found";

    private const string Extreme = "extreme";

    private const string Bound = "bound";

    private const string Candidate = "candidate";

    public TerminalKind Kind => kind;

    private bool Least => TerminalForms.Method(kind) == "Min";

    public CsStatement Empty(SinkNode node, CsType element) => Empty(node, element, EmptyArray.Of(element));

    public CsStatement Empty(SinkNode node, CsType element, CsExpression nothing) => SinkSyntax.Refusing(
        node,
        SinkValues.Number(TypeText.Parse(node.ResultType)).Nullable
            ? Cs.Return(SinkSyntax.Default())
            : SinkSyntax.Asked(node, nothing));

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) => SinkSyntax.Words(kind);

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver)
    {
        var (core, nullable) = SinkValues.Number(SinkValues.Read(node, driver));
        var walk = driver.Walk(body => Visit(node, body, core, nullable));
        CsStatement[] refusals = [.. SinkSyntax.Refusals(node)];
        if (nullable)
        {
            return [.. refusals, .. Absent(core), walk, Cs.Return(Cs.Id(Extreme))];
        }

        return
        [
            .. refusals,
            Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)),
            Cs.Local(core, Extreme, Seed(core)),
            walk,
            SinkSyntax.When(SinkSyntax.Not(Cs.Id(Found)), SinkSyntax.Raise(SinkSyntax.NoElements)),
            Cs.Return(Cs.Id(Extreme)),
        ];
    }

    private static bool Floats(CsType core) => core.Name is "float" or "double";

    private static CsExpression IsNaN(CsType core, CsExpression value) =>
        NodeFactory.TypeReference(core).Member("IsNaN").Call(value);

    private IEnumerable<CsStatement> Absent(CsType core)
    {
        yield return Cs.Local(Cs.Nullable(core), Extreme, Cs.Literal(null));
        if (core.Name != "decimal")
        {
            yield return Cs.Local(core, Bound, Seed(core));
        }
    }

    private CsExpression Seed(CsType core) => core.Name == "decimal"
        ? Cs.Literal(0)
        : NodeFactory.TypeReference(core).Member(Floats(core) ? "NaN" : Least ? "MaxValue" : "MinValue");

    private void Visit(SinkNode node, LoopBody body, CsType core, bool nullable)
    {
        var value = body.Current;
        if (node.Arguments.Length > 0)
        {
            var projected = nullable ? Cs.Nullable(core) : core;
            body.Add(Cs.Local(projected, Candidate, SinkSyntax.Argument(node, 0).Call(value)));
            value = Cs.Id(Candidate);
        }

        if (nullable)
        {
            body.Test(value.Member("HasValue"));
        }

        var number = nullable ? value.Member("GetValueOrDefault").Call() : value;
        if (core.Name == "decimal")
        {
            body.Add(Decimal(value, number, nullable));
        }
        else if (Floats(core))
        {
            body.Add(Floating(core, value, number, nullable));
        }
        else
        {
            var reaching = Least ? CsOperator.LessThanOrEqual : CsOperator.GreaterThanOrEqual;
            var held = Cs.Id(nullable ? Bound : Extreme);
            body.Add(SinkSyntax.When(Cs.Binary(reaching, number, held), Kept(value, number, nullable)));
        }
    }

    private CsStatement Decimal(CsExpression value, CsExpression number, bool nullable)
    {
        var extreme = Cs.Id(Extreme);
        var none = SinkSyntax.Not(nullable ? extreme.Member("HasValue") : Cs.Id(Found));
        var held = nullable ? extreme.Member("GetValueOrDefault").Call() : extreme;
        var beats = Cs.Binary(Least ? CsOperator.LessThan : CsOperator.GreaterThan, number, held);
        var store = nullable ? [SinkSyntax.Set(extreme, value)] : Kept(value, number, false);
        return SinkSyntax.When(Cs.Binary(CsOperator.OrElse, none, beats), store);
    }

    private CsStatement Floating(CsType core, CsExpression value, CsExpression number, bool nullable)
    {
        var held = Cs.Id(nullable ? Bound : Extreme);
        var passes = SinkSyntax.Not(Least
            ? Cs.Binary(CsOperator.GreaterThanOrEqual, number, held)
            : Cs.Binary(CsOperator.GreaterThanOrEqual, held, number));
        var keep = Kept(value, number, nullable);
        if (Least)
        {
            return SinkSyntax.When(passes, [SinkSyntax.When(IsNaN(core, number), Cs.Return(value)), .. keep]);
        }

        var taken = Cs.Binary(CsOperator.OrElse, SinkSyntax.Not(IsNaN(core, number)), IsNaN(core, held));
        return SinkSyntax.When(passes, SinkSyntax.When(taken, keep));
    }

    private static CsStatement[] Kept(CsExpression value, CsExpression number, bool nullable) => nullable
        ? [SinkSyntax.Set(Cs.Id(Bound), number), SinkSyntax.Set(Cs.Id(Extreme), value)]
        : [SinkSyntax.Set(Cs.Id(Extreme), value), SinkSyntax.Set(Cs.Id(Found), Cs.Literal(true))];
}
