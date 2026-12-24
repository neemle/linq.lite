using System.Collections.Immutable;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal sealed record LinqCall(IMethodSymbol Method, OperatorKind? Operator, TerminalKind? Terminal)
{
    public ArgumentKind Argument => Parameters.Length == 0 ? ArgumentKind.None
        : Operator is OperatorKind.Chunk ? ArgumentKind.Size
        : Operator is OperatorKind.DefaultIfEmptyValue ? ArgumentKind.Fallback
        : Operator is { } op && OperatorTraits.Later(op) ? LaterCalls.Kind(Declared(Method).Parameters[1].Type)
        : KindOf(Method);

    public ImmutableArray<IParameterSymbol> Parameters => ParametersOf(Method);

    public static LinqCall? Bind(IMethodSymbol? method)
    {
        if (method is null)
        {
            return null;
        }

        var immutable = method.ReducedFrom is not null && IsImmutable(method.ContainingType);
        if (!immutable && !IsStaticForm(method.ReducedFrom ?? method))
        {
            return null;
        }

        var op = AsOperator(method) ?? (immutable ? null : LaterCalls.Of(Declared(method)));
        var terminal = immutable ? null : AsTerminal(method);
        return Made(method, op, terminal);
    }

    private static LinqCall? Made(IMethodSymbol method, OperatorKind? op, TerminalKind? terminal) =>
        op is null && terminal is null ? null : new LinqCall(method, op, terminal);

    internal static bool IsStaticForm(IMethodSymbol method) =>
        method is { ReducedFrom: null, IsExtensionMethod: true } && IsEnumerable(method.ContainingType);

    internal static bool IsEnumerable(INamedTypeSymbol type) =>
        IsNamedEnumerable(type) && type.ContainingAssembly.Name == "System.Linq";

    internal static bool IsImmutable(INamedTypeSymbol type) =>
        type is { Name: "ImmutableArrayExtensions", ContainingAssembly.Name: "System.Collections.Immutable" };

    internal static bool IsNamedEnumerable(INamedTypeSymbol type) =>
        type is
        {
            Name: "Enumerable",
            ContainingNamespace:
            {
                Name: "Linq",
                ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true }
            }
        };

    private static ImmutableArray<IParameterSymbol> ParametersOf(IMethodSymbol method) =>
        method.ReducedFrom is null ? method.Parameters.RemoveAt(0) : method.Parameters;

    private static IMethodSymbol Declared(IMethodSymbol method) => (method.ReducedFrom ?? method).OriginalDefinition;

    private static OperatorKind? AsOperator(IMethodSymbol method) =>
        ParametersOf(method).Length != 1
            ? null
            : (KindOf(method), method.Name, method.TypeArguments.Length) switch
            {
                (ArgumentKind.Count, "Skip", 1) => OperatorKind.Skip,
                (ArgumentKind.Count, "Take", 1) => OperatorKind.Take,
                (ArgumentKind.Range, "Take", 1) => OperatorKind.TakeRange,
                (ArgumentKind.Item, "Append", 1) => OperatorKind.Append,
                (ArgumentKind.Item, "Prepend", 1) => OperatorKind.Prepend,
                (ArgumentKind.Sequence, "Concat", 1) => OperatorKind.Concat,
                (ArgumentKind.Delegate, _, _) => AsDelegateOperator(method),
                _ => null,
            };

    private static ArgumentKind KindOf(IMethodSymbol method) => Declared(method).Parameters[1].Type switch
    {
        { SpecialType: SpecialType.System_Int32 } => ArgumentKind.Count,
        ITypeParameterSymbol => ArgumentKind.Item,
        INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T } =>
            ArgumentKind.Sequence,
        INamedTypeSymbol { Name: "Range", TypeArguments.Length: 0 } type when IsSystem(type) => ArgumentKind.Range,
        _ => ArgumentKind.Delegate,
    };

    private static OperatorKind? AsDelegateOperator(IMethodSymbol method)
    {
        if (ParametersOf(method)[0].Type is not INamedTypeSymbol { Name: "Func" } function || !IsSystem(function))
        {
            return null;
        }

        return function.TypeArguments.Length switch
        {
            2 => AsElementOperator(method, function),
            3 when TakesAnIndex(function) => AsIndexOperator(method, function),
            _ => null,
        };
    }

    private static bool TakesAnIndex(INamedTypeSymbol function) =>
        function.TypeArguments[1].SpecialType == SpecialType.System_Int32;

    private static OperatorKind? AsElementOperator(IMethodSymbol method, INamedTypeSymbol function) =>
        (method.Name, method.TypeArguments.Length) switch
        {
            ("Where", 1) when ReturnsBool(function) => OperatorKind.Where,
            ("Select", 2) => OperatorKind.Select,
            _ => null,
        };

    private static OperatorKind? AsIndexOperator(IMethodSymbol method, INamedTypeSymbol function) =>
        (method.Name, method.TypeArguments.Length) switch
        {
            ("Where", 1) when ReturnsBool(function) => OperatorKind.WhereIndexed,
            ("Select", 2) => OperatorKind.SelectIndexed,
            _ => null,
        };

    private static bool ReturnsBool(INamedTypeSymbol function) =>
        function.TypeArguments[function.TypeArguments.Length - 1].SpecialType == SpecialType.System_Boolean;

    private static TerminalKind? AsTerminal(IMethodSymbol method) =>
        ReductionCalls.Of(Declared(method)) ?? AsTabled(method);

    private static TerminalKind? AsTabled(IMethodSymbol method) => method.Name switch
    {
        "ToDictionary" => AsKeyedTerminal(method),
        "SequenceEqual" => AsSecondTerminal(method),
        _ => AsOtherTerminal(method),
    };

    private static TerminalKind? AsSecondTerminal(IMethodSymbol method)
    {
        var definition = Declared(method);
        var element = definition.TypeParameters[0];
        return definition.Parameters.Length == 2 || IsComparerOf(definition.Parameters[2].Type, element)
            ? TerminalKind.SequenceEqual
            : null;
    }

    // ToDictionary of a key selector, an element selector and a comparer, or of pair elements and a comparer.
    private static TerminalKind? AsKeyedTerminal(IMethodSymbol method)
    {
        var definition = Declared(method);
        var types = definition.TypeParameters;
        var arguments = definition.Parameters.Skip(1).Select(parameter => parameter.Type).ToArray();
        if (TakesPairs(method))
        {
            return TerminalKind.ToDictionaryElements;
        }

        var selectors = types.Length - 1;
        if (selectors < 1
            || arguments.Length < selectors
            || arguments.Length > selectors + 1
            || !Enumerable.Range(0, selectors).All(at => Selects(arguments[at], types[0], types[at + 1]))
            || (arguments.Length > selectors && !IsComparerOf(arguments[selectors], types[1])))
        {
            return null;
        }

        var form = selectors == 1 ? TerminalArgumentForm.KeySelector : TerminalArgumentForm.ElementSelectors;
        return TerminalForms.TryForm(form, method.Name, out var kind) ? kind : null;
    }

    // The KeyValuePair and the tuple overloads of ToDictionary: TKey and TValue are the parts of the element.
    public static bool TakesPairs(IMethodSymbol method)
    {
        var definition = Declared(method);
        var types = definition.TypeParameters;
        var parameters = definition.Parameters;
        return definition.Name == "ToDictionary"
            && types.Length == 2
            && parameters.Length is 1 or 2
            && parameters[0].Type is INamedTypeSymbol { TypeArguments.Length: 1 } sequence
            && IsPairOf(sequence.TypeArguments[0], types[0], types[1])
            && (parameters.Length == 1 || IsComparerOf(parameters[1].Type, types[0]));
    }

    private static bool IsPairOf(ITypeSymbol element, ITypeParameterSymbol key, ITypeParameterSymbol value) =>
        element is INamedTypeSymbol { TypeArguments.Length: 2 } pair
        && (pair.IsTupleType || pair.Name == "KeyValuePair")
        && SymbolEqualityComparer.Default.Equals(pair.TypeArguments[0], key)
        && SymbolEqualityComparer.Default.Equals(pair.TypeArguments[1], value);

    private static bool Selects(ITypeSymbol type, ITypeParameterSymbol source, ITypeParameterSymbol result) =>
        IsFunction(type)
        && ((INamedTypeSymbol)type).TypeArguments is var taken
        && SymbolEqualityComparer.Default.Equals(taken[0], source)
        && SymbolEqualityComparer.Default.Equals(taken[1], result);

    private static TerminalKind? AsOtherTerminal(IMethodSymbol method) => ParametersOf(method).Length switch
    {
        0 => AsPlainTerminal(method),
        1 => AsArgumentTerminal(method) ?? AsTrailingTerminal(method) ?? AsFoldTerminal(method),
        _ => AsTrailingTerminal(method) ?? AsFoldTerminal(method),
    };

    // An overload with a default value or a comparer behind what the terminal takes without one.
    private static TerminalKind? AsTrailingTerminal(IMethodSymbol method)
    {
        var definition = Declared(method);
        if (definition.TypeParameters.Length != 1)
        {
            return null;
        }

        var element = definition.TypeParameters[0];
        var last = definition.Parameters[definition.Parameters.Length - 1].Type;
        TerminalArgumentForm? form = definition.Parameters.Length switch
        {
            2 => TerminalArgumentForm.None,
            3 when IsPredicate(definition.Parameters[1].Type) => TerminalArgumentForm.Predicate,
            _ => null,
        };
        if (form is not { } named || !TerminalForms.TryForm(named, method.Name, out var kind))
        {
            return null;
        }

        var taken = SymbolEqualityComparer.Default.Equals(last, element)
            ? TerminalForms.TakesFallback(kind)
            : IsComparerOf(last, element) && TerminalForms.TakesComparer(kind);
        return taken ? kind : null;
    }

    private static bool IsComparerOf(ITypeSymbol type, ITypeParameterSymbol element) =>
        type is INamedTypeSymbol { Name: "IEqualityComparer", TypeArguments.Length: 1 } comparer
        && SymbolEqualityComparer.Default.Equals(comparer.TypeArguments[0], element);

    private static TerminalKind? AsFoldTerminal(IMethodSymbol method) =>
        FoldForms.Of(Declared(method)) is { } form
        && TerminalForms.TryForm(form, method.Name, out var kind)
            ? kind
            : null;

    private static TerminalKind? AsPlainTerminal(IMethodSymbol method)
    {
        if (!TerminalForms.TryForm(TerminalArgumentForm.None, method.Name, out var kind))
        {
            return null;
        }

        if (TerminalForms.OverInt(kind))
        {
            return AsIntTerminal(method, kind);
        }

        return method.TypeArguments.Length == 1 ? kind : null;
    }

    private static TerminalKind? AsIntTerminal(IMethodSymbol method, TerminalKind kind) =>
        (method.TypeArguments.Length == 0 && method.ReturnType.SpecialType == SpecialType.System_Int32)
        || IsOfCodeUnits(method, kind)
            ? kind
            : null;

    private static bool IsOfCodeUnits(IMethodSymbol method, TerminalKind kind) =>
        kind is TerminalKind.Min or TerminalKind.Max
        && method.TypeArguments.Length == 1
        && method.TypeArguments[0].SpecialType == SpecialType.System_Char;

    private static TerminalKind? AsArgumentTerminal(IMethodSymbol method)
    {
        var declared = Declared(method).Parameters[1].Type;
        if (method.TypeArguments.Length != 1 || ArgumentForm(declared) is not { } form)
        {
            return null;
        }

        return TerminalForms.TryForm(form, method.Name, out var kind) ? kind : null;
    }

    private static TerminalArgumentForm? ArgumentForm(ITypeSymbol declared) => declared switch
    {
        ITypeParameterSymbol => TerminalArgumentForm.Value,
        { SpecialType: SpecialType.System_Int32 } => TerminalArgumentForm.Index,
        INamedTypeSymbol { Name: "Index", TypeArguments.Length: 0 } type when IsSystem(type) =>
            TerminalArgumentForm.Index,
        _ when IsPredicate(declared) => TerminalArgumentForm.Predicate,
        _ => null,
    };

    private static bool IsPredicate(ITypeSymbol declared) =>
        IsFunction(declared)
        && ((INamedTypeSymbol)declared).TypeArguments[1].SpecialType == SpecialType.System_Boolean;

    private static bool IsFunction(ITypeSymbol type) =>
        type is INamedTypeSymbol { Name: "Func", TypeArguments.Length: 2 } function && IsSystem(function);

    private static bool IsSystem(INamedTypeSymbol type) =>
        type.ContainingNamespace is { Name: "System", ContainingNamespace.IsGlobalNamespace: true };
}
