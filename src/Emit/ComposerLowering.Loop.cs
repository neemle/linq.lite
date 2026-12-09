using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    private void LowerLoop(EnumerateLoop loop, List<CsStatement> output)
    {
        if (loop.Kind == SourceKind.Array) LowerArrayLoop(loop, output);
        else LowerEnumeratorLoop(loop, output);
        var stop = labels.StopLabelOf(loop.Level);
        if (stop != null) output.Add(Label(stop));
    }

    /// <summary>
    /// An array is read by index; the source is evaluated once and the guard is checked before each element is read. The index moves where the element is read, not in a for-iterator, so a body that always returns leaves no unreachable code
    /// for the compiler to warn about in the consumer's build.
    /// </summary>
    private void LowerArrayLoop(EnumerateLoop loop, List<CsStatement> output)
    {
        var source = names.New("source");
        var index = names.New("index");
        output.Add(Cs.Var(source, Lower(loop.Source)));
        output.Add(Cs.Var(index, Cs.Literal(0)));
        var length = Cs.Id(source).Member("Length");
        var within = Cs.Binary(CsOperator.LessThan, Cs.Id(index), length);
        var condition = loop.Guard == null ? within : Cs.Binary(CsOperator.AndAlso, within, Lower(loop.Guard));
        var item = Cs.Local(Type(loop.Item.Type), NameOf(loop.Item), Index(Cs.Id(source), Cs.PostIncrement(Cs.Id(index))));
        output.Add(Cs.While(condition, LoopBody(loop, item)));
    }

    /// <summary>
    /// A List through its struct enumerator, anything else through the interface enumerator. With a guard the enumerator is not taken when the guard is false at the start, and the guard is checked before MoveNext asks the source for
    /// another element.
    /// </summary>
    private void LowerEnumeratorLoop(EnumerateLoop loop, List<CsStatement> output)
    {
        var enumerator = names.New("enumerator");
        var item = Cs.Local(Type(loop.Item.Type), NameOf(loop.Item), Cs.Id(enumerator).Member("Current"));
        var advance = Cs.Id(enumerator).Member("MoveNext").Call();
        var condition = loop.Guard == null ? advance : Cs.Binary(CsOperator.AndAlso, Lower(loop.Guard), advance);
        var walk = Cs.While(condition, LoopBody(loop, item));
        var scoped = Cs.Using(Cs.Var(enumerator, Lower(loop.Source).Member("GetEnumerator").Call()), new CsBody(walk));
        if (loop.Guard == null) output.Add(scoped);
        else output.Add(Cs.If(Lower(loop.Guard), new CsBody(scoped)));
    }

    private CsBody LoopBody(EnumerateLoop loop, CsStatement item) => LoopBody(loop.Level, loop.Body, item);

    // The body of a loop of any kind: the statements of the program, then the label of the Next edges that cross an inner loop, if there is one.
    private CsBody LoopBody(LevelId level, IEnumerable<Stmt> body, CsStatement? first = null)
    {
        var statements = new List<CsStatement>();
        if (first != null) statements.Add(first);
        foreach (var statement in body) Lower(statement, statements);
        var next = labels.NextLabelOf(level);
        if (next != null) statements.Add(Label(next));
        return new CsBody(statements.ToArray());
    }

    private void LowerWhile(WhileLoop loop, List<CsStatement> output)
    {
        output.Add(Cs.While(Lower(loop.Condition), LoopBody(loop.Level, loop.Body)));
        var stop = labels.StopLabelOf(loop.Level);
        if (stop != null) output.Add(Label(stop));
    }

    // The consumer of a producer with several yield points: a local function of the helper over the locals declared
    // before it, `bool Sink(T item)`, which the compiler inlines (a struct closure, no delegate). The parameter and the
    // function are named where they are declared.
    private CsStatement LowerSink(SinkFunction sink)
    {
        var name = NameOf(sink.Function);
        var parameter = new CsParameter(Type(sink.Item.Type), NameOf(sink.Item));
        var inlining = Cs.RawExpression("global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining");
        var attribute = Cs.RawType("global::System.Runtime.CompilerServices.MethodImpl");
        var function = new CsMethod(Cs.RawType("bool"), name)
        {
            Parameters = new[] { parameter },
            Body = new CsBody(LowerAll(sink.Body).ToArray()),
            Attributes = new[] { Cs.Attribute(attribute, Cs.Arg(inlining, null)) },
        };
        return new CsStatement(StatementKind.LocalFunction) { Function = function };
    }

    private CsStatement LowerTryFinally(TryFinally guarded) =>
        Cs.Try(new CsBody(LowerAll(guarded.Body).ToArray()), null, new CsBody(LowerAll(guarded.Finally).ToArray()));
}
