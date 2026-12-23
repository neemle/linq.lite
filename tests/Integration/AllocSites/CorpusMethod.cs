using System.Collections.Immutable;
using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration;

internal sealed record CorpusMethod(
    ImmutableArray<string> TypeParameters,
    ImmutableArray<string> Parameters,
    string Expression)
{
    public static string? Refusal(Shape shape, CorpusLayout layout)
    {
        if (!shape.Accepted)
        {
            return "the unit table refuses the chain";
        }

        if (RootType(shape.Root, "int") is null)
        {
            return "the corpus writer has no root type for " + shape.Root;
        }

        return shape.Terminal == TerminalKind.Sum && layout != CorpusLayout.ClosedValue && LastSelect(shape) < 0
            ? "Sum needs an int element and the chain has no Select that can produce one"
            : null;
    }

    public static CorpusMethod Of(Shape shape, CorpusLayout layout)
    {
        var element = layout switch
        {
            CorpusLayout.ClosedValue => "int",
            CorpusLayout.ClosedReference => "string",
            _ => "T0",
        };
        var method = new CorpusMethod(
            layout == CorpusLayout.Generic ? [element] : [],
            [RootType(shape.Root, element) + " source"],
            "source");
        for (var index = 0; index < shape.Operators.Count; index++)
        {
            (method, element) = method.Linked(shape, layout, index, element);
        }

        return method.Ended(shape.Terminal, element);
    }

    public string Declaration(string name)
    {
        var generics = TypeParameters.IsEmpty ? string.Empty : "<" + string.Join(", ", TypeParameters) + ">";
        return "    public static void " + name + generics + "(" + string.Join(", ", Parameters) + ") =>\n"
            + "        _ = " + Expression + ";\n";
    }

    private static string? RootType(RootKind root, string element) => root switch
    {
        RootKind.Array => element + "[]",
        RootKind.List => "List<" + element + ">",
        _ => null,
    };

    private static int LastSelect(Shape shape) => shape.Operators
        .Select((op, index) => op == OperatorKind.Select ? index : -1)
        .DefaultIfEmpty(-1)
        .Max();

    private (CorpusMethod Method, string Element) Linked(
        Shape shape,
        CorpusLayout layout,
        int index,
        string element)
    {
        var op = shape.Operators[index];
        var types = TypeParameters;
        var next = element;
        var result = "bool";
        if (op == OperatorKind.Select)
        {
            var counted = shape.Terminal == TerminalKind.Sum && index == LastSelect(shape);
            next = counted ? "int" : layout == CorpusLayout.Generic ? "T" + types.Length : element;
            types = layout == CorpusLayout.Generic && !counted ? types.Add(next) : types;
            result = next;
        }

        var parameter = "Func<" + element + ", " + result + "> p" + index;
        var method = new CorpusMethod(types, Parameters.Add(parameter), Expression + "." + op + "(p" + index + ")");
        return (method, next);
    }

    private CorpusMethod Ended(TerminalKind terminal, string element)
    {
        var (parameter, argument) = TerminalForms.Argument(terminal) switch
        {
            TerminalArgumentForm.Predicate => ("Func<" + element + ", bool> match", "match"),
            TerminalArgumentForm.Index => ("int index", "index"),
            TerminalArgumentForm.Value => (element + " value", "value"),
            _ => (string.Empty, string.Empty),
        };
        var parameters = parameter.Length == 0 ? Parameters : Parameters.Add(parameter);
        var call = Expression + "." + TerminalForms.Method(terminal) + "(" + argument + ")";
        return new CorpusMethod(TypeParameters, parameters, call);
    }
}
