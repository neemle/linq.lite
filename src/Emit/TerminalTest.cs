using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TerminalTest
{
    public static void Refuse(ChainShape shape, string current, List<CsStatement> body)
    {
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            var accepted = Cs.Id(argument.Name).Call(Cs.Id(current));
            body.Add(Cs.If(Cs.Unary(CsOperator.Not, accepted), Cs.Body(Cs.Continue())));
        }
    }
}
