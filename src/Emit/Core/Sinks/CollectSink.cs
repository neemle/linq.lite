using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// ToArray, ToList, ToHashSet: a known count sizes the result, a grown list is added to as System.Linq adds.
internal sealed class CollectSink(TerminalKind kind) : ISink
{
    private const string Scratch = "scratch";

    private const string Builder = "builder";

    private const string Held = "held";

    private const string Span = "span";

    private const string Set = "set";

    private const string Comparer = "comparer";

    public TerminalKind Kind => kind;

    public CsStatement Empty(SinkNode node, CsType element) => Cs.Return(kind switch
    {
        TerminalKind.ToArray => EmptyArray.Of(element),
        _ => Made(node),
    });

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) =>
        kind != TerminalKind.ToHashSet && driver.Bare is { } bare ? bare.Helpers
        : kind == TerminalKind.ToHashSet || Sized(driver.Capabilities) || Grown(driver.Capabilities) ? []
        : kind == TerminalKind.ToArray ? [ListBuilderType.Arrays()]
        : [ListBuilderType.Lists()];

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver) =>
        kind != TerminalKind.ToHashSet && driver.Bare is { } bare ? Copied(node, driver, bare)
        : kind == TerminalKind.ToHashSet || Grown(driver.Capabilities) ? Added(node, driver)
        : !Sized(driver.Capabilities) ? Gathered(driver)
        : kind == TerminalKind.ToArray ? Array(driver)
        : List(node, driver);

    private static bool Sized(Capabilities capabilities) =>
        capabilities.Count != CountCost.Unknown && capabilities.Access == AccessKind.Indexed;

    private bool Grown(Capabilities capabilities) =>
        kind == TerminalKind.ToList && capabilities.Gather == Gather.Grown;

    private static CsExpression Made(SinkNode node, CsExpression? capacity = null) => NodeFactory.New(
        TypeText.Parse(node.ResultType),
        [.. new[] { capacity, SinkSyntax.Given(node, Comparer) }.OfType<CsExpression>()]);

    private static IEnumerable<CsStatement> Added(SinkNode node, ILoopDriver driver)
    {
        var set = Cs.Id(Set);
        var bare = driver.Bare is not null;
        CsStatement[] trimmed = bare ? [ToHashSetTerminal.Trimmed(set)] : [];
        return
        [
            Cs.Local(TypeText.Parse(node.ResultType), Set, Made(node, bare ? driver.Length : null)),
            driver.Walk(body => body.Add(Cs.Statement(set.Member("Add").Call(body.Current)))),
            .. trimmed,
            Cs.Return(set),
        ];
    }

    private static IEnumerable<CsStatement> Array(ILoopDriver driver)
    {
        var made = Cs.Id(CoreNames.Made);
        return
        [
            Cs.Local(TypeSpelling.ArrayOf(driver.Element), CoreNames.Made,
                NodeFactory.NewArray(driver.Element, driver.Length)),
            Cs.Local(Cs.Generic("global::System.Span", driver.Element), Span, made),
            Filled(driver),
            Cs.Return(made),
        ];
    }

    private static IEnumerable<CsStatement> List(SinkNode node, ILoopDriver driver)
    {
        var made = Cs.Id(CoreNames.Made);
        var type = TypeText.Parse(node.ResultType);
        return
        [
            NodeFactory.Int(CoreNames.Count, driver.Length),
            Cs.Local(type, CoreNames.Made, NodeFactory.New(type, Cs.Id(CoreNames.Count))),
            Cs.Statement(ToListNames.Marshal("SetCount").Call(made, Cs.Id(CoreNames.Count))),
            Cs.Local(Cs.Generic("global::System.Span", driver.Element), Span,
                ToListNames.Marshal("AsSpan").Call(made)),
            Filled(driver),
            Cs.Return(made),
        ];
    }

    private static CsStatement Filled(ILoopDriver driver)
    {
        var span = Cs.Id(Span);
        return driver.Fill(null, span.Member("Length"), (body, slot) => body.Add(
            SinkSyntax.Set(NodeFactory.Index(span, slot), body.Current)));
    }

    private IEnumerable<CsStatement> Copied(SinkNode node, ILoopDriver driver, BareWindow bare)
    {
        var made = Cs.Id(CoreNames.Made);
        if (kind == TerminalKind.ToArray)
        {
            var target = NodeFactory.New(Cs.Generic("global::System.Span", driver.Element), made);
            return
            [
                Cs.Local(TypeSpelling.ArrayOf(driver.Element), CoreNames.Made,
                    NodeFactory.NewArray(driver.Element, driver.Length)),
                bare.Copy(target),
                Cs.Return(made),
            ];
        }

        var type = TypeText.Parse(node.ResultType);
        return
        [
            Cs.Local(type, CoreNames.Made, bare.List(type)),
            Cs.Statement(ToListNames.Marshal("SetCount").Call(made, driver.Length)),
            bare.Copy(ToListNames.Marshal("AsSpan").Call(made)),
            Cs.Return(made),
        ];
    }

    private IEnumerable<CsStatement> Gathered(ILoopDriver driver)
    {
        var builder = Cs.Id(Builder);
        var walk = driver.Walk(body =>
        {
            body.Add(Cs.Local(driver.Element, Held, body.Current));
            body.Add(BuilderCalls.Add(builder, Cs.Id(Held)));
        });
        var answer = builder.Member(TerminalForms.Method(kind)).Call();
        var disposed = Cs.Body(Cs.Statement(builder.Member("Dispose").Call()));
        return
        [
            .. BuilderCalls.Created(driver.Element, Scratch, Builder),
            Cs.Try(Cs.Body(walk, Cs.Return(answer)), null, disposed),
        ];
    }
}
