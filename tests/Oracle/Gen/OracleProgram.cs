using LinqLite.Emit;

namespace LinqLite.Oracle;

public sealed record OracleProgram(string Source, int Chains, int Interceptors, int Intercepted, int Refused)
{
    public static OracleProgram Build()
    {
        var chains = ChainWalk.All();
        var expected = ExpectedCount.FromTable();
        if (chains.Count != expected)
        {
            throw new InvalidOperationException("The walk wrote " + chains.Count + " chains but the unit table gives " + expected);
        }

        var duplicates = chains.GroupBy(chain => chain.Id).Where(group => group.Count() > 1).Select(group => group.Key).ToList();
        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException("Chain ids repeat: " + string.Join(", ", duplicates));
        }

        var uncovered = Coverage.Uncovered([]);
        if (uncovered.Count > 0)
        {
            throw new InvalidOperationException("Emitter branches no corpus entry reaches: " + string.Join("; ", uncovered));
        }

        var source = ProgramWriter.Write(chains);
        var methods = source.Split("private static string C").Length - 1;
        if (methods != expected)
        {
            throw new InvalidOperationException("The source holds " + methods + " chain methods but the unit table gives " + expected);
        }

        var intercepted = chains.Count(chain => UnitTable.Fold(chain.Root, chain.Operators, chain.Terminal).Accepted);
        return new OracleProgram(source, chains.Count, chains.Sum(chain => chain.Operators.Count + 1), intercepted, chains.Count - intercepted);
    }
}
