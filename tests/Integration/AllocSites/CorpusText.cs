using System.Collections.Immutable;
using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

// The text of one chain over a parameter: its expression, the parameters it reads and their type parameters.
internal sealed class CorpusText
{
    private const string Accumulator = FormSignatures.Accumulated;

    private const string Result = FormSignatures.Selected;

    private static readonly Dictionary<OperatorKind, string> Bounds = new()
    {
        { OperatorKind.Skip, "int" },
        { OperatorKind.Take, "int" },
        { OperatorKind.TakeRange, "global::System.Range" },
    };

    private readonly Shape _shape;

    private readonly string _mark;

    private readonly ImmutableArray<string> _elements;

    private readonly List<string> _names = [];

    private readonly List<string> _types = [];

    // The gate is a condition the first lambda asks before the lambda it was given.
    public CorpusText(Shape shape, string mark, string? gate = null)
    {
        _shape = shape;
        _mark = mark;
        _elements = CorpusElements.Of(shape, mark);
        var expression = Declared("source", Root(shape.Root, _elements[0]));
        for (var position = 0; position < shape.Operators.Count; position++)
        {
            var argument = Declared("p" + position, Argument(position));
            var written = gate is null || position > 0 ? argument : Gated(gate, argument);
            expression += "." + OperatorTraits.Method(shape.Operators[position]) + "(" + written + ")";
        }

        Expression = expression + "." + TerminalForms.Method(shape.Terminal) + "(" + Terminal() + ")";
    }

    public string Expression { get; }

    public bool Rejected => _shape.Terminal == TerminalKind.Sum && _elements[^1] != CorpusElements.Int;

    public string Names => string.Join(", ", _names);

    public IEnumerable<string> Parameters => _types.Zip(_names, (type, name) => type + " " + name);

    public IEnumerable<string> Generics =>
        CorpusElements.Generics([.. _elements, .. Signature.TypeParameters]);

    private FormSignature Signature => FormSignatures.Of(TerminalForms.Argument(_shape.Terminal));

    private static string Root(RootKind root, string element) => root switch
    {
        RootKind.Array => element + "[]",
        RootKind.List => "List<" + element + ">",
        _ => throw new NotSupportedException("the corpus has no source type for " + root),
    };

    private static string Lambda(OperatorKind op, string element, string result) =>
        "Func<" + element + (OperatorTraits.Indexed(op) ? ", int, " : ", ") + result + ">";

    private string Declared(string name, string type)
    {
        _names.Add(name + _mark);
        _types.Add(type);
        return name + _mark;
    }

    private string Gated(string gate, string lambda) => OperatorTraits.Filters(_shape.Operators[0])
        ? "x => " + gate + " && " + lambda + "(x)"
        : "x => " + gate + " ? " + lambda + "(x) : " + lambda + "(x)";

    private string Argument(int position)
    {
        var op = _shape.Operators[position];
        var element = _elements[position];
        return op switch
        {
            _ when OperatorTraits.Filters(op) => Lambda(op, element, "bool"),
            _ when OperatorTraits.Maps(op) => Lambda(op, element, _elements[position + 1]),
            _ when Bounds.TryGetValue(op, out var bound) => bound,
            OperatorKind.Append or OperatorKind.Prepend => element,
            OperatorKind.Concat => Root(_shape.OperandAt(position), element),
            _ => throw new NotSupportedException("the corpus has no argument for " + op),
        };
    }

    private string Terminal() => string.Join(", ", Signature.Arguments.Select(argument =>
        Declared(argument.Name, argument.Type(_elements[^1], Accumulator, Result))));
}
