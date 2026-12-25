using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The names the frame of a closed site shares between its carrier and its interceptors.
internal static class FrameNames
{
    public const string Carrier = "Carrier";

    public const string Chain = "chain";

    public const string Source = "source";

    public const string Stripe = "0";

    public static CsType CarrierType => Cs.Type(Carrier);

    public static CsType Sequence(string element) => Cs.Generic("IEnumerable", TypeText.Parse(element));

    public static string Field(StageNode node) => "_" + node.Local;

    public static CsExpression Held(string field) => Cs.Id(Chain).Member(field);
}
