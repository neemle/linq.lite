using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The fold of Sum and Average: System.Linq's accumulator of each number type, added to in element order.
internal sealed class SumSink(TerminalKind kind) : ISink
{
    private const string Total = "total";

    private const string Tally = "tally";

    private const string Candidate = "candidate";

    public TerminalKind Kind => kind;

    private bool Averages => kind is TerminalKind.Average or TerminalKind.AverageSelector;

    public CsStatement Empty(SinkNode node, CsType element) =>
        SinkSyntax.Refusing(node, Averages ? OverNothing(node) : Cs.Return(Cs.Literal(0)));

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) => [];

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver)
    {
        var (core, nullable) = SinkValues.Number(SinkValues.Read(node, driver));
        var total = Cs.Id(Total);
        var walk = driver.Walk(body => Add(node, body, core, nullable));
        CsStatement[] start = [.. SinkSyntax.Refusals(node), Cs.Local(Wide(core), Total, Start(core))];
        if (!Averages)
        {
            var sum = core.Name == "float" ? NodeFactory.Cast(core, total) : total;
            return [.. start, walk, Cs.Return(sum)];
        }

        var tally = Cs.Id(Tally);
        return
        [
            .. start,
            Cs.Local(Cs.Type("long"), Tally, Cs.Literal(0)),
            walk,
            SinkSyntax.When(Cs.Binary(CsOperator.Equal, tally, Cs.Literal(0)), OverNothing(node)),
            Cs.Return(Quotient(core, total, tally)),
        ];
    }

    // The average of nothing: null where the result can be null, else the refusal.
    private static CsStatement OverNothing(SinkNode node) => SinkValues.Number(TypeText.Parse(node.ResultType)).Nullable
        ? Cs.Return(SinkSyntax.Default())
        : SinkSyntax.Raise(SinkSyntax.NoElements);

    private static CsExpression Quotient(CsType core, CsExpression total, CsExpression tally)
    {
        var dividend = core.Name is "int" or "long" ? NodeFactory.Cast(Cs.Type("double"), total) : total;
        var quotient = Cs.Binary(CsOperator.Divide, dividend, tally);
        return core.Name == "float" ? NodeFactory.Cast(core, quotient) : quotient;
    }

    private CsType Wide(CsType core) => core.Name switch
    {
        "float" => Cs.Type("double"),
        "int" when Averages => Cs.Type("long"),
        _ => core,
    };

    // An average starts at the zero that leaves every first value, the negative one included, as it is.
    private CsExpression Start(CsType core) => Averages && core.Name is "float" or "double"
        ? NodeFactory.TypeReference(Cs.Type("double")).Member("NegativeZero")
        : Cs.Literal(0);

    private void Add(SinkNode node, LoopBody body, CsType core, bool nullable)
    {
        var value = body.Current;
        if (node.Arguments.Length > 0)
        {
            body.Add(Cs.Var(Candidate, SinkSyntax.Argument(node, 0).Call(value)));
            value = Cs.Id(Candidate);
        }

        if (nullable)
        {
            body.Test(value.Member("HasValue"));
            value = value.Member("GetValueOrDefault").Call();
        }

        var total = Cs.Id(Total);
        var tally = Cs.Id(Tally);
        var added = NodeFactory.Checked(Cs.Binary(CsOperator.Add, total, value));
        if (Averages && core.Name == "decimal")
        {
            added = NodeFactory.Conditional(Cs.Binary(CsOperator.Equal, tally, Cs.Literal(0)), value, added);
        }

        body.Add(SinkSyntax.Set(total, added));
        if (Averages)
        {
            body.Add(SinkSyntax.Set(tally, Arithmetic.Sum(tally, Cs.Literal(1))));
        }
    }
}
