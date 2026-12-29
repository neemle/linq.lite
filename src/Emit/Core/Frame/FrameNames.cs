using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The names, types and kept values the frame of a closed site shares between its carrier and interceptors.
internal static class FrameNames
{
    public const string Carrier = "Carrier";

    public const string Chain = "chain";

    public const string Source = "source";

    public const string Stripe = "0";

    private static readonly HashSet<ArgumentKind> Numbers =
        [ArgumentKind.Count, ArgumentKind.Size, ArgumentKind.Limit, ArgumentKind.Range];

    private static readonly HashSet<ArgumentKind> Objects =
        [ArgumentKind.Delegate, ArgumentKind.Sequence, ArgumentKind.Operand, ArgumentKind.Comparer];

    public static CsType CarrierType => Cs.Type(Carrier);

    public static CsType Sequence(string element) => Cs.Generic("IEnumerable", TypeText.Parse(element));

    public static CsType Returned(LinkNode node) =>
        node.Returns is { } type ? TypeText.Parse(type) : Sequence(node.Output);

    public static IEnumerable<FrameValue> Values(LinkNode node) => node.Arguments.Select((argument, at) =>
    {
        var type = TypeText.Parse(argument.Type);
        var declared = Objects.Contains(argument.Kind) ? Cs.Nullable(type) : type;
        var local = node.LocalOf(at);
        return new FrameValue(type, declared, local, "_" + local, !Numbers.Contains(argument.Kind));
    });

    public static CsExpression Held(string field) => Cs.Id(Chain).Member(field);
}
