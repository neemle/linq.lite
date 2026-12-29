namespace Neemle.LinqLite.Tools;

internal sealed record StackRow(string State, string Name, StackSample Off, StackSample On)
{
    public bool IsWorse => On.Gap > Off.Gap || On.Depth < Off.Depth;

    public static StackRow Of(string state, string name, StackSample off, StackSample on)
    {
        return off.Answer == on.Answer
            ? new StackRow(state, name, off, on)
            : throw new ToolFailure($"{name}, {state}: the answers differ, off {off.Answer}, on {on.Answer}");
    }
}
