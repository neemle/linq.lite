namespace LinqLite.Oracle;

public sealed record OracleProgram(string Source, int Chains)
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

        return new OracleProgram(ProgramWriter.Write(chains), chains.Count);
    }
}
