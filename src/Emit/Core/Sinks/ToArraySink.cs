using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// A count known ahead sizes the array; otherwise the segmented builder gathers, as System.Linq does behind a filter.
internal sealed class ToArraySink : ISink
{
    private const string Scratch = "scratch";

    private const string Builder = "builder";

    private const string Held = "held";

    private const string Span = "span";

    public TerminalKind Kind => TerminalKind.ToArray;

    public CsStatement Empty(SinkNode node, CsType element) => Cs.Return(EmptyArray.Of(element));

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) =>
        Sized(driver.Capabilities) ? [] : [ListBuilderType.Arrays()];

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver) => Sized(driver.Capabilities)
        ? Filled(driver)
        : Gathered(driver);

    private static bool Sized(Capabilities capabilities) =>
        capabilities.Count != CountCost.Unknown && capabilities.Access == AccessKind.Indexed;

    private static IEnumerable<CsStatement> Filled(ILoopDriver driver)
    {
        var made = Cs.Id(CoreNames.Made);
        var span = Cs.Id(Span);
        var index = Cs.Id(CoreNames.Index);
        return
        [
            Cs.Local(TypeSpelling.ArrayOf(driver.Element), CoreNames.Made,
                NodeFactory.NewArray(driver.Element, driver.Length)),
            Cs.Local(Cs.Generic("global::System.Span", driver.Element), Span, made),
            driver.Fill(span.Member("Length"), body => body.Add(
                Cs.Statement(Cs.Assign(NodeFactory.Index(span, index), body.Current)))),
            Cs.Return(made),
        ];
    }

    private static IEnumerable<CsStatement> Gathered(ILoopDriver driver)
    {
        var builder = Cs.Id(Builder);
        var walk = driver.Walk(body =>
        {
            body.Add(Cs.Local(driver.Element, Held, body.Current));
            body.Add(BuilderCalls.Add(builder, Cs.Id(Held)));
        });
        CsStatement[] filled = [walk, Cs.Return(builder.Member("ToArray").Call())];
        var disposed = Cs.Body(Cs.Statement(builder.Member("Dispose").Call()));
        return
        [
            .. BuilderCalls.Created(driver.Element, Scratch, Builder),
            Cs.Try(Cs.Body(filled), null, disposed),
        ];
    }
}
