using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// System.Linq's Fill shape: the looping function receives both spans, which costs fewer instructions in x64 JIT code.
internal static class SpanFill
{
    private const string Name = "Fill";
    private const string Direct = "FillList";
    private const string Span = "span";
    private const string Index = "index";
    private const string Position = "position";
    private const string At = "at";

    public static IEnumerable<CsStatement> Whole(ChainShape shape, CsExpression destination)
    {
        var index = Cs.Id(Index);
        var items = Cs.Id(ChainShape.ItemsName);
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.Index(items, index));
        var body = new List<CsStatement> { read };
        var last = FusedLoop.Stages(shape, false, body);
        body.Add(Write(index, Cs.Id(last)));
        var source = shape.Plan.Root == RootKind.Listed
            ? shape.Root
            : Cs.Generic("global::System.ReadOnlySpan", shape.Element(0));
        var loop = Loop(Index, [Cs.PostIncrement(index)], body);
        var (call, function) = Called(shape, Name, (source, items), destination, loop, []);
        return [call, function];
    }

    public static IEnumerable<CsStatement> Window(ChainShape shape, CsExpression destination)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var (call, function) = From(shape, Name, (shape.Items, items), destination);
        if (shape.Plan.Root != RootKind.List)
        {
            return [call, function];
        }

        var (direct, listed) = From(shape, Direct, (shape.Root, NodeFactory.Cast(shape.Root, items)), destination);
        var chosen = Cs.If(WindowCopy.Exact(shape), Cs.Body(direct), Cs.Block([call]));
        return [chosen, listed, function];
    }

    private static (CsStatement Call, CsStatement Function) From(
        ChainShape shape,
        string name,
        (CsType Type, CsExpression Argument) source,
        CsExpression destination)
    {
        var position = Cs.Id(Position);
        var at = Cs.Id(At);
        var body = WindowTerminal.Mapped(shape, at, false, value => Write(position, value));
        var loop = Loop(Position, [Cs.PostIncrement(position), Cs.PostIncrement(at)], body);
        var first = (new CsParameter(Cs.Type("int"), At), Cs.Id(WindowBounds.Min));
        return Called(shape, name, source, destination, loop, [first]);
    }

    private static (CsStatement Call, CsStatement Function) Called(
        ChainShape shape,
        string name,
        (CsType Type, CsExpression Argument) source,
        CsExpression destination,
        CsStatement loop,
        (CsParameter Parameter, CsExpression Argument)[] further)
    {
        var target = Cs.Generic("global::System.Span", shape.Element(shape.TerminalIndex));
        (CsParameter Parameter, CsExpression Argument)[] bound =
        [
            (new CsParameter(source.Type, ChainShape.ItemsName), source.Argument),
            (new CsParameter(target, Span), destination),
            .. Selectors(shape),
            .. further,
        ];
        var call = Cs.Statement(Cs.Id(name).Call([.. bound.Select(pair => pair.Argument)]));
        var function = new CsStatement(StatementKind.LocalFunction, null!, string.Empty)
        {
            Function = new CsMethod(Cs.Type("void"), name)
            {
                Modifiers = new Values<string>(["static"]),
                Attributes = new Values<CsAttribute>([SiteBuilder.Impl("NoInlining")]),
                Parameters = new Values<CsParameter>([.. bound.Select(pair => pair.Parameter)]),
                Body = Cs.Body([loop]),
            },
        };
        return (call, function);
    }

    private static IEnumerable<(CsParameter Parameter, CsExpression Argument)> Selectors(ChainShape shape) =>
        Enumerable.Range(0, shape.Stages)
            .Where(stage => !shape.Counted(stage))
            .Select(stage => (new CsParameter(shape.Delegate(stage), shape.Local(stage)), Cs.Id(shape.Local(stage))));

    private static CsStatement Write(CsExpression index, CsExpression value) =>
        Cs.Statement(Cs.Assign(NodeFactory.Index(Cs.Id(Span), index), value));

    private static CsStatement Loop(string counter, CsExpression[] steps, IEnumerable<CsStatement> body)
    {
        var more = Cs.Binary(CsOperator.LessThan, Cs.Id(counter), Cs.Id(Span).Member("Length"));
        return Cs.For(
            Cs.ForVar(counter, Cs.Literal(0)), more, new Values<CsExpression>(steps), Cs.Body([.. body]));
    }
}
