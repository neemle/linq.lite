using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    private static CsStatement LowerThrow(Throw thrown)
    {
        var (type, message) = thrown.Kind switch
        {
            ThrowKind.ArgumentNull => ("ArgumentNullException", thrown.ParameterName),
            ThrowKind.ArgumentOutOfRange => ("ArgumentOutOfRangeException", thrown.ParameterName),
            ThrowKind.NoElements => ("InvalidOperationException", "Sequence contains no elements"),
            ThrowKind.NoMatch => ("InvalidOperationException", "Sequence contains no matching element"),
            ThrowKind.MoreThanOne => ("InvalidOperationException", "Sequence contains more than one element"),
            ThrowKind.MoreThanOneMatch => ("InvalidOperationException", "Sequence contains more than one matching element"),
            _ => throw new InvalidOperationException("the lowering has no exception for " + thrown.Kind),
        };
        var arguments = message == null ? System.Array.Empty<CsExpression>() : new[] { Cs.Literal(message) };
        return Cs.Throw(new CsExpression(ExpressionKind.New, "", arguments) { Type = Cs.RawType("global::System." + type) });
    }

    private CsStatement LowerNullCheck(NullCheck check) =>
        Cs.Statement(Cs.RawExpression("global::System.ArgumentNullException.ThrowIfNull").Call(Lower(check.Value), Cs.Literal(check.ParameterName)));
}
