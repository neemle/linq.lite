using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class SlotValues
{
    public const int AbsentItem = 1;

    public const int SeveralOperand = 2;

    public const int EmptyOperand = 0;

    public const int NullOperand = 3;

    private const string ItemName = "items";

    private const string ArrayName = "arrays";

    private const string ListName = "lists";

    public static readonly IReadOnlyList<int> Items = [0, AbsentItem, 2];

    public static IReadOnlyList<int> Operands(RootKind root, RootKind operand) =>
        root == operand ? [0, 1, SeveralOperand, 3, 4] : [0, 1, SeveralOperand, 3];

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
