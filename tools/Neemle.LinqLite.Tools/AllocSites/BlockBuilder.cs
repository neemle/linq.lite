using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection.Emit;
using System.Reflection.Metadata;

namespace Neemle.LinqLite.Tools;

internal sealed class BlockBuilder
{
    private readonly ImageMethod _method;

    private readonly ImmutableArray<IlInstruction> _code;

    private readonly Dictionary<int, int> _index;

    private readonly List<BasicBlock> _blocks = [];

    private readonly int[] _blockOf;

    private BlockBuilder(ImageMethod method, Func<IlInstruction, bool> ends)
    {
        _method = method;
        _code = method.Code;
        _index = _code.Select((instruction, index) => (instruction.Offset, index)).ToDictionary();
        _blockOf = new int[_code.Length];
        Split(Leaders(ends));
        foreach (var block in _blocks)
        {
            block.Ends = ends(_code[block.Last]);
            if (!block.Ends)
            {
                Connect(block);
            }

            Raise(block);
        }
    }

    public static (ImmutableArray<BasicBlock> Blocks, int[] BlockOf) Build(
        ImageMethod method,
        Func<IlInstruction, bool> ends)
    {
        var builder = new BlockBuilder(method, ends);
        return ([.. builder._blocks], builder._blockOf);
    }

    private SortedSet<int> Leaders(Func<IlInstruction, bool> ends)
    {
        var leaders = new SortedSet<int> { 0 };
        for (var index = 0; index < _code.Length; index++)
        {
            var instruction = _code[index];
            leaders.UnionWith(instruction.Targets.Select(target => _index[target]));
            if (ends(instruction) || instruction.Code.FlowControl is FlowControl.Branch
                or FlowControl.Cond_Branch or FlowControl.Return or FlowControl.Throw)
            {
                leaders.Add(index + 1);
            }
        }

        foreach (var region in _method.Regions)
        {
            leaders.UnionWith(Bounds(region).Where(_index.ContainsKey).Select(offset => _index[offset]));
        }

        leaders.RemoveWhere(leader => leader >= _code.Length);
        return leaders;
    }

    private static int[] Bounds(ExceptionRegion region) =>
    [
        region.TryOffset,
        region.TryOffset + region.TryLength,
        region.HandlerOffset,
        region.HandlerOffset + region.HandlerLength,
        region.Kind == ExceptionRegionKind.Filter ? region.FilterOffset : region.HandlerOffset,
    ];

    private void Split(SortedSet<int> leaders)
    {
        var starts = leaders.ToArray();
        for (var block = 0; block < starts.Length; block++)
        {
            var end = block + 1 < starts.Length ? starts[block + 1] : _code.Length;
            _blocks.Add(new BasicBlock(starts[block], end - 1));
            Array.Fill(_blockOf, block, starts[block], end - starts[block]);
        }
    }

    private int At(int offset) => _blockOf[_index[offset]];

    private void Connect(BasicBlock block)
    {
        var last = _code[block.Last];
        var flow = last.Code.FlowControl;
        if (last.Code == OpCodes.Endfinally)
        {
            block.Next.AddRange(Resumed(last.Offset));
        }
        else if (last.Code == OpCodes.Leave || last.Code == OpCodes.Leave_S)
        {
            block.Next.AddRange(Left(last));
        }
        else if (flow is not (FlowControl.Return or FlowControl.Throw))
        {
            block.Next.AddRange(last.Targets.Select(At));
            if (flow != FlowControl.Branch && block.Last + 1 < _code.Length)
            {
                block.Next.Add(_blockOf[block.Last + 1]);
            }
        }
    }

    private IEnumerable<int> Left(IlInstruction leave)
    {
        var target = leave.Targets[0];
        var finals = _method.Regions
            .Where(region => region.Kind == ExceptionRegionKind.Finally
                && Tried(region, leave.Offset) && !Tried(region, target))
            .Select(region => At(region.HandlerOffset));
        return finals.Append(At(target));
    }

    private IEnumerable<int> Resumed(int offset)
    {
        foreach (var region in _method.Regions.Where(r => r.Kind == ExceptionRegionKind.Finally && Handled(r, offset)))
        {
            var leaves = _code.Where(instruction =>
                (instruction.Code == OpCodes.Leave || instruction.Code == OpCodes.Leave_S)
                && Tried(region, instruction.Offset) && !Tried(region, instruction.Targets[0]));
            foreach (var leave in leaves)
            {
                yield return At(leave.Targets[0]);
            }
        }
    }

    private void Raise(BasicBlock block)
    {
        var offset = _code[block.First].Offset;
        var handlers = _method.Regions
            .Where(region => region.Kind is ExceptionRegionKind.Catch or ExceptionRegionKind.Filter
                && Tried(region, offset))
            .Select(region => At(region.HandlerOffset));
        block.Raised.AddRange(handlers);
    }

    private static bool Tried(ExceptionRegion region, int offset) =>
        offset >= region.TryOffset && offset < region.TryOffset + region.TryLength;

    private static bool Handled(ExceptionRegion region, int offset) =>
        offset >= region.HandlerOffset && offset < region.HandlerOffset + region.HandlerLength;
}
