using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The answers a generated root gives from its bounds, without a loop that counts.
internal static class RootTerminal
{
    public static IEnumerable<CsStatement> Count(ChainShape shape, TerminalExit exit) => exit.Answer(Length(shape));

    public static IEnumerable<CsStatement> MappedCount(ChainShape shape, TerminalExit exit)
    {
        var body = new List<CsStatement>();
        FusedLoop.Stages(shape, true, body);
        return [.. FusedLoop.Over(shape, body), .. exit.Answer(Length(shape))];
    }

    private static CsExpression Length(ChainShape shape) => Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
}
