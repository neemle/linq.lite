using System.Collections.Immutable;
using System.Reflection.Emit;
using System.Reflection.Metadata;

namespace LinqLite.Integration;

public sealed class FlowGraph
{
    private readonly ImageMethod _method;

    private readonly ImmutableArray<BasicBlock> _blocks;

    private readonly int[] _blockOf;

    private readonly Lazy<HashSet<int>[]> _after;

    public FlowGraph(ImageMethod method, Func<IlInstruction, bool> ends)
    {
        _method = method;
        (_blocks, _blockOf) = BlockBuilder.Build(method, ends);
        _after = new Lazy<HashSet<int>[]>(PostDominators);
    }

    public ImmutableArray<IlInstruction> Code => _method.Code;

    public int BlockOf(int instruction) => _blockOf[instruction];

    public IEnumerable<int> Reaching(int instruction, Func<int, bool> defines)
    {
        var seen = new HashSet<int>();
        var pending = new Stack<(int Block, int From)>([(BlockOf(instruction), instruction - 1)]);
        while (pending.TryPop(out var at))
        {
            var index = at.From;
            while (index >= _blocks[at.Block].First && !defines(index))
            {
                index--;
            }

            if (index >= _blocks[at.Block].First)
            {
                yield return index;
                continue;
            }

            foreach (var previous in Enumerable.Range(0, _blocks.Length).Where(b => Edges(b).Contains(at.Block)))
            {
                if (seen.Add(previous))
                {
                    pending.Push((previous, _blocks[previous].Last));
                }
            }
        }
    }

    public int LastOf(int block) => _blocks[block].Last;

    public bool Returns(int block) => Reached([block])
        .Any(b => !_blocks[b].Ends && _method.Code[_blocks[b].Last].Code == OpCodes.Ret);

    public bool InLoop(int block) => Reached(Edges(block)).Contains(block);

    public bool InHandler(int block)
    {
        var offset = _method.Code[_blocks[block].First].Offset;
        return _method.Regions.Any(region =>
            (offset >= region.HandlerOffset && offset < region.HandlerOffset + region.HandlerLength)
            || (region.Kind == ExceptionRegionKind.Filter
                && offset >= region.FilterOffset && offset < region.HandlerOffset));
    }

    public (int Block, bool Jumped)? Controller(int block)
    {
        var seen = new HashSet<int> { block };
        var level = new List<int> { block };
        while (level.Count > 0)
        {
            level = [.. level.SelectMany(Predecessors).Where(seen.Add).OrderDescending()];
            foreach (var candidate in level)
            {
                if (Decides(candidate, block) is { } jumped)
                {
                    return (candidate, jumped);
                }
            }
        }

        return null;
    }

    private bool? Decides(int branch, int block)
    {
        var from = _blocks[branch];
        var last = _method.Code[from.Last];
        if (from.Ends || last.Code.FlowControl != FlowControl.Cond_Branch || _after.Value[branch].Contains(block))
        {
            return null;
        }

        for (var successor = 0; successor < from.Next.Count; successor++)
        {
            if (_after.Value[from.Next[successor]].Contains(block))
            {
                return successor < last.Targets.Length;
            }
        }

        return null;
    }

    private IEnumerable<int> Predecessors(int block) =>
        Enumerable.Range(0, _blocks.Length).Where(b => _blocks[b].Next.Contains(block));

    private IEnumerable<int> Edges(int block) => _blocks[block].Next.Concat(_blocks[block].Raised);

    private HashSet<int> Reached(IEnumerable<int> from)
    {
        var seen = new HashSet<int>();
        var pending = new Stack<int>(from);
        while (pending.TryPop(out var block))
        {
            if (seen.Add(block))
            {
                foreach (var next in Edges(block))
                {
                    pending.Push(next);
                }
            }
        }

        return seen;
    }

    private HashSet<int>[] PostDominators()
    {
        var all = Enumerable.Range(0, _blocks.Length).ToArray();
        var after = all.Select(b => _blocks[b].Next.Count == 0 ? [b] : new HashSet<int>(all)).ToArray();
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var block in all.Reverse().Where(b => _blocks[b].Next.Count > 0))
            {
                var next = new HashSet<int>(after[_blocks[block].Next[0]]);
                _blocks[block].Next.ForEach(successor => next.IntersectWith(after[successor]));
                next.Add(block);
                changed |= !next.SetEquals(after[block]);
                after[block] = next;
            }
        }

        return after;
    }
}
