using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// ToDictionary by selectors: the key, then the element, then Add. A cheap count sizes it as in System.Linq.
internal sealed class KeyedSink(TerminalKind kind) : ISink
{
    private const string Map = "map";

    private const string Comparer = "comparer";

    public TerminalKind Kind => kind;

    public CsStatement Empty(SinkNode node, CsType element) =>
        SinkSyntax.Refusing(node, Cs.Return(Made(node, null)));

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) => [];

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver)
    {
        var map = Cs.Id(Map);
        // A list walked by its enumerator is Forward, yet System.Linq still sizes the dictionary from its count.
        var sized = driver.Capabilities.Count != CountCost.Unknown;
        var walk = driver.Walk(body => body.Add(Cs.Statement(map.Member("Add").Call(
            SinkSyntax.Argument(node, 0).Call(body.Current),
            kind == TerminalKind.ToDictionaryElements
                ? SinkSyntax.Argument(node, 1).Call(body.Current)
                : body.Current))));
        return
        [
            .. SinkSyntax.Refusals(node),
            Cs.Local(TypeText.Parse(node.ResultType), Map, Made(node, sized ? driver.Length : null)),
            walk,
            Cs.Return(map),
        ];
    }

    private static CsExpression Made(SinkNode node, CsExpression? capacity)
    {
        var type = TypeText.Parse(node.ResultType);
        CsExpression[] size = capacity is null ? [] : [capacity];
        CsExpression[] comparer = SinkSyntax.Given(node, Comparer) is { } given ? [given] : [];
        return NodeFactory.New(type, [.. size, .. comparer]);
    }
}
