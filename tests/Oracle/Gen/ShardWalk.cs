using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Neemle.LinqLite.Tools;

namespace LinqLite.Oracle;

// One walk over the whole set, too large to hold as a list: the chains of one shard are kept, the others counted.
internal sealed class ShardWalk
{
    private readonly HashSet<Int128> ids = [];

    private readonly HashSet<string> reached = [];

    private readonly HashSet<string> otherMethods = new(StringComparer.Ordinal);

    private readonly List<string> repeated = [];

    private ShardWalk()
    {
    }

    public List<ChainSpec> Own { get; } = [];

    public int Records { get; private set; }

    public int OtherMethods => otherMethods.Count;

    public static ShardWalk Of(OracleSet set, ShardSpec shard)
    {
        var walk = new ShardWalk();
        foreach (var chain in set.Walk())
        {
            walk.Take(chain, shard);
        }

        walk.Check(set);
        return walk;
    }

    private void Take(ChainSpec chain, ShardSpec shard)
    {
        Records++;
        if (!ids.Add(MemoryMarshal.Read<Int128>(SHA256.HashData(Encoding.UTF8.GetBytes(chain.Id)))))
        {
            repeated.Add(chain.Id);
        }

        ReachedBranches.Add(reached, chain);
        if (shard.Owns(chain.Shape.Key))
        {
            Own.Add(chain);
        }
        else
        {
            otherMethods.Add(ChainGroups.Key(chain));
        }
    }

    private void Check(OracleSet set)
    {
        var expected = ExpectedCount.From(set);
        if (Records != expected)
        {
            throw new InvalidOperationException("The walk wrote " + Records + " chains but the unit table gives "
                + expected);
        }

        if (repeated.Count > 0)
        {
            throw new InvalidOperationException("Chain ids repeat: " + string.Join(", ", repeated.Distinct()));
        }

        var uncovered = Coverage.Required(set).Where(branch => !reached.Contains(branch)).ToList();
        if (uncovered.Count > 0)
        {
            throw new InvalidOperationException("Emitter branches no corpus entry reaches: "
                + string.Join("; ", uncovered));
        }
    }
}
