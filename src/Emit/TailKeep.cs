using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailKeep
{
    private const string Kept = "_kept";
    private const string Found = "_found";

    private static readonly TerminalEmission[] FullScans =
        [TerminalEmission.LastFullScan, TerminalEmission.LastOrDefaultFullScan];

    public static bool Keeps(ChainShape shape, int stage) =>
        shape.Emission is { } emission && FullScans.Contains(emission)
        && stage == shape.Cut - 1 && stage < shape.Plan.Stages.Length - 1;

    public static IEnumerable<(string Name, CsType Type)> Fields(ChainShape shape, int stage)
    {
        if (Keeps(shape, stage))
        {
            yield return (Kept, Cs.Nullable(TypeText.Parse(shape.SignatureText(stage))));
            yield return (Found, Cs.Type("bool"));
        }
    }

    public static IEnumerable<CsStatement> Accept()
    {
        var self = NodeFactory.This();
        yield return Cs.Statement(Cs.Assign(self.Member(Kept), Cs.Id("item")));
        yield return Cs.Statement(Cs.Assign(self.Member(Found), Cs.Literal(true)));
    }

    public static IEnumerable<CsStatement> Free(ChainShape shape, int stage)
    {
        var self = NodeFactory.This();
        if (Keeps(shape, stage))
        {
            yield return Cs.Statement(Cs.Assign(self.Member(Kept), NodeFactory.Default()));
            yield return Cs.Statement(Cs.Assign(self.Member(Found), Cs.Literal(false)));
        }
    }

    public static IEnumerable<CsStatement> Deferred(ChainShape shape, int stage)
    {
        if (Keeps(shape, stage))
        {
            var self = NodeFactory.This();
            var sink = NodeFactory.NullForgiving(self.Member("_sink"));
            var push = sink.Member(SourceInterfaces.Accept).Call(NodeFactory.NullForgiving(self.Member(Kept)));
            yield return Cs.If(self.Member(Found), Cs.Body(Cs.Statement(push)));
        }
    }
}
