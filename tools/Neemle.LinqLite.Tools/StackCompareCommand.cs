using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// Reads the stack of every samples/Stack row, generator off and on, and fails when a row takes more with it on.
internal sealed class StackCompareCommand(ToolContext? context = null) : ICommand
{
    public string Name => "stack-compare";

    public int Run(string[] args)
    {
        if (args.Length is not (3 or 5))
        {
            throw new ToolFailure("usage: stack-compare <label> <off dll> <on dll> [<off binary> <on binary>]");
        }

        var names = StackPaths.Names(Answer(args[1], "--paths"), Answer(args[2], "--paths"));
        var rows = args[1..].Chunk(2).SelectMany(pair => Measure(names, pair[0], pair[1])).ToList();
        return Publish(args[0], rows, context ?? ToolContext.Process);
    }

    public static int Publish(string label, IReadOnlyList<StackRow> rows, ToolContext tool)
    {
        StepSummary.Publish(StackSummary.Build(label, rows), tool);
        var worse = rows.Count(row => row.IsWorse);
        if (worse > 0)
        {
            tool.Output.WriteLine($"::error title=Stack {label}::{worse} rows take more stack than System.Linq");
        }

        return worse > 0 ? 1 : 0;
    }

    private static IEnumerable<StackRow> Measure(IReadOnlyList<string> names, string off, string on)
    {
        return StackState.Of(off).SelectMany(state => names.Select(
            name => StackRow.Of(state.Name, name, Sample(off, name, state), Sample(on, name, state))));
    }

    private static StackSample Sample(string binary, string name, StackState state)
    {
        var calls = state.WarmCalls.ToString(CultureInfo.InvariantCulture);
        return StackSample.Parse(name, Answer(binary, [name, calls], state.Variables));
    }

    private static string Answer(string binary, params string[] arguments)
    {
        return Answer(binary, arguments, null);
    }

    private static string Answer(string binary, string[] arguments, IReadOnlyDictionary<string, string>? variables)
    {
        var command = StackState.Command(binary);
        var result = ProcessRunner.Capture(command[0], [.. command.Skip(1), .. arguments], variables);
        return result.ExitCode == 0
            ? result.Output
            : throw new ToolFailure($"{binary} {string.Join(' ', arguments)} failed: {result.Errors}");
    }
}
