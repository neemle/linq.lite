using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// One turn of a loop, and what stands around it: state a stage keeps is declared before and finished after.
internal sealed class LoopBody(CsExpression current)
{
    private readonly List<CsStatement> _statements = [];

    private readonly List<CsStatement> _declared = [];

    private readonly List<CsStatement> _finished = [];

    public LoopBody()
        : this(Cs.Id(CoreNames.Item))
    {
    }

    public IReadOnlyList<CsStatement> Statements => _statements;

    public IReadOnlyList<CsStatement> Declared => _declared;

    public IReadOnlyList<CsStatement> Finished => _finished;

    public CsExpression Current { get; private set; } = current;

    public void Add(CsStatement statement) => _statements.Add(statement);

    public void Declare(CsStatement statement) => _declared.Add(statement);

    // Runs when the loop ends by itself or by a break; a return or a throw inside the loop passes it by.
    public void Finish(CsStatement statement) => _finished.Add(statement);

    public void Test(CsExpression condition) =>
        Add(Cs.If(Cs.Unary(CsOperator.Not, condition), Cs.Body(Cs.Continue())));

    public void Map(CsType type, string name, CsExpression value)
    {
        Add(Cs.Local(type, name, value));
        Current = Cs.Id(name);
    }

    // The one place a lambda is applied: writing its body in changes no stage or sink.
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
