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

    public static IReadOnlyList<int> Operands(RootKind root, RootKind operand) =>
        root == operand ? [0, 1, SeveralOperand, 3, 4] : [0, 1, SeveralOperand, 3];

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

    public static string Item(string index) => ItemName + "[" + index + "]";

    public static string Operand(RootKind operand, string index) => Name(operand) + "[" + index + "]!";

    public static string Declarations(Shape shape)
    {
        var domain = shape.At(0);
        var text = shape.Operators.Any(op => op is OperatorKind.Append or OperatorKind.Prepend)
            ? "            var " + ItemName + " = new " + domain.Type + "[] { Trace.Held<" + domain.Type
                + ">(source), " + domain.Make("11") + ", " + domain.Make("0") + " };\n"
            : string.Empty;
        return text + string.Concat((shape.Operands ?? []).Distinct().Select(operand => Sequences(shape, operand)));
    }

    private static string Name(RootKind operand) => operand == RootKind.Array ? ArrayName : ListName;

    private static string Sequences(Shape shape, RootKind operand)
    {
        var domain = shape.At(0);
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
            values.Add("source");
        }

        return "            var " + Name(operand) + " = new " + type + "?[] { " + string.Join(", ", values) + " };\n";
    }
}
