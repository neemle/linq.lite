namespace LinqLite.Oracle;

internal sealed record ChainGroup(string Class, bool Rowed, IReadOnlyList<ChainSpec> Chains)
{
    public ChainSpec First => Chains[0];

    public IEnumerable<Site> Sites => Rowed ? First.Sites : Chains.SelectMany(chain => chain.Sites);
}
