using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailState
{
    private const string Accumulator = "_acc";
    private const string List = "_list";
    private const string Buffer = "_buffer";

    public static IEnumerable<(string Name, CsType Type)> Fields(ChainShape shape, string output)
    {
        var kind = shape.Plan.Terminal.Kind;
        yield return (Accumulator, Cs.Type(TerminalForms.AccumulatesFlag(kind) ? "bool" : "int"));
        if (TerminalForms.ReturnsElement(kind))
        {
            yield return (TailBuilder.Result, Cs.Nullable(TypeText.Parse(output)));
        }

        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            if (Held(kind) is { } name)
            {
                yield return (name, Cs.Nullable(TypeText.Parse(argument.TypeText)));
            }
        }

        if (kind == TerminalKind.ToList)
        {
            var element = TypeText.Parse(output);
            yield return TailTerminal.Buffered(shape)
                ? (Buffer, Cs.Nullable(Cs.Array(element, 1)))
                : (List, Cs.Nullable(Cs.Generic("global::System.Collections.Generic.List", element)));
        }
    }

    public static IEnumerable<CsStatement> Clears(ChainShape shape)
    {
        var self = NodeFactory.This();
        var kind = shape.Plan.Terminal.Kind;
        if (kind == TerminalKind.ToList)
        {
            var held = TailTerminal.Buffered(shape) ? Buffer : List;
            yield return Cs.Statement(Cs.Assign(self.Member(held), Cs.Literal(null)));
        }

        if (Held(kind) is { } name)
        {
            var cleared = TerminalForms.TakesPredicate(kind) ? Cs.Literal(null) : NodeFactory.Default();
            yield return Cs.Statement(Cs.Assign(self.Member(name), cleared));
        }

        if (TerminalForms.ReturnsElement(kind))
        {
            yield return Cs.Statement(Cs.Assign(self.Member(TailBuilder.Result), NodeFactory.Default()));
        }

        if (Matches(kind))
        {
            yield return Cs.Statement(Cs.Assign(self.Member(Accumulator), NodeFactory.Default()));
        }
    }

    private static string? Held(TerminalKind kind) => TerminalForms.Argument(kind) switch
    {
        TerminalArgumentForm.Predicate => TailBuilder.Predicate,
        TerminalArgumentForm.Value => TailBuilder.Value,
        _ => null,
    };

    private static bool Matches(TerminalKind kind) =>
        TerminalForms.Only(kind) || (TerminalForms.ReturnsElement(kind) && TerminalForms.TakesPredicate(kind));
}
