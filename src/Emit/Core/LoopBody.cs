using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// One turn of a loop. Apply is the one place a lambda is applied: writing its body in changes no stage or sink.
internal sealed class LoopBody
{
    private readonly List<CsStatement> _statements = [];

    public IReadOnlyList<CsStatement> Statements => _statements;

    public CsExpression Current { get; private set; } = Cs.Id(CoreNames.Item);

    public void Add(CsStatement statement) => _statements.Add(statement);

    public void Test(CsExpression condition) =>
        Add(Cs.If(Cs.Unary(CsOperator.Not, condition), Cs.Body(Cs.Continue())));

    public void Map(CsType type, string name, CsExpression value)
    {
        Add(Cs.Local(type, name, value));
        Current = Cs.Id(name);
    }

    public CsExpression Apply(StageNode node)
    {
        if (node.Lambda.Inlined is not { } inlined)
        {
            return Cs.Id(node.Local).Call(Current);
        }

        Add(Cs.Var(inlined.Parameter, Current));
        return inlined.Body;
    }
}
