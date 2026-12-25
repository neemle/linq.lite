using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// The types of one plan; a type the generated file cannot write is read as one more type parameter (LINQ-382).
internal sealed class PlanTypes(Compilation compilation, ITypeSymbol root)
{
    private const string Prefix = "TUnwritten";

    private readonly List<ITypeSymbol> _types = [root];

    private readonly List<(ITypeSymbol Type, string Text)> _carried = [];

    public ITypeSymbol Root => _types[0];

    public ITypeSymbol Last => _types[^1];

    public void Add(ITypeSymbol type) => _types.Add(type);

    public void Widen(ITypeSymbol root) => _types[0] = root;

    public void AddRange(IEnumerable<ITypeSymbol> types) => _types.AddRange(types);

    public string Text(ITypeSymbol type) => TypeFormat.Text(Written(type));

    public ImmutableArray<TypeParameter> Parameters()
    {
        foreach (var type in _types)
        {
            Written(type);
        }

        var open = TypeParameterReader.Read(_types);
        var carried = _carried.Select((one, index) => new TypeParameter(
            Prefix + index, open.IsEmpty || TypeSupport.IsLost(one.Type, compilation)));
        return [.. open, .. carried];
    }

    // The placeholder of the one class no name of the generated file reaches, in a chain with no other such type.
    public string? Unwritten() => Parameters() is [{ Carried: true }] && _carried[0].Type is INamedTypeSymbol
    {
        TypeKind: TypeKind.Class,
    } only && TypeSupport.IsLost(only, compilation)
        ? Prefix + 0
        : null;

    public bool AreBound() => TypeSupport.AreBound(_types, compilation) && !HidesAParameter();

    public bool AreNamed(IReadOnlyList<ITypeSymbol> types) => TypeParameterReader.Read(types).IsEmpty
        && types.All(type => TypeSupport.IsWritten(type, compilation) && ReferenceEquals(Written(type), type));

    private bool HidesAParameter() =>
        Parameters().GroupBy(parameter => parameter.Name).Any(sameName => sameName.Skip(1).Any());

    private ITypeSymbol Written(ITypeSymbol type)
    {
        if (TypeSupport.IsCarried(type, compilation))
        {
            return Placeholder(type);
        }

        return type switch
        {
            IArrayTypeSymbol array => Rebuilt(array),
            INamedTypeSymbol { IsTupleType: true, TupleElements.Length: > 1 } tuple => RebuiltTuple(tuple),
            INamedTypeSymbol { TypeArguments.Length: > 0, IsUnboundGenericType: false } named => Rebuilt(named),
            _ => type,
        };
    }

    private ITypeSymbol Placeholder(ITypeSymbol type)
    {
        var bare = type.WithNullableAnnotation(NullableAnnotation.None);
        var text = TypeFormat.Text(bare);
        var index = _carried.FindIndex(
            one => one.Text == text && SymbolEqualityComparer.Default.Equals(one.Type, bare));
        if (index < 0)
        {
            index = _carried.Count;
            _carried.Add((bare, text));
        }

        var annotation = type.IsValueType ? NullableAnnotation.None : type.NullableAnnotation;
        return compilation.CreateErrorTypeSymbol(null, Prefix + index, 0).WithNullableAnnotation(annotation);
    }

    private ITypeSymbol Rebuilt(IArrayTypeSymbol array)
    {
        var element = Written(array.ElementType);
        return ReferenceEquals(element, array.ElementType)
            ? array
            : compilation.CreateArrayTypeSymbol(element, array.Rank, element.NullableAnnotation)
                .WithNullableAnnotation(array.NullableAnnotation);
    }

    private ITypeSymbol Rebuilt(INamedTypeSymbol named)
    {
        var arguments = named.TypeArguments;
        var written = arguments.Select(Written).ToImmutableArray();
        return Same(arguments, written)
            ? named
            : named.ConstructedFrom.Construct(written, named.TypeArgumentNullableAnnotations)
                .WithNullableAnnotation(named.NullableAnnotation);
    }

    private ITypeSymbol RebuiltTuple(INamedTypeSymbol tuple)
    {
        var elements = tuple.TupleElements;
        var types = elements.Select(element => element.Type).ToImmutableArray();
        var written = types.Select(Written).ToImmutableArray();
        return Same(types, written)
            ? tuple
            : compilation.CreateTupleTypeSymbol(
                    written,
                    [.. elements.Select(element => element.IsExplicitlyNamedTupleElement ? element.Name : null)],
                    elementNullableAnnotations: [.. written.Select(type => type.NullableAnnotation)])
                .WithNullableAnnotation(tuple.NullableAnnotation);
    }

    private static bool Same(ImmutableArray<ITypeSymbol> types, ImmutableArray<ITypeSymbol> written) =>
        types.Zip(written, ReferenceEquals).All(same => same);
}
