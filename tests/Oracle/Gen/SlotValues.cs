using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class SlotValues
{
    public const int AbsentItem = 1;

    public const int SeveralOperand = 2;

    public const int EmptyOperand = 0;

    public const int NullOperand = 3;

    public const int WholeRange = Largest;

    private const int Largest = 49;

    private const int Reversed = 50;

    private const int Shift = 100;

    private const string ItemName = "items";

    private const string ArrayName = "arrays";

    private const string ListName = "lists";

    public static readonly IReadOnlyList<int> Items = [0, AbsentItem, 2];

    // A generated operand takes its count, one of them rejected; an array or a list takes a place in its arrays.
    public static IReadOnlyList<int> Operands(RootKind root, RootKind operand) =>
        RootTraits.Generated(operand) ? [-1, 0, 1, 3]
        : root == operand ? [0, 1, SeveralOperand, 3, 4]
        : [0, 1, SeveralOperand, 3];

    // A range is one number: a hundred times its start plus its end, fifty more for an index from the end.
    public static IReadOnlyList<int> Ranges(int length) =>
    [
        .. new (int Start, int End)[]
        {
            (0, Largest), (1, length), (Math.Max(length - 1, 0), length + 1), (2, 2), (0, Reversed + 1), (1, Reversed),
            (length, Reversed), (Reversed + 1, Reversed), (Reversed + 2, Reversed + 1),
            (Reversed + length + 1, Reversed), (Reversed, 1), (Reversed + 2, 2),
        }.Select(range => (range.Start * Shift) + range.End).Distinct(),
    ];

    public static Range Cut(int code) => End(code / Shift)..End(code % Shift);

    private static Index End(int part)
    {
        var value = part % Reversed;
        return new Index(value == Largest ? int.MaxValue : value, part >= Reversed);
    }

    public static string Item(Shape shape, int link, string index) =>
        Name(ItemName, shape, shape.At(link)) + "[" + index + "]";

    public static string Operand(Shape shape, int link, string index) => shape.OperandAt(link) switch
    {
        RootKind.Range => "Enumerable.Range(7, " + index + ")",
        RootKind.Repeat => "Enumerable.Repeat(" + shape.At(link).Make("7") + ", " + index + ")",
        var operand => Name(Stem(operand), shape, shape.At(link)) + "[" + index + "]!",
    };

    // A Select before a link changes the element, so each element type has its own arrays of values.
    public static string Declarations(Shape shape)
    {
        var links = shape.Operators.Select((op, link) => (Op: op, Domain: shape.At(link), Link: link)).ToList();
        var items = links.Where(link => link.Op is OperatorKind.Append or OperatorKind.Prepend)
            .Select(link => link.Domain)
            .Distinct()
            .Select(domain => Held(shape, domain));
        var operands = links.Where(link => link.Op == OperatorKind.Concat)
            .Select(link => (shape.OperandAt(link.Link), link.Domain))
            .Where(pair => !RootTraits.Generated(pair.Item1))
            .Distinct()
            .Select(pair => Sequences(shape, pair.Item1, pair.Domain));
        return string.Concat(items.Concat(operands));
    }

    private static string Held(Shape shape, Domain domain)
    {
        // The source of a generated root is the two arguments of its call, no element of the chain.
        var first = domain == shape.At(0) && !RootTraits.Generated(shape.Root)
            ? "Trace.Held<" + domain.Type + ">(source)"
            : domain.Make("5");
        return "            var " + Name(ItemName, shape, domain) + " = new " + domain.Type + "[] { " + first + ", "
            + domain.Make("11") + ", " + domain.Make("0") + " };\n";
    }

    private static string Name(string stem, Shape shape, Domain domain) =>
        domain == shape.At(0) ? stem : stem + "Of" + domain.Name;

    private static string Stem(RootKind operand) => operand == RootKind.Array ? ArrayName : ListName;

    private static string Sequences(Shape shape, RootKind operand, Domain domain)
    {
        var type = ChainText.RootType(operand, domain);
        var opening = operand == RootKind.Array ? "new " + domain.Type + "[] { " : "new " + type + " { ";
        var values = new List<string>
        {
            opening + "}",
            opening + domain.Make("7") + " }",
            opening + domain.Make("9") + ", " + domain.Make("0") + ", " + domain.Make("4") + " }",
            "null",
        };
        if (operand == shape.Root)
        {
            values.Add(domain == shape.At(0) ? "source" : opening + domain.Make("6") + " }");
        }

        return "            var " + Name(Stem(operand), shape, domain) + " = new " + type + "?[] { "
            + string.Join(", ", values) + " };\n";
    }
}
