using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

internal static class ConcatCastDifferential
{
    private static readonly int[]?[] Firsts = [null, [1, 2]];

    private static readonly int[]?[] Seconds = [null, [3]];

    private static readonly object?[] Operands = [null, new[] { 4, 5 }, "text"];

    internal static void Order()
    {
        foreach (var name in new[] { "Count", "ToArray" })
        {
            var program = Compiled(name);
            foreach (var first in Firsts)
                foreach (var second in Seconds)
                    foreach (var operand in Operands)
                        Compare(program, name, first, second, operand);
        }
    }

    private static Program Compiled(string name)
    {
        var array = new ArraySource(new ElementType("int"));
        var builder = PlanBuilder.From(array).Concat(array).Concat(array, new ElementType("object"));
        var outcome = SiteCompiler.Compile(name == "Count" ? builder.Count() : builder.ToArray());
        Harness.Require(outcome is Compiled, "the Concat site with a cast operand was not compiled: " + outcome);
        return ((Compiled)outcome).Program;
    }

    private static object? Terminal(IEnumerable<int> chain, string name) =>
        name == "Count" ? chain.Count() : chain.ToArray();

    private static void Compare(Program program, string name, int[]? first, int[]? second, object? operand)
    {
        var expected = RulesDifferential.Answer(
            () => Terminal(first!.Concat(second!).Concat((int[])operand!), name), []);
        object?[] arguments = [first, second, operand];
        var actual = RulesDifferential.Answer(() => new Interpreter(program, arguments, (_, _) => null).Run(), []);
        Harness.Require(expected == actual,
            $"{name}, first {Text(first)}, second {Text(second)}, operand {Text(operand)}: "
            + $"linq {expected} | program {actual}");
    }

    private static string Text(object? value) => RulesDifferential.Text(value);
}
