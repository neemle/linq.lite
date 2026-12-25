using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace LinqLite.Generator;

// SPIKE: writes a bound expression again from what the compiler bound, so that usings, overloads and the checked
// context of the call site cannot change it. Null is a refusal: every node outside this list keeps the delegate.
internal sealed class LambdaTranscript(Compilation compilation, IParameterSymbol parameter, string name)
{
    public string? Write(IOperation operation) => operation.ConstantValue.HasValue
        ? LiteralText.Of(operation, Named(operation.Type))
        : operation switch
        {
            IParameterReferenceOperation read =>
                SymbolEqualityComparer.Default.Equals(read.Parameter, parameter) ? name : null,
            IBinaryOperation binary => Binary(binary),
            IUnaryOperation unary => Unary(unary),
            IConversionOperation conversion => Conversion(conversion),
            IConditionalOperation conditional => Conditional(conditional),
            IPropertyReferenceOperation read => Property(read),
            IFieldReferenceOperation read => Field(read),
            _ => null,
        };

    private string? Binary(IBinaryOperation binary)
    {
        if (binary.OperatorMethod is not null || binary.IsLifted || OperatorText.Of(binary.OperatorKind) is not { } op)
        {
            return null;
        }

        return Write(binary.LeftOperand) is { } left && Write(binary.RightOperand) is { } right
            ? Context(binary.IsChecked, "(" + left + ") " + op + " (" + right + ")")
            : null;
    }

    private string? Unary(IUnaryOperation unary)
    {
        if (unary.OperatorMethod is not null || unary.IsLifted || OperatorText.Of(unary.OperatorKind) is not { } op)
        {
            return null;
        }

        return Write(unary.Operand) is { } value ? Context(unary.IsChecked, op + "(" + value + ")") : null;
    }

    private string? Conversion(IConversionOperation conversion)
    {
        if (conversion.OperatorMethod is not null || conversion.IsTryCast || Named(conversion.Type) is not { } type)
        {
            return null;
        }

        return Write(conversion.Operand) is { } value
            ? Context(conversion.IsChecked, "(" + type + ")(" + value + ")")
            : null;
    }

    private string? Conditional(IConditionalOperation conditional)
    {
        if (conditional.IsRef || conditional.WhenFalse is null)
        {
            return null;
        }

        return Write(conditional.Condition) is { } test && Write(conditional.WhenTrue) is { } first
            && Write(conditional.WhenFalse) is { } second
                ? "((" + test + ") ? (" + first + ") : (" + second + "))"
                : null;
    }

    private string? Property(IPropertyReferenceOperation read) =>
        read.Arguments.Length == 0 && read.Property.GetMethod is { } getter && Visible(getter)
            ? Member(read.Instance, read.Property, read.Property.Name)
            : null;

    private string? Field(IFieldReferenceOperation read) =>
        Member(read.Instance, read.Field, (read.Field.CorrespondingTupleField ?? read.Field).Name);

    // Instance members only: a static one can move the moment a type initialiser runs.
    private string? Member(IOperation? instance, ISymbol member, string written)
    {
        if (instance?.Type is not { } receiver || !Readable(member) || Named(receiver) is null
            || Write(instance) is not { } value)
        {
            return null;
        }

        return "(" + Seen(value, receiver, member.ContainingType) + ").@" + written;
    }

    private bool Readable(ISymbol member) => !member.IsStatic && Visible(member) && !IsMarked(member)
        && Named(member.ContainingType) is not null;

    // An inherited member is read through its own type: a member that hides it may be invisible at the call site only.
    private string Seen(string value, ITypeSymbol receiver, INamedTypeSymbol containing) =>
        receiver.IsValueType || receiver.TypeKind == TypeKind.Array
        || SymbolEqualityComparer.Default.Equals(receiver, containing)
            ? value
            : "(" + Named(containing) + ")(" + value + ")";

    private static string Context(bool isChecked, string expression) =>
        (isChecked ? "checked(" : "unchecked(") + expression + ")";

    private bool Visible(ISymbol symbol) => compilation.IsSymbolAccessibleWithin(symbol, compilation.Assembly);

    // The type as the generated file can write it, or null where it cannot.
    private string? Named(ITypeSymbol? type) => type is not null && IsAllowed(type)
        ? type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
        : null;

    private bool IsAllowed(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => IsAllowed(array.ElementType),
        INamedTypeSymbol named => named is { IsAnonymousType: false, IsFileLocal: false }
            && named.TypeKind != TypeKind.Error && Visible(named) && !IsMarked(named)
            && named.TypeArguments.All(IsAllowed)
            && (named.ContainingType is null || IsAllowed(named.ContainingType)),
        _ => false,
    };

    // A use would report a diagnostic in the generated file.
    private static bool IsMarked(ISymbol symbol) => symbol.GetAttributes().Any(attribute =>
        attribute.AttributeClass?.Name is "ObsoleteAttribute" or "ExperimentalAttribute");
}
