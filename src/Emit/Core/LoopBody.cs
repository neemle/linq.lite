using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// One turn of a loop and what stands around it: state by link, nested scopes, a tail and the stop.
internal sealed class LoopBody(CsExpression current, string label = "stop")
{
    public const string Stopped = "stopped";

    private readonly List<(List<CsStatement> Before, Func<IReadOnlyList<CsStatement>, IEnumerable<CsStatement>> Around)>
        _open = [];

    private readonly List<LoopState> _states = [new()];

    private readonly List<LoopTail> _tails = [];

    private List<CsStatement> _turn = [];

    public LoopBody()
        : this(Cs.Id(CoreNames.Item))
    {
    }

    public IReadOnlyList<CsStatement> Statements => Enumerable.Reverse(_open).Aggregate(
        (IReadOnlyList<CsStatement>)_turn,
        (inner, scope) => [.. scope.Before, .. scope.Around(inner)]);

    public IReadOnlyList<LoopState> States => _states;

    public IReadOnlyList<LoopTail> Tails => _tails;

    public string Label => label;

    public bool Stops { get; private set; }

    public CsExpression Current { get; private set; } = current;

    public void Enter() => _states.Add(new LoopState());

    public void Add(CsStatement statement) => _turn.Add(statement);

    public void Declare(CsStatement statement) => _states[_states.Count - 1].Declared.Add(statement);

    public void Release(CsStatement statement) => _states[_states.Count - 1].Released.Add(statement);

    public void Finish(CsStatement statement) => _states[_states.Count - 1].Finished.Add(statement);

    public void Tail(int link, CsExpression when, CsType type, CsExpression value) =>
        _tails.Add(new LoopTail(link, when, type, value));

    public void Open(Func<IReadOnlyList<CsStatement>, IEnumerable<CsStatement>> around)
    {
        _open.Add((_turn, around));
        _turn = [];
    }

    public IReadOnlyList<CsStatement> Stop(int link)
    {
        Stops = true;
        return
        [
            Cs.Statement(Cs.Assign(Cs.Id(Stopped), Cs.Literal(link))),
            new CsStatement(StatementKind.Goto, null!, label),
        ];
    }

    public CsExpression Counted(StageNode node)
    {
        var position = Cs.Id(CoreNames.Index + node.Link);
        Declare(Cs.Local(Cs.Int, CoreNames.Index + node.Link, Cs.Literal(-1)));
        var next = NodeFactory.Checked(Cs.Binary(CsOperator.Add, position, Cs.Literal(1)));
        Add(Cs.Statement(Cs.Assign(position, next)));
        return position;
    }

    public void Test(CsExpression condition) =>
        Add(Cs.If(Cs.Unary(CsOperator.Not, condition), Cs.Body(Cs.Continue())));

    public void Map(CsType type, string name, CsExpression value)
    {
        Add(Cs.Local(type, name, value));
        Current = Cs.Id(name);
    }

    public CsExpression Apply(StageNode node, params CsExpression[] more)
    {
        if (node.Lambda.Inlined is not { } inlined)
        {
            return Cs.Id(node.Local).Call([Current, .. more]);
        }

        Add(Cs.Local(TypeText.Parse(node.Lambda.Type).Arguments[0], inlined.Parameter, Current));
        return inlined.Body;
    }
}
