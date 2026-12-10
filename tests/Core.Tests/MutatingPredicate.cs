using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;

internal static class MutatingPredicate
{
    public static void LastReadsTheElementAgain()
    {
        foreach (var shape in new[] { "W", "WS" })
        {
            var plan = new PlanSpec(StaticSource.Array, shape, 0, "Last", 0).Plan();
            var outcome = SiteCompiler.Compile(plan);
            Harness.Require(outcome is Compiled, shape + " was not compiled");
            var linq = new[] { 1, 2, 3 };
            var chain = linq.Where(x => { linq[2] = 99; return true; });
            var expected = shape == "W" ? chain.Last() : chain.Select(x => x + 1).Last();
            var data = new[] { 1, 2, 3 };
            object? Slot(SlotId id, object?[] values)
            {
                if (id.Value == 0) { data[2] = 99; return true; }
                return (int)values[0]! + 1;
            }
            var actual = new Interpreter(((Compiled)outcome).Program, [data], Slot).Run();
            Harness.Require(Equals(expected, actual), $"{shape}: linq {expected} / program {actual}");
        }
    }
}
