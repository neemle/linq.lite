using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection.Emit;
using System.Reflection.Metadata;

namespace Neemle.LinqLite.Tools;

internal sealed class FlowGraph
{
    private readonly ImageMethod _method;

    private readonly ImmutableArray<BasicBlock> _blocks;

    private readonly int[] _blockOf;

    private readonly Lazy<HashSet<int>[]> _after;

    private readonly Lazy<HashSet<int>[]> _before;

    public FlowGraph(ImageMethod method, Func<IlInstruction, bool> ends)
    {
        _method = method;
        (_blocks, _blockOf) = BlockBuilder.Build(method, ends);
        _after = new Lazy<HashSet<int>[]>(PostDominators);
        _before = new Lazy<HashSet<int>[]>(Dominators);
    }

    public ImageMethod Method => _method;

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

            if (at.Block == 0)
            {
                yield return -1;
            }

            foreach (var previous in Predecessors(at.Block).Where(seen.Add))
            {
                pending.Push((previous, _blocks[previous].Last));
            }
        }
    }

    public int LastOf(int block) => _blocks[block].Last;

    public bool Returns(int block) => Reached([block])
        .Any(b => !_blocks[b].Ends && _method.Code[_blocks[b].Last].Code == OpCodes.Ret);

    public bool Caught(int block) => _blocks[block].Raised.Any(Returns);

    public bool InLoop(int block) => Reached(Edges(block)).Contains(block);

    public bool InHandler(int block)
    {
        var offset = _method.Code[_blocks[block].First].Offset;
        return _method.Regions.Any(region =>
            (offset >= region.HandlerOffset && offset < region.HandlerOffset + region.HandlerLength)
            || (region.Kind == ExceptionRegionKind.Filter
                && offset >= region.FilterOffset && offset < region.HandlerOffset));
    }

    public (int Block, bool Jumped)? Guarding(int block)
    {
        var edges =
            from branch in Enumerable.Range(0, _blocks.Length).Where(Branches)
            from successor in Enumerable.Range(0, _blocks[branch].Next.Count)
            where Guards(branch, successor, block)
            select (Branch: branch, Successor: successor);
        var inner = edges
            .OrderByDescending(edge => _before.Value[_blocks[edge.Branch].Next[edge.Successor]].Count)
            .Cast<(int Branch, int Successor)?>()
            .FirstOrDefault();
        return inner is { } found
            ? (found.Branch, found.Successor < _method.Code[_blocks[found.Branch].Last].Targets.Length)
            : null;
    }

    public bool Conditional(int block) => Enumerable.Range(0, _blocks.Length)
        .Where(Branches)
        .Any(branch => !_after.Value[branch].Contains(block)
            && _blocks[branch].Next.Any(next => _after.Value[next].Contains(block)));

    private bool Branches(int block) =>
        !_blocks[block].Ends && _method.Code[_blocks[block].Last].Code.FlowControl == FlowControl.Cond_Branch;

    private bool Guards(int branch, int successor, int block)
    {
        var next = _blocks[branch].Next;
        var target = next[successor];
        return next.Count(other => other == target) == 1
            && _before.Value[block].Contains(target)
            && Predecessors(target).All(from => from == branch || _before.Value[from].Contains(target));
    }

    private IEnumerable<int> Predecessors(int block) =>
        Enumerable.Range(0, _blocks.Length).Where(b => Edges(b).Contains(block));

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

    private HashSet<int>[] Dominators()
    {
        var into = Enumerable.Range(0, _blocks.Length).Select(b => Predecessors(b).ToList()).ToArray();
        return Meet(into, Enumerable.Range(0, _blocks.Length).Where(b => b > 0 && into[b].Count > 0));
    }

    private HashSet<int>[] PostDominators()
    {
        var from = _blocks.Select(block => block.Next).ToArray();
        return Meet(from, Enumerable.Range(0, _blocks.Length).Reverse().Where(b => from[b].Count > 0));
    }

    private static HashSet<int>[] Meet(IReadOnlyList<List<int>> into, IEnumerable<int> order)
    {
        var open = order.ToList();
        var all = Enumerable.Range(0, into.Count).ToArray();
        var sets = all.Select(b => open.Contains(b) ? new HashSet<int>(all) : [b]).ToArray();
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var block in open)
            {
                var next = new HashSet<int>(sets[into[block][0]]);
                into[block].ForEach(other => next.IntersectWith(sets[other]));
                next.Add(block);
                changed |= !next.SetEquals(sets[block]);
                sets[block] = next;
            }
        }

        return sets;
    }
}
